/*
   Stored procedures para registrar y anular ventas.
   Ejecutar despues de 01_schema.sql:
   sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i database\02_stored_procedures.sql
*/

USE [EventosDb];
GO

CREATE OR ALTER PROCEDURE dbo.usp_RegistrarVenta
    @EventoId   INT,
    @VendedorId INT,
    @Cantidad   INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Cantidad IS NULL OR @Cantidad <= 0
    BEGIN
        SELECT Codigo = N'DATOS_INVALIDOS',
               Mensaje = N'La cantidad de entradas debe ser mayor a cero.',
               VentaId = CAST(NULL AS INT),
               ImporteTotal = CAST(NULL AS DECIMAL(18,2)),
               EntradasDisponibles = CAST(NULL AS INT);
        RETURN;
    END

    DECLARE @Estado NVARCHAR(10),
            @FechaEvento DATETIME2(0),
            @Precio DECIMAL(18,2),
            @Capacidad INT,
            @Vendidas INT = 0,
            @Disponibles INT,
            @Importe DECIMAL(18,2),
            @VentaId INT;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Bloqueamos la fila del evento hasta el final de la transaccion.
        -- Si llegan dos ventas del mismo evento a la vez, la segunda espera aqui
        -- y ya lee el cupo actualizado por la primera.
        SELECT @Estado = Estado,
               @FechaEvento = FechaCelebracion,
               @Precio = PrecioEntrada,
               @Capacidad = CapacidadTotal
        FROM dbo.Eventos WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @EventoId;

        IF @Estado IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT Codigo = N'EVENTO_NO_ENCONTRADO',
                   Mensaje = N'El evento no existe.',
                   VentaId = CAST(NULL AS INT),
                   ImporteTotal = CAST(NULL AS DECIMAL(18,2)),
                   EntradasDisponibles = CAST(NULL AS INT);
            RETURN;
        END

        IF @Estado <> N'Activo'
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT Codigo = N'EVENTO_INACTIVO',
                   Mensaje = N'El evento no esta activo para la venta.',
                   VentaId = CAST(NULL AS INT),
                   ImporteTotal = CAST(NULL AS DECIMAL(18,2)),
                   EntradasDisponibles = CAST(NULL AS INT);
            RETURN;
        END

        IF @FechaEvento <= CAST(SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'SA Pacific Standard Time' AS DATETIME2(0))
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT Codigo = N'EVENTO_FINALIZADO',
                   Mensaje = N'El evento ya se realizo, no se pueden vender entradas.',
                   VentaId = CAST(NULL AS INT),
                   ImporteTotal = CAST(NULL AS DECIMAL(18,2)),
                   EntradasDisponibles = CAST(NULL AS INT);
            RETURN;
        END

        -- Solo las ventas confirmadas ocupan cupo (las anuladas ya lo devolvieron).
        SELECT @Vendidas = ISNULL(SUM(Cantidad), 0)
        FROM dbo.Ventas
        WHERE EventoId = @EventoId
          AND Estado = N'Confirmada';

        SET @Disponibles = @Capacidad - @Vendidas;

        IF @Cantidad > @Disponibles
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT Codigo = N'SIN_CUPO',
                   Mensaje = N'No hay entradas suficientes. Disponibles: ' + CAST(@Disponibles AS NVARCHAR(10)) + N'.',
                   VentaId = CAST(NULL AS INT),
                   ImporteTotal = CAST(NULL AS DECIMAL(18,2)),
                   EntradasDisponibles = @Disponibles;
            RETURN;
        END

        -- El importe lo calcula el servidor: nunca se recibe del cliente.
        SET @Importe = @Precio * @Cantidad;

        INSERT INTO dbo.Ventas (EventoId, VendedorId, Cantidad, ImporteTotal, Estado)
        VALUES (@EventoId, @VendedorId, @Cantidad, @Importe, N'Confirmada');

        SET @VentaId = SCOPE_IDENTITY();

        COMMIT TRANSACTION;

        SELECT Codigo = N'OK',
               Mensaje = N'Venta registrada correctamente.',
               VentaId = @VentaId,
               ImporteTotal = @Importe,
               EntradasDisponibles = @Disponibles - @Cantidad;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_AnularVenta
    @VentaId   INT,
    @UsuarioId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EventoId INT,
            @Capacidad INT,
            @Vendidas INT,
            @Disponibles INT;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Obtenemos el evento de la venta (ese dato no cambia) para bloquearlo primero,
        -- igual que en usp_RegistrarVenta, y mantener siempre el mismo orden de bloqueo.
        SELECT @EventoId = EventoId
        FROM dbo.Ventas
        WHERE Id = @VentaId;

        IF @EventoId IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT Codigo = N'VENTA_NO_ENCONTRADA',
                   Mensaje = N'La venta no existe.',
                   VentaId = CAST(NULL AS INT),
                   EntradasDisponibles = CAST(NULL AS INT);
            RETURN;
        END

        SELECT @Capacidad = CapacidadTotal
        FROM dbo.Eventos WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @EventoId;

        -- Anulacion logica: la venta no se borra, solo cambia de estado.
        -- El filtro Estado = 'Confirmada' asegura que se anule una sola vez.
        UPDATE dbo.Ventas
        SET Estado = N'Anulada',
            FechaAnulacion = SYSUTCDATETIME(),
            AnuladaPorUsuarioId = @UsuarioId
        WHERE Id = @VentaId
          AND Estado = N'Confirmada';

        IF @@ROWCOUNT = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT Codigo = N'VENTA_YA_ANULADA',
                   Mensaje = N'La venta ya habia sido anulada.',
                   VentaId = @VentaId,
                   EntradasDisponibles = CAST(NULL AS INT);
            RETURN;
        END

        -- Al quedar anulada, esta venta deja de sumar en el cupo ocupado.
        SELECT @Vendidas = ISNULL(SUM(Cantidad), 0)
        FROM dbo.Ventas
        WHERE EventoId = @EventoId
          AND Estado = N'Confirmada';

        SET @Disponibles = @Capacidad - @Vendidas;

        COMMIT TRANSACTION;

        SELECT Codigo = N'OK',
               Mensaje = N'Venta anulada correctamente.',
               VentaId = @VentaId,
               EntradasDisponibles = @Disponibles;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO
