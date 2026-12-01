namespace FlowZapas.Domain.Entities;

public class Usuario
{
    public int IdUsuario { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? DniCuit { get; set; }
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaAlta { get; set; } = DateTime.Now;
    public int? UserResp { get; set; }
    public string? UserRespNombre { get; set; }
    public Domicilio? Domicilio { get; set; }

    public List<string> Roles { get; set; } = new();
    public HashSet<string> Permisos { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public string RolesTexto => string.Join(", ", Roles);
    public string DomicilioTexto => Domicilio?.ResumenTexto ?? "—";
    public bool TienePermiso(string permiso) => Permisos.Contains(permiso);
    public bool EsDueno => Roles.Any(r => r.Equals("DUENO", StringComparison.OrdinalIgnoreCase));
    public bool EsEncargado => Roles.Any(r => r.Equals("ENCARGADO", StringComparison.OrdinalIgnoreCase));
    public bool EsVendedor => Roles.Any(r => r.Equals("VENDEDOR", StringComparison.OrdinalIgnoreCase));
    public string DisplayCombo => $"{Nombre} ({RolesTexto})";
    public override string ToString() => DisplayCombo;
}
