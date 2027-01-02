/* =====================================================================
   FREELANCEOPS - Script de base de datos (SQL Server 2016+)
   Tablas, restricciones, índices, vistas, procedimientos y datos iniciales
   ===================================================================== */

CREATE DATABASE FreelanceOps;
GO
USE FreelanceOps;
GO

/* =========================
   1. TABLAS
   ========================= */

-- Catálogo de servicios y extras (precios "desde")
CREATE TABLE dbo.Servicio (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    Nombre       NVARCHAR(100)  NOT NULL UNIQUE,
    Descripcion  NVARCHAR(300)  NULL,
    Tipo         VARCHAR(10)    NOT NULL CONSTRAINT CK_Servicio_Tipo CHECK (Tipo IN ('SERVICIO','EXTRA')),
    PrecioBase   DECIMAL(10,2)  NOT NULL CONSTRAINT CK_Servicio_Precio CHECK (PrecioBase >= 0),
    Activo       BIT            NOT NULL DEFAULT 1
);

CREATE TABLE dbo.Cliente (
    Id             INT IDENTITY(1,1) PRIMARY KEY,
    Nombre         NVARCHAR(120)  NOT NULL,
    Empresa        NVARCHAR(150)  NULL,
    Telefono       VARCHAR(15)    NULL,          -- WhatsApp, 9 dígitos sin +51
    Email          VARCHAR(120)   NULL,
    Rubro          NVARCHAR(80)   NULL,
    Origen         VARCHAR(20)    NULL CONSTRAINT CK_Cliente_Origen
                   CHECK (Origen IN ('REFERIDO','FLYER','REDES','PORTAFOLIO','OTRO')),
    Notas          NVARCHAR(500)  NULL,
    FechaRegistro  DATETIME2      NOT NULL DEFAULT SYSDATETIME(),
    Activo         BIT            NOT NULL DEFAULT 1,
    -- Un prospecto es un cliente que todavía no ha aceptado ninguna cotización
    Etapa                VARCHAR(12)    NOT NULL CONSTRAINT DF_Cliente_Etapa DEFAULT 'CLIENTE'
                         CONSTRAINT CK_Cliente_Etapa
                         CHECK (Etapa IN ('NUEVO','CONTACTADO','INTERESADO','CLIENTE','DESCARTADO')),
    ServicioInteresId    INT            NULL CONSTRAINT FK_Cliente_ServicioInteres REFERENCES dbo.Servicio(Id),
    PresupuestoEstimado  DECIMAL(10,2)  NULL CONSTRAINT CK_Cliente_Presupuesto CHECK (PresupuestoEstimado >= 0),
    MotivoDescarte       NVARCHAR(300)  NULL,
    FechaConversion      DATETIME2      NULL,      -- solo para quien fue prospecto antes de ser cliente
    CONSTRAINT CK_Cliente_Descarte CHECK (
        (Etapa = 'DESCARTADO' AND MotivoDescarte IS NOT NULL)
        OR (Etapa <> 'DESCARTADO' AND MotivoDescarte IS NULL))
);

-- Cada cambio de etapa de un cliente o prospecto (lo llena el trigger trg_Cliente_Etapa)
CREATE TABLE dbo.EtapaHistorial (
    Id         INT IDENTITY(1,1) PRIMARY KEY,
    ClienteId  INT          NOT NULL CONSTRAINT FK_EtapaHistorial_Cliente
                            REFERENCES dbo.Cliente(Id) ON DELETE CASCADE,
    Etapa      VARCHAR(12)  NOT NULL CONSTRAINT CK_EtapaHistorial_Etapa
                            CHECK (Etapa IN ('NUEVO','CONTACTADO','INTERESADO','CLIENTE','DESCARTADO')),
    Fecha      DATETIME2    NOT NULL CONSTRAINT DF_EtapaHistorial_Fecha DEFAULT SYSDATETIME(),
    Estimado   BIT          NOT NULL CONSTRAINT DF_EtapaHistorial_Estimado DEFAULT 0  -- 1 = fecha desconocida
);
CREATE INDEX IX_EtapaHistorial_Cliente ON dbo.EtapaHistorial(ClienteId, Fecha);

-- Acceso a la API. La contraseña se guarda como hash, nunca en texto
CREATE TABLE dbo.Usuario (
    Id             INT IDENTITY(1,1) PRIMARY KEY,
    NombreUsuario  NVARCHAR(50)   NOT NULL CONSTRAINT UQ_Usuario_Nombre UNIQUE,
    PasswordHash   VARCHAR(200)   NOT NULL,
    FechaCreacion  DATETIME2      NOT NULL CONSTRAINT DF_Usuario_Fecha DEFAULT SYSDATETIME()
);

CREATE TABLE dbo.Cotizacion (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    Codigo          AS ('COT-' + RIGHT('00000' + CAST(Id AS VARCHAR(10)), 5)) PERSISTED,
    ClienteId       INT            NOT NULL REFERENCES dbo.Cliente(Id),
    Fecha           DATE           NOT NULL DEFAULT CAST(GETDATE() AS DATE),
    FechaValidez    DATE           NOT NULL DEFAULT DATEADD(DAY, 15, CAST(GETDATE() AS DATE)),
    Estado          VARCHAR(10)    NOT NULL DEFAULT 'BORRADOR' CONSTRAINT CK_Cotizacion_Estado
                    CHECK (Estado IN ('BORRADOR','ENVIADA','ACEPTADA','RECHAZADA','VENCIDA')),
    Descuento       DECIMAL(10,2)  NOT NULL DEFAULT 0 CONSTRAINT CK_Cotizacion_Descuento CHECK (Descuento >= 0),
    Observaciones   NVARCHAR(1000) NULL,
    FechaRespuesta  DATETIME2      NULL,
    FechaEnvio      DATETIME2      NULL,          -- cuando pasó a ENVIADA (BORRADOR -> ENVIADA)
    MotivoRechazo   VARCHAR(20)    NULL CONSTRAINT CK_Cotizacion_Motivo
                    CHECK (MotivoRechazo IN ('PRECIO','COMPETENCIA','SIN_PRESUPUESTO','SIN_RESPUESTA','OTRO')),
    NotaRespuesta   NVARCHAR(300)  NULL           -- detalle libre del rechazo
);

CREATE TABLE dbo.CotizacionDetalle (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    CotizacionId    INT            NOT NULL REFERENCES dbo.Cotizacion(Id) ON DELETE CASCADE,
    ServicioId      INT            NULL REFERENCES dbo.Servicio(Id),   -- NULL = ítem personalizado
    Descripcion     NVARCHAR(300)  NOT NULL,
    Cantidad        INT            NOT NULL DEFAULT 1 CONSTRAINT CK_Detalle_Cantidad CHECK (Cantidad > 0),
    PrecioUnitario  DECIMAL(10,2)  NOT NULL CONSTRAINT CK_Detalle_Precio CHECK (PrecioUnitario >= 0),
    Subtotal        AS (Cantidad * PrecioUnitario) PERSISTED
);

CREATE TABLE dbo.Proyecto (
    Id                    INT IDENTITY(1,1) PRIMARY KEY,
    CotizacionId          INT            NOT NULL UNIQUE REFERENCES dbo.Cotizacion(Id),
    ClienteId             INT            NOT NULL REFERENCES dbo.Cliente(Id),
    Nombre                NVARCHAR(150)  NOT NULL,
    MontoTotal            DECIMAL(10,2)  NOT NULL CONSTRAINT CK_Proyecto_Monto CHECK (MontoTotal > 0),
    Estado                VARCHAR(25)    NOT NULL DEFAULT 'ESPERANDO_CONTENIDO' CONSTRAINT CK_Proyecto_Estado
                          CHECK (Estado IN ('ESPERANDO_CONTENIDO','EN_DESARROLLO','EN_REVISION','ENTREGADO','CANCELADO')),
    FechaInicio           DATE           NOT NULL DEFAULT CAST(GETDATE() AS DATE),
    FechaEntregaEstimada  DATE           NULL,
    FechaEntrega          DATE           NULL,
    UrlProduccion         VARCHAR(250)   NULL,
    Notas                 NVARCHAR(1000) NULL
);

CREATE TABLE dbo.Pago (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    ProyectoId  INT            NOT NULL REFERENCES dbo.Proyecto(Id),
    Fecha       DATE           NOT NULL DEFAULT CAST(GETDATE() AS DATE),
    Monto       DECIMAL(10,2)  NOT NULL CONSTRAINT CK_Pago_Monto CHECK (Monto > 0),
    Metodo      VARCHAR(15)    NOT NULL CONSTRAINT CK_Pago_Metodo
                CHECK (Metodo IN ('YAPE','PLIN','TRANSFERENCIA','EFECTIVO','OTRO')),
    Concepto    VARCHAR(10)    NOT NULL CONSTRAINT CK_Pago_Concepto
                CHECK (Concepto IN ('ADELANTO','PARCIAL','FINAL')),
    Nota        NVARCHAR(300)  NULL,
    FechaAnulacion   DATETIME2     NULL,          -- un pago anulado no se borra ni cuenta
    MotivoAnulacion  NVARCHAR(300) NULL,
    CONSTRAINT CK_Pago_Anulacion CHECK (
        (FechaAnulacion IS NULL AND MotivoAnulacion IS NULL)
        OR (FechaAnulacion IS NOT NULL AND MotivoAnulacion IS NOT NULL))
);

-- Periodo de mantenimiento gratis y cuota posterior
CREATE TABLE dbo.Mantenimiento (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    ProyectoId      INT            NOT NULL UNIQUE REFERENCES dbo.Proyecto(Id),
    FechaInicio     DATE           NOT NULL,
    FechaFinGratis  DATE           NOT NULL,
    CuotaMensual    DECIMAL(10,2)  NULL CONSTRAINT CK_Mant_Cuota CHECK (CuotaMensual >= 0),
    Activo          BIT            NOT NULL DEFAULT 1,
    CONSTRAINT CK_Mant_Fechas CHECK (FechaFinGratis >= FechaInicio)
);

-- Dominios, hosting y otras renovaciones de cada cliente
CREATE TABLE dbo.Vencimiento (
    Id                INT IDENTITY(1,1) PRIMARY KEY,
    ProyectoId        INT            NOT NULL REFERENCES dbo.Proyecto(Id),
    Tipo              VARCHAR(10)    NOT NULL CONSTRAINT CK_Venc_Tipo CHECK (Tipo IN ('DOMINIO','HOSTING','OTRO')),
    Descripcion       NVARCHAR(200)  NOT NULL,          -- ej: miempresa.com
    FechaVencimiento  DATE           NOT NULL,
    Monto             DECIMAL(10,2)  NULL,
    PagaCliente       BIT            NOT NULL DEFAULT 1,
    Renovado          BIT            NOT NULL DEFAULT 0
);

-- Contactos y notas con cada cliente (llamadas, mensajes, reuniones) y su próxima acción
CREATE TABLE dbo.Actividad (
    Id                  INT IDENTITY(1,1) PRIMARY KEY,
    ClienteId           INT            NOT NULL REFERENCES dbo.Cliente(Id),
    CotizacionId        INT            NULL REFERENCES dbo.Cotizacion(Id),   -- si el contacto fue por una cotización
    Tipo                VARCHAR(10)    NOT NULL CONSTRAINT CK_Actividad_Tipo
                        CHECK (Tipo IN ('LLAMADA','WHATSAPP','CORREO','REUNION','NOTA')),
    Fecha               DATETIME2      NOT NULL DEFAULT SYSDATETIME(),       -- cuándo ocurrió
    Nota                NVARCHAR(500)  NOT NULL,
    ProximaAccionFecha  DATE           NULL,                                 -- cuándo toca volver a contactar
    ProximaAccion       NVARCHAR(200)  NULL,                                 -- qué hay que hacer ese día
    Completada          BIT            NOT NULL DEFAULT 0,                   -- la próxima acción ya se hizo
    -- fecha y acción van juntas o no va ninguna
    CONSTRAINT CK_Actividad_Seguimiento CHECK (
        (ProximaAccionFecha IS NULL AND ProximaAccion IS NULL)
        OR (ProximaAccionFecha IS NOT NULL AND ProximaAccion IS NOT NULL)),
    -- solo se puede completar algo que tenía seguimiento
    CONSTRAINT CK_Actividad_Completada CHECK (Completada = 0 OR ProximaAccionFecha IS NOT NULL)
);
GO

/* =========================
   2. ÍNDICES
   ========================= */
CREATE INDEX IX_Cotizacion_Cliente      ON dbo.Cotizacion(ClienteId);
CREATE INDEX IX_Cotizacion_Estado       ON dbo.Cotizacion(Estado, FechaValidez);
CREATE INDEX IX_Detalle_Cotizacion      ON dbo.CotizacionDetalle(CotizacionId);
CREATE INDEX IX_Proyecto_Cliente        ON dbo.Proyecto(ClienteId);
CREATE INDEX IX_Pago_Proyecto           ON dbo.Pago(ProyectoId) INCLUDE (Monto);
CREATE INDEX IX_Pago_Fecha              ON dbo.Pago(Fecha) INCLUDE (Monto);
CREATE INDEX IX_Vencimiento_Fecha       ON dbo.Vencimiento(Renovado, FechaVencimiento);
CREATE INDEX IX_Actividad_Cliente       ON dbo.Actividad(ClienteId, Fecha DESC);
CREATE INDEX IX_Actividad_Seguimiento   ON dbo.Actividad(Completada, ProximaAccionFecha) INCLUDE (ClienteId);
CREATE INDEX IX_Actividad_Cotizacion    ON dbo.Actividad(CotizacionId);
GO

/* =========================
   3. VISTAS
   ========================= */

-- Resumen de cotizaciones con totales
CREATE OR ALTER VIEW dbo.vw_CotizacionesResumen AS
SELECT
    co.Id,
    co.Codigo,
    cl.Nombre                                   AS Cliente,
    cl.Empresa,
    co.Fecha,
    co.FechaValidez,
    co.Estado,
    ISNULL(SUM(d.Subtotal), 0)                  AS Subtotal,
    co.Descuento,
    ISNULL(SUM(d.Subtotal), 0) - co.Descuento   AS Total,
    co.FechaEnvio,
    co.FechaRespuesta,
    co.MotivoRechazo
FROM dbo.Cotizacion co
JOIN dbo.Cliente cl            ON cl.Id = co.ClienteId
LEFT JOIN dbo.CotizacionDetalle d ON d.CotizacionId = co.Id
GROUP BY co.Id, co.Codigo, cl.Nombre, cl.Empresa, co.Fecha, co.FechaValidez, co.Estado, co.Descuento,
         co.FechaEnvio, co.FechaRespuesta, co.MotivoRechazo;
GO

-- Quién te debe y cuánto
CREATE OR ALTER VIEW dbo.vw_SaldosPendientes AS
SELECT
    p.Id                                      AS ProyectoId,
    p.Nombre                                  AS Proyecto,
    cl.Nombre                                 AS Cliente,
    cl.Telefono,
    CASE WHEN cl.Telefono IS NOT NULL
         THEN 'https://wa.me/51' + cl.Telefono END AS LinkWhatsApp,
    p.Estado,
    p.MontoTotal,
    ISNULL(pg.Pagado, 0)                      AS Pagado,
    p.MontoTotal - ISNULL(pg.Pagado, 0)       AS Saldo
FROM dbo.Proyecto p
JOIN dbo.Cliente cl ON cl.Id = p.ClienteId
OUTER APPLY (SELECT SUM(Monto) AS Pagado FROM dbo.Pago WHERE ProyectoId = p.Id AND FechaAnulacion IS NULL) pg
WHERE p.Estado <> 'CANCELADO'
  AND p.MontoTotal - ISNULL(pg.Pagado, 0) > 0;
GO

-- Dinero cobrado por mes
CREATE OR ALTER VIEW dbo.vw_IngresosPorMes AS
SELECT
    YEAR(Fecha)   AS Anio,
    MONTH(Fecha)  AS Mes,
    COUNT(*)      AS CantidadPagos,
    SUM(Monto)    AS Total
FROM dbo.Pago
WHERE FechaAnulacion IS NULL
GROUP BY YEAR(Fecha), MONTH(Fecha);
GO

-- Qué servicios vendes más (cotizaciones aceptadas)
CREATE OR ALTER VIEW dbo.vw_VentasPorServicio AS
SELECT
    ISNULL(s.Nombre, N'Ítems personalizados')  AS Servicio,
    COUNT(*)                                    AS VecesVendido,
    SUM(d.Subtotal)                             AS MontoVendido
FROM dbo.CotizacionDetalle d
JOIN dbo.Cotizacion co   ON co.Id = d.CotizacionId AND co.Estado = 'ACEPTADA'
LEFT JOIN dbo.Servicio s ON s.Id = d.ServicioId
GROUP BY ISNULL(s.Nombre, N'Ítems personalizados');
GO

-- Cotizaciones enviadas y cómo terminaron, por mes de envío
CREATE OR ALTER VIEW dbo.vw_TasaConversion AS
SELECT
    YEAR(FechaEnvio)   AS Anio,
    MONTH(FechaEnvio)  AS Mes,
    COUNT(*)           AS Enviadas,
    SUM(CASE WHEN Estado = 'ACEPTADA'  THEN 1 ELSE 0 END) AS Aceptadas,
    SUM(CASE WHEN Estado = 'RECHAZADA' THEN 1 ELSE 0 END) AS Rechazadas,
    SUM(CASE WHEN Estado = 'VENCIDA'   THEN 1 ELSE 0 END) AS Vencidas,
    SUM(CASE WHEN Estado = 'ENVIADA'   THEN 1 ELSE 0 END) AS Abiertas,
    -- tasa = aceptadas / cotizaciones ya resueltas (las abiertas todavía no cuentan); NULL si no hay resueltas
    CAST(100.0 * SUM(CASE WHEN Estado = 'ACEPTADA' THEN 1 ELSE 0 END)
         / NULLIF(SUM(CASE WHEN Estado IN ('ACEPTADA','RECHAZADA','VENCIDA') THEN 1 ELSE 0 END), 0)
         AS DECIMAL(5,2)) AS TasaPct
FROM dbo.Cotizacion
WHERE FechaEnvio IS NOT NULL
GROUP BY YEAR(FechaEnvio), MONTH(FechaEnvio);
GO

-- Seguimientos por hacer. DiasRestantes: 0 = hoy, negativo = atrasado
CREATE OR ALTER VIEW dbo.vw_SeguimientosPendientes AS
SELECT
    a.Id,
    a.ClienteId,
    cl.Nombre                                   AS Cliente,
    cl.Empresa,
    cl.Telefono,
    CASE WHEN cl.Telefono IS NOT NULL
         THEN 'https://wa.me/51' + cl.Telefono END AS LinkWhatsApp,
    a.CotizacionId,
    co.Codigo                                   AS CotizacionCodigo,
    a.Tipo,
    a.Nota,
    a.ProximaAccion,
    a.ProximaAccionFecha,
    DATEDIFF(DAY, CAST(GETDATE() AS DATE), a.ProximaAccionFecha) AS DiasRestantes
FROM dbo.Actividad a
JOIN dbo.Cliente cl           ON cl.Id = a.ClienteId AND cl.Activo = 1
LEFT JOIN dbo.Cotizacion co   ON co.Id = a.CotizacionId
WHERE a.Completada = 0
  AND a.ProximaAccionFecha IS NOT NULL;
GO

-- Línea de tiempo de cada cliente: actividades, cotizaciones, proyectos y pagos en una sola lista.
-- Cada fila de origen se "despliega" en varios eventos con CROSS APPLY (VALUES ...).
CREATE OR ALTER VIEW dbo.vw_HistorialCliente AS
SELECT a.ClienteId, a.Fecha,
       CAST('ACTIVIDAD' AS VARCHAR(12))     AS Categoria,
       CAST(a.Tipo AS VARCHAR(15))          AS Evento,
       CASE a.Tipo WHEN 'LLAMADA'  THEN N'Llamada'
                   WHEN 'WHATSAPP' THEN N'WhatsApp'
                   WHEN 'CORREO'   THEN N'Correo'
                   WHEN 'REUNION'  THEN N'Reunión'
                   ELSE N'Nota' END         AS Titulo,
       CAST(a.Nota AS NVARCHAR(500))        AS Detalle,
       CAST(NULL AS DECIMAL(10,2))          AS Monto,
       a.Id                                 AS ReferenciaId
FROM dbo.Actividad a

UNION ALL

SELECT co.ClienteId, e.Fecha, 'COTIZACION', e.Evento,
       co.Codigo + e.Titulo,
       e.Detalle,
       CAST(t.Total AS DECIMAL(10,2)),
       co.Id
FROM dbo.Cotizacion co
OUTER APPLY (SELECT ISNULL(SUM(d.Subtotal), 0) - co.Descuento AS Total
             FROM dbo.CotizacionDetalle d WHERE d.CotizacionId = co.Id) t
CROSS APPLY (VALUES
    (CAST(co.Fecha AS DATETIME2),                                          'COT_CREADA',    N' creada',    CAST(NULL AS NVARCHAR(500))),
    (co.FechaEnvio,                                                        'COT_ENVIADA',   N' enviada',   NULL),
    (CASE WHEN co.Estado = 'ACEPTADA'  THEN co.FechaRespuesta END,         'COT_ACEPTADA',  N' aceptada',  NULL),
    (CASE WHEN co.Estado = 'RECHAZADA' THEN co.FechaRespuesta END,         'COT_RECHAZADA', N' rechazada',
        CONCAT_WS(N' · ',
            CASE co.MotivoRechazo WHEN 'PRECIO'          THEN N'Precio'
                                  WHEN 'COMPETENCIA'     THEN N'Eligió a otro proveedor'
                                  WHEN 'SIN_PRESUPUESTO' THEN N'Sin presupuesto por ahora'
                                  WHEN 'SIN_RESPUESTA'   THEN N'Dejó de responder'
                                  WHEN 'OTRO'            THEN N'Otro' END,
            co.NotaRespuesta)),
    (CASE WHEN co.Estado = 'VENCIDA'   THEN CAST(co.FechaValidez AS DATETIME2) END, 'COT_VENCIDA', N' vencida', NULL)
) e(Fecha, Evento, Titulo, Detalle)
WHERE e.Fecha IS NOT NULL

UNION ALL

SELECT p.ClienteId, e.Fecha, 'PROYECTO', e.Evento, e.Titulo, p.Nombre, e.Monto, p.Id
FROM dbo.Proyecto p
CROSS APPLY (VALUES
    (CAST(p.FechaInicio  AS DATETIME2), 'PROY_INICIADO',  N'Proyecto iniciado',  p.MontoTotal),
    (CAST(p.FechaEntrega AS DATETIME2), 'PROY_ENTREGADO', N'Proyecto entregado', CAST(NULL AS DECIMAL(10,2)))
) e(Fecha, Evento, Titulo, Monto)
WHERE e.Fecha IS NOT NULL

UNION ALL

SELECT p.ClienteId, CAST(g.Fecha AS DATETIME2), 'PAGO',
       CASE WHEN g.FechaAnulacion IS NULL THEN 'PAGO' ELSE 'PAGO_ANULADO' END,
       CASE WHEN g.FechaAnulacion IS NULL THEN N'Pago recibido (' ELSE N'Pago anulado (' END
           + LOWER(g.Concepto) + N')',
       CONCAT_WS(N' · ', p.Nombre, g.Metodo, g.Nota, g.MotivoAnulacion),
       g.Monto,
       g.Id
FROM dbo.Pago g
JOIN dbo.Proyecto p ON p.Id = g.ProyectoId;
GO

/* =========================
   4. PROCEDIMIENTOS ALMACENADOS
   ========================= */

-- Convierte una cotización en proyecto (transaccional)
CREATE OR ALTER PROCEDURE dbo.sp_AceptarCotizacion
    @CotizacionId          INT,
    @NombreProyecto        NVARCHAR(150),
    @FechaEntregaEstimada  DATE = NULL,
    @ProyectoId            INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Estado VARCHAR(10), @ClienteId INT, @FechaValidez DATE,
            @Descuento DECIMAL(10,2), @Total DECIMAL(10,2);

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @Estado = Estado, @ClienteId = ClienteId,
               @FechaValidez = FechaValidez, @Descuento = Descuento
        FROM dbo.Cotizacion WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @CotizacionId;

        IF @Estado IS NULL
            THROW 50001, N'La cotización no existe.', 1;
        IF @Estado NOT IN ('BORRADOR','ENVIADA')
            THROW 50002, N'Solo se pueden aceptar cotizaciones en BORRADOR o ENVIADA.', 1;
        IF @FechaValidez < CAST(GETDATE() AS DATE)
            THROW 50003, N'La cotización está vencida. Actualiza la fecha de validez.', 1;

        SELECT @Total = SUM(Subtotal) FROM dbo.CotizacionDetalle WHERE CotizacionId = @CotizacionId;

        IF @Total IS NULL
            THROW 50004, N'La cotización no tiene ítems.', 1;

        SET @Total = @Total - @Descuento;
        IF @Total <= 0
            THROW 50005, N'El total de la cotización debe ser mayor a 0.', 1;

        UPDATE dbo.Cotizacion
        SET Estado = 'ACEPTADA', FechaRespuesta = SYSDATETIME(),
            FechaEnvio = ISNULL(FechaEnvio, SYSDATETIME())   -- aceptada desde BORRADOR: se entregó igual
        WHERE Id = @CotizacionId;

        -- La cotización ya se resolvió: sus recordatorios de seguimiento dejan de tener sentido
        UPDATE dbo.Actividad
        SET Completada = 1
        WHERE CotizacionId = @CotizacionId AND Completada = 0 AND ProximaAccionFecha IS NOT NULL;

        -- Si era un prospecto, al aceptar pasa a ser cliente
        UPDATE dbo.Cliente
        SET Etapa = 'CLIENTE', FechaConversion = SYSDATETIME(), MotivoDescarte = NULL
        WHERE Id = @ClienteId AND Etapa <> 'CLIENTE';

        INSERT INTO dbo.Proyecto (CotizacionId, ClienteId, Nombre, MontoTotal, FechaEntregaEstimada)
        VALUES (@CotizacionId, @ClienteId, @NombreProyecto, @Total, @FechaEntregaEstimada);

        SET @ProyectoId = SCOPE_IDENTITY();

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- BORRADOR -> ENVIADA. Opcionalmente renueva la fecha de validez (no puede quedar en el pasado)
-- y programa un recordatorio de seguimiento dentro de @SeguimientoDias días (1 a 60)
CREATE OR ALTER PROCEDURE dbo.sp_EnviarCotizacion
    @CotizacionId     INT,
    @FechaValidez     DATE = NULL,
    @SeguimientoDias  INT  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Estado VARCHAR(10), @ValidezActual DATE, @Descuento DECIMAL(10,2),
            @Total DECIMAL(10,2), @FechaEnvio DATETIME2 = SYSDATETIME(),
            @ClienteId INT, @Codigo VARCHAR(9);

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @Estado = Estado, @ValidezActual = FechaValidez, @Descuento = Descuento,
               @ClienteId = ClienteId, @Codigo = Codigo
        FROM dbo.Cotizacion WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @CotizacionId;

        IF @Estado IS NULL
            THROW 50031, N'La cotización no existe.', 1;
        IF @Estado <> 'BORRADOR'
            THROW 50032, N'Solo se pueden enviar cotizaciones en BORRADOR.', 1;

        SELECT @Total = SUM(Subtotal) FROM dbo.CotizacionDetalle WHERE CotizacionId = @CotizacionId;

        IF @Total IS NULL
            THROW 50033, N'La cotización no tiene ítems.', 1;
        IF @Total - @Descuento <= 0
            THROW 50034, N'El total de la cotización debe ser mayor a 0.', 1;

        IF @SeguimientoDias IS NOT NULL AND @SeguimientoDias NOT BETWEEN 1 AND 60
            THROW 50036, N'Los días de seguimiento deben estar entre 1 y 60.', 1;

        SET @FechaValidez = ISNULL(@FechaValidez, @ValidezActual);
        IF @FechaValidez < CAST(GETDATE() AS DATE)
            THROW 50035, N'La fecha de validez ya pasó. Indica una fecha de validez futura al enviarla.', 1;

        UPDATE dbo.Cotizacion
        SET Estado = 'ENVIADA', FechaEnvio = @FechaEnvio, FechaValidez = @FechaValidez
        WHERE Id = @CotizacionId;

        IF @SeguimientoDias IS NOT NULL
            INSERT dbo.Actividad (ClienteId, CotizacionId, Tipo, Nota, ProximaAccionFecha, ProximaAccion)
            VALUES (@ClienteId, @CotizacionId, 'NOTA', N'Seguimiento programado al enviar ' + @Codigo + N'.',
                    DATEADD(DAY, @SeguimientoDias, CAST(GETDATE() AS DATE)), N'Dar seguimiento a ' + @Codigo);

        COMMIT TRANSACTION;

        SELECT @FechaEnvio AS FechaEnvio, @FechaValidez AS FechaValidez;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- ENVIADA -> RECHAZADA, con motivo (para saber por qué se pierden las ventas)
CREATE OR ALTER PROCEDURE dbo.sp_RechazarCotizacion
    @CotizacionId  INT,
    @Motivo        VARCHAR(20),
    @Nota          NVARCHAR(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Estado VARCHAR(10);

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @Estado = Estado
        FROM dbo.Cotizacion WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @CotizacionId;

        IF @Estado IS NULL
            THROW 50041, N'La cotización no existe.', 1;
        IF @Estado <> 'ENVIADA'
            THROW 50042, N'Solo se pueden rechazar cotizaciones en ENVIADA.', 1;
        IF @Motivo IS NULL OR @Motivo NOT IN ('PRECIO','COMPETENCIA','SIN_PRESUPUESTO','SIN_RESPUESTA','OTRO')
            THROW 50043, N'El motivo debe ser PRECIO, COMPETENCIA, SIN_PRESUPUESTO, SIN_RESPUESTA u OTRO.', 1;

        UPDATE dbo.Cotizacion
        SET Estado = 'RECHAZADA', FechaRespuesta = SYSDATETIME(),
            MotivoRechazo = @Motivo, NotaRespuesta = @Nota
        WHERE Id = @CotizacionId;

        -- La cotización ya se resolvió: sus recordatorios de seguimiento dejan de tener sentido
        UPDATE dbo.Actividad
        SET Completada = 1
        WHERE CotizacionId = @CotizacionId AND Completada = 0 AND ProximaAccionFecha IS NOT NULL;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- Registra un pago validando que no exceda el saldo
CREATE OR ALTER PROCEDURE dbo.sp_RegistrarPago
    @ProyectoId  INT,
    @Monto       DECIMAL(10,2),
    @Metodo      VARCHAR(15),
    @Concepto    VARCHAR(10),
    @Fecha       DATE = NULL,
    @Nota        NVARCHAR(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Estado VARCHAR(25), @MontoTotal DECIMAL(10,2), @Pagado DECIMAL(10,2);

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @Estado = Estado, @MontoTotal = MontoTotal
        FROM dbo.Proyecto WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @ProyectoId;

        IF @Estado IS NULL
            THROW 50011, N'El proyecto no existe.', 1;
        IF @Estado = 'CANCELADO'
            THROW 50012, N'No se pueden registrar pagos en un proyecto cancelado.', 1;
        IF @Monto IS NULL OR @Monto <= 0
            THROW 50013, N'El monto debe ser mayor a 0.', 1;

        SELECT @Pagado = ISNULL(SUM(Monto), 0) FROM dbo.Pago
        WHERE ProyectoId = @ProyectoId AND FechaAnulacion IS NULL;

        IF @Pagado + @Monto > @MontoTotal
            THROW 50014, N'El pago supera el saldo pendiente del proyecto.', 1;

        INSERT INTO dbo.Pago (ProyectoId, Fecha, Monto, Metodo, Concepto, Nota)
        VALUES (@ProyectoId, ISNULL(@Fecha, CAST(GETDATE() AS DATE)), @Monto, @Metodo, @Concepto, @Nota);

        COMMIT TRANSACTION;

        SELECT SCOPE_IDENTITY()                   AS PagoId,
               @MontoTotal                        AS MontoTotal,
               @Pagado + @Monto                   AS Pagado,
               @MontoTotal - (@Pagado + @Monto)   AS Saldo;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- Anula un pago registrado por error: se conserva con su motivo, pero deja de contar
CREATE OR ALTER PROCEDURE dbo.sp_AnularPago
    @ProyectoId  INT,
    @PagoId      INT,
    @Motivo      NVARCHAR(300)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MontoTotal DECIMAL(10,2), @Pagado DECIMAL(10,2), @Anulado DATETIME2, @Existe BIT = 0;

    SET @Motivo = NULLIF(LTRIM(RTRIM(@Motivo)), N'');

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Mismo bloqueo que sp_RegistrarPago: los pagos de un proyecto se modifican de uno en uno
        SELECT @MontoTotal = MontoTotal
        FROM dbo.Proyecto WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @ProyectoId;

        SELECT @Existe = 1, @Anulado = FechaAnulacion
        FROM dbo.Pago
        WHERE Id = @PagoId AND ProyectoId = @ProyectoId;

        IF @Existe = 0
            THROW 50051, N'El pago no existe en ese proyecto.', 1;
        IF @Anulado IS NOT NULL
            THROW 50052, N'El pago ya está anulado.', 1;
        IF @Motivo IS NULL
            THROW 50053, N'Indica el motivo de la anulación.', 1;

        UPDATE dbo.Pago
        SET FechaAnulacion = SYSDATETIME(), MotivoAnulacion = @Motivo
        WHERE Id = @PagoId;

        SELECT @Pagado = ISNULL(SUM(Monto), 0) FROM dbo.Pago
        WHERE ProyectoId = @ProyectoId AND FechaAnulacion IS NULL;

        COMMIT TRANSACTION;

        SELECT @PagoId               AS PagoId,
               @MontoTotal           AS MontoTotal,
               @Pagado               AS Pagado,
               @MontoTotal - @Pagado AS Saldo;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- Marca el proyecto como entregado e inicia el mantenimiento
CREATE OR ALTER PROCEDURE dbo.sp_EntregarProyecto
    @ProyectoId     INT,
    @UrlProduccion  VARCHAR(250) = NULL,
    @FechaEntrega   DATE = NULL,
    @MesesGratis    INT = 6,
    @CuotaMensual   DECIMAL(10,2) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Estado VARCHAR(25);
    SET @FechaEntrega = ISNULL(@FechaEntrega, CAST(GETDATE() AS DATE));

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @Estado = Estado FROM dbo.Proyecto WITH (UPDLOCK, HOLDLOCK) WHERE Id = @ProyectoId;

        IF @Estado IS NULL
            THROW 50021, N'El proyecto no existe.', 1;
        IF @Estado IN ('ENTREGADO','CANCELADO')
            THROW 50022, N'El proyecto ya fue entregado o está cancelado.', 1;
        IF @MesesGratis < 0
            THROW 50023, N'Los meses gratis no pueden ser negativos.', 1;

        UPDATE dbo.Proyecto
        SET Estado = 'ENTREGADO',
            FechaEntrega = @FechaEntrega,
            UrlProduccion = ISNULL(@UrlProduccion, UrlProduccion)
        WHERE Id = @ProyectoId;

        IF @MesesGratis > 0 OR @CuotaMensual IS NOT NULL
            INSERT INTO dbo.Mantenimiento (ProyectoId, FechaInicio, FechaFinGratis, CuotaMensual)
            VALUES (@ProyectoId, @FechaEntrega, DATEADD(MONTH, @MesesGratis, @FechaEntrega), @CuotaMensual);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- Dominios/hosting por renovar y mantenimientos gratis por terminar
CREATE OR ALTER PROCEDURE dbo.sp_ProximosVencimientos
    @Dias INT = 30
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Hoy DATE = CAST(GETDATE() AS DATE);
    DECLARE @Limite DATE = DATEADD(DAY, @Dias, @Hoy);

    SELECT v.Tipo,
           cl.Nombre                                AS Cliente,
           cl.Telefono,
           p.Nombre                                 AS Proyecto,
           v.Descripcion,
           v.FechaVencimiento                       AS Fecha,
           DATEDIFF(DAY, @Hoy, v.FechaVencimiento)  AS DiasRestantes,   -- negativo = ya venció
           v.Monto
    FROM dbo.Vencimiento v
    JOIN dbo.Proyecto p ON p.Id = v.ProyectoId
    JOIN dbo.Cliente cl ON cl.Id = p.ClienteId
    WHERE v.Renovado = 0
      AND v.FechaVencimiento <= @Limite

    UNION ALL

    SELECT 'FIN_MANT_GRATIS',
           cl.Nombre,
           cl.Telefono,
           p.Nombre,
           N'Termina el mantenimiento gratis',
           m.FechaFinGratis,
           DATEDIFF(DAY, @Hoy, m.FechaFinGratis),
           m.CuotaMensual
    FROM dbo.Mantenimiento m
    JOIN dbo.Proyecto p ON p.Id = m.ProyectoId
    JOIN dbo.Cliente cl ON cl.Id = p.ClienteId
    WHERE m.Activo = 1
      AND m.FechaFinGratis BETWEEN @Hoy AND @Limite

    ORDER BY Fecha;
END;
GO

-- Pasa a VENCIDA las cotizaciones enviadas fuera de fecha (llamar al iniciar la app o a diario)
CREATE OR ALTER PROCEDURE dbo.sp_MarcarCotizacionesVencidas
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Cotizacion
    SET Estado = 'VENCIDA'
    WHERE Estado = 'ENVIADA'
      AND FechaValidez < CAST(GETDATE() AS DATE);

    SELECT @@ROWCOUNT AS CotizacionesVencidas;
END;
GO

-- Registra la etapa al crear un cliente y cada vez que cambia, venga de la API o de un procedimiento
CREATE OR ALTER TRIGGER dbo.trg_Cliente_Etapa ON dbo.Cliente
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    INSERT dbo.EtapaHistorial (ClienteId, Etapa)
    SELECT i.Id, i.Etapa
    FROM inserted i
    LEFT JOIN deleted d ON d.Id = i.Id
    WHERE d.Id IS NULL OR d.Etapa <> i.Etapa;
END;
GO

-- Prospectos registrados en el periodo: dónde están, hasta dónde llegaron y cuánto duran en cada etapa
CREATE OR ALTER PROCEDURE dbo.sp_ReporteEmbudo
    @Desde DATE = NULL,
    @Hasta DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    WITH Cohorte AS (
        SELECT ClienteId
        FROM dbo.EtapaHistorial
        WHERE Etapa = 'NUEVO'
        GROUP BY ClienteId
        HAVING (@Desde IS NULL OR MIN(Fecha) >= @Desde)
           AND (@Hasta IS NULL OR MIN(Fecha) < DATEADD(DAY, 1, @Hasta))
    ),
    Tramos AS (
        -- LEAD: la fecha del siguiente cambio es el final de la etapa actual
        SELECT h.ClienteId, h.Etapa, h.Fecha, h.Estimado,
               LEAD(h.Fecha)    OVER (PARTITION BY h.ClienteId ORDER BY h.Fecha, h.Id) AS Fin,
               LEAD(h.Estimado) OVER (PARTITION BY h.ClienteId ORDER BY h.Fecha, h.Id) AS FinEstimado
        FROM dbo.EtapaHistorial h
        JOIN Cohorte c ON c.ClienteId = h.ClienteId
    ),
    Etapas AS (
        SELECT * FROM (VALUES (1,'NUEVO'), (2,'CONTACTADO'), (3,'INTERESADO'), (4,'CLIENTE'), (5,'DESCARTADO'))
                      AS v(Orden, Etapa)
    )
    SELECT e.Etapa,
           (SELECT COUNT(*) FROM Cohorte c JOIN dbo.Cliente cl ON cl.Id = c.ClienteId
             WHERE cl.Etapa = e.Etapa)                                   AS Actuales,
           COUNT(DISTINCT t.ClienteId)                                   AS Alcanzaron,
           CAST(100.0 * COUNT(DISTINCT t.ClienteId)
                / NULLIF((SELECT COUNT(*) FROM Cohorte), 0) AS DECIMAL(5,2)) AS PctCohorte,
           CAST(AVG(CASE WHEN t.Estimado = 0 AND t.FinEstimado = 0
                         THEN DATEDIFF(SECOND, t.Fecha, t.Fin) / 86400.0 END) AS DECIMAL(10,1)) AS DiasPromedio
    FROM Etapas e
    LEFT JOIN Tramos t ON t.Etapa = e.Etapa
    GROUP BY e.Orden, e.Etapa
    ORDER BY e.Orden;
END;
GO

-- Qué canal trae más clientes y dinero (personas registradas en el periodo)
CREATE OR ALTER PROCEDURE dbo.sp_ReporteOrigen
    @Desde DATE = NULL,
    @Hasta DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    WITH Personas AS (
        SELECT Id, ISNULL(Origen, 'SIN_DATO') AS Origen, Etapa
        FROM dbo.Cliente
        WHERE (@Desde IS NULL OR FechaRegistro >= @Desde)
          AND (@Hasta IS NULL OR FechaRegistro < DATEADD(DAY, 1, @Hasta))
    ),
    Dinero AS (
        -- Primero se suman los pagos por proyecto para no duplicar el monto al unir
        SELECT p.ClienteId,
               SUM(CASE WHEN p.Estado <> 'CANCELADO' THEN p.MontoTotal ELSE 0 END) AS Aceptado,
               SUM(ISNULL(pg.Pagado, 0))                                           AS Cobrado
        FROM dbo.Proyecto p
        OUTER APPLY (SELECT SUM(Monto) AS Pagado FROM dbo.Pago
                     WHERE ProyectoId = p.Id AND FechaAnulacion IS NULL) pg
        GROUP BY p.ClienteId
    )
    SELECT pe.Origen,
           COUNT(*)                                                               AS Registrados,
           SUM(CASE WHEN pe.Etapa = 'CLIENTE' THEN 1 ELSE 0 END)                  AS Clientes,
           SUM(CASE WHEN pe.Etapa = 'DESCARTADO' THEN 1 ELSE 0 END)               AS Descartados,
           SUM(CASE WHEN pe.Etapa NOT IN ('CLIENTE','DESCARTADO') THEN 1 ELSE 0 END) AS Abiertos,
           ISNULL(SUM(d.Aceptado), 0)                                             AS MontoAceptado,
           ISNULL(SUM(d.Cobrado), 0)                                              AS Cobrado,
           CAST(DENSE_RANK() OVER (ORDER BY ISNULL(SUM(d.Cobrado), 0) DESC) AS INT) AS Puesto
    FROM Personas pe
    LEFT JOIN Dinero d ON d.ClienteId = pe.Id
    GROUP BY pe.Origen
    ORDER BY Puesto, pe.Origen;
END;
GO

-- Por qué se pierden cotizaciones (rechazadas y vencidas) y cuánto dinero representan
CREATE OR ALTER PROCEDURE dbo.sp_ReporteMotivosPerdida
    @Desde DATE = NULL,
    @Hasta DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    WITH Perdidas AS (
        SELECT CASE WHEN co.Estado = 'VENCIDA' THEN 'VENCIDA' ELSE ISNULL(co.MotivoRechazo, 'OTRO') END AS Motivo,
               CASE WHEN co.Estado = 'VENCIDA' THEN CAST(co.FechaValidez AS DATETIME2)
                    ELSE co.FechaRespuesta END AS Fecha,
               ISNULL(t.Subtotal, 0) - co.Descuento AS Total
        FROM dbo.Cotizacion co
        OUTER APPLY (SELECT SUM(Subtotal) AS Subtotal FROM dbo.CotizacionDetalle WHERE CotizacionId = co.Id) t
        WHERE co.Estado IN ('RECHAZADA','VENCIDA')
    )
    SELECT Motivo,
           COUNT(*)   AS Cantidad,
           SUM(Total) AS Monto,
           CAST(100.0 * COUNT(*) / SUM(COUNT(*)) OVER () AS DECIMAL(5,2)) AS PctCantidad
    FROM Perdidas
    WHERE (@Desde IS NULL OR Fecha >= @Desde)
      AND (@Hasta IS NULL OR Fecha < DATEADD(DAY, 1, @Hasta))
    GROUP BY Motivo
    ORDER BY Monto DESC;
END;
GO

-- Cuántos días toma que respondan, entregar un proyecto y convertir a un prospecto
CREATE OR ALTER PROCEDURE dbo.sp_ReporteTiempos
    @Desde DATE = NULL,
    @Hasta DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    WITH Casos AS (
        -- Las aceptadas directo desde borrador tienen envío = respuesta y no se cuentan
        SELECT 'RESPUESTA' AS Metrica, DATEDIFF(DAY, FechaEnvio, FechaRespuesta) AS Dias, FechaRespuesta AS Fecha
        FROM dbo.Cotizacion
        WHERE Estado IN ('ACEPTADA','RECHAZADA') AND FechaEnvio IS NOT NULL
          AND DATEDIFF(SECOND, FechaEnvio, FechaRespuesta) > 0
        UNION ALL
        SELECT 'ENTREGA', DATEDIFF(DAY, FechaInicio, FechaEntrega), CAST(FechaEntrega AS DATETIME2)
        FROM dbo.Proyecto
        WHERE FechaEntrega IS NOT NULL
        UNION ALL
        SELECT 'CONVERSION', DATEDIFF(DAY, FechaRegistro, FechaConversion), FechaConversion
        FROM dbo.Cliente
        WHERE FechaConversion IS NOT NULL
    )
    SELECT m.Metrica,
           COUNT(c.Dias) AS Casos,
           CAST(AVG(CAST(c.Dias AS DECIMAL(10,2))) AS DECIMAL(10,1)) AS Promedio,
           MIN(c.Dias)   AS Minimo,
           MAX(c.Dias)   AS Maximo
    FROM (VALUES ('RESPUESTA'), ('ENTREGA'), ('CONVERSION')) AS m(Metrica)
    LEFT JOIN Casos c ON c.Metrica = m.Metrica
         AND (@Desde IS NULL OR c.Fecha >= @Desde)
         AND (@Hasta IS NULL OR c.Fecha < DATEADD(DAY, 1, @Hasta))
    GROUP BY m.Metrica;
END;
GO

-- Cifras del periodo. PorCobrarHoy es el saldo actual y no depende de las fechas
CREATE OR ALTER PROCEDURE dbo.sp_ReporteResumen
    @Desde DATE = NULL,
    @Hasta DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Ini DATE = ISNULL(@Desde, '19000101');
    DECLARE @Fin DATE = DATEADD(DAY, 1, ISNULL(@Hasta, '99991230'));

    SELECT
        (SELECT ISNULL(SUM(d.Subtotal), 0) FROM dbo.CotizacionDetalle d
           JOIN dbo.Cotizacion co ON co.Id = d.CotizacionId
          WHERE co.FechaEnvio >= @Ini AND co.FechaEnvio < @Fin)
      - (SELECT ISNULL(SUM(Descuento), 0) FROM dbo.Cotizacion
          WHERE FechaEnvio >= @Ini AND FechaEnvio < @Fin)                AS Cotizado,
        (SELECT ISNULL(SUM(MontoTotal), 0) FROM dbo.Proyecto
          WHERE Estado <> 'CANCELADO' AND FechaInicio >= @Ini AND FechaInicio < @Fin) AS Aceptado,
        (SELECT ISNULL(SUM(Monto), 0) FROM dbo.Pago
          WHERE FechaAnulacion IS NULL AND Fecha >= @Ini AND Fecha < @Fin)           AS Cobrado,
        (SELECT ISNULL(SUM(Saldo), 0) FROM dbo.vw_SaldosPendientes)                   AS PorCobrarHoy,
        (SELECT COUNT(DISTINCT ClienteId) FROM dbo.EtapaHistorial
          WHERE Etapa = 'NUEVO' AND Fecha >= @Ini AND Fecha < @Fin)                   AS ProspectosNuevos,
        (SELECT COUNT(*) FROM dbo.Cliente
          WHERE FechaConversion >= @Ini AND FechaConversion < @Fin)                   AS Convertidos;
END;
GO

/* =========================
   5. DATOS INICIALES (catálogo del flyer)
   ========================= */
INSERT INTO dbo.Servicio (Nombre, Descripcion, Tipo, PrecioBase) VALUES
(N'Landing page',                    N'Página única para promocionar un producto o servicio', 'SERVICIO', 350),
(N'Web informativa',                 N'Sitio web con varias secciones para empresas',        'SERVICIO', 650),
(N'Catálogo web',                    N'Sitio con catálogo de productos',                     'SERVICIO', 850),
(N'Tienda online',                   N'E-commerce con carrito y pedidos',                    'SERVICIO', 1300),
(N'Software a medida',               N'Sistema web según requerimientos del cliente',        'SERVICIO', 2500),
(N'Dominio personalizado',           N'Configuración de dominio propio',                     'EXTRA',    100),
(N'Correos corporativos',            N'Configuración de correos con el dominio',             'EXTRA',    0);  -- ajusta el precio
GO

/* =========================
   6. PRUEBA RÁPIDA (opcional: descomenta y ejecuta)
   ========================= */
/*
INSERT INTO dbo.Cliente (Nombre, Empresa, Telefono, Origen) VALUES (N'Cliente Prueba', N'Empresa Prueba SAC', '999888777', 'REFERIDO');

INSERT INTO dbo.Cotizacion (ClienteId, Estado, Descuento) VALUES (1, 'ENVIADA', 50);
INSERT INTO dbo.CotizacionDetalle (CotizacionId, ServicioId, Descripcion, PrecioUnitario) VALUES
(1, 2, N'Web informativa', 650),
(1, 6, N'Dominio personalizado', 100);

DECLARE @P INT;
EXEC dbo.sp_AceptarCotizacion @CotizacionId = 1, @NombreProyecto = N'Web Empresa Prueba', @ProyectoId = @P OUTPUT;
EXEC dbo.sp_RegistrarPago @ProyectoId = @P, @Monto = 350, @Metodo = 'YAPE', @Concepto = 'ADELANTO';

INSERT INTO dbo.Vencimiento (ProyectoId, Tipo, Descripcion, FechaVencimiento, Monto)
VALUES (@P, 'DOMINIO', 'empresaprueba.com', DATEADD(DAY, 20, GETDATE()), 60);

EXEC dbo.sp_EntregarProyecto @ProyectoId = @P, @UrlProduccion = 'https://empresaprueba.com';

SELECT * FROM dbo.vw_CotizacionesResumen;
SELECT * FROM dbo.vw_SaldosPendientes;
EXEC dbo.sp_ProximosVencimientos @Dias = 30;
*/