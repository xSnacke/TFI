namespace FlowZapas.Application.DTOs;

public class CierreCajaMedioPagoDto
{
    public int IdTipoPago { get; set; }
    public string MedioPago { get; set; } = string.Empty;
    public int CantidadCobros { get; set; }
    public decimal TotalCobrado { get; set; }
    public int CantidadDevoluciones { get; set; }
    public decimal TotalDevoluciones { get; set; }
    public decimal NetoEnCaja { get; set; }
    public decimal ParticipacionPorcentaje { get; set; }
}
