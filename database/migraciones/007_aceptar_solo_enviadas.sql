/* =====================================================================
   MIGRACIÓN 007 - Solo se aceptan cotizaciones enviadas
   Es idempotente. Con sqlcmd usa -I y -f 65001.
   No cambia datos: las cotizaciones ya aceptadas quedan como están.
   ===================================================================== */
USE FreelanceOps;
GO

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
        IF @Estado <> 'ENVIADA'
            THROW 50002, N'Solo se pueden aceptar cotizaciones ENVIADAS. Primero márcala como enviada.', 1;
        IF @FechaValidez < CAST(GETDATE() AS DATE)
            THROW 50003, N'La cotización está vencida. Actualiza la fecha de validez.', 1;

        SELECT @Total = SUM(Subtotal) FROM dbo.CotizacionDetalle WHERE CotizacionId = @CotizacionId;

        IF @Total IS NULL
            THROW 50004, N'La cotización no tiene ítems.', 1;

        SET @Total = @Total - @Descuento;
        IF @Total <= 0
            THROW 50005, N'El total de la cotización debe ser mayor a 0.', 1;

        UPDATE dbo.Cotizacion
        SET Estado = 'ACEPTADA', FechaRespuesta = SYSDATETIME()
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
