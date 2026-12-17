import { HttpErrorResponse } from '@angular/common/http';
import { mensajeDeError } from './errores';

describe('mensajeDeError', () => {
  it('sin conexión (status 0)', () => {
    const e = new HttpErrorResponse({ status: 0 });
    expect(mensajeDeError(e)).toContain('No se pudo conectar');
  });

  it('error de negocio: usa el campo "mensaje"', () => {
    const e = new HttpErrorResponse({ status: 400, error: { mensaje: 'El cliente no existe.' } });
    expect(mensajeDeError(e)).toBe('El cliente no existe.');
  });

  it('validación del DTO: junta los mensajes de "errors"', () => {
    const e = new HttpErrorResponse({
      status: 400,
      error: { errors: { Nombre: ['Falta el nombre.'], Telefono: ['Celular no válido.'] } },
    });
    expect(mensajeDeError(e)).toBe('Falta el nombre. Celular no válido.');
  });

  it('error sin cuerpo conocido', () => {
    const e = new HttpErrorResponse({ status: 500 });
    expect(mensajeDeError(e)).toBe('Error 500 del servidor.');
  });

  it('algo que no es HttpErrorResponse', () => {
    expect(mensajeDeError(new Error('x'))).toBe('Ocurrió un error inesperado.');
  });
});
