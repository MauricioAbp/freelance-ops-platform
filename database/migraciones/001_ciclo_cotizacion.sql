/* =====================================================================
   MIGRACIÓN 001 - Ciclo de vida de la cotización (fase 1)
   Ejecutar UNA VEZ sobre la base que ya existe (FreelanceOps). Es idempotente:
   si se corre dos veces no rompe nada.
   Para la base de pruebas NO hace falta: los tests la recrean desde freelance_ops.sql.
   ===================================================================== */
USE FreelanceOps;
GO

/* 1. Columnas nuevas en Cotizacion (FechaRespuesta ya existía) */
IF COL_LENGTH('dbo.Cotizacion', 'FechaEnvio') IS NULL
    ALTER TABLE dbo.Cotizacion ADD FechaEnvio DATETIME2 NULL;
IF COL_LENGTH('dbo.Cotizacion', 'MotivoRechazo') IS NULL
    ALTER TABLE dbo.Cotizacion ADD MotivoRechazo VARCHAR(20) NULL;
IF COL_LENGTH('dbo.Cotizacion', 'NotaRespuesta') IS NULL
    ALTER TABLE dbo.Cotizacion ADD NotaRespuesta NVARCHAR(300) NULL;
GO

IF OBJECT_ID(N'dbo.CK_Cotizacion_Motivo', 'C') IS NULL
    ALTER TABLE dbo.Cotizacion ADD CONSTRAINT CK_Cotizacion_Motivo
        CHECK (MotivoRechazo IN ('PRECIO','COMPETENCIA','SIN_PRESUPUESTO','SIN_RESPUESTA','OTRO'));
GO

/* 2. Datos antiguos: todo lo que no es BORRADOR se envió alguna vez.
      No se sabe el día exacto, así que se toma la fecha de creación como aproximación. */
UPDATE dbo.Cotizacion
SET FechaEnvio = CAST(Fecha AS DATETIME2)
WHERE FechaEnvio IS NULL AND Estado <> 'BORRADOR';
GO

/* 3. Vistas */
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

/* 4. Procedimientos */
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
CREATE OR ALTER PROCEDURE dbo.sp_EnviarCotizacion
    @CotizacionId  INT,
    @FechaValidez  DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Estado VARCHAR(10), @ValidezActual DATE, @Descuento DECIMAL(10,2),
            @Total DECIMAL(10,2), @FechaEnvio DATETIME2 = SYSDATETIME();

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @Estado = Estado, @ValidezActual = FechaValidez, @Descuento = Descuento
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

        SET @FechaValidez = ISNULL(@FechaValidez, @ValidezActual);
        IF @FechaValidez < CAST(GETDATE() AS DATE)
            THROW 50035, N'La fecha de validez ya pasó. Indica una fecha de validez futura al enviarla.', 1;

        UPDATE dbo.Cotizacion
        SET Estado = 'ENVIADA', FechaEnvio = @FechaEnvio, FechaValidez = @FechaValidez
        WHERE Id = @CotizacionId;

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

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO
