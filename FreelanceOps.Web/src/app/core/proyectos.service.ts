import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { EntregarProyecto, Pago, PagoResultado, ProyectoResumen, RegistrarPago, SaldoPendiente } from './models';

@Injectable({ providedIn: 'root' })
export class ProyectosService {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/proyectos';

  listar(estado = ''): Observable<ProyectoResumen[]> {
    let params = new HttpParams();
    if (estado) params = params.set('estado', estado);
    return this.http.get<ProyectoResumen[]>(this.url, { params });
  }

  obtener(id: number): Observable<ProyectoResumen> {
    return this.http.get<ProyectoResumen>(`${this.url}/${id}`);
  }

  saldosPendientes(): Observable<SaldoPendiente[]> {
    return this.http.get<SaldoPendiente[]>(`${this.url}/saldos-pendientes`);
  }

  cambiarEstado(id: number, estado: string): Observable<void> {
    return this.http.patch<void>(`${this.url}/${id}/estado`, { estado });
  }

  entregar(id: number, dto: EntregarProyecto): Observable<ProyectoResumen> {
    return this.http.post<ProyectoResumen>(`${this.url}/${id}/entregar`, dto);
  }

  listarPagos(id: number): Observable<Pago[]> {
    return this.http.get<Pago[]>(`${this.url}/${id}/pagos`);
  }

  registrarPago(id: number, dto: RegistrarPago): Observable<PagoResultado> {
    return this.http.post<PagoResultado>(`${this.url}/${id}/pagos`, dto);
  }
}
