import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CotizacionesService } from './cotizaciones.service';

describe('CotizacionesService', () => {
  let servicio: CotizacionesService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    servicio = TestBed.inject(CotizacionesService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('urlPdf apunta al endpoint del PDF', () => {
    expect(servicio.urlPdf(5)).toBe('/api/cotizaciones/5/pdf');
  });

  it('listar filtra por estado', () => {
    servicio.listar('ENVIADA').subscribe();
    http.expectOne(r => r.url === '/api/cotizaciones' && r.params.get('estado') === 'ENVIADA').flush([]);
  });

  it('aceptar envía POST a /aceptar y devuelve el proyectoId', () => {
    let proyectoId = 0;
    servicio.aceptar(7, { nombreProyecto: 'Web demo', fechaEntregaEstimada: null }).subscribe(r => (proyectoId = r.proyectoId));

    const req = http.expectOne('/api/cotizaciones/7/aceptar');
    expect(req.request.method).toBe('POST');
    req.flush({ proyectoId: 12 });
    expect(proyectoId).toBe(12);
  });

  it('enviar hace POST a /enviar con la fecha de validez', () => {
    let fechaEnvio = '';
    servicio.enviar(3, { fechaValidez: '2027-02-01' }).subscribe(r => (fechaEnvio = r.fechaEnvio));

    const req = http.expectOne('/api/cotizaciones/3/enviar');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ fechaValidez: '2027-02-01' });
    req.flush({ fechaEnvio: '2027-01-15T10:00:00', fechaValidez: '2027-02-01T00:00:00' });
    expect(fechaEnvio).toBe('2027-01-15T10:00:00');
  });

  it('rechazar hace POST a /rechazar con motivo y nota', () => {
    servicio.rechazar(4, { motivo: 'PRECIO', nota: 'Muy caro' }).subscribe();

    const req = http.expectOne('/api/cotizaciones/4/rechazar');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ motivo: 'PRECIO', nota: 'Muy caro' });
    req.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('vencer hace POST a /vencer y devuelve cuántas cambió', () => {
    let vencidas = -1;
    servicio.vencer().subscribe(r => (vencidas = r.vencidas));

    const req = http.expectOne('/api/cotizaciones/vencer');
    expect(req.request.method).toBe('POST');
    req.flush({ vencidas: 2 });
    expect(vencidas).toBe(2);
  });
});
