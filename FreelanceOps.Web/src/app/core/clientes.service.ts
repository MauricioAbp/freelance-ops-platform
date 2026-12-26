import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Cliente, ClienteGuardar } from './models';

@Injectable({ providedIn: 'root' })
export class ClientesService {
  private readonly http = inject(HttpClient);
  // Ruta relativa: en desarrollo el proxy (proxy.conf.json) la envía a http://localhost:5004
  private readonly url = '/api/clientes';

  listar(buscar = ''): Observable<Cliente[]> {
    let params = new HttpParams();
    if (buscar) params = params.set('buscar', buscar);
    return this.http.get<Cliente[]>(this.url, { params });
  }

  obtener(id: number): Observable<Cliente> {
    return this.http.get<Cliente>(`${this.url}/${id}`);
  }

  crear(cliente: ClienteGuardar): Observable<Cliente> {
    return this.http.post<Cliente>(this.url, cliente);
  }

  actualizar(id: number, cliente: ClienteGuardar): Observable<void> {
    return this.http.put<void>(`${this.url}/${id}`, cliente);
  }

  desactivar(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`);
  }
}
