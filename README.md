# FreelanceOps

Plataforma web para administrar las operaciones de un negocio freelance de desarrollo web y software: clientes, cotizaciones, proyectos, pagos, vencimientos y reportes.

El proyecto nace de una necesidad práctica: centralizar el seguimiento de clientes, propuestas, trabajos y cobros sin depender de hojas de cálculo. Actualmente cuenta con una API REST desarrollada con **ASP.NET Core 10**, una base de datos **SQL Server** y una interfaz web construida con **Angular**.

> **Estado del proyecto:** backend y frontend implementados en una primera versión funcional. La interfaz actual se mantiene deliberadamente sencilla; su rediseño visual y modernización quedan para una etapa posterior.

---

## Funcionalidades

| Módulo | Funcionalidades |
|---|---|
| Inicio / Dashboard | Resumen de saldos pendientes, próximos vencimientos e ingresos del año. |
| Clientes | Registro, búsqueda, edición y desactivación de clientes. |
| Cotizaciones | Creación con servicios del catálogo o ítems personalizados, cálculo de importes, aceptación y generación de PDF. |
| Proyectos | Consulta, detalle, actualización de estado y entrega de proyectos. |
| Pagos | Registro y consulta de pagos asociados a proyectos, con control del saldo pendiente. |
| Vencimientos | Registro, actualización, consulta de pendientes y próximos vencimientos; permite marcar renovaciones. |
| Servicios | Consulta del catálogo de servicios disponible para elaborar cotizaciones. |
| Reportes | Ingresos por mes, ventas por servicio y tasa de conversión de cotizaciones. |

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
│   └── freelance_ops.sql  Script de creación de la base de datos
│
└── FreelanceOps.slnx
```

### Criterio de uso de EF Core y Dapper

| Módulo | EF Core | Dapper |
|---|---|---|
| Clientes | CRUD y desactivación lógica | — |
| Cotizaciones | Creación y consulta de datos para PDF | Listado y aceptación mediante procedimiento almacenado |
| Proyectos | Actualización de estado | Consultas, saldos, entrega y registro de pagos |
| Vencimientos | Registro y actualización | Consulta de próximos vencimientos |
| Reportes | — | Consultas sobre vistas SQL |

Criterio general: **EF Core** se utiliza para operaciones sobre entidades y **Dapper** cuando la consulta está definida directamente en SQL, como vistas, agregaciones y procedimientos almacenados.

---

## Modelo de datos

Entidades principales:

- **Cliente:** información de las personas o empresas atendidas.
- **Servicio:** catálogo de servicios que se pueden incluir en una cotización.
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
| `vw_IngresosPorMes` | Dinero cobrado agrupado por año y mes. |
| `vw_VentasPorServicio` | Servicios más vendidos a partir de cotizaciones aceptadas. |
| `vw_TasaConversion` | Cotizaciones enviadas y aceptadas por mes. |

### Procedimientos almacenados

| Procedimiento | Descripción |
|---|---|
| `sp_AceptarCotizacion` | Valida y acepta una cotización y crea el proyecto dentro de una transacción. |
| `sp_RegistrarPago` | Registra un pago y valida que no supere el saldo pendiente. |
| `sp_EntregarProyecto` | Registra la entrega e inicia el mantenimiento gratuito. |
| `sp_ProximosVencimientos` | Consulta dominios, hosting y mantenimientos próximos a vencer. |
| `sp_MarcarCotizacionesVencidas` | Actualiza cotizaciones enviadas cuya fecha de validez ya terminó. El procedimiento existe en la base de datos, pero todavía no está expuesto como endpoint ni programado como tarea automática. |

### Concurrencia y transacciones

Los procedimientos `sp_AceptarCotizacion` y `sp_RegistrarPago` utilizan transacciones y bloqueos `UPDLOCK, HOLDLOCK` para evitar que dos operaciones simultáneas acepten la misma cotización o registren pagos que excedan el saldo disponible.

---

## Frontend actual

La aplicación Angular incluye las siguientes pantallas:

| Ruta | Pantalla |
|---|---|
| `/inicio` | Dashboard con indicadores generales. |
| `/clientes` | Gestión de clientes. |
| `/cotizaciones` | Listado, creación, aceptación y descarga de cotizaciones PDF. |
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

Ejecuta `database/freelance_ops.sql` en SQL Server Management Studio o Azure Data Studio.

También puedes utilizar `sqlcmd`:

```bash
sqlcmd -S "localhost\\SQLEXPRESS" -E -f 65001 -i database/freelance_ops.sql
```

El script crea la base de datos `FreelanceOps`, sus tablas, restricciones, índices, vistas, procedimientos almacenados y el catálogo inicial de servicios.

### 3. Configurar la conexión

La cadena de conexión se encuentra en `FreelanceOps.Api/appsettings.json`. El valor predeterminado utiliza SQL Server Express local con autenticación de Windows.

Si utilizas otra instancia, puedes modificar la configuración local o definir la variable de entorno:

```text
ConnectionStrings__FreelanceOps
```

No publiques contraseñas ni credenciales reales en el repositorio.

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
| GET | `/api/servicios` | Lista los servicios disponibles en el catálogo. |

### Cotizaciones

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/cotizaciones?estado=` | Lista cotizaciones y permite filtrar por estado. |
| POST | `/api/cotizaciones` | Crea una cotización con sus ítems. |
| POST | `/api/cotizaciones/{id}/aceptar` | Acepta la cotización y crea el proyecto. |
| GET | `/api/cotizaciones/{id}/pdf` | Genera y descarga la cotización en PDF. |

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
| GET | `/api/reportes/tasa-conversion?anio=` | Consulta cotizaciones enviadas frente a aceptadas. |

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
| Violación de unicidad | `409 Conflict`. |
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

- **Unitarias:** cubren servicios de proyectos y vencimientos, listados y manejo global de errores mediante EF Core InMemory.
- **Integración:** validan procedimientos almacenados como `sp_AceptarCotizacion` y `sp_RegistrarPago` contra SQL Server. Incluyen reglas de negocio, manejo de errores, rollback y concurrencia.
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
- [x] Catálogo de servicios.
- [x] Creación y aceptación de cotizaciones.
- [x] Generación de cotizaciones PDF.
- [x] Gestión de proyectos y pagos.
- [x] Registro, actualización y consulta de vencimientos.
- [x] Reportes financieros y comerciales.
- [x] Dashboard de inicio.
- [x] Frontend Angular con pantallas para los módulos principales.
- [x] Pruebas unitarias y de integración del backend.
- [x] Servicios HTTP y pruebas de componentes/servicios seleccionados en Angular.

### Pendiente / siguientes etapas

- [ ] Exponer `sp_MarcarCotizacionesVencidas` mediante un servicio y ejecutar el proceso automáticamente.
- [ ] Incorporar integración continua con GitHub Actions.
- [ ] Ampliar la cobertura de pruebas y realizar pruebas funcionales completas del flujo frontend-backend.
- [ ] Incorporar gestión de prospectos, oportunidades y actividades de seguimiento.
- [ ] Mejorar el historial de interacciones con clientes.
- [ ] Diseñar e implementar autenticación y registro de usuarios.
- [ ] Aislar los datos por usuario o espacio de trabajo (multi-tenancy).
- [ ] Integrar Resend para correos de confirmación y notificaciones transaccionales.
- [ ] Desplegar frontend, API y base de datos en la nube y configurar un dominio propio.
- [ ] Modernizar el diseño visual y la experiencia de usuario del frontend.
- [ ] Evaluar servicios recurrentes asociados directamente a clientes, con independencia de un proyecto activo.

> Las funcionalidades de autenticación, multiusuario, envío de correos y despliegue en la nube son objetivos futuros; no forman parte de la versión actual.

## Autor

Proyecto personal desarrollado por Mauricio, estudiante de Ingeniería de Sistemas, como solución para organizar la gestión comercial y operativa de un negocio freelance.
