import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { ActividadesService } from '../../core/actividades.service';
import { ClientesService } from '../../core/clientes.service';
import { mensajeDeError } from '../../core/errores';
import { Cliente, HistorialItem, SeguimientoPendiente, TIPOS_ACTIVIDAD } from '../../core/models';

@Component({
  selector: 'app-cliente-detalle',
  imports: [ReactiveFormsModule, CurrencyPipe, DatePipe, RouterLink],
  templateUrl: './cliente-detalle.html',
})
export class ClienteDetalle {
  private readonly clientesApi = inject(ClientesService);
  private readonly api = inject(ActividadesService);
  private readonly fb = inject(FormBuilder);
  private readonly id = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));

  protected readonly tipos = TIPOS_ACTIVIDAD;

  protected readonly cliente = signal<Cliente | null>(null);
  protected readonly pendientes = signal<SeguimientoPendiente[]>([]);
  protected readonly historial = signal<HistorialItem[]>([]);
  protected readonly cargando = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly errorAccion = signal<string | null>(null);
  protected readonly aviso = signal<string | null>(null);
  protected readonly guardando = signal(false);

  protected readonly form = this.fb.nonNullable.group({
    tipo: ['LLAMADA', Validators.required],
    nota: ['', [Validators.required, Validators.maxLength(500)]],
    fecha: [''],
    proximaAccionFecha: [''],
    proximaAccion: ['', Validators.maxLength(200)],
  });

  constructor() {
    this.cargar();
  }

  protected cargar() {
    this.cargando.set(true);
    this.error.set(null);
    forkJoin({
      cliente: this.clientesApi.obtener(this.id),
      pendientes: this.api.pendientes(365, this.id),
      historial: this.api.historial(this.id),
    }).subscribe({
      next: r => {
        this.cliente.set(r.cliente);
        this.pendientes.set(r.pendientes);
        this.historial.set(r.historial);
        this.cargando.set(false);
      },
      error: e => {
        this.error.set(e.status === 404 ? 'El cliente no existe.' : mensajeDeError(e));
        this.cargando.set(false);
      },
    });
  }

  protected guardar() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const v = this.form.getRawValue();
    const fecha = v.proximaAccionFecha;
    const accion = v.proximaAccion.trim();
    if (!!fecha !== !!accion) {
      this.errorAccion.set('El seguimiento necesita fecha y descripción, o ninguna de las dos.');
      return;
    }

    this.guardando.set(true);
    this.errorAccion.set(null);
    this.aviso.set(null);
    this.api
      .crear({
        clienteId: this.id,
        cotizacionId: null,
        tipo: v.tipo,
        nota: v.nota.trim(),
        // Una fecha sin hora se interpreta a medianoche; se manda con la hora actual para que quede ordenada
        fecha: v.fecha ? `${v.fecha}T${this.horaActual()}` : null,
        proximaAccionFecha: fecha || null,
        proximaAccion: accion || null,
      })
      .subscribe({
        next: () => {
          this.guardando.set(false);
          this.aviso.set('Actividad registrada.');
          this.form.patchValue({ nota: '', fecha: '', proximaAccionFecha: '', proximaAccion: '' });
          this.form.markAsUntouched();
          this.cargar();
        },
        error: e => {
          this.guardando.set(false);
          this.errorAccion.set(mensajeDeError(e));
        },
      });
  }

  protected hecho(s: SeguimientoPendiente) {
    this.errorAccion.set(null);
    this.api.completar(s.id).subscribe({
      next: () => this.cargar(),
      error: e => this.errorAccion.set(mensajeDeError(e)),
    });
  }

  protected textoDias(dias: number): string {
    if (dias < 0) return `Atrasado ${-dias} d`;
    if (dias === 0) return 'Hoy';
    return `En ${dias} d`;
  }

  protected claseDias(dias: number): string {
    return dias < 0 ? 'vencido' : dias === 0 ? 'pronto' : '';
  }

  protected claseEvento(h: HistorialItem): string {
    return 'punto punto-' + h.categoria.toLowerCase();
  }

  protected invalido(control: AbstractControl): boolean {
    return control.invalid && control.touched;
  }

  private horaActual(): string {
    return new Date().toTimeString().slice(0, 8);
  }
}
