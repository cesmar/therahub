import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from './api-error';

interface ProblemDetails {
  title: string;
  code?: string;
  errors?: Record<string, string[]>;
}

/** Turns failed API responses into `ApiError`. Other requests pass through untouched. */
export const apiErrorInterceptor: HttpInterceptorFn = (req, next) => {
  if (!isApiUrl(req.url)) {
    return next(req);
  }

  return next(req).pipe(
    catchError((error: unknown) =>
      throwError(() => (error instanceof HttpErrorResponse ? toApiError(error) : error)),
    ),
  );
};

function isApiUrl(url: string): boolean {
  const { apiUrl } = environment;
  return url === apiUrl || url.startsWith(`${apiUrl}/`) || url.startsWith(`${apiUrl}?`);
}

function toApiError({ status, error: body }: HttpErrorResponse): ApiError {
  if (status === 0) {
    return new ApiError(
      status,
      'network.unavailable',
      'No se pudo conectar con el servidor. Revisa tu conexión.',
    );
  }

  if (isProblemDetails(body)) {
    return new ApiError(status, body.code ?? `http.${status}`, body.title, body.errors ?? {});
  }

  if (status === 502 || status === 503 || status === 504) {
    return new ApiError(
      status,
      'server.unavailable',
      'El servidor no está disponible. Intenta nuevamente en unos minutos.',
    );
  }

  return new ApiError(
    status,
    'server.error',
    'Ocurrió un error inesperado. Intenta nuevamente más tarde.',
  );
}

function isProblemDetails(body: unknown): body is ProblemDetails {
  return (
    typeof body === 'object' && body !== null && 'title' in body && typeof body.title === 'string'
  );
}
