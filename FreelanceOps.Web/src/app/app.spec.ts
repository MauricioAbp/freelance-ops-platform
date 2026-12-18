import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([])],
    }).compileComponents();
  });

  it('muestra la marca y todas las secciones del menú', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    const enlaces = [...el.querySelectorAll('nav a')].map(a => a.textContent?.trim());

    expect(el.querySelector('.marca')?.textContent).toContain('FreelanceOps');
    expect(enlaces).toEqual(['Inicio', 'Clientes', 'Cotizaciones', 'Proyectos', 'Vencimientos', 'Reportes']);
  });
});
