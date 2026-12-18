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
});
