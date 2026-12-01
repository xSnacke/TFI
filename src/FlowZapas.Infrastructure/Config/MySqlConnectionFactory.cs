using FlowZapas.Application.Interfaces;
using MySqlConnector;

namespace FlowZapas.Infrastructure.Config;

public class MySqlConnectionFactory : IDbConnectionTester
{
    private readonly DbSettingsManager _settingsManager;

    public MySqlConnectionFactory(DbSettingsManager settingsManager)
    {
        _settingsManager = settingsManager;
    }

    public string ObtenerConnectionString()
    {
        var s = _settingsManager.Cargar();
        var builder = new MySqlConnectionStringBuilder
        {
            Server = s.Server,
            Port = s.Port,
            Database = s.Database,
            UserID = s.User,
            Password = s.Password,
            CharacterSet = "utf8mb4",
            AllowUserVariables = true
        };
        return builder.ConnectionString;
    }

    public MySqlConnection CrearConexionAbierta()
    {
        var conn = new MySqlConnection(ObtenerConnectionString());
        conn.Open();
        return conn;
    }

    public (bool Exito, string Mensaje) ProbarConexion()
    {
        try
        {
            using var conn = CrearConexionAbierta();
            using var cmd = new MySqlCommand("SELECT COUNT(*) FROM USUARIO", conn);
            var count = Convert.ToInt32(cmd.ExecuteScalar());
            return (true, $"Conexión exitosa a '{conn.Database}' en {conn.DataSource}. Usuarios registrados: {count}.");
        }
        catch (Exception ex)
        {
            return (false, $"Error de conexión a MySQL: {ex.Message}");
        }
    }
}
