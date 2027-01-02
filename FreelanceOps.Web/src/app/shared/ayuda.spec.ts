import { TestBed } from '@angular/core/testing';
import { Ayuda } from './ayuda';

describe('Ayuda', () => {
  it('muestra un botón «?» asociado a su texto', async () => {
    const fixture = TestBed.createComponent(Ayuda);
    fixture.componentRef.setInput('texto', 'Para qué sirve');
    await fixture.whenStable();

    const el: HTMLElement = fixture.nativeElement;
    const boton = el.querySelector('button')!;
    const globo = el.querySelector('[role="tooltip"]')!;

    expect(boton.type).toBe('button');   // no debe enviar el formulario
    expect(boton.getAttribute('aria-describedby')).toBe(globo.id);
    expect(globo.textContent).toContain('Para qué sirve');
  });
});
