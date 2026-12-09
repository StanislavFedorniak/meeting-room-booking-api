import { HttpErrorResponse } from '@angular/common/http';

import { ProblemDetails } from '../models/problem-details';

export function errorMessage(error: unknown): string {
  const httpError = findHttpError(error);
  if (!httpError) {
    return 'Something went wrong. Please try again.';
  }

  if (httpError.status === 0) {
    return 'The API is not reachable. Check that it is running.';
  }

  const problem = httpError.error as ProblemDetails | null;
  const hasProblem = !!problem && typeof problem === 'object';

  if (httpError.status === 401) {
    return (hasProblem && problem.detail) || 'Your session has expired. Please log in again.';
  }

  if (httpError.status === 403) {
    return ['You are not allowed to do this.', hasProblem ? problem.detail : undefined]
      .filter((text): text is string => !!text)
      .join(' ');
  }

  if (httpError.status === 503) {
    return (
      (hasProblem && problem.detail) ||
      'A service the API depends on is unavailable. Please try again later.'
    );
  }

  if (!hasProblem || !problem.title) {
    return `Request failed with status ${httpError.status}.`;
  }

  const details = [problem.detail, ...Object.values(problem.errors ?? {}).flat()].filter(
    (text): text is string => !!text,
  );

  return [problem.title, ...details].join(' ');
}

export function problemFieldErrors(error: unknown): Record<string, string[]> {
  const httpError = findHttpError(error);
  const problem = httpError?.error as ProblemDetails | null | undefined;
  if (httpError?.status !== 400 || !problem || typeof problem !== 'object' || !problem.errors) {
    return {};
  }

  const fieldErrors: Record<string, string[]> = {};
  for (const [key, messages] of Object.entries(problem.errors)) {
    const field = fieldName(key);
    fieldErrors[field] = [...(fieldErrors[field] ?? []), ...messages];
  }

  return fieldErrors;
}

function fieldName(key: string): string {
  const name = key.replace(/^\$\./, '');
  return name.charAt(0).toLowerCase() + name.slice(1);
}

function findHttpError(error: unknown): HttpErrorResponse | undefined {
  if (error instanceof HttpErrorResponse) {
    return error;
  }

  if (error instanceof Error && error.cause !== undefined) {
    return findHttpError(error.cause);
  }

  return undefined;
}
