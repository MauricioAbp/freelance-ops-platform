import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { mensajeDeError } from '../../core/errores';
import { ESTADOS_PROYECTO, ProyectoResumen } from '../../core/models';
import { ProyectosService } from '../../core/proyectos.service';

@Component({
  selector: 'app-proyectos',
  imports: [CurrencyPipe, DatePipe, RouterLink],
  templateUrl: './proyectos.html',
})
export class Proyectos {
  private readonly api = inject(ProyectosService);

  protected readonly estados = ESTADOS_PROYECTO;
  protected readonly proyectos = signal<ProyectoResumen[]>([]);
  protected readonly cargando = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly filtroEstado = signal('');

  constructor() {
    this.cargar();
  }

  protected cargar() {
    this.cargando.set(true);
    this.error.set(null);
    this.api.listar(this.filtroEstado()).subscribe({
      next: lista => {
        this.proyectos.set(lista);
        this.cargando.set(false);
      },
      error: e => {
        this.error.set(mensajeDeError(e));
        this.cargando.set(false);
      },
    });
  }

  protected cambiarFiltro(estado: string) {
    this.filtroEstado.set(estado);
    this.cargar();
  }
}
