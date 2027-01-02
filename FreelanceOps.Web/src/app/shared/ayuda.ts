import { Component, input } from '@angular/core';

let siguiente = 0;

// Círculo «?» en la esquina de un campo. El texto aparece al pasar el cursor o al enfocarlo con Tab.
// El elemento que lo contiene necesita la clase «caja».
@Component({
  selector: 'app-ayuda',
  template: `
    <button type="button" class="circulo" aria-label="Ayuda" [attr.aria-describedby]="id">?</button>
    <span class="globo" role="tooltip" [id]="id">{{ texto() }}</span>
  `,
  styles: `
    :host { position: absolute; top: -.55rem; right: -.45rem; z-index: 2; line-height: 1; }
    :host:hover, :host:focus-within { z-index: 20; }
    .circulo {
      width: 1.1rem; height: 1.1rem; padding: 0; border-radius: 50%;
      border: 1px solid var(--borde); background: var(--panel); color: var(--suave);
      font: 700 .72rem/1 system-ui, sans-serif; cursor: help;
    }
    .circulo:hover, .circulo:focus-visible { border-color: var(--primario); color: var(--primario); }
    .globo {
      display: none; position: absolute; right: 0; top: 100%;
      width: max-content; max-width: min(230px, 70vw); padding: .5rem .65rem;
      background: var(--texto); color: var(--panel); border-radius: 8px;
      font-size: .8rem; font-weight: 400; line-height: 1.35; text-align: left;
      text-transform: none; letter-spacing: normal; white-space: normal;
    }
    :host:hover .globo, .circulo:focus-visible + .globo { display: block; }
  `,
})
export class Ayuda {
  readonly texto = input.required<string>();
  protected readonly id = `ayuda-${++siguiente}`;
}
