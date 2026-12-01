namespace FlowZapas.Domain.Entities;

public class Cliente
{
    public const string DniConsumidorFinal = "00000000";

    public int IdCliente { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string DniCuit { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaAlta { get; set; } = DateTime.Now;
    public int? UserResp { get; set; }
    public string? UserRespNombre { get; set; }
    public Domicilio? Domicilio { get; set; }

    public bool EsConsumidorFinal => DniCuit == DniConsumidorFinal;
    public string DomicilioTexto => Domicilio?.ResumenTexto ?? "—";
    public string NombreCompleto => EsConsumidorFinal ? "Consumidor Final" : $"{Apellido}, {Nombre} ({DniCuit})";
    public override string ToString() => NombreCompleto;
}
