import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { mensajeDeError } from '../../core/errores';
import { CONCEPTOS_PAGO, ESTADOS_PROYECTO_CAMBIABLES, METODOS_PAGO, Pago, ProyectoResumen } from '../../core/models';
import { ProyectosService } from '../../core/proyectos.service';
import { Ayuda } from '../../shared/ayuda';

@Component({
  selector: 'app-proyecto-detalle',
  imports: [ReactiveFormsModule, CurrencyPipe, DatePipe, RouterLink, Ayuda],
  templateUrl: './proyecto-detalle.html',
})
export class ProyectoDetalle {
  private readonly api = inject(ProyectosService);
  private readonly fb = inject(FormBuilder);
  private readonly id = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));

  protected readonly metodos = METODOS_PAGO;
  protected readonly conceptos = CONCEPTOS_PAGO;
  protected readonly estadosCambiables = ESTADOS_PROYECTO_CAMBIABLES;

  protected readonly proyecto = signal<ProyectoResumen | null>(null);
  protected readonly pagos = signal<Pago[]>([]);
  protected readonly cargando = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly aviso = signal<string | null>(null);
  protected readonly errorAccion = signal<string | null>(null);
  protected readonly ocupado = signal(false);

  protected readonly formPago = this.fb.nonNullable.group({
    monto: [0, [Validators.required, Validators.min(0.01)]],
    metodo: ['YAPE', Validators.required],
    concepto: ['ADELANTO', Validators.required],
    fecha: [''],
    nota: ['', Validators.maxLength(300)],
  });

  protected readonly formEstado = this.fb.nonNullable.group({ estado: ['EN_DESARROLLO'] });

  protected readonly formEntrega = this.fb.nonNullable.group({
    urlProduccion: ['', Validators.maxLength(250)],
    fechaEntrega: [''],
    mesesGratis: [6, [Validators.min(0), Validators.max(60)]],
    cuotaMensual: this.fb.control<number | null>(null, Validators.min(0)),
  });

  constructor() {
    this.cargar();
  }

  protected cargar() {
    this.cargando.set(true);
    this.error.set(null);
    this.api.obtener(this.id).subscribe({
      next: p => {
        this.proyecto.set(p);
        this.cargando.set(false);
        this.api.listarPagos(this.id).subscribe({
          next: pagos => this.pagos.set(pagos),
          error: e => this.error.set(mensajeDeError(e)),
        });
      },
      error: e => {
        this.error.set(e.status === 404 ? 'El proyecto no existe.' : mensajeDeError(e));
        this.cargando.set(false);
      },
    });
  }

  protected abierto(p: ProyectoResumen): boolean {
    return p.estado !== 'ENTREGADO' && p.estado !== 'CANCELADO';
  }

  protected registrarPago() {
    if (this.formPago.invalid) {
      this.formPago.markAllAsTouched();
      return;
    }
    const v = this.formPago.getRawValue();
    this.ejecutar(
      this.api.registrarPago(this.id, {
        monto: v.monto,
        metodo: v.metodo,
        concepto: v.concepto,
        fecha: v.fecha || null,
        nota: v.nota.trim() || null,
      }),
      r => {
        this.aviso.set(`Pago registrado. Saldo pendiente: S/ ${r.saldo.toFixed(2)}`);
        this.formPago.patchValue({ monto: 0, fecha: '', nota: '' });
        this.formPago.markAsUntouched();
      },
    );
  }

  protected cambiarEstado() {
    const estado = this.formEstado.getRawValue().estado;
    if (estado === 'CANCELADO' && !confirm('¿Cancelar el proyecto? Ya no se podrán registrar pagos.')) return;
    this.ejecutar(this.api.cambiarEstado(this.id, estado), () => this.aviso.set('Estado actualizado.'));
  }

  protected entregar() {
    if (this.formEntrega.invalid) {
      this.formEntrega.markAllAsTouched();
      return;
    }
    const v = this.formEntrega.getRawValue();
    this.ejecutar(
      this.api.entregar(this.id, {
        urlProduccion: v.urlProduccion.trim() || null,
        fechaEntrega: v.fechaEntrega || null,
        mesesGratis: v.mesesGratis,
        cuotaMensual: v.cuotaMensual,
      }),
      () => this.aviso.set('Proyecto entregado. El mantenimiento gratuito ya está registrado.'),
    );
  }

  // Patrón común: ejecuta la acción, muestra el resultado y recarga los datos
  private ejecutar<T>(peticion: Observable<T>, alExito: (r: T) => void) {
    this.ocupado.set(true);
    this.errorAccion.set(null);
    this.aviso.set(null);
    peticion.subscribe({
      next: r => {
        this.ocupado.set(false);
        alExito(r);
        this.cargar();
      },
      error: e => {
        this.ocupado.set(false);
        this.errorAccion.set(mensajeDeError(e));
      },
    });
  }

  protected invalido(control: AbstractControl): boolean {
    return control.invalid && control.touched;
  }
}
