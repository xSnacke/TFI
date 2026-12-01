using FlowZapas.Domain.Enums;

namespace FlowZapas.Domain.Entities;

public class Comprobante
{
    public int IdComprobante { get; set; }
    public string NumeroComprobante { get; set; } = string.Empty;
    public TipoComprobante TipoComprobante { get; set; }
    public DateTime FechaEmision { get; set; }
    public int IdPedido { get; set; }
    public Pedido? Pedido { get; set; }
    public List<DetallePago> MovimientosPago { get; set; } = new();
}
