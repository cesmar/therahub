import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ApiError } from './api-error';
import { apiErrorInterceptor } from './api-error.interceptor';

describe('apiErrorInterceptor', () => {
  let http: HttpClient;
  let controller: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiErrorInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    controller = TestBed.inject(HttpTestingController);
  });

  afterEach(() => controller.verify());

  function fail(url: string, status: number, body: string | object): unknown {
    let received: unknown;
    http.get(url).subscribe({ error: (error: unknown) => (received = error) });
    const request = controller.expectOne(url);

    if (status === 0) {
      request.error(new ProgressEvent('error'));
    } else {
      request.flush(body, { status, statusText: 'Error' });
    }

    return received;
  }

  function failApi(status: number, body: string | object): ApiError {
    const error = fail('/api/test', status, body);
    expect(error).toBeInstanceOf(ApiError);
    return error as ApiError;
  }

  it('keeps field errors and uses the title as message on 400', () => {
    const error = failApi(400, {
      title: 'Datos no válidos.',
      code: 'validation.failed',
      errors: { name: ['El nombre es obligatorio.'] },
    });

    expect(error.status).toBe(400);
    expect(error.message).toBe('Datos no válidos.');
    expect(error.fieldErrors['name']).toEqual(['El nombre es obligatorio.']);
  });

  it('preserves code and message on 409', () => {
    const error = failApi(409, { title: 'Ya existe.', code: 'patient.duplicate' });

    expect(error.code).toBe('patient.duplicate');
    expect(error.message).toBe('Ya existe.');
    expect(error.fieldErrors).toEqual({});
  });

  it('maps a 500 ProblemDetails to server.error', () => {
    const error = failApi(500, { title: 'Ocurrió un error inesperado.', code: 'server.error' });

    expect(error.code).toBe('server.error');
  });

  it('maps status 0 to network.unavailable', () => {
    expect(failApi(0, '').code).toBe('network.unavailable');
  });

  it('maps a 504 with a non-JSON body to server.unavailable', () => {
    expect(failApi(504, '<html>Gateway Timeout</html>').code).toBe('server.unavailable');
  });

  it('falls back to http.<status> when the ProblemDetails has no code', () => {
    expect(failApi(404, { title: 'No encontrado.' }).code).toBe('http.404');
  });

  it.each(['/assets/config.json', '/apiary'])('does not touch errors from %s', (url) => {
    const error = fail(url, 404, 'Not found');

    expect(error).not.toBeInstanceOf(ApiError);
    expect(error).toMatchObject({ status: 404, error: 'Not found' });
  });
});
