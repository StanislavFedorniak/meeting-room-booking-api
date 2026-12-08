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
  if (!problem || typeof problem !== 'object' || !problem.title) {
    return `Request failed with status ${httpError.status}.`;
  }

  const details = [problem.detail, ...Object.values(problem.errors ?? {}).flat()].filter(
    (text): text is string => !!text,
  );

  return [problem.title, ...details].join(' ');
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
