import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { mensajeDeError } from '../../core/errores';
import { IngresoMensual, SaldoPendiente, VencimientoProximo } from '../../core/models';
import { ProyectosService } from '../../core/proyectos.service';
import { ReportesService } from '../../core/reportes.service';
import { VencimientosService } from '../../core/vencimientos.service';

@Component({
  selector: 'app-inicio',
  imports: [CurrencyPipe, DatePipe, RouterLink],
  templateUrl: './inicio.html',
})
export class Inicio {
  private readonly proyectosApi = inject(ProyectosService);
  private readonly vencimientosApi = inject(VencimientosService);
  private readonly reportesApi = inject(ReportesService);

  protected readonly cargando = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly saldos = signal<SaldoPendiente[]>([]);
  protected readonly vencimientos = signal<VencimientoProximo[]>([]);
  protected readonly ingresos = signal<IngresoMensual[]>([]);

  protected readonly porCobrar = computed(() => this.saldos().reduce((s, x) => s + x.saldo, 0));
  protected readonly cobradoMes = computed(() => {
    const mes = new Date().getMonth() + 1;
    return this.ingresos().find(i => i.mes === mes)?.total ?? 0;
  });

  constructor() {
    // Las tres consultas salen a la vez; la pantalla se pinta cuando llegan todas
    forkJoin({
      saldos: this.proyectosApi.saldosPendientes(),
      vencimientos: this.vencimientosApi.proximos(30),
      ingresos: this.reportesApi.ingresosPorMes(new Date().getFullYear()),
    }).subscribe({
      next: r => {
        this.saldos.set(r.saldos);
        this.vencimientos.set(r.vencimientos);
        this.ingresos.set(r.ingresos);
        this.cargando.set(false);
      },
      error: e => {
        this.error.set(mensajeDeError(e));
        this.cargando.set(false);
      },
    });
  }

  protected claseDias(dias: number): string {
    return dias < 0 ? 'vencido' : dias <= 7 ? 'pronto' : '';
  }

  protected textoDias(dias: number): string {
    if (dias < 0) return `Venció hace ${-dias} d`;
    if (dias === 0) return 'Vence hoy';
    return `En ${dias} d`;
  }
}
