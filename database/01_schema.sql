/* =============================================================================
   Proyecto : Eventos - venta de entradas (reto tecnico Developer .NET)
   Script   : 01_schema.sql
   Objetivo : Crear la base de datos EventosDb y las tablas Usuarios, Eventos y
              Ventas con sus restricciones (PK, UNIQUE, FK, CHECK) e indices.
   Uso      : sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i database\01_schema.sql
   Nota     : Script idempotente: puede ejecutarse varias veces sin duplicar
              objetos ni perder datos.
   ============================================================================= */

SET NOCOUNT ON;
GO

IF DB_ID(N'EventosDb') IS NULL
BEGIN
    CREATE DATABASE [EventosDb];
END
GO

USE [EventosDb];
GO

/* -----------------------------------------------------------------------------
   1) Usuarios: quienes operan el sistema.
      - Rol: 'Admin' o 'Vendedor' (regla 4 del reto).
      - PasswordHash: nunca se guarda la contrasena en texto plano (PBKDF2).
   ----------------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Usuarios', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Usuarios
    (
        Id            INT IDENTITY(1,1) NOT NULL,
        Nombre        NVARCHAR(100)     NOT NULL,
        Email         NVARCHAR(150)     NOT NULL,
        PasswordHash  NVARCHAR(500)     NOT NULL,
        Rol           NVARCHAR(20)      NOT NULL,

        CONSTRAINT PK_Usuarios PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UQ_Usuarios_Email UNIQUE (Email),
        CONSTRAINT CK_Usuarios_Nombre CHECK (LEN(LTRIM(RTRIM(Nombre))) > 0),
        CONSTRAINT CK_Usuarios_Email CHECK (LEN(LTRIM(RTRIM(Email))) > 0),
        CONSTRAINT CK_Usuarios_Rol CHECK (Rol IN (N'Admin', N'Vendedor'))
    );
END
GO

/* -----------------------------------------------------------------------------
   2) Eventos: cada evento tiene fecha, precio, capacidad total y estado.
      - No existe columna "cupo disponible": se calcula siempre como
        CapacidadTotal - SUM(Cantidad de ventas Confirmadas). Asi el cupo nunca
        se desincroniza (las ventas Anuladas ya no suman).
      - Indices para el filtro por nombre y por fecha (paginacion en BD).
   ----------------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Eventos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Eventos
    (
        Id                INT IDENTITY(1,1) NOT NULL,
        Nombre            NVARCHAR(150)     NOT NULL,
        FechaCelebracion  DATETIME2(0)      NOT NULL,
        PrecioEntrada     DECIMAL(18,2)     NOT NULL,
        CapacidadTotal    INT               NOT NULL,
        Estado            NVARCHAR(10)      NOT NULL
                          CONSTRAINT DF_Eventos_Estado DEFAULT (N'Activo'),

        CONSTRAINT PK_Eventos PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_Eventos_Nombre CHECK (LEN(LTRIM(RTRIM(Nombre))) > 0),
        CONSTRAINT CK_Eventos_PrecioEntrada CHECK (PrecioEntrada > 0),
        CONSTRAINT CK_Eventos_CapacidadTotal CHECK (CapacidadTotal > 0),
        CONSTRAINT CK_Eventos_Estado CHECK (Estado IN (N'Activo', N'Inactivo')),

        INDEX IX_Eventos_Nombre NONCLUSTERED (Nombre),
        INDEX IX_Eventos_FechaCelebracion NONCLUSTERED (FechaCelebracion)
    );
END
GO

/* -----------------------------------------------------------------------------
   3) Ventas: registro de cada venta (confirmada o anulada logicamente).
      - Sin borrado fisico: las FKs son NO ACTION y la anulacion solo cambia
        Estado a 'Anulada' (regla 3 del reto).
      - ImporteTotal y FechaVenta los calcula el servidor (SP), nunca el cliente.
      - CK_Ventas_Anulacion garantiza que una venta anulada tenga fecha y
        usuario administrador que anulo, y que una confirmada no los tenga.
      - IX_Ventas_EventoId_Estado cubre el calculo de cupo por evento.
      - IX_Ventas_VendedorId cubre el listado de ventas del vendedor.
   ----------------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Ventas', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Ventas
    (
        Id                   INT IDENTITY(1,1) NOT NULL,
        EventoId             INT               NOT NULL,
        VendedorId           INT               NOT NULL,
        Cantidad             INT               NOT NULL,
        ImporteTotal         DECIMAL(18,2)     NOT NULL,
        FechaVenta           DATETIME2(0)      NOT NULL
                             CONSTRAINT DF_Ventas_FechaVenta DEFAULT (SYSUTCDATETIME()),
        Estado               NVARCHAR(10)      NOT NULL
                             CONSTRAINT DF_Ventas_Estado DEFAULT (N'Confirmada'),
        FechaAnulacion       DATETIME2(0)      NULL,
        AnuladaPorUsuarioId  INT               NULL,

        CONSTRAINT PK_Ventas PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Ventas_Eventos FOREIGN KEY (EventoId) REFERENCES dbo.Eventos (Id),
        CONSTRAINT FK_Ventas_Usuarios_Vendedor FOREIGN KEY (VendedorId) REFERENCES dbo.Usuarios (Id),
        CONSTRAINT FK_Ventas_Usuarios_Anulacion FOREIGN KEY (AnuladaPorUsuarioId) REFERENCES dbo.Usuarios (Id),
        CONSTRAINT CK_Ventas_Cantidad CHECK (Cantidad > 0),
        CONSTRAINT CK_Ventas_ImporteTotal CHECK (ImporteTotal > 0),
        CONSTRAINT CK_Ventas_Estado CHECK (Estado IN (N'Confirmada', N'Anulada')),
        CONSTRAINT CK_Ventas_Anulacion CHECK (
            (Estado = N'Confirmada' AND FechaAnulacion IS NULL AND AnuladaPorUsuarioId IS NULL)
            OR
            (Estado = N'Anulada'  AND FechaAnulacion IS NOT NULL AND AnuladaPorUsuarioId IS NOT NULL)
        ),

        INDEX IX_Ventas_EventoId_Estado NONCLUSTERED (EventoId, Estado) INCLUDE (Cantidad),
        INDEX IX_Ventas_VendedorId NONCLUSTERED (VendedorId)
    );
END
GO
