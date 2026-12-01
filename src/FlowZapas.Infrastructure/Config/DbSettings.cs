namespace FlowZapas.Infrastructure.Config;

public class DbSettings
{
    public string Server { get; set; } = "localhost";
    public uint Port { get; set; } = 3306;
    public string Database { get; set; } = "flow_zapas_db";
    public string User { get; set; } = "root";
    public string Password { get; set; } = "1234";
}
