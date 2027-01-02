import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';

export interface Sesion {
  token: string;
  expira: string;
  usuario: string;
}

const CLAVE = 'freelanceops.sesion';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly sesion = signal<Sesion | null>(leer());

  login(usuario: string, password: string): Observable<Sesion> {
    return this.http
      .post<Sesion>('/api/auth/login', { usuario, password })
      .pipe(tap(s => this.guardar(s)));
  }

  cerrar(): void {
    this.guardar(null);
  }

  // null si no hay sesión o ya venció
  token(): string | null {
    const s = this.sesion();
    return s && Date.parse(s.expira) > Date.now() ? s.token : null;
  }

  autenticado(): boolean {
    return this.token() !== null;
  }

  usuario(): string {
    return this.sesion()?.usuario ?? '';
  }

  private guardar(s: Sesion | null): void {
    this.sesion.set(s);
    try {
      if (s) localStorage.setItem(CLAVE, JSON.stringify(s));
      else localStorage.removeItem(CLAVE);
    } catch {
      // sin almacenamiento la sesión dura hasta recargar la página
    }
  }
}

function leer(): Sesion | null {
  try {
    return JSON.parse(localStorage.getItem(CLAVE) ?? 'null');
  } catch {
    return null;
  }
}
