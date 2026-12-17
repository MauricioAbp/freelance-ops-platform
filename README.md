# FreelanceOps

API REST para gestionar un negocio freelance de desarrollo web: clientes, cotizaciones (con PDF), proyectos, pagos, vencimientos de dominios y hosting, y reportes de ingresos.

Nació de una necesidad real: llevar mis propios clientes y cobros sin hojas de cálculo. Está hecha con **ASP.NET Core 10 + SQL Server**, combinando **EF Core** y **Dapper** según lo que pide cada caso, con lógica transaccional en procedimientos almacenados y pruebas contra una base de datos real.

## Qué resuelve

| Pregunta del negocio | Dónde se responde |
|---|---|
| ¿Qué le cotizé a cada cliente y cuánto vale? | `POST /api/cotizaciones`, `GET /api/cotizaciones/{id}/pdf` |
| ¿Aceptó? Convertir la cotización en proyecto | `POST /api/cotizaciones/{id}/aceptar` |
| ¿Quién me debe y cuánto? | `GET /api/proyectos/saldos-pendientes` |
| Registrar un pago sin pasarme del saldo | `POST /api/proyectos/{id}/pagos` |
| ¿Qué dominios y hostings vencen pronto? | `GET /api/vencimientos/proximos?dias=30` |
| ¿Cuánto cobré por mes y qué servicio vendo más? | `GET /api/reportes/...` |

## Stack

- **ASP.NET Core 10** (controladores, Swagger/OpenAPI)
- **SQL Server Express** (tablas, vistas, procedimientos almacenados)
- **Entity Framework Core 10** para escrituras y lecturas con entidades
- **Dapper** para vistas, reportes y procedimientos almacenados
- **QuestPDF** para generar las cotizaciones en PDF
- **xUnit** para pruebas unitarias y de integración

## EF Core y Dapper: cuándo uso cada uno

| Módulo | EF Core | Dapper |
|---|---|---|
| Clientes | CRUD completo (borrado lógico) | — |
| Cotizaciones | Crear (cabecera + detalle), datos para el PDF | Listar desde `vw_CotizacionesResumen`; aceptar con `sp_AceptarCotizacion` |
| Proyectos | Cambiar estado | Listar con `OUTER APPLY`, saldos pendientes (vista), entregar y registrar pago (SP) |
| Vencimientos | Registrar y actualizar | Próximos vencimientos con `sp_ProximosVencimientos` |
| Reportes | — | Consultas sobre las vistas |

Criterio: **EF Core** cuando se trabaja con una entidad (insertar, modificar, validar contra otras tablas); **Dapper** cuando la consulta ya está escrita en SQL (vistas, agregaciones, procedimientos) y solo hay que mapear filas a DTOs.

## Modelo de datos

```mermaid
erDiagram
    Cliente ||--o{ Cotizacion : solicita
    Cotizacion ||--|{ CotizacionDetalle : contiene
    Servicio |o--o{ CotizacionDetalle : "catálogo (opcional)"
    Cotizacion ||--o| Proyecto : "se acepta como"
    Cliente ||--o{ Proyecto : tiene
    Proyecto ||--o{ Pago : recibe
    Proyecto ||--o| Mantenimiento : "inicia al entregar"
    Proyecto ||--o{ Vencimiento : programa

    Cliente {
        int Id PK
        nvarchar Nombre
        varchar Telefono
        bit Activo
    }
    Cotizacion {
        int Id PK
        varchar Codigo "COT-00001 (calculada)"
        varchar Estado
        decimal Descuento
        date FechaValidez
    }
    CotizacionDetalle {
        int Id PK
        int Cantidad
        decimal PrecioUnitario
        decimal Subtotal "calculada"
    }
    Proyecto {
        int Id PK
        int CotizacionId UK
        decimal MontoTotal
        varchar Estado
    }
    Pago {
        int Id PK
        decimal Monto
        varchar Metodo
        varchar Concepto
    }
    Vencimiento {
        int Id PK
        varchar Tipo "DOMINIO, HOSTING, OTRO"
        date FechaVencimiento
        bit Renovado
    }
    Mantenimiento {
        int Id PK
        date FechaFinGratis
        decimal CuotaMensual
    }
```

**Flujo de una cotización:** `BORRADOR` → `ENVIADA` → `ACEPTADA` (crea el proyecto) o `RECHAZADA` / `VENCIDA`.
**Estados de un proyecto:** `ESPERANDO_CONTENIDO` → `EN_DESARROLLO` → `EN_REVISION` → `ENTREGADO` (o `CANCELADO`).

### Vistas

| Vista | Qué responde |
|---|---|
| `vw_CotizacionesResumen` | Cotizaciones con subtotal, descuento y total |
| `vw_SaldosPendientes` | Proyectos con deuda, con enlace de WhatsApp al cliente |
| `vw_IngresosPorMes` | Dinero cobrado por año y mes |
| `vw_VentasPorServicio` | Qué servicios se venden más (cotizaciones aceptadas) |
| `vw_TasaConversion` | Cotizaciones enviadas vs aceptadas por mes |

### Procedimientos almacenados

| Procedimiento | Qué hace |
|---|---|
| `sp_AceptarCotizacion` | Valida la cotización, la marca `ACEPTADA` y crea el proyecto en una sola transacción |
| `sp_RegistrarPago` | Registra un pago y rechaza los que superan el saldo |
| `sp_EntregarProyecto` | Marca el proyecto como entregado e inicia el mantenimiento gratuito |
| `sp_ProximosVencimientos` | Une dominios/hosting por renovar con mantenimientos gratuitos por terminar |
| `sp_MarcarCotizacionesVencidas` | Pasa a `VENCIDA` las cotizaciones enviadas fuera de fecha (definido en la base; aún no expuesto en la API) |

### Concurrencia

`sp_AceptarCotizacion` y `sp_RegistrarPago` leen la fila con `WITH (UPDLOCK, HOLDLOCK)` dentro de una transacción. Si dos peticiones intentan aceptar la misma cotización, o pagar a la vez el saldo completo de un proyecto, la segunda espera, ve el estado ya actualizado y falla con un error de negocio. Hay pruebas de integración que lo verifican.

## Puesta en marcha

### Requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- SQL Server o SQL Server Express (por defecto `localhost\SQLEXPRESS`, autenticación de Windows)

### 1. Clonar

```bash
git clone https://github.com/MauricioAbp/freelance-ops-platform.git
cd freelance-ops-platform
```

### 2. Crear la base de datos

Ejecuta `database/freelance_ops.sql` en SSMS o Azure Data Studio, o desde la terminal:

```bash
sqlcmd -S "localhost\SQLEXPRESS" -E -f 65001 -i database/freelance_ops.sql
```

El script crea la base `FreelanceOps` con tablas, restricciones, índices, vistas, procedimientos y el catálogo inicial de servicios.

### 3. Configurar la conexión

La cadena está en `FreelanceOps.Api/appsettings.json`:

```json
"ConnectionStrings": {
  "FreelanceOps": "Server=localhost\\SQLEXPRESS;Database=FreelanceOps;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

Si usas otra instancia, cámbiala ahí o define la variable de entorno `ConnectionStrings__FreelanceOps`.

### 4. Ejecutar

```bash
dotnet run --project FreelanceOps.Api
```

Swagger queda en <http://localhost:5004/swagger>.

## Endpoints

### Clientes
| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/clientes?buscar=` | Lista clientes activos; `buscar` filtra por nombre o empresa |
| GET | `/api/clientes/{id}` | Obtiene un cliente |
| POST | `/api/clientes` | Crea un cliente |
| PUT | `/api/clientes/{id}` | Actualiza un cliente |
| DELETE | `/api/clientes/{id}` | Desactiva un cliente (borrado lógico) |

### Cotizaciones
| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/cotizaciones?estado=` | Lista cotizaciones con totales |
| POST | `/api/cotizaciones` | Crea una cotización con sus ítems |
| POST | `/api/cotizaciones/{id}/aceptar` | La acepta y crea el proyecto |
| GET | `/api/cotizaciones/{id}/pdf` | Descarga la cotización en PDF |

### Proyectos y pagos
| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/proyectos?estado=` | Lista proyectos con monto, pagado y saldo |
| GET | `/api/proyectos/{id}` | Obtiene un proyecto |
| GET | `/api/proyectos/saldos-pendientes` | Quién debe y cuánto |
| PATCH | `/api/proyectos/{id}/estado` | Cambia el estado del proyecto |
| POST | `/api/proyectos/{id}/entregar` | Entrega el proyecto e inicia el mantenimiento gratuito |
| GET | `/api/proyectos/{id}/pagos` | Lista los pagos del proyecto |
| POST | `/api/proyectos/{id}/pagos` | Registra un pago |

### Vencimientos
| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/vencimientos/proximos?dias=30` | Renovaciones y fin de mantenimiento en los próximos N días |
| GET | `/api/vencimientos/{id}` | Obtiene un vencimiento |
| POST | `/api/vencimientos` | Registra un vencimiento |
| PUT | `/api/vencimientos/{id}` | Actualiza un vencimiento (incluye marcarlo como renovado) |

### Reportes
| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/reportes/ingresos-por-mes?anio=` | Dinero cobrado por mes |
| GET | `/api/reportes/ventas-por-servicio` | Servicios más vendidos |
| GET | `/api/reportes/tasa-conversion?anio=` | Cotizaciones enviadas vs aceptadas |

## Ejemplos

**Crear una cotización** (`POST /api/cotizaciones`). Un ítem puede venir del catálogo (`servicioId`) o ser personalizado (con descripción y precio):

```json
{
  "clienteId": 1,
  "descuento": 50,
  "observaciones": "Incluye dominio por un año",
  "items": [
    { "servicioId": 2, "cantidad": 1 },
    { "descripcion": "Integración con WhatsApp", "cantidad": 1, "precioUnitario": 120 }
  ]
}
```

**Aceptarla** (`POST /api/cotizaciones/1/aceptar`):

```json
{ "nombreProyecto": "Web Empresa Demo", "fechaEntregaEstimada": "2027-01-31" }
```

Respuesta: `{ "proyectoId": 1 }`

**Registrar un pago** (`POST /api/proyectos/1/pagos`):

```json
{ "monto": 350, "metodo": "YAPE", "concepto": "ADELANTO" }
```

Respuesta (`201`):

```json
{ "pagoId": 1, "montoTotal": 700.00, "pagado": 350.00, "saldo": 350.00 }
```

Métodos válidos: `YAPE`, `PLIN`, `TRANSFERENCIA`, `EFECTIVO`, `OTRO`. Conceptos: `ADELANTO`, `PARCIAL`, `FINAL`.

**Registrar un vencimiento** (`POST /api/vencimientos`):

```json
{
  "proyectoId": 1,
  "tipo": "DOMINIO",
  "descripcion": "empresademo.com",
  "fechaVencimiento": "2027-01-15",
  "monto": 60,
  "pagaCliente": true
}
```

## Manejo de errores

Un manejador global (`GlobalExceptionHandler`) traduce los errores a respuestas coherentes:

| Situación | Respuesta |
|---|---|
| Datos con formato inválido (DTO) | `400` con el detalle de cada campo |
| Regla de negocio (`THROW 5xxxx` de un SP o validación del servicio) | `400` con `{ "mensaje": "..." }` |
| Violación de clave foránea o `CHECK` en SQL Server (547) | `400` con un mensaje genérico, sin filtrar nombres internos |
| Violación de unicidad en SQL Server (2627, 2601) | `409` |
| Cualquier otro error | `500`, sin detalles internos; se registra en el log |

## Pruebas

```bash
dotnet test                                          # todas (32)
dotnet test --filter "Categoria!=Integracion"        # solo unitarias, no necesitan SQL Server
dotnet test --filter "Categoria=Integracion"         # solo integración
```

- **Unitarias:** los servicios de vencimientos y proyectos y el manejador de errores, con EF Core InMemory.
- **Integración:** `sp_AceptarCotizacion` y `sp_RegistrarPago` contra SQL Server real. Cada ejecución recrea una base separada, `FreelanceOps_Test`, desde `database/freelance_ops.sql`, así que la base de trabajo no se toca. Cubren cada error de negocio, el rollback y la concurrencia (dos peticiones simultáneas sobre la misma cotización o el mismo saldo).
- Para usar otra instancia de SQL Server: variable de entorno `FREELANCEOPS_TEST_SERVER`.

## Estructura

```
FreelanceOps.Api/
├── Controllers/    Endpoints HTTP
├── Services/       Lógica de aplicación (EF Core y Dapper)
├── DTOs/           Contratos de entrada y salida, con validaciones
├── Data/           DbContext, entidades y fábrica de conexiones
└── Middleware/     Manejo global de errores
FreelanceOps.Tests/ Pruebas unitarias y de integración
database/           Script SQL completo
```

## Estado y próximos pasos

- [x] Clientes, cotizaciones, proyectos y pagos
- [x] Cotizaciones en PDF
- [x] Vencimientos y reportes
- [x] Pruebas unitarias y de integración
- [ ] Frontend en Angular
- [ ] Exponer `sp_MarcarCotizacionesVencidas` (tarea diaria)
- [ ] Integración continua con GitHub Actions

## Autor

Mauricio — estudiante de Ingeniería de Sistemas, orientado a ingeniería de datos.
