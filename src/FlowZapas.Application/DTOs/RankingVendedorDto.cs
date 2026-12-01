namespace FlowZapas.Application.DTOs;

public class RankingVendedorDto
{
    public int IdUsuario { get; set; }
    public string Vendedor { get; set; } = string.Empty;
    public int CantidadVentas { get; set; }
    public int UnidadesVendidas { get; set; }
    public decimal TotalFacturado { get; set; }
    public decimal TicketPromedio { get; set; }
    public decimal ParticipacionPorcentaje { get; set; }
}
