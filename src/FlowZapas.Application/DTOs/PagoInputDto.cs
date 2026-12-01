namespace FlowZapas.Application.DTOs;

public class PagoInputDto
{
    public int IdTipoPago { get; set; }
    public string NombreTipoPago { get; set; } = string.Empty;
    /// <summary>
    /// Monto base del pedido cubierto por este medio de pago (la suma de MontoBase debe igualar el subtotal de productos).
    /// </summary>
    public decimal Monto { get; set; }
    public decimal RecargoPorcentaje { get; set; }
    public decimal MontoAjuste => Math.Round(MontoFinal - Monto, 2);
    public decimal MontoFinal => Math.Round(Monto * (1m + (RecargoPorcentaje / 100m)), 2);
}
