import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { IngresoMensual, TasaConversion, VentaPorServicio } from './models';

@Injectable({ providedIn: 'root' })
export class ReportesService {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/reportes';

  private conAnio(anio?: number): HttpParams {
    return anio ? new HttpParams().set('anio', anio) : new HttpParams();
  }

  ingresosPorMes(anio?: number): Observable<IngresoMensual[]> {
    return this.http.get<IngresoMensual[]>(`${this.url}/ingresos-por-mes`, { params: this.conAnio(anio) });
  }

  ventasPorServicio(): Observable<VentaPorServicio[]> {
    return this.http.get<VentaPorServicio[]>(`${this.url}/ventas-por-servicio`);
  }

  tasaConversion(anio?: number): Observable<TasaConversion[]> {
    return this.http.get<TasaConversion[]>(`${this.url}/tasa-conversion`, { params: this.conAnio(anio) });
  }
}
