/* =====================================================================
   MIGRACIÓN 002 - Actividades, seguimientos e historial por cliente (fase 2)
   Requiere haber corrido antes la 001. Es idempotente.
   IMPORTANTE con sqlcmd: usa -I (QUOTED_IDENTIFIER ON). Sin -I los procedimientos
   quedan guardados con esa opción apagada. SSMS ya lo trae encendido.
   NO vuelvas a correr la 001 después de esta: devolvería los SP a la versión anterior.
   ===================================================================== */
USE FreelanceOps;
GO

IF OBJECT_ID(N'dbo.Actividad', N'U') IS NULL
BEGIN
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
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Actividad_Cliente' AND object_id = OBJECT_ID(N'dbo.Actividad'))
    CREATE INDEX IX_Actividad_Cliente ON dbo.Actividad(ClienteId, Fecha DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Actividad_Seguimiento' AND object_id = OBJECT_ID(N'dbo.Actividad'))
    CREATE INDEX IX_Actividad_Seguimiento ON dbo.Actividad(Completada, ProximaAccionFecha) INCLUDE (ClienteId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Actividad_Cotizacion' AND object_id = OBJECT_ID(N'dbo.Actividad'))
    CREATE INDEX IX_Actividad_Cotizacion ON dbo.Actividad(CotizacionId);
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

SELECT p.ClienteId, CAST(g.Fecha AS DATETIME2), 'PAGO', 'PAGO',
       N'Pago recibido (' + LOWER(g.Concepto) + N')',
       CONCAT_WS(N' · ', p.Nombre, g.Metodo, g.Nota),
       g.Monto,
       g.Id
FROM dbo.Pago g
JOIN dbo.Proyecto p ON p.Id = g.ProyectoId;
GO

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
