import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Actividad, ActividadCrear, HistorialItem, SeguimientoPendiente } from './models';

@Injectable({ providedIn: 'root' })
export class ActividadesService {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/actividades';

  crear(actividad: ActividadCrear): Observable<Actividad> {
    return this.http.post<Actividad>(this.url, actividad);
  }

  completar(id: number): Observable<void> {
    return this.http.put<void>(`${this.url}/${id}/completar`, {});
  }

  // dias = 0: lo de hoy y lo atrasado
  pendientes(dias = 0, clienteId?: number): Observable<SeguimientoPendiente[]> {
    let params = new HttpParams().set('dias', dias);
    if (clienteId !== undefined) params = params.set('clienteId', clienteId);
    return this.http.get<SeguimientoPendiente[]>(`${this.url}/pendientes`, { params });
  }

  historial(clienteId: number, limite = 200): Observable<HistorialItem[]> {
    const params = new HttpParams().set('limite', limite);
    return this.http.get<HistorialItem[]>(`/api/clientes/${clienteId}/historial`, { params });
  }
}
