# Fase 1: ciclo de vida de la cotización

Las carpetas de este zip replican las de tu repo: copia cada archivo en la misma ruta, sobrescribiendo.

## Pasos (en este orden)

1. **Detén la API** si está corriendo (si no, `dotnet test` falla por el .exe bloqueado).
2. **Copia los archivos** del zip sobre `~/Desktop/FreelanceOps`.
3. **Migra tu base real** (`FreelanceOps`). Es idempotente; si la corres dos veces no pasa nada:
   `sqlcmd -S localhost\SQLEXPRESS -E -f 65001 -i database\migraciones\001_ciclo_cotizacion.sql`
   (o ábrelo en SSMS y ejecútalo). La base de pruebas NO necesita migración: los tests la recrean desde `database/freelance_ops.sql`.
4. **Pruebas:** `dotnet test`. Esperado: 34 anteriores + 19 nuevas = 53. Las nuevas están en `CicloCotizacionTests.cs`.
5. **Corre la API y el front** y prueba: crear cotización -> Enviar -> Rechazar (o Aceptar) -> Reportes.

## Archivos

Base de datos
- `database/freelance_ops.sql` (reemplaza; además repara las tildes que estaban dañadas)
- `database/migraciones/001_ciclo_cotizacion.sql` (nuevo)

API (`FreelanceOps.Api/`)
- `Data/Entities/Cotizacion.cs`, `VwCotizacionesResuman.cs`, `VwTasaConversion.cs`
- `Data/FreelanceOpsContext.cs`
- `DTOs/CotizacionDtos.cs`, `DTOs/ReporteDtos.cs`
- `Services/CotizacionService.cs`, `Services/ReporteService.cs`
- `Controllers/CotizacionesController.cs`
- `FreelanceOps.Api.http` (quita /weatherforecast y agrega las peticiones nuevas)

Pruebas (`FreelanceOps.Tests/Integracion/`)
- `Bd.cs` (3 helpers nuevos), `CicloCotizacionTests.cs` (nuevo)

Frontend (`FreelanceOps.Web/src/app/`)
- `core/models.ts`, `core/cotizaciones.service.ts`, `core/cotizaciones.service.spec.ts`
- `pages/cotizaciones/cotizaciones.ts` y `.html`
- `pages/reportes/reportes.html`

## Endpoints nuevos
- `POST /api/cotizaciones/{id}/enviar` cuerpo opcional `{ "fechaValidez": "2027-01-31" }`
- `POST /api/cotizaciones/{id}/rechazar` cuerpo `{ "motivo": "PRECIO", "nota": "..." }`
- `POST /api/cotizaciones/vencer` devuelve `{ "vencidas": n }`

Motivos: PRECIO, COMPETENCIA, SIN_PRESUPUESTO, SIN_RESPUESTA, OTRO.

## Códigos de error de los SP nuevos (todos dan 400 por tu GlobalExceptionHandler)
- sp_EnviarCotizacion: 50031 no existe, 50032 no está en BORRADOR, 50033 sin ítems, 50034 total <= 0, 50035 validez pasada
- sp_RechazarCotizacion: 50041 no existe, 50042 no está ENVIADA, 50043 motivo inválido

## Decisiones a tener en cuenta
- Tasa de conversión = aceptadas / (aceptadas + rechazadas + vencidas). Las abiertas (ENVIADA) no cuentan hasta que se resuelvan. Se agrupa por mes de **envío**.
- Aceptar desde BORRADOR sigue permitido (cliente que dice sí por WhatsApp sin que hayas marcado "enviada"); en ese caso se registra FechaEnvio = fecha de aceptación para que cuente en la tasa.
- Las cotizaciones antiguas que no eran BORRADOR reciben FechaEnvio = su fecha de creación (aproximación, solo en la migración).
- La pantalla de Cotizaciones llama a `vencer` al abrirse, así nunca ves una ENVIADA ya caducada.
