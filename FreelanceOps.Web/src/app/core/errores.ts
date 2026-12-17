import { HttpErrorResponse } from '@angular/common/http';

// La API responde de tres formas distintas; aquí se unifican en un texto para el usuario:
//   - Sin conexión: status 0
//   - Regla de negocio: { "mensaje": "..." }
//   - Validación del DTO (ProblemDetails): { "errors": { "Campo": ["..."] } }
export function mensajeDeError(err: unknown): string {
  if (!(err instanceof HttpErrorResponse)) return 'Ocurrió un error inesperado.';

  if (err.status === 0) return 'No se pudo conectar con la API. ¿Está corriendo en el puerto 5004?';

  const cuerpo = err.error;
  if (cuerpo?.mensaje) return cuerpo.mensaje;
  if (cuerpo?.errors) return (Object.values(cuerpo.errors) as string[][]).flat().join(' ');

  return `Error ${err.status} del servidor.`;
}
