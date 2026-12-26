/* =====================================================================
   MIGRACIÓN 003 - Anulación de pagos
   Requiere la 001 y la 002. Es idempotente. Con sqlcmd usa -I y -f 65001.
   NO vuelvas a correr la 001 ni la 002 después de esta: restaurarían versiones anteriores.
   ===================================================================== */
USE FreelanceOps;
GO

IF COL_LENGTH('dbo.Pago', 'FechaAnulacion') IS NULL
    ALTER TABLE dbo.Pago ADD FechaAnulacion DATETIME2 NULL;
IF COL_LENGTH('dbo.Pago', 'MotivoAnulacion') IS NULL
    ALTER TABLE dbo.Pago ADD MotivoAnulacion NVARCHAR(300) NULL;
GO

IF OBJECT_ID(N'dbo.CK_Pago_Anulacion', 'C') IS NULL
    ALTER TABLE dbo.Pago ADD CONSTRAINT CK_Pago_Anulacion CHECK (
        (FechaAnulacion IS NULL AND MotivoAnulacion IS NULL)
        OR (FechaAnulacion IS NOT NULL AND MotivoAnulacion IS NOT NULL));
GO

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
