import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AceptarCotizacion,
  CotizacionCrear,
  CotizacionResumen,
  EnviarCotizacion,
  EnviarCotizacionResultado,
  RechazarCotizacion,
} from './models';

@Injectable({ providedIn: 'root' })
export class CotizacionesService {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/cotizaciones';

  listar(estado = ''): Observable<CotizacionResumen[]> {
    let params = new HttpParams();
    if (estado) params = params.set('estado', estado);
    return this.http.get<CotizacionResumen[]>(this.url, { params });
  }

  crear(cotizacion: CotizacionCrear): Observable<{ id: number }> {
    return this.http.post<{ id: number }>(this.url, cotizacion);
  }

  aceptar(id: number, dto: AceptarCotizacion): Observable<{ proyectoId: number }> {
    return this.http.post<{ proyectoId: number }>(`${this.url}/${id}/aceptar`, dto);
  }

  enviar(id: number, dto: EnviarCotizacion): Observable<EnviarCotizacionResultado> {
    return this.http.post<EnviarCotizacionResultado>(`${this.url}/${id}/enviar`, dto);
  }

  rechazar(id: number, dto: RechazarCotizacion): Observable<void> {
    return this.http.post<void>(`${this.url}/${id}/rechazar`, dto);
  }

  // Pasa a VENCIDA las enviadas con la validez pasada; devuelve cuántas cambió
  vencer(): Observable<{ vencidas: number }> {
    return this.http.post<{ vencidas: number }>(`${this.url}/vencer`, {});
  }

  // El PDF se descarga con un enlace normal; el navegador se encarga
  urlPdf(id: number): string {
    return `${this.url}/${id}/pdf`;
  }

  pdf(id: number): Observable<Blob> {
    return this.http.get(this.urlPdf(id), { responseType: 'blob' });
  }
}
