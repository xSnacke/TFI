using FlowZapas.Domain.Enums;

namespace FlowZapas.Domain.Entities;

public class DetallePago
{
    public int IdDetallePago { get; set; }
    public int IdComprobante { get; set; }
    public int IdTipoPago { get; set; }
    public string? NombreTipoPago { get; set; }
    public TipoMovimientoPago TipoMovimiento { get; set; }
    public decimal Monto { get; set; }
    public DateTime FechaPago { get; set; }
}
