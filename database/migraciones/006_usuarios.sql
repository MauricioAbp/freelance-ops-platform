/* =====================================================================
   MIGRACIÓN 006 - Usuario para autenticación
   Es idempotente. Con sqlcmd usa -I y -f 65001.
   ===================================================================== */
USE FreelanceOps;
GO

IF OBJECT_ID(N'dbo.Usuario', N'U') IS NULL
BEGIN
    -- Acceso a la API. La contraseña se guarda como hash, nunca en texto
    CREATE TABLE dbo.Usuario (
        Id             INT IDENTITY(1,1) PRIMARY KEY,
        NombreUsuario  NVARCHAR(50)   NOT NULL CONSTRAINT UQ_Usuario_Nombre UNIQUE,
        PasswordHash   VARCHAR(200)   NOT NULL,
        FechaCreacion  DATETIME2      NOT NULL CONSTRAINT DF_Usuario_Fecha DEFAULT SYSDATETIME()
    );
END
GO
