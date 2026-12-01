using System.Text.Json;
using FlowZapas.Application.DTOs;
using FlowZapas.Application.Interfaces;

namespace FlowZapas.Infrastructure.Config;

public class DbSettingsManager : ILocalSettingsStore
{
    private readonly string _configPath;

    public DbSettingsManager(string? configPath = null)
    {
        _configPath = configPath ?? Path.Combine(AppContext.BaseDirectory, "appsettings.json");
    }

    public DbSettings Cargar()
    {
        try
        {
            if (!File.Exists(_configPath))
                return new DbSettings();

            var json = File.ReadAllText(_configPath);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("Database", out var dbElement))
            {
                var settings = JsonSerializer.Deserialize<DbSettings>(dbElement.GetRawText(),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                return settings ?? new DbSettings();
            }
        }
        catch { }
        return new DbSettings();
    }

    public LocalSettingsDto CargarLocal()
    {
        try
        {
            if (!File.Exists(_configPath))
                return new LocalSettingsDto();

            var json = File.ReadAllText(_configPath);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("Local", out var locElement))
            {
                var settings = JsonSerializer.Deserialize<LocalSettingsDto>(locElement.GetRawText(),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                return settings ?? new LocalSettingsDto();
            }
        }
        catch { }
        return new LocalSettingsDto();
    }

    public void Guardar(DbSettings settings)
    {
        var local = CargarLocal();
        EscribirTodo(settings, local);
    }

    public void GuardarLocal(LocalSettingsDto local)
    {
        var db = Cargar();
        EscribirTodo(db, local);
    }

    private void EscribirTodo(DbSettings db, LocalSettingsDto local)
    {
        var wrapper = new { Database = db, Local = local };
        var json = JsonSerializer.Serialize(wrapper, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_configPath, json);
    }
}
