namespace FlowZapas.Domain.Entities;

public class Rol
{
    public int IdRol { get; set; }
    public string NombreRol { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public List<Permiso> Permisos { get; set; } = new();
    public override string ToString() => NombreRol;
}
