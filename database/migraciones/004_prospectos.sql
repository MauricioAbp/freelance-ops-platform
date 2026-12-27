/* =====================================================================
   MIGRACIÓN 004 - Prospectos
   Requiere la 001, 002 y 003. Es idempotente. Con sqlcmd usa -I y -f 65001.
   Los clientes que ya existen quedan con la etapa CLIENTE.
   NO vuelvas a correr migraciones anteriores después de esta.
   ===================================================================== */
USE FreelanceOps;
GO

IF COL_LENGTH('dbo.Cliente', 'Etapa') IS NULL
    ALTER TABLE dbo.Cliente ADD Etapa VARCHAR(12) NOT NULL CONSTRAINT DF_Cliente_Etapa DEFAULT 'CLIENTE';
IF COL_LENGTH('dbo.Cliente', 'ServicioInteresId') IS NULL
    ALTER TABLE dbo.Cliente ADD ServicioInteresId INT NULL;
IF COL_LENGTH('dbo.Cliente', 'PresupuestoEstimado') IS NULL
    ALTER TABLE dbo.Cliente ADD PresupuestoEstimado DECIMAL(10,2) NULL;
IF COL_LENGTH('dbo.Cliente', 'MotivoDescarte') IS NULL
    ALTER TABLE dbo.Cliente ADD MotivoDescarte NVARCHAR(300) NULL;
IF COL_LENGTH('dbo.Cliente', 'FechaConversion') IS NULL
    ALTER TABLE dbo.Cliente ADD FechaConversion DATETIME2 NULL;
GO

IF OBJECT_ID(N'dbo.CK_Cliente_Etapa', 'C') IS NULL
    ALTER TABLE dbo.Cliente ADD CONSTRAINT CK_Cliente_Etapa
        CHECK (Etapa IN ('NUEVO','CONTACTADO','INTERESADO','CLIENTE','DESCARTADO'));
IF OBJECT_ID(N'dbo.FK_Cliente_ServicioInteres', 'F') IS NULL
    ALTER TABLE dbo.Cliente ADD CONSTRAINT FK_Cliente_ServicioInteres
        FOREIGN KEY (ServicioInteresId) REFERENCES dbo.Servicio(Id);
IF OBJECT_ID(N'dbo.CK_Cliente_Presupuesto', 'C') IS NULL
    ALTER TABLE dbo.Cliente ADD CONSTRAINT CK_Cliente_Presupuesto CHECK (PresupuestoEstimado >= 0);
IF OBJECT_ID(N'dbo.CK_Cliente_Descarte', 'C') IS NULL
    ALTER TABLE dbo.Cliente ADD CONSTRAINT CK_Cliente_Descarte CHECK (
        (Etapa = 'DESCARTADO' AND MotivoDescarte IS NOT NULL)
        OR (Etapa <> 'DESCARTADO' AND MotivoDescarte IS NULL));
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
