import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable, Subject, catchError, debounceTime, distinctUntilChanged, of, switchMap, tap } from 'rxjs';
import { ClientesService } from '../../core/clientes.service';
import { mensajeDeError } from '../../core/errores';
import { Cliente, ClienteGuardar, ORIGENES } from '../../core/models';

@Component({
  selector: 'app-clientes',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './clientes.html',
})
export class Clientes {
  private readonly api = inject(ClientesService);

  protected readonly origenes = ORIGENES;

  // Estado de la pantalla (signals)
  protected readonly clientes = signal<Cliente[]>([]);
  protected readonly cargando = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly buscar = signal('');

  protected readonly formAbierto = signal(false);
  protected readonly editandoId = signal<number | null>(null);
  protected readonly guardando = signal(false);
  protected readonly errorForm = signal<string | null>(null);

  // Mismas reglas que ClienteGuardarDto en la API
  protected readonly form = inject(FormBuilder).nonNullable.group({
    nombre: ['', [Validators.required, Validators.maxLength(120)]],
    empresa: ['', Validators.maxLength(150)],
    telefono: ['', Validators.pattern(/^9\d{8}$/)],
    email: ['', Validators.email],
    rubro: ['', Validators.maxLength(80)],
    origen: [''],
    notas: ['', Validators.maxLength(500)],
  });

  // Lo que el usuario escribe pasa primero por debounce; luego va a la consulta
  private readonly escritura$ = new Subject<string>();
  private readonly consulta$ = new Subject<string>();

  constructor() {
    // Espera 300 ms sin teclear y no repite la misma búsqueda
    this.escritura$
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe(texto => this.consulta$.next(texto));

    // switchMap cancela la petición anterior si llega otra: evita que una respuesta lenta
    // pise a una más reciente
    this.consulta$
      .pipe(
        tap(() => {
          this.cargando.set(true);
          this.error.set(null);
        }),
        switchMap(texto =>
          this.api.listar(texto).pipe(
            catchError(e => {
              this.error.set(mensajeDeError(e));
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe(lista => {
        if (lista) this.clientes.set(lista);
        this.cargando.set(false);
      });

    this.consulta$.next('');
  }

  protected alEscribir(texto: string) {
    this.buscar.set(texto);
    this.escritura$.next(texto.trim());
  }

  protected recargar() {
    this.consulta$.next(this.buscar().trim());
  }

  protected nuevo() {
    this.form.reset();
    this.editandoId.set(null);
    this.errorForm.set(null);
    this.formAbierto.set(true);
  }

  protected editar(c: Cliente) {
    this.form.reset({
      nombre: c.nombre,
      empresa: c.empresa ?? '',
      telefono: c.telefono ?? '',
      email: c.email ?? '',
      rubro: c.rubro ?? '',
      origen: c.origen ?? '',
      notas: c.notas ?? '',
    });
    this.editandoId.set(c.id);
    this.errorForm.set(null);
    this.formAbierto.set(true);
  }

  protected cancelar() {
    this.formAbierto.set(false);
  }

  protected guardar() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const v = this.form.getRawValue();
    // La API espera null (no cadena vacía) en los campos opcionales
    const dto: ClienteGuardar = {
      nombre: v.nombre.trim(),
      empresa: v.empresa.trim() || null,
      telefono: v.telefono.trim() || null,
      email: v.email.trim() || null,
      rubro: v.rubro.trim() || null,
      origen: v.origen || null,
      notas: v.notas.trim() || null,
    };

    const id = this.editandoId();
    const peticion: Observable<unknown> = id === null ? this.api.crear(dto) : this.api.actualizar(id, dto);

    this.guardando.set(true);
    this.errorForm.set(null);
    peticion.subscribe({
      next: () => {
        this.guardando.set(false);
        this.formAbierto.set(false);
        this.recargar();
      },
      error: e => {
        this.guardando.set(false);
        this.errorForm.set(mensajeDeError(e));
      },
    });
  }

  protected desactivar(c: Cliente) {
    if (!confirm(`¿Desactivar a ${c.nombre}? Sus cotizaciones y pagos se conservan.`)) return;

    this.api.desactivar(c.id).subscribe({
      next: () => this.recargar(),
      error: e => this.error.set(mensajeDeError(e)),
    });
  }

  // Muestra el error de un campo solo después de que el usuario lo tocó
  protected invalido(campo: string): boolean {
    const control = this.form.get(campo);
    return !!control && control.invalid && control.touched;
  }
}
