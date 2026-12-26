import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActividadesService } from './actividades.service';

describe('ActividadesService', () => {
  let servicio: ActividadesService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    servicio = TestBed.inject(ActividadesService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('crear envía un POST con la actividad', () => {
    const dto = {
      clienteId: 1, cotizacionId: null, tipo: 'LLAMADA', nota: 'Hola',
      fecha: null, proximaAccionFecha: null, proximaAccion: null,
    };
    servicio.crear(dto).subscribe();
    const req = http.expectOne('/api/actividades');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(dto);
    req.flush({});
  });

  it('completar hace PUT a /{id}/completar', () => {
    servicio.completar(7).subscribe();
    const req = http.expectOne('/api/actividades/7/completar');
    expect(req.request.method).toBe('PUT');
    req.flush(null);
  });

  it('pendientes envía dias y, si se indica, clienteId', () => {
    servicio.pendientes(3, 5).subscribe();
    const req = http.expectOne(r => r.url === '/api/actividades/pendientes');
    expect(req.request.params.get('dias')).toBe('3');
    expect(req.request.params.get('clienteId')).toBe('5');
    req.flush([]);
  });

  it('pendientes sin clienteId no envía ese parámetro', () => {
    servicio.pendientes().subscribe();
    const req = http.expectOne(r => r.url === '/api/actividades/pendientes');
    expect(req.request.params.get('dias')).toBe('0');
    expect(req.request.params.has('clienteId')).toBe(false);
    req.flush([]);
  });

  it('historial pide /api/clientes/{id}/historial con el límite', () => {
    servicio.historial(4, 50).subscribe();
    const req = http.expectOne(r => r.url === '/api/clientes/4/historial');
    expect(req.request.params.get('limite')).toBe('50');
    req.flush([]);
  });
});
