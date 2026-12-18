import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { mensajeDeError } from '../../core/errores';
import { ProyectoResumen, TIPOS_VENCIMIENTO, Vencimiento, VencimientoProximo } from '../../core/models';
import { ProyectosService } from '../../core/proyectos.service';
import { VencimientosService } from '../../core/vencimientos.service';

@Component({
  selector: 'app-vencimientos',
  imports: [ReactiveFormsModule, CurrencyPipe, DatePipe],
  templateUrl: './vencimientos.html',
})
export class Vencimientos {
  private readonly api = inject(VencimientosService);
  private readonly proyectosApi = inject(ProyectosService);
  private readonly fb = inject(FormBuilder);

  protected readonly tipos = TIPOS_VENCIMIENTO;
  protected readonly opcionesDias = [30, 60, 90, 180];

  protected readonly dias = signal(30);
  protected readonly proximos = signal<VencimientoProximo[]>([]);
  protected readonly pendientes = signal<Vencimiento[]>([]);
  protected readonly proyectos = signal<ProyectoResumen[]>([]);
  protected readonly cargando = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly errorForm = signal<string | null>(null);
  protected readonly aviso = signal<string | null>(null);
  protected readonly formAbierto = signal(false);
  protected readonly guardando = signal(false);

  // Nombre del proyecto por id, para mostrarlo en la lista de pendientes
  protected readonly nombreProyecto = computed(
    () => new Map(this.proyectos().map(p => [p.id, `${p.nombre} (${p.cliente})`])),
  );

  protected readonly form = this.fb.nonNullable.group({
    proyectoId: [0, Validators.min(1)],
    tipo: ['DOMINIO', Validators.required],
    descripcion: ['', [Validators.required, Validators.maxLength(200)]],
    fechaVencimiento: ['', Validators.required],
    monto: this.fb.control<number | null>(null, Validators.min(0)),
    pagaCliente: [true],
  });

  constructor() {
    this.proyectosApi.listar().subscribe({ next: p => this.proyectos.set(p), error: e => this.error.set(mensajeDeError(e)) });
    this.cargar();
  }

  protected cargar() {
    this.cargando.set(true);
    this.error.set(null);
    this.api.proximos(this.dias()).subscribe({
      next: lista => {
        this.proximos.set(lista);
        this.cargando.set(false);
      },
      error: e => {
        this.error.set(mensajeDeError(e));
        this.cargando.set(false);
      },
    });
    this.api.pendientes().subscribe({
      next: lista => this.pendientes.set(lista),
      error: e => this.error.set(mensajeDeError(e)),
    });
  }

  protected cambiarDias(valor: string) {
    this.dias.set(Number(valor));
    this.cargar();
  }

  protected abrirForm() {
    this.form.reset({ proyectoId: 0, tipo: 'DOMINIO', descripcion: '', fechaVencimiento: '', monto: null, pagaCliente: true });
    this.errorForm.set(null);
    this.formAbierto.set(true);
  }

  protected cerrarForm() {
    this.formAbierto.set(false);
  }

  protected guardar() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.errorForm.set('Elige un proyecto y completa descripción y fecha.');
      return;
    }
    const v = this.form.getRawValue();
    this.guardando.set(true);
    this.errorForm.set(null);
    this.api
      .crear({
        proyectoId: v.proyectoId,
        tipo: v.tipo,
        descripcion: v.descripcion.trim(),
        fechaVencimiento: v.fechaVencimiento,
        monto: v.monto,
        pagaCliente: v.pagaCliente,
      })
      .subscribe({
        next: () => {
          this.guardando.set(false);
          this.formAbierto.set(false);
          this.aviso.set('Vencimiento registrado.');
          this.cargar();
        },
        error: e => {
          this.guardando.set(false);
          this.errorForm.set(mensajeDeError(e));
        },
      });
  }

  protected renovar(v: Vencimiento) {
    if (!confirm(`¿Marcar «${v.descripcion}» como renovado?`)) return;
    this.api.marcarRenovado(v).subscribe({
      next: () => {
        this.aviso.set('Marcado como renovado.');
        this.cargar();
      },
      error: e => this.error.set(mensajeDeError(e)),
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
