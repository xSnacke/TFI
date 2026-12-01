namespace FlowZapas.Domain.Entities;

public class Proveedor
{
    public int IdProveedor { get; set; }
    public string RazonSocial { get; set; } = string.Empty;
    public string Cuit { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaAlta { get; set; } = DateTime.Now;
    public int? UserResp { get; set; }
    public string? UserRespNombre { get; set; }
    public Domicilio? Domicilio { get; set; }

    public string DomicilioTexto => Domicilio?.ResumenTexto ?? "—";
    public string DescripcionCombo => $"{RazonSocial} ({Cuit})";
    public override string ToString() => DescripcionCombo;
}
