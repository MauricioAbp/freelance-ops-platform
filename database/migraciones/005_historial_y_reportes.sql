/* =====================================================================
   MIGRACIÓN 005 - Historial de etapas y reportes
   Requiere la 001 a la 004. Es idempotente. Con sqlcmd usa -I y -f 65001.
   NO vuelvas a correr migraciones anteriores después de esta.
   ===================================================================== */
USE FreelanceOps;
GO

IF OBJECT_ID(N'dbo.EtapaHistorial', N'U') IS NULL
BEGIN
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
END
GO

/* Historial de lo que ya existe. Solo se usan fechas que la base conoce;
   la etapa actual de un prospecto abierto o descartado se marca como estimada. */
INSERT dbo.EtapaHistorial (ClienteId, Etapa, Fecha, Estimado)
SELECT c.Id, v.Etapa, v.Fecha, v.Estimado
FROM dbo.Cliente c
CROSS APPLY (VALUES
    (CASE WHEN c.Etapa <> 'CLIENTE' OR c.FechaConversion IS NOT NULL THEN 'NUEVO' END, c.FechaRegistro, 0),
    (CASE WHEN c.Etapa = 'CLIENTE' THEN 'CLIENTE' END, ISNULL(c.FechaConversion, c.FechaRegistro), 0),
    (CASE WHEN c.Etapa NOT IN ('CLIENTE','NUEVO') THEN c.Etapa END, SYSDATETIME(), 1)
) v(Etapa, Fecha, Estimado)
WHERE v.Etapa IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.EtapaHistorial h WHERE h.ClienteId = c.Id);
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
