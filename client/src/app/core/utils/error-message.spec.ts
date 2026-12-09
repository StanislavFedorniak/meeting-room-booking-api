import { HttpErrorResponse } from '@angular/common/http';

import { errorMessage, problemFieldErrors } from './error-message';

describe('problemFieldErrors', () => {
  it('returns validation errors per field with camelCase names', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: {
        title: 'One or more validation errors occurred.',
        errors: { Title: ['The Title field is required.'], end: ['End must be after start.'] },
      },
    });

    expect(problemFieldErrors(error)).toEqual({
      title: ['The Title field is required.'],
      end: ['End must be after start.'],
    });
  });

  it('maps JSON path keys to field names', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { title: 'Bad Request', errors: { '$.start': ['The JSON value could not be converted.'] } },
    });

    expect(problemFieldErrors(error)).toEqual({ start: ['The JSON value could not be converted.'] });
  });

  it('returns no field errors for conflicts and an unreachable API', () => {
    const conflict = new HttpErrorResponse({
      status: 409,
      error: { title: 'Conflict', detail: 'The room already has an active booking.' },
    });

    expect(problemFieldErrors(conflict)).toEqual({});
    expect(problemFieldErrors(new HttpErrorResponse({ status: 0 }))).toEqual({});
  });
});

describe('errorMessage', () => {
  it('combines the ProblemDetails title with validation errors', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: {
        title: 'One or more validation errors occurred.',
        errors: { date: ['The date field is required.'] },
      },
    });

    expect(errorMessage(error)).toBe(
      'One or more validation errors occurred. The date field is required.',
    );
  });

  it('uses the ProblemDetails title and detail', () => {
    const error = new HttpErrorResponse({
      status: 404,
      error: { title: 'Not Found', detail: 'Room 42 was not found.' },
    });

    expect(errorMessage(error)).toBe('Not Found Room 42 was not found.');
  });

  it('asks to log in again on 401 without details', () => {
    const error = new HttpErrorResponse({ status: 401, error: { title: 'Unauthorized' } });

    expect(errorMessage(error)).toBe('Your session has expired. Please log in again.');
  });

  it('uses the 401 detail for rejected credentials', () => {
    const error = new HttpErrorResponse({
      status: 401,
      error: { title: 'Unauthorized', detail: 'Invalid email or password.' },
    });

    expect(errorMessage(error)).toBe('Invalid email or password.');
  });

  it('explains a 403 and keeps its detail', () => {
    const error = new HttpErrorResponse({
      status: 403,
      error: { title: 'Forbidden', detail: 'Only the owner can cancel this booking.' },
    });

    expect(errorMessage(error)).toBe(
      'You are not allowed to do this. Only the owner can cancel this booking.',
    );
    expect(errorMessage(new HttpErrorResponse({ status: 403 }))).toBe(
      'You are not allowed to do this.',
    );
  });

  it('uses the 503 detail when an external provider is unavailable', () => {
    const error = new HttpErrorResponse({
      status: 503,
      error: {
        title: 'Service Unavailable',
        detail: 'The exchange-rate service is unavailable. Try again later.',
      },
    });

    expect(errorMessage(error)).toBe('The exchange-rate service is unavailable. Try again later.');
    expect(errorMessage(new HttpErrorResponse({ status: 503 }))).toBe(
      'A service the API depends on is unavailable. Please try again later.',
    );
  });

  it('reports an unreachable API', () => {
    expect(errorMessage(new HttpErrorResponse({ status: 0 }))).toContain('not reachable');
  });

  it('falls back to the status code when the body is not ProblemDetails', () => {
    expect(errorMessage(new HttpErrorResponse({ status: 502, error: 'Bad gateway' }))).toBe(
      'Request failed with status 502.',
    );
  });

  it('finds the HTTP error in the cause chain', () => {
    const cause = new HttpErrorResponse({ status: 0 });

    expect(errorMessage(new Error('wrapped', { cause }))).toContain('not reachable');
  });

  it('returns a generic message for other errors', () => {
    expect(errorMessage('boom')).toBe('Something went wrong. Please try again.');
  });
});
