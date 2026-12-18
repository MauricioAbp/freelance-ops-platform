import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ClientesService } from '../../core/clientes.service';
import { CotizacionesService } from '../../core/cotizaciones.service';
import { mensajeDeError } from '../../core/errores';
import { Cliente, CotizacionCrear, CotizacionResumen, ESTADOS_COTIZACION, Servicio } from '../../core/models';
import { ServiciosService } from '../../core/servicios.service';

@Component({
  selector: 'app-cotizaciones',
  imports: [ReactiveFormsModule, DatePipe, CurrencyPipe, RouterLink],
  templateUrl: './cotizaciones.html',
})
export class Cotizaciones {
  private readonly api = inject(CotizacionesService);
  private readonly clientesApi = inject(ClientesService);
  private readonly serviciosApi = inject(ServiciosService);
  private readonly fb = inject(FormBuilder);

  protected readonly estados = ESTADOS_COTIZACION;

  protected readonly cotizaciones = signal<CotizacionResumen[]>([]);
  protected readonly cargando = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly filtroEstado = signal('');
  protected readonly proyectoCreado = signal<number | null>(null);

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

  constructor() {
    this.cargar();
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

  protected urlPdf(id: number) {
    return this.api.urlPdf(id);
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

  protected puedeAceptar(estado: string): boolean {
    return estado === 'BORRADOR' || estado === 'ENVIADA';
  }
}
