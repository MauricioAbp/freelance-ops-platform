import { CurrencyPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { forkJoin } from 'rxjs';
import { mensajeDeError } from '../../core/errores';
import { IngresoMensual, MESES, TasaConversion, VentaPorServicio } from '../../core/models';
import { ReportesService } from '../../core/reportes.service';

@Component({
  selector: 'app-reportes',
  imports: [CurrencyPipe],
  templateUrl: './reportes.html',
})
export class Reportes {
  private readonly api = inject(ReportesService);

  protected readonly meses = MESES;
  protected readonly anioActual = new Date().getFullYear();
  protected readonly anios = [this.anioActual, this.anioActual - 1, this.anioActual - 2];

  protected readonly anio = signal(this.anioActual);
  protected readonly ingresos = signal<IngresoMensual[]>([]);
  protected readonly ventas = signal<VentaPorServicio[]>([]);
  protected readonly conversion = signal<TasaConversion[]>([]);
  protected readonly cargando = signal(true);
  protected readonly error = signal<string | null>(null);

  protected readonly totalIngresos = computed(() => this.ingresos().reduce((s, i) => s + i.total, 0));
  private readonly maxIngreso = computed(() => Math.max(1, ...this.ingresos().map(i => i.total)));
  private readonly maxVenta = computed(() => Math.max(1, ...this.ventas().map(v => v.montoVendido)));

  // Suma de los meses del año: cuántas cotizaciones enviadas se cerraron
  protected readonly cierre = computed(() => {
    const suma = (campo: 'enviadas' | 'aceptadas' | 'rechazadas' | 'vencidas' | 'abiertas') =>
      this.conversion().reduce((s, c) => s + c[campo], 0);
    const aceptadas = suma('aceptadas');
    const rechazadas = suma('rechazadas');
    const vencidas = suma('vencidas');
    const resueltas = aceptadas + rechazadas + vencidas;
    return {
      enviadas: suma('enviadas'),
      aceptadas,
      rechazadas,
      vencidas,
      abiertas: suma('abiertas'),
      tasa: resueltas === 0 ? null : Math.round((100 * aceptadas) / resueltas),
    };
  });

  constructor() {
    this.cargar();
  }

  protected cargar() {
    this.cargando.set(true);
    this.error.set(null);
    forkJoin({
      ingresos: this.api.ingresosPorMes(this.anio()),
      ventas: this.api.ventasPorServicio(),
      conversion: this.api.tasaConversion(this.anio()),
    }).subscribe({
      next: r => {
        this.ingresos.set(r.ingresos);
        this.ventas.set(r.ventas);
        this.conversion.set(r.conversion);
        this.cargando.set(false);
      },
      error: e => {
        this.error.set(mensajeDeError(e));
        this.cargando.set(false);
      },
    });
  }

  protected cambiarAnio(valor: string) {
    this.anio.set(Number(valor));
    this.cargar();
  }

  protected porcentajeIngreso(i: IngresoMensual): number {
    return (i.total / this.maxIngreso()) * 100;
  }

  protected porcentajeVenta(v: VentaPorServicio): number {
    return (v.montoVendido / this.maxVenta()) * 100;
  }
}
