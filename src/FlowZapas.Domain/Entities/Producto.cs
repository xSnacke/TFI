namespace FlowZapas.Domain.Entities;

public class Producto
{
    public int IdProducto { get; set; }
    public string? Sku { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Marca { get; set; } = string.Empty;
    public string? Talle { get; set; }
    public string? Color { get; set; }
    public int Stock { get; set; }
    public decimal PrecioActual { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaAlta { get; set; } = DateTime.Now;
    public int? UserResp { get; set; }
    public string? UserRespNombre { get; set; }

    public string SkuTexto => string.IsNullOrWhiteSpace(Sku) ? "—" : Sku;
    public string TalleTexto => string.IsNullOrWhiteSpace(Talle) ? "—" : Talle;
    public string ColorTexto => string.IsNullOrWhiteSpace(Color) ? "—" : Color;

    public string NombreDescriptivo
    {
        get
        {
            var partes = new List<string> { $"{Marca} {Nombre}".Trim() };
            if (!string.IsNullOrWhiteSpace(Talle)) partes.Add($"T.{Talle}");
            if (!string.IsNullOrWhiteSpace(Color)) partes.Add($"({Color})");
            return string.Join(" ", partes);
        }
    }

    public string DescripcionCompleta
    {
        get
        {
            string prefijo = !string.IsNullOrWhiteSpace(Sku) ? $"[{Sku}] " : "";
            return $"{prefijo}{NombreDescriptivo} | Stock: {Stock} | ${PrecioActual:N2}";
        }
    }

    public override string ToString() => DescripcionCompleta;
}
