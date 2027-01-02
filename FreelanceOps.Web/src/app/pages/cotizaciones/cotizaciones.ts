import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ClientesService } from '../../core/clientes.service';
import { CotizacionesService } from '../../core/cotizaciones.service';
import { mensajeDeError } from '../../core/errores';
import {
  Cliente,
  CotizacionCrear,
  CotizacionResumen,
  ESTADOS_COTIZACION,
  MOTIVOS_RECHAZO,
  Servicio,
} from '../../core/models';
import { ServiciosService } from '../../core/servicios.service';
import { Ayuda } from '../../shared/ayuda';

@Component({
  selector: 'app-cotizaciones',
  imports: [ReactiveFormsModule, DatePipe, CurrencyPipe, RouterLink, Ayuda],
  templateUrl: './cotizaciones.html',
})
export class Cotizaciones {
  private readonly api = inject(CotizacionesService);
  private readonly clientesApi = inject(ClientesService);
  private readonly serviciosApi = inject(ServiciosService);
  private readonly fb = inject(FormBuilder);

  protected readonly estados = ESTADOS_COTIZACION;
  protected readonly motivos = MOTIVOS_RECHAZO;

  protected readonly cotizaciones = signal<CotizacionResumen[]>([]);
  protected readonly cargando = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly filtroEstado = signal('');
  protected readonly proyectoCreado = signal<number | null>(null);
  protected readonly aviso = signal<string | null>(null);

  // Formulario de nueva cotización
  protected readonly formAbierto = signal(false);
  protected readonly clientes = signal<Cliente[]>([]);
  protected readonly servicios = signal<Servicio[]>([]);
  protected readonly guardando = signal(false);
  protected readonly errorForm = signal<string | null>(null);

  protected readonly items = this.fb.array([this.nuevoItem()]);
  protected readonly form = this.fb.nonNullable.group({
    clienteId: [0, [Validators.min(1)]],
    descuento: [0, [Validators.min(0)]],
    observaciones: [''],
    items: this.items,
  });

  // Aceptar cotización
  protected readonly aceptando = signal<CotizacionResumen | null>(null);
  protected readonly errorAceptar = signal<string | null>(null);
  protected readonly formAceptar = this.fb.nonNullable.group({
    nombreProyecto: ['', [Validators.required, Validators.maxLength(150)]],
    fechaEntregaEstimada: [''],
  });

  // Enviar cotización
  protected readonly enviando = signal<CotizacionResumen | null>(null);
  protected readonly errorEnviar = signal<string | null>(null);
  protected readonly formEnviar = this.fb.nonNullable.group({
    fechaValidez: ['', [Validators.required]],
    // Días hasta el recordatorio de seguimiento; vacío o 0 = sin recordatorio
    seguimientoDias: this.fb.control<number | null>(3, [Validators.min(0), Validators.max(60)]),
  });

  // Rechazar cotización
  protected readonly rechazando = signal<CotizacionResumen | null>(null);
  protected readonly errorRechazar = signal<string | null>(null);
  protected readonly formRechazar = this.fb.nonNullable.group({
    motivo: ['PRECIO', [Validators.required]],
    nota: ['', [Validators.maxLength(300)]],
  });

  constructor() {
    // Antes de listar se marcan las vencidas, así nunca se ve una ENVIADA que ya caducó.
    // Si falla (API caída), igual se intenta listar para mostrar el error real.
    this.api.vencer().subscribe({
      next: r => {
        if (r.vencidas > 0)
          this.aviso.set(`${r.vencidas} cotización(es) pasaron a VENCIDA por fecha de validez.`);
        this.cargar();
      },
      error: () => this.cargar(),
    });
  }

  protected cargar() {
    this.cargando.set(true);
    this.error.set(null);
    this.api.listar(this.filtroEstado()).subscribe({
      next: lista => {
        this.cotizaciones.set(lista);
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

  protected descargarPdf(id: number, codigo: string) {
    this.api.pdf(id).subscribe({
      next: archivo => {
        const url = URL.createObjectURL(archivo);
        const enlace = document.createElement('a');
        enlace.href = url;
        enlace.download = `cotizacion-${codigo}.pdf`;
        enlace.click();
        URL.revokeObjectURL(url);
      },
      error: e => this.error.set(mensajeDeError(e)),
    });
  }

  // ---------- Nueva cotización ----------

  private nuevoItem() {
    const grupo = this.fb.group({
      servicioId: this.fb.nonNullable.control(0), // 0 = ítem personalizado
      descripcion: this.fb.nonNullable.control(''),
      cantidad: this.fb.nonNullable.control(1, [Validators.required, Validators.min(1), Validators.max(100)]),
      precioUnitario: this.fb.control<number | null>(null, [Validators.min(0)]),
    });

    // Al elegir un servicio del catálogo se propone su precio (editable)
    grupo.controls.servicioId.valueChanges.subscribe(id => {
      const s = this.servicios().find(x => x.id === id);
      grupo.patchValue({ precioUnitario: s ? s.precioBase : null, descripcion: '' });
    });
    return grupo;
  }

  protected abrirForm() {
    this.errorForm.set(null);
    this.proyectoCreado.set(null);
    this.aviso.set(null);
    this.formAbierto.set(true);

    if (this.clientes().length === 0)
      this.clientesApi.listar().subscribe({ next: c => this.clientes.set(c), error: e => this.errorForm.set(mensajeDeError(e)) });
    if (this.servicios().length === 0)
      this.serviciosApi.listar().subscribe({ next: s => this.servicios.set(s), error: e => this.errorForm.set(mensajeDeError(e)) });
  }

  protected cerrarForm() {
    this.formAbierto.set(false);
  }

  protected agregarItem() {
    this.items.push(this.nuevoItem());
  }

  protected quitarItem(i: number) {
    if (this.items.length > 1) this.items.removeAt(i);
  }

  protected subtotalFila(i: number): number {
    const v = this.items.at(i).getRawValue();
    return (v.cantidad ?? 0) * (v.precioUnitario ?? 0);
  }

  protected subtotal(): number {
    return this.items.controls.reduce((suma, _, i) => suma + this.subtotalFila(i), 0);
  }

  protected total(): number {
    return this.subtotal() - (this.form.controls.descuento.value ?? 0);
  }

  protected guardar() {
    this.errorForm.set(null);
    const v = this.form.getRawValue();

    if (v.clienteId < 1) return this.errorForm.set('Elige un cliente.');
    if (this.items.invalid || this.form.controls.descuento.invalid)
      return this.errorForm.set('Revisa las cantidades (1 a 100) y los precios.');

    for (const [i, it] of v.items.entries()) {
      if (it.servicioId === 0 && (!it.descripcion.trim() || it.precioUnitario === null))
        return this.errorForm.set(`El ítem ${i + 1} es personalizado: necesita descripción y precio.`);
    }
    if (this.total() <= 0) return this.errorForm.set('El total debe ser mayor a 0.');

    const dto: CotizacionCrear = {
      clienteId: v.clienteId,
      descuento: v.descuento ?? 0,
      observaciones: v.observaciones.trim() || null,
      items: v.items.map(it => ({
        servicioId: it.servicioId || null,
        descripcion: it.descripcion.trim() || null,
        cantidad: it.cantidad,
        precioUnitario: it.precioUnitario,
      })),
    };

    this.guardando.set(true);
    this.api.crear(dto).subscribe({
      next: () => {
        this.guardando.set(false);
        this.formAbierto.set(false);
        this.reiniciarForm();
        this.cargar();
      },
      error: e => {
        this.guardando.set(false);
        this.errorForm.set(mensajeDeError(e));
      },
    });
  }

  private reiniciarForm() {
    this.items.clear();
    this.items.push(this.nuevoItem());
    this.form.patchValue({ clienteId: 0, descuento: 0, observaciones: '' });
  }

  // ---------- Aceptar ----------

  protected abrirAceptar(c: CotizacionResumen) {
    this.cerrarEnviar();
    this.cerrarRechazar();
    this.aviso.set(null);
    this.formAceptar.reset({ nombreProyecto: `Web ${c.empresa ?? c.cliente}`, fechaEntregaEstimada: '' });
    this.errorAceptar.set(null);
    this.proyectoCreado.set(null);
    this.aceptando.set(c);
  }

  protected cerrarAceptar() {
    this.aceptando.set(null);
  }

  protected aceptar() {
    const c = this.aceptando();
    if (!c) return;
    if (this.formAceptar.invalid) {
      this.formAceptar.markAllAsTouched();
      return;
    }

    const v = this.formAceptar.getRawValue();
    this.guardando.set(true);
    this.api
      .aceptar(c.id, { nombreProyecto: v.nombreProyecto.trim(), fechaEntregaEstimada: v.fechaEntregaEstimada || null })
      .subscribe({
        next: r => {
          this.guardando.set(false);
          this.aceptando.set(null);
          this.proyectoCreado.set(r.proyectoId);
          this.cargar();
        },
        error: e => {
          this.guardando.set(false);
          this.errorAceptar.set(mensajeDeError(e));
        },
      });
  }

  // Solo se acepta lo que ya se envió (la base de datos también lo exige)
  protected puedeAceptar(estado: string): boolean {
    return estado === 'ENVIADA';
  }

  // ---------- Enviar ----------

  protected puedeEnviar(estado: string): boolean {
    return estado === 'BORRADOR';
  }

  // yyyy-MM-dd en hora local (toISOString usaría UTC y en Lima, de noche, daría el día siguiente)
  private fechaLocal(d: Date): string {
    const mes = String(d.getMonth() + 1).padStart(2, '0');
    const dia = String(d.getDate()).padStart(2, '0');
    return `${d.getFullYear()}-${mes}-${dia}`;
  }

  protected abrirEnviar(c: CotizacionResumen) {
    this.cerrarAceptar();
    this.cerrarRechazar();

    // Se propone la validez que ya tiene; si ya pasó, 15 días desde hoy (el SP no deja enviar con fecha pasada)
    let validez = c.fechaValidez.slice(0, 10);
    if (validez < this.fechaLocal(new Date())) {
      const d = new Date();
      d.setDate(d.getDate() + 15);
      validez = this.fechaLocal(d);
    }

    this.formEnviar.reset({ fechaValidez: validez, seguimientoDias: 3 });
    this.errorEnviar.set(null);
    this.proyectoCreado.set(null);
    this.aviso.set(null);
    this.enviando.set(c);
  }

  protected cerrarEnviar() {
    this.enviando.set(null);
  }

  protected enviar() {
    const c = this.enviando();
    if (!c) return;
    if (this.formEnviar.invalid) {
      this.formEnviar.markAllAsTouched();
      return;
    }

    this.guardando.set(true);
    const v = this.formEnviar.getRawValue();
    const dias = v.seguimientoDias ? Math.trunc(v.seguimientoDias) : null;
    this.api.enviar(c.id, { fechaValidez: v.fechaValidez, seguimientoDias: dias }).subscribe({
      next: () => {
        this.guardando.set(false);
        this.enviando.set(null);
        this.aviso.set(
          `${c.codigo} marcada como ENVIADA.` + (dias ? ` Seguimiento programado en ${dias} día${dias === 1 ? '' : 's'}.` : ''),
        );
        this.cargar();
      },
      error: e => {
        this.guardando.set(false);
        this.errorEnviar.set(mensajeDeError(e));
      },
    });
  }

  // ---------- Rechazar ----------

  protected puedeRechazar(estado: string): boolean {
    return estado === 'ENVIADA';
  }

  protected abrirRechazar(c: CotizacionResumen) {
    this.cerrarAceptar();
    this.cerrarEnviar();
    this.formRechazar.reset({ motivo: 'PRECIO', nota: '' });
    this.errorRechazar.set(null);
    this.proyectoCreado.set(null);
    this.aviso.set(null);
    this.rechazando.set(c);
  }

  protected cerrarRechazar() {
    this.rechazando.set(null);
  }

  protected rechazar() {
    const c = this.rechazando();
    if (!c) return;
    if (this.formRechazar.invalid) {
      this.formRechazar.markAllAsTouched();
      return;
    }

    const v = this.formRechazar.getRawValue();
    this.guardando.set(true);
    this.api.rechazar(c.id, { motivo: v.motivo, nota: v.nota.trim() || null }).subscribe({
      next: () => {
        this.guardando.set(false);
        this.rechazando.set(null);
        this.aviso.set(`${c.codigo} marcada como RECHAZADA.`);
        this.cargar();
      },
      error: e => {
        this.guardando.set(false);
        this.errorRechazar.set(mensajeDeError(e));
      },
    });
  }

  protected etiquetaMotivo(valor: string | null): string {
    return this.motivos.find(m => m.valor === valor)?.etiqueta ?? valor ?? '';
  }
}
