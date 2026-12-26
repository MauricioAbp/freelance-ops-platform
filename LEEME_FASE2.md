# Fase 2: actividades y historial por cliente

Este zip incluye todo lo de la fase 1 más la fase 2. Copia cada archivo a la misma ruta en tu carpeta `FreelanceOps` (reemplazando) y haz tus commits como prefieras.

> Nada del C# ni del SQL se compiló ni se ejecutó contra SQL Server desde aquí (NuGet y SQL Server no están disponibles en mi entorno). El Angular sí compila y sus 23 tests pasan. Corre `dotnet build` y `dotnet test` antes de commitear.

## 1. Base de datos (orden importa)

Usa **`-I`** (QUOTED_IDENTIFIER ON) y `-f 65001`. Sin `-I`, SQL Server guarda los procedimientos con esa opción apagada.

```
sqlcmd -S localhost\SQLEXPRESS -d FreelanceOps -E -I -f 65001 -i database\migraciones\001_ciclo_cotizacion.sql
sqlcmd -S localhost\SQLEXPRESS -d FreelanceOps -E -I -f 65001 -i database\migraciones\002_actividades.sql
```

- Corrección a la guía de la fase 1: ahí el comando no llevaba `-I`. Si ya corriste la 001 así, vuelve a correrla con `-I`; es idempotente.
- **Nunca vuelvas a correr la 001 después de la 002**: la 001 recrearía `sp_AceptarCotizacion` y `sp_RechazarCotizacion` sin el cierre de seguimientos.
- `freelance_ops.sql` ya trae todo para una base nueva (y los tests lo usan para crear `FreelanceOps_Test`).

Qué crea la 002:
- Tabla `Actividad` (tipos: LLAMADA, WHATSAPP, CORREO, REUNION, NOTA; seguimiento = fecha + acción, juntas o ninguna).
- Vistas `vw_SeguimientosPendientes` e `vw_HistorialCliente`.
- `sp_EnviarCotizacion` con `@SeguimientoDias` (1 a 60; error **50036** si está fuera de rango). Crea el recordatorio en la misma transacción.
- `sp_AceptarCotizacion` y `sp_RechazarCotizacion` cierran los seguimientos pendientes de esa cotización.

## 2. API

| Método | Ruta | Qué hace |
|---|---|---|
| GET | `/api/actividades/pendientes?dias=0&clienteId=` | Seguimientos hasta dentro de N días (0 = hoy y atrasados) |
| GET | `/api/actividades/{id}` | Una actividad |
| POST | `/api/actividades` | Registra actividad (201) |
| PUT | `/api/actividades/{id}/completar` | Marca el seguimiento como hecho (204/404) |
| GET | `/api/clientes/{id}/historial?limite=200` | Línea de tiempo del cliente (404 si no existe) |
| POST | `/api/cotizaciones/{id}/enviar` | Ahora acepta `seguimientoDias` en el body |

Reglas de `ActividadService` (todas devuelven 400): tipo válido, nota obligatoria, cliente existente y activo, la cotización debe ser de ese cliente, fecha y texto del seguimiento van juntos, el seguimiento no puede ser pasado, la actividad no puede ser futura.

Decisiones:
- `Historial` y `Pendientes` usan Dapper con SQL en línea contra las vistas; crear y completar usan EF.
- `Actividad` no tiene propiedades de navegación, así que `Cliente.cs` y `Cotizacion.cs` no se tocaron.
- El historial incluye clientes desactivados (desactivar no borra la historia); los seguimientos pendientes no.

## 3. Tests (esperados, sin ejecutar)

- Fase 1: 34 + 19 = 53.
- Fase 2: `ActividadServiceTests` (unitarios, EF InMemory) y `Integracion/ActividadesBdTests` (SQL Server). Cuenta el total con `dotnet test`; no te doy una cifra fija porque no pude compilar.
- Frontend: `ng test` → 23 pasan (6 archivos).

## 4. Frontend

- Nueva página `clientes/:id` (detalle): formulario de actividad, seguimientos pendientes con botón "Hecho" y línea de tiempo.
- `Clientes`: el nombre ahora enlaza al detalle.
- `Inicio`: bloque "Seguimientos de hoy" (incluye atrasados) con WhatsApp y "Hecho".
- `Cotizaciones` → Enviar: campo "Seguimiento en (días)", por defecto 3; vacío o 0 = sin recordatorio.

## 5. Archivos nuevos y modificados

Ver el árbol del zip. Además del código, se actualizó `FreelanceOps.Api.http` con las peticiones nuevas.
