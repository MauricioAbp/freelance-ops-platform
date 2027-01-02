# FreelanceOps

[![CI](https://github.com/MauricioAbp/freelance-ops-platform/actions/workflows/ci.yml/badge.svg)](https://github.com/MauricioAbp/freelance-ops-platform/actions/workflows/ci.yml)

Plataforma web para administrar las operaciones de un negocio freelance de desarrollo web y software: clientes, seguimiento comercial, cotizaciones, proyectos, pagos, vencimientos y reportes.

El proyecto nace de una necesidad práctica: centralizar el seguimiento de clientes, propuestas, trabajos y cobros sin depender de hojas de cálculo. Actualmente cuenta con una API REST desarrollada con **ASP.NET Core 10**, una base de datos **SQL Server** y una interfaz web construida con **Angular**.

> **Estado del proyecto:** backend y frontend implementados en una primera versión funcional. La interfaz actual se mantiene deliberadamente sencilla; su rediseño visual y modernización quedan para una etapa posterior.

---

## Funcionalidades

| Módulo | Funcionalidades |
|---|---|
| Inicio / Dashboard | Resumen de saldos pendientes, próximos vencimientos, ingresos del año y seguimientos de hoy. |
| Clientes | Registro, búsqueda, edición, desactivación y ficha de cada cliente. |
| Prospectos | Registro, etapas, descarte con motivo y conversión en cliente; se les puede cotizar antes de convertirlos (API). |
| Actividades e historial | Registro de llamadas, mensajes, correos, reuniones y notas; recordatorios de seguimiento y línea de tiempo por cliente. |
| Cotizaciones | Creación, edición y eliminación de borradores; envío, aceptación, rechazo con motivo, vencimiento y generación de PDF. |
| Proyectos | Consulta, detalle, actualización de estado y entrega de proyectos. |
| Pagos | Registro y consulta de pagos por proyecto, control del saldo y anulación con motivo. |
| Vencimientos | Registro, actualización, consulta de pendientes y próximos vencimientos; permite marcar renovaciones. |
| Servicios | Catálogo para las cotizaciones: crear, editar, desactivar y reactivar. |
| Reportes | Ingresos, ventas, conversión, embudo de prospectos, rendimiento por origen, motivos de pérdida, tiempos y resumen por periodo. |

## Tecnologías

### Backend
- **ASP.NET Core 10** — API REST, controladores y Swagger/OpenAPI.
- **SQL Server Express** — base de datos relacional, vistas y procedimientos almacenados.
- **Entity Framework Core 10** — operaciones con entidades y persistencia.
- **Dapper** — consultas SQL, vistas, reportes y procedimientos almacenados.
- **QuestPDF** — generación de cotizaciones en PDF.
- **xUnit** — pruebas unitarias y de integración.

### Frontend
- **Angular 22**
- **TypeScript**
- **RxJS**
- **Angular Router**
- **Vitest** — entorno de pruebas del frontend.

---

## Arquitectura y estructura

El repositorio está organizado en tres proyectos principales y el script de base de datos:

```text
FreelanceOps/
├── FreelanceOps.Api/
│   ├── Controllers/       Endpoints HTTP de la API
│   ├── DTOs/              Contratos de entrada y salida
│   ├── Data/
│   │   └── Entities/      Entidades y DbContext
│   ├── Services/          Lógica de aplicación
│   ├── Middleware/        Manejo global de errores
│   └── Program.cs         Configuración e inicio de la API
│
├── FreelanceOps.Tests/
│   ├── Integracion/       Pruebas que utilizan SQL Server
│   └── *.cs               Pruebas unitarias
│
├── FreelanceOps.Web/
│   └── src/app/
│       ├── core/          Servicios HTTP, modelos y utilidades
│       └── pages/         Pantallas de la aplicación
│
├── database/
│   ├── migraciones/       Cambios para una base ya existente
│   └── freelance_ops.sql  Script de creación de la base de datos
│
└── FreelanceOps.slnx
```

### Criterio de uso de EF Core y Dapper

| Módulo | EF Core | Dapper |
|---|---|---|
| Clientes | CRUD y desactivación lógica | — |
| Cotizaciones | Creación y consulta de datos para PDF | Listado sobre vista; envío, aceptación, rechazo y vencimiento mediante procedimientos almacenados |
| Actividades | Registro y marcado como completadas | Seguimientos pendientes e historial sobre vistas |
| Proyectos | Actualización de estado | Consultas, saldos, entrega y registro de pagos |
| Vencimientos | Registro y actualización | Consulta de próximos vencimientos |
| Reportes | — | Consultas sobre vistas y procedimientos almacenados |

Criterio general: **EF Core** se utiliza para operaciones sobre entidades y **Dapper** cuando la consulta está definida directamente en SQL, como vistas, agregaciones y procedimientos almacenados.

---

## Modelo de datos

Entidades principales:

- **Cliente:** información de las personas o empresas atendidas.
- **Servicio:** catálogo de servicios que se pueden incluir en una cotización.
- **Actividad:** contacto o nota con un cliente, con una próxima acción opcional.
- **Cotizacion:** cabecera de una propuesta comercial.
- **CotizacionDetalle:** conceptos, cantidades y precios de la cotización.
- **Proyecto:** trabajo generado a partir de una cotización aceptada.
- **Pago:** abonos y pagos registrados para un proyecto.
- **Vencimiento:** fechas de renovación de dominios, hosting u otros conceptos.
- **Mantenimiento:** información del periodo de mantenimiento gratuito asociado a la entrega de un proyecto.

Relaciones principales:

```mermaid
erDiagram
    Cliente ||--o{ Cotizacion : solicita
    Cliente ||--o{ Actividad : registra
    Cotizacion |o--o{ Actividad : origina
    Cotizacion ||--|{ CotizacionDetalle : contiene
    Servicio |o--o{ CotizacionDetalle : referencia
    Cotizacion ||--o| Proyecto : genera
    Cliente ||--o{ Proyecto : tiene
    Proyecto ||--o{ Pago : recibe
    Proyecto ||--o| Mantenimiento : inicia
    Proyecto ||--o{ Vencimiento : registra
```

### Vistas SQL

| Vista | Descripción |
|---|---|
| `vw_CotizacionesResumen` | Cotizaciones con subtotal, descuento y total. |
| `vw_SaldosPendientes` | Proyectos con deuda y datos de contacto del cliente. |
| `vw_IngresosPorMes` | Dinero cobrado por año y mes, sin contar pagos anulados. |
| `vw_VentasPorServicio` | Servicios más vendidos a partir de cotizaciones aceptadas. |
| `vw_TasaConversion` | Cotizaciones enviadas, aceptadas, rechazadas, vencidas y abiertas por mes de envío, con la tasa de conversión. |
| `vw_SeguimientosPendientes` | Próximas acciones sin completar de clientes activos. |
| `vw_HistorialCliente` | Actividades, cotizaciones, proyectos y pagos de cada cliente en una línea de tiempo. |

### Procedimientos almacenados

| Procedimiento | Descripción |
|---|---|
| `sp_EnviarCotizacion` | Pasa un borrador a enviada y, opcionalmente, programa un seguimiento. |
| `sp_Reporte*` | Cinco reportes por periodo: embudo, origen, motivos de pérdida, tiempos y resumen. |
| `sp_AceptarCotizacion` | Acepta una cotización, cierra sus seguimientos, convierte al prospecto en cliente y crea el proyecto en una transacción. |
| `sp_RechazarCotizacion` | Rechaza una cotización enviada, guarda el motivo y cierra sus seguimientos. |
| `sp_RegistrarPago` | Registra un pago y valida que no supere el saldo pendiente. |
| `sp_AnularPago` | Anula un pago conservándolo con su motivo; deja de contar en saldos e ingresos. |
| `sp_EntregarProyecto` | Registra la entrega e inicia el mantenimiento gratuito. |
| `sp_ProximosVencimientos` | Consulta dominios, hosting y mantenimientos próximos a vencer. |
| `sp_MarcarCotizacionesVencidas` | Marca como vencidas las cotizaciones enviadas cuya validez ya terminó. La pantalla de Cotizaciones lo ejecuta al abrirse. |

### Historial de etapas

La tabla `EtapaHistorial` guarda cada cambio de etapa de clientes y prospectos. La llena el trigger `trg_Cliente_Etapa`, así que registra los cambios hechos desde la API y desde los procedimientos.

### Concurrencia y transacciones

Los procedimientos que envían, aceptan o rechazan cotizaciones y `sp_RegistrarPago` utilizan transacciones y bloqueos `UPDLOCK, HOLDLOCK` para evitar que dos operaciones simultáneas cambien la misma cotización o registren pagos que excedan el saldo disponible.

### Ciclo de vida de una cotización

```mermaid
stateDiagram-v2
    [*] --> BORRADOR
    BORRADOR --> ENVIADA : enviar
    ENVIADA --> ACEPTADA : aceptar
    ENVIADA --> RECHAZADA : rechazar
    ENVIADA --> VENCIDA : fin de validez
```

Solo se puede aceptar una cotización enviada. La tasa de conversión es `aceptadas / (aceptadas + rechazadas + vencidas)`. Las cotizaciones abiertas no cuentan hasta que se resuelven.

---

## Frontend actual

La aplicación Angular incluye las siguientes pantallas:

| Ruta | Pantalla |
|---|---|
| `/inicio` | Dashboard con indicadores generales. |
| `/clientes` | Gestión de clientes. |
| `/clientes/:id` | Ficha del cliente: actividades, seguimientos pendientes e historial. |
| `/cotizaciones` | Listado, creación, envío, aceptación, rechazo y descarga en PDF. |
| `/proyectos` | Listado de proyectos. |
| `/proyectos/:id` | Detalle del proyecto, pagos, estado y entrega. |
| `/vencimientos` | Vencimientos pendientes, próximos y registro de renovaciones. |
| `/reportes` | Indicadores financieros y comerciales. |

La interfaz actual cumple el objetivo de ofrecer acceso visual a los módulos principales. **No se considera el diseño visual definitivo**: una renovación de la experiencia de usuario y de la estética queda prevista para una fase futura, sin ser un bloqueo para continuar desarrollando el sistema.

---

## Puesta en marcha local

### Requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [SQL Server Express](https://www.microsoft.com/sql-server/sql-server-downloads) o una instancia compatible de SQL Server.
- [SQL Server Management Studio](https://learn.microsoft.com/sql/ssms/download-sql-server-management-studio-ssms) o Azure Data Studio para ejecutar el script.
- [Node.js](https://nodejs.org/) y npm.
- Angular CLI (opcional, los comandos del proyecto usan el CLI instalado localmente).

### 1. Clonar el repositorio

```bash
git clone https://github.com/MauricioAbp/freelance-ops-platform.git
cd freelance-ops-platform
```

### 2. Crear la base de datos

**Instalación nueva:** ejecuta `database/freelance_ops.sql` en SQL Server Management Studio o con `sqlcmd`:

```bash
sqlcmd -S "localhost\\SQLEXPRESS" -E -C -b -I -f 65001 -i database/freelance_ops.sql
```

El script crea la base de datos `FreelanceOps`, sus tablas, restricciones, índices, vistas, procedimientos almacenados y el catálogo inicial de servicios. En una instalación nueva no se ejecutan las migraciones.

**Base creada con una versión anterior:** haz un backup y aplica en orden las migraciones que falten:

```bash
sqlcmd -S "localhost\\SQLEXPRESS" -E -C -b -I -f 65001 -i database/migraciones/001_ciclo_cotizacion.sql
sqlcmd -S "localhost\\SQLEXPRESS" -E -C -b -I -f 65001 -i database/migraciones/002_actividades.sql
sqlcmd -S "localhost\\SQLEXPRESS" -E -C -b -I -f 65001 -i database/migraciones/003_anular_pagos.sql
sqlcmd -S "localhost\\SQLEXPRESS" -E -C -b -I -f 65001 -i database/migraciones/004_prospectos.sql
sqlcmd -S "localhost\\SQLEXPRESS" -E -C -b -I -f 65001 -i database/migraciones/005_historial_y_reportes.sql
sqlcmd -S "localhost\\SQLEXPRESS" -E -C -b -I -f 65001 -i database/migraciones/006_usuarios.sql
sqlcmd -S "localhost\\SQLEXPRESS" -E -C -b -I -f 65001 -i database/migraciones/007_aceptar_solo_enviadas.sql
```

> No vuelvas a ejecutar una migración anterior después de una posterior: restauraría versiones antiguas de vistas y procedimientos.

### 3. Configurar la conexión

La cadena de conexión se encuentra en `FreelanceOps.Api/appsettings.json`. El valor predeterminado utiliza SQL Server Express local con autenticación de Windows.

Si utilizas otra instancia, puedes modificar la configuración local o definir la variable de entorno:

```text
ConnectionStrings__FreelanceOps
```

No publiques contraseñas ni credenciales reales en el repositorio.

### Autenticación

Configura la clave de firma de los tokens y crea tu usuario. Ninguno de los dos se guarda en el repositorio.

```bash
dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 48)" --project FreelanceOps.Api
dotnet run --project FreelanceOps.Api -- crear-usuario tu_usuario
```

El mismo comando cambia la contraseña de un usuario existente. Todos los endpoints exigen el token, excepto `POST /api/auth/login`, que admite 5 intentos por minuto. En Swagger, usa el botón **Authorize** con el token devuelto por el login.

### 4. Ejecutar el backend

Desde la raíz del repositorio:

```bash
dotnet run --project FreelanceOps.Api
```

La API queda disponible en:

- API: `http://localhost:5004`
- Swagger: `http://localhost:5004/swagger` (en entorno de desarrollo).

### 5. Ejecutar el frontend

En otra terminal:

```bash
cd FreelanceOps.Web
npm install
npm start
```

Angular queda disponible en `http://localhost:4200`. El proyecto utiliza `proxy.conf.json` para redirigir las solicitudes `/api` al backend en `http://localhost:5004`.

Es necesario mantener el backend y la base de datos en ejecución mientras se utiliza el frontend.

---

## Endpoints principales

### Clientes

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/clientes?buscar=` | Lista clientes activos y permite buscar por nombre o empresa. |
| GET | `/api/clientes/{id}` | Obtiene un cliente. |
| POST | `/api/clientes` | Registra un cliente. |
| PUT | `/api/clientes/{id}` | Actualiza un cliente. |
| DELETE | `/api/clientes/{id}` | Desactiva un cliente (borrado lógico). |

### Servicios

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/servicios?incluirInactivos=false` | Lista el catálogo de servicios. |
| GET | `/api/servicios/{id}` | Obtiene un servicio. |
| POST | `/api/servicios` | Crea un servicio. |
| PUT | `/api/servicios/{id}` | Actualiza un servicio. |
| DELETE | `/api/servicios/{id}` | Desactiva un servicio. |
| POST | `/api/servicios/{id}/activar` | Reactiva un servicio. |

### Cotizaciones

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/cotizaciones?estado=` | Lista cotizaciones y permite filtrar por estado. |
| POST | `/api/cotizaciones` | Crea una cotización con sus ítems. |
| GET | `/api/cotizaciones/{id}` | Obtiene una cotización con sus ítems. |
| PUT | `/api/cotizaciones/{id}` | Edita un borrador. |
| DELETE | `/api/cotizaciones/{id}` | Elimina un borrador. |
| POST | `/api/cotizaciones/{id}/enviar` | Envía un borrador. |
| POST | `/api/cotizaciones/{id}/aceptar` | Acepta la cotización y crea el proyecto. |
| POST | `/api/cotizaciones/{id}/rechazar` | Rechaza una cotización enviada. |
| POST | `/api/cotizaciones/vencer` | Marca como vencidas las enviadas fuera de fecha. |
| GET | `/api/cotizaciones/{id}/pdf` | Genera y descarga la cotización en PDF. |

### Prospectos

Un prospecto es un registro de `Cliente` cuya etapa todavía no es `CLIENTE`: `NUEVO`, `CONTACTADO`, `INTERESADO` o `DESCARTADO`. Se convierte al aceptar una cotización o manualmente.

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/prospectos?etapa=&buscar=` | Lista los prospectos abiertos; `etapa=DESCARTADO` muestra los descartados. |
| GET | `/api/prospectos/{id}` | Obtiene un prospecto. |
| POST | `/api/prospectos` | Registra un prospecto. |
| PUT | `/api/prospectos/{id}` | Actualiza sus datos. |
| PATCH | `/api/prospectos/{id}/etapa` | Cambia la etapa o reactiva un descartado. |
| POST | `/api/prospectos/{id}/convertir` | Lo convierte en cliente. |
| POST | `/api/prospectos/{id}/descartar` | Lo descarta; requiere `motivo`. |

### Actividades e historial

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/actividades/pendientes?dias=0&clienteId=` | Seguimientos atrasados y de los próximos N días (0 = hasta hoy). |
| GET | `/api/actividades/{id}` | Obtiene una actividad. |
| POST | `/api/actividades` | Registra una actividad. |
| PUT | `/api/actividades/{id}/completar` | Marca su seguimiento como hecho. |
| GET | `/api/clientes/{id}/historial?limite=200` | Línea de tiempo del cliente. |

### Proyectos y pagos

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/proyectos?estado=` | Lista proyectos y permite filtrar por estado. |
| GET | `/api/proyectos/{id}` | Obtiene el detalle de un proyecto. |
| GET | `/api/proyectos/saldos-pendientes` | Consulta proyectos con saldos por cobrar. |
| PATCH | `/api/proyectos/{id}/estado` | Actualiza el estado del proyecto. |
| POST | `/api/proyectos/{id}/entregar` | Registra la entrega e inicia el mantenimiento gratuito. |
| GET | `/api/proyectos/{id}/pagos` | Lista los pagos del proyecto. |
| POST | `/api/proyectos/{id}/pagos` | Registra un pago. |
| POST | `/api/proyectos/{id}/pagos/{pagoId}/anular` | Anula un pago; requiere `motivo`. |

### Vencimientos

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/vencimientos` | Lista vencimientos pendientes. |
| GET | `/api/vencimientos/proximos?dias=30` | Consulta vencimientos y mantenimientos dentro de los próximos N días. |
| GET | `/api/vencimientos/{id}` | Obtiene un vencimiento. |
| POST | `/api/vencimientos` | Registra un vencimiento. |
| PUT | `/api/vencimientos/{id}` | Actualiza un vencimiento, incluido su estado de renovación. |

### Reportes

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/reportes/ingresos-por-mes?anio=` | Consulta ingresos cobrados por mes. |
| GET | `/api/reportes/ventas-por-servicio` | Consulta ventas agrupadas por servicio. |
| GET | `/api/reportes/tasa-conversion?anio=` | Consulta la tasa de conversión de cotizaciones. |
| GET | `/api/reportes/embudo-prospectos?desde=&hasta=` | Prospectos por etapa, porcentaje que llegó a cada una y días promedio. |
| GET | `/api/reportes/rendimiento-origen?desde=&hasta=` | Clientes y dinero por canal de origen. |
| GET | `/api/reportes/motivos-perdida?desde=&hasta=` | Cotizaciones rechazadas y vencidas por motivo. |
| GET | `/api/reportes/tiempos?desde=&hasta=` | Días de respuesta, entrega y conversión. |
| GET | `/api/reportes/resumen?desde=&hasta=` | Cotizado, aceptado, cobrado, por cobrar y prospectos. |

---

## Ejemplos de uso de la API

### Crear una cotización

Solicitud `POST /api/cotizaciones`:

```json
{
  "clienteId": 1,
  "descuento": 50,
  "observaciones": "Incluye dominio por un año",
  "items": [
    { "servicioId": 2, "cantidad": 1 },
    {
      "descripcion": "Integración con WhatsApp",
      "cantidad": 1,
      "precioUnitario": 120
    }
  ]
}
```

Un ítem puede referenciar un servicio del catálogo mediante `servicioId` o ser personalizado mediante descripción y precio.

### Enviar una cotización

Solicitud `POST /api/cotizaciones/1/enviar` (cuerpo opcional):

```json
{
  "fechaValidez": "2027-01-31",
  "seguimientoDias": 3
}
```

### Rechazar una cotización

Solicitud `POST /api/cotizaciones/1/rechazar`:

```json
{
  "motivo": "PRECIO",
  "nota": "Fuera de su presupuesto"
}
```

Motivos: `PRECIO`, `COMPETENCIA`, `SIN_PRESUPUESTO`, `SIN_RESPUESTA` y `OTRO`.

### Registrar una actividad

Solicitud `POST /api/actividades`:

```json
{
  "clienteId": 1,
  "tipo": "WHATSAPP",
  "nota": "Pidió ajustar el alcance",
  "proximaAccionFecha": "2027-01-10",
  "proximaAccion": "Enviar propuesta actualizada"
}
```

Tipos: `LLAMADA`, `WHATSAPP`, `CORREO`, `REUNION` y `NOTA`.

### Aceptar una cotización

Solicitud `POST /api/cotizaciones/1/aceptar`:

```json
{
  "nombreProyecto": "Web Empresa Demo",
  "fechaEntregaEstimada": "2027-01-31"
}
```

### Registrar un pago

Solicitud `POST /api/proyectos/1/pagos`:

```json
{
  "monto": 350,
  "metodo": "YAPE",
  "concepto": "ADELANTO"
}
```

Métodos de pago contemplados: `YAPE`, `PLIN`, `TRANSFERENCIA`, `EFECTIVO` y `OTRO`. Conceptos: `ADELANTO`, `PARCIAL` y `FINAL`.

### Registrar un vencimiento

Solicitud `POST /api/vencimientos`:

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

---

## Manejo de errores

La API utiliza `GlobalExceptionHandler` para centralizar el tratamiento de excepciones y devolver respuestas consistentes.

| Situación | Respuesta |
|---|---|
| Datos de entrada inválidos | `400 Bad Request` con detalle de validación. |
| Regla de negocio incumplida | `400 Bad Request` con mensaje controlado. |
| Violación de clave foránea o restricción CHECK | `400 Bad Request` con mensaje genérico. |
| Violación de unicidad o edición simultánea | `409 Conflict`. |
| Error inesperado | `500 Internal Server Error`, sin exponer detalles internos. |

---

## Pruebas

### Backend

Ejecutar todas las pruebas:

```bash
dotnet test
```

Ejecutar pruebas unitarias:

```bash
dotnet test --filter "Categoria!=Integracion"
```

Ejecutar pruebas de integración:

```bash
dotnet test --filter "Categoria=Integracion"
```

- **Unitarias:** cubren servicios de actividades, proyectos y vencimientos, listados y manejo global de errores mediante EF Core InMemory.
- **Integración:** validan el ciclo de cotización, las actividades, los pagos y el historial contra SQL Server. Incluyen reglas de negocio, manejo de errores, rollback y concurrencia.
- Las pruebas de integración recrean una base separada llamada `FreelanceOps_Test` a partir de `database/freelance_ops.sql`; no utilizan la base de datos de trabajo.
- Para utilizar otra instancia de SQL Server, se puede definir `FREELANCEOPS_TEST_SERVER`.

### Frontend

Desde `FreelanceOps.Web`:

```bash
npm test
```

---

## Estado del desarrollo

### Implementado

- [x] API REST con ASP.NET Core 10.
- [x] Base de datos SQL Server con tablas, vistas y procedimientos almacenados.
- [x] Gestión de clientes.
- [x] Gestión de prospectos (API).
- [x] Catálogo de servicios.
- [x] Ciclo de cotización: envío, aceptación, rechazo y vencimiento.
- [x] Actividades, seguimientos e historial por cliente.
- [x] Generación de cotizaciones PDF.
- [x] Gestión de proyectos y pagos, con anulación de pagos.
- [x] Edición y eliminación de borradores, y gestión del catálogo de servicios (API).
- [x] Registro, actualización y consulta de vencimientos.
- [x] Reportes financieros y comerciales.
- [x] Historial de etapas y reportes por periodo (API).
- [x] Dashboard de inicio.
- [x] Frontend Angular con pantallas para los módulos principales.
- [x] Pruebas unitarias y de integración del backend.
- [x] Integración continua con GitHub Actions (API y web).
- [x] Servicios HTTP y pruebas de componentes/servicios seleccionados en Angular.

### Pendiente / siguientes etapas

- [ ] Programar el vencimiento de cotizaciones como tarea automática.
- [ ] Pantallas web para editar borradores, gestionar servicios y anular pagos.
- [ ] Ampliar la cobertura de pruebas y realizar pruebas funcionales completas del flujo frontend-backend.
- [ ] Pantallas web de prospectos y oportunidades.
- [x] Autenticación con JWT para un usuario (API y web).
- [ ] Aislar los datos por usuario o espacio de trabajo (multi-tenancy).
- [ ] Integrar Resend para correos de confirmación y notificaciones transaccionales.
- [ ] Desplegar frontend, API y base de datos en la nube y configurar un dominio propio.
- [ ] Modernizar el diseño visual y la experiencia de usuario del frontend.
- [ ] Evaluar servicios recurrentes asociados directamente a clientes, con independencia de un proyecto activo.

> Las funcionalidades de autenticación, multiusuario, envío de correos y despliegue en la nube son objetivos futuros; no forman parte de la versión actual.

## Autor

Proyecto personal desarrollado por Mauricio, estudiante de Ingeniería de Sistemas, como solución para organizar la gestión comercial y operativa de un negocio freelance.
