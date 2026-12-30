using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Eventos.IntegrationTests;

public class ApiFactory : WebApplicationFactory<Program>
{
    private const string Servidor = @"(localdb)\MSSQLLocalDB";
    private const string NombreBaseDatos = "EventosDb_IntegrationTests";
    private const string ClaveJwt = "ClaveDePruebasDeIntegracionConLongitudSuficiente2026!";

    public string CadenaConexion =>
        $@"Server={Servidor};Database={NombreBaseDatos};Trusted_Connection=True;TrustServerCertificate=True;";

    public ApiFactory()
    {
        InicializarBaseDatos();

        var configuracion = Services.GetRequiredService<IConfiguration>();
        if (configuracion.GetConnectionString("EventosDb") != CadenaConexion)
            throw new InvalidOperationException("Las pruebas no están usando la base de datos de integración.");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:EventosDb", CadenaConexion);
        builder.UseSetting("Jwt:Key", ClaveJwt);
        builder.UseSetting("Jwt:Issuer", "Eventos.Api");
        builder.UseSetting("Jwt:Audience", "Eventos.Web");
        builder.UseSetting("Jwt:ExpirationMinutes", "60");
    }

    public void RestablecerBaseDatos()
    {
        using var connection = new SqlConnection(CadenaConexion);
        connection.Open();

        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                DELETE FROM dbo.Ventas;
                DELETE FROM dbo.Eventos;
                DELETE FROM dbo.Usuarios;
                DBCC CHECKIDENT ('dbo.Ventas', RESEED, 0) WITH NO_INFOMSGS;
                DBCC CHECKIDENT ('dbo.Eventos', RESEED, 0) WITH NO_INFOMSGS;
                DBCC CHECKIDENT ('dbo.Usuarios', RESEED, 0) WITH NO_INFOMSGS;
                """;
            command.ExecuteNonQuery();
        }

        EjecutarScript(connection, "03_seed.sql");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
            EliminarBaseDatos();
    }

    private void InicializarBaseDatos()
    {
        EliminarBaseDatos();

        var cadenaMaster = $@"Server={Servidor};Database=master;Trusted_Connection=True;TrustServerCertificate=True;";

        using var connection = new SqlConnection(cadenaMaster);
        connection.Open();

        EjecutarScript(connection, "01_schema.sql");
        EjecutarScript(connection, "02_stored_procedures.sql");
        EjecutarScript(connection, "03_seed.sql");
    }

    private static void EliminarBaseDatos()
    {
        SqlConnection.ClearAllPools();

        var cadenaMaster = $@"Server={Servidor};Database=master;Trusted_Connection=True;TrustServerCertificate=True;";
        using var connection = new SqlConnection(cadenaMaster);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = $"""
            IF DB_ID(N'{NombreBaseDatos}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{NombreBaseDatos}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{NombreBaseDatos}];
            END
            """;
        command.ExecuteNonQuery();
    }

    private static void EjecutarScript(SqlConnection connection, string archivo)
    {
        var ruta = Path.Combine(EncontrarRaizProyecto(), "database", archivo);
        var script = File.ReadAllText(ruta).Replace("EventosDb", NombreBaseDatos);
        var bloques = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline);

        foreach (var bloque in bloques.Where(b => !string.IsNullOrWhiteSpace(b)))
        {
            using var command = connection.CreateCommand();
            command.CommandText = bloque;
            command.ExecuteNonQuery();
        }
    }

    private static string EncontrarRaizProyecto()
    {
        var directorio = new DirectoryInfo(AppContext.BaseDirectory);

        while (directorio is not null && !File.Exists(Path.Combine(directorio.FullName, "database", "01_schema.sql")))
            directorio = directorio.Parent;

        return directorio?.FullName
            ?? throw new InvalidOperationException("No se encontró la carpeta database en el repositorio.");
    }
}
