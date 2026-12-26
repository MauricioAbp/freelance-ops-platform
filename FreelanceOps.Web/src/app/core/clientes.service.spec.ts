import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ClientesService } from './clientes.service';

describe('ClientesService', () => {
  let servicio: ClientesService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    servicio = TestBed.inject(ClientesService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('listar sin búsqueda no envía el parámetro', () => {
    servicio.listar().subscribe();
    const req = http.expectOne('/api/clientes');
    expect(req.request.method).toBe('GET');
    req.flush([]);
  });

  it('obtener pide un cliente por id', () => {
    servicio.obtener(3).subscribe();
    const req = http.expectOne('/api/clientes/3');
    expect(req.request.method).toBe('GET');
    req.flush({});
  });

  it('listar con búsqueda envía ?buscar=', () => {
    servicio.listar('demo').subscribe();
    const req = http.expectOne(r => r.url === '/api/clientes' && r.params.get('buscar') === 'demo');
    req.flush([]);
  });

  it('desactivar usa DELETE con el id', () => {
    servicio.desactivar(6).subscribe();
    const req = http.expectOne('/api/clientes/6');
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
  });
});
