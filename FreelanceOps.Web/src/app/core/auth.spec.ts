import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('Autenticación', () => {
  let auth: AuthService;
  let cliente: HttpClient;
  let http: HttpTestingController;

  const sesion = (milisegundos: number) => ({
    token: 'abc',
    usuario: 'mauricio',
    expira: new Date(Date.now() + milisegundos).toISOString(),
  });

  const entrar = (milisegundos = 60_000) => {
    auth.login('mauricio', 'x').subscribe();
    http.expectOne('/api/auth/login').flush(sesion(milisegundos));
  };

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    auth = TestBed.inject(AuthService);
    cliente = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('después del login envía el token a la API', () => {
    entrar();
    cliente.get('/api/clientes').subscribe();
    const req = http.expectOne('/api/clientes');
    expect(req.request.headers.get('Authorization')).toBe('Bearer abc');
    req.flush([]);
  });

  it('una sesión vencida no cuenta', () => {
    entrar(-1000);
    expect(auth.autenticado()).toBe(false);
  });

  it('un 401 cierra la sesión y lleva al login', () => {
    const navegar = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    entrar();
    cliente.get('/api/clientes').subscribe({ error: () => {} });
    http.expectOne('/api/clientes').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.autenticado()).toBe(false);
    expect(navegar).toHaveBeenCalledWith(['/login']);
  });
});
