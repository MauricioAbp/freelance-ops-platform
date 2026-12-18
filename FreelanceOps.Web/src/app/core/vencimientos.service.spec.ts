import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Vencimiento } from './models';
import { VencimientosService } from './vencimientos.service';

describe('VencimientosService', () => {
  let servicio: VencimientosService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    servicio = TestBed.inject(VencimientosService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('proximos envía ?dias=', () => {
    servicio.proximos(90).subscribe();
    const req = http.expectOne(r => r.url === '/api/vencimientos/proximos' && r.params.get('dias') === '90');
    req.flush([]);
  });

  it('marcarRenovado reenvía todos los campos con renovado = true', () => {
    const v: Vencimiento = {
      id: 3, proyectoId: 2, tipo: 'HOSTING', descripcion: 'Hosting anual',
      fechaVencimiento: '2027-01-15', monto: 250, pagaCliente: true, renovado: false,
    };
    servicio.marcarRenovado(v).subscribe();

    const req = http.expectOne('/api/vencimientos/3');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual({
      tipo: 'HOSTING', descripcion: 'Hosting anual', fechaVencimiento: '2027-01-15',
      monto: 250, pagaCliente: true, renovado: true,
    });
    req.flush({ ...v, renovado: true });
  });
});
