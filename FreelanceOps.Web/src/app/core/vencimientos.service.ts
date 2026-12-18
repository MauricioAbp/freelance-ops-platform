import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ActualizarVencimiento, CrearVencimiento, Vencimiento, VencimientoProximo } from './models';

@Injectable({ providedIn: 'root' })
export class VencimientosService {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/vencimientos';

  proximos(dias: number): Observable<VencimientoProximo[]> {
    return this.http.get<VencimientoProximo[]>(`${this.url}/proximos`, { params: new HttpParams().set('dias', dias) });
  }

  pendientes(): Observable<Vencimiento[]> {
    return this.http.get<Vencimiento[]>(this.url);
  }

  crear(dto: CrearVencimiento): Observable<Vencimiento> {
    return this.http.post<Vencimiento>(this.url, dto);
  }

  actualizar(id: number, dto: ActualizarVencimiento): Observable<Vencimiento> {
    return this.http.put<Vencimiento>(`${this.url}/${id}`, dto);
  }

  // El PUT reemplaza todos los campos, así que se reenvían los actuales con renovado = true
  marcarRenovado(v: Vencimiento): Observable<Vencimiento> {
    return this.actualizar(v.id, {
      tipo: v.tipo,
      descripcion: v.descripcion,
      fechaVencimiento: v.fechaVencimiento,
      monto: v.monto,
      pagaCliente: v.pagaCliente,
      renovado: true,
    });
  }
}
