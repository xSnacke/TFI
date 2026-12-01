using FlowZapas.Domain.Enums;

namespace FlowZapas.Domain.Entities;

public class Domicilio
{
    public int IdDomicilio { get; set; }
    public string Calle { get; set; } = string.Empty;
    public string Numero { get; set; } = string.Empty;
    public string? PisoDepto { get; set; }
    public string? Barrio { get; set; }
    public string Localidad { get; set; } = string.Empty;
    public string Provincia { get; set; } = "Tucumán";
    public string? CodigoPostal { get; set; }
    public TipoPersonaDomicilio TipoPersona { get; set; }
    public int? IdCliente { get; set; }
    public int? IdProveedor { get; set; }
    public int? IdUsuario { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaAlta { get; set; } = DateTime.Now;

    public bool EstaVacio =>
        string.IsNullOrWhiteSpace(Calle) &&
        string.IsNullOrWhiteSpace(Numero) &&
        string.IsNullOrWhiteSpace(Localidad);

    public string ResumenTexto
    {
        get
        {
            if (EstaVacio) return "—";
            var partes = new List<string> { $"{Calle} {Numero}".Trim() };
            if (!string.IsNullOrWhiteSpace(PisoDepto)) partes.Add(PisoDepto.Trim());
            if (!string.IsNullOrWhiteSpace(Barrio)) partes.Add($"B° {Barrio.Trim()}");
            if (!string.IsNullOrWhiteSpace(Localidad)) partes.Add(Localidad.Trim());
            if (!string.IsNullOrWhiteSpace(Provincia)) partes.Add(Provincia.Trim());
            return string.Join(", ", partes);
        }
    }

    public override string ToString() => ResumenTexto;
}
