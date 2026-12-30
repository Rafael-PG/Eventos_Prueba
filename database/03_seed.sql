/*
   Datos de prueba para usar el sistema desde cero.
   Ejecutar despues de 02_stored_procedures.sql:
   sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i database\03_seed.sql

   Usuarios de prueba (las contrasenas se guardan hasheadas con PBKDF2):
   - admin@gmail.com     / Admin123.     (Admin)
   - vendedor@gmail.com  / Vendedor123.  (Vendedor)
   - vendedor2@gmail.com / Vendedor123.  (Vendedor)
*/

USE [EventosDb];
GO

SET NOCOUNT ON;

DECLARE @Ahora DATETIME2(0) = CAST(SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'SA Pacific Standard Time' AS DATETIME2(0));

-- Usuarios
IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE Email = N'admin@gmail.com')
BEGIN
    INSERT INTO dbo.Usuarios (Nombre, Email, PasswordHash, Rol)
    VALUES (N'Administrador', N'admin@gmail.com', N'AQAAAAIAAYagAAAAEBzV2GnQJz8uzolKCT9Zt0YiuZVqRA1p0dbPOMUDbZoRQ41vmvAXut+Pkyu2DMOQsg==', N'Admin');
END

IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE Email = N'vendedor@gmail.com')
BEGIN
    INSERT INTO dbo.Usuarios (Nombre, Email, PasswordHash, Rol)
    VALUES (N'Vendedor Uno', N'vendedor@gmail.com', N'AQAAAAIAAYagAAAAEMR9LPHTbR+2a4bmel42xGknWLHje9DvbGV2+i1FmUnTnIq9kPeKthE0VaS3nx8PAQ==', N'Vendedor');
END

IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE Email = N'vendedor2@gmail.com')
BEGIN
    INSERT INTO dbo.Usuarios (Nombre, Email, PasswordHash, Rol)
    VALUES (N'Vendedor Dos', N'vendedor2@gmail.com', N'AQAAAAIAAYagAAAAEMR9LPHTbR+2a4bmel42xGknWLHje9DvbGV2+i1FmUnTnIq9kPeKthE0VaS3nx8PAQ==', N'Vendedor');
END

-- Eventos: uno activo con cupo 5, uno inactivo y uno con fecha pasada (tambien activo,
-- para que el rechazo lo haga la regla de fecha y no solo el estado).
IF NOT EXISTS (SELECT 1 FROM dbo.Eventos WHERE Nombre = N'Concierto de Guns N'' Roses')
BEGIN
    INSERT INTO dbo.Eventos (Nombre, FechaCelebracion, PrecioEntrada, CapacidadTotal, Estado)
    VALUES (N'Concierto de Guns N'' Roses', DATEADD(DAY, 30, @Ahora), 50.00, 5, N'Activo');
END

IF NOT EXISTS (SELECT 1 FROM dbo.Eventos WHERE Nombre = N'Festival de Teatro')
BEGIN
    INSERT INTO dbo.Eventos (Nombre, FechaCelebracion, PrecioEntrada, CapacidadTotal, Estado)
    VALUES (N'Festival de Teatro', DATEADD(DAY, 45, @Ahora), 35.00, 100, N'Inactivo');
END

IF NOT EXISTS (SELECT 1 FROM dbo.Eventos WHERE Nombre = N'Conferencia de Tecnologia')
BEGIN
    INSERT INTO dbo.Eventos (Nombre, FechaCelebracion, PrecioEntrada, CapacidadTotal, Estado)
    VALUES (N'Conferencia de Tecnologia', DATEADD(DAY, -15, @Ahora), 20.00, 50, N'Activo');
END
GO
