import { HttpErrorResponse } from '@angular/common/http';

import { errorMessage } from './error-message';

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
