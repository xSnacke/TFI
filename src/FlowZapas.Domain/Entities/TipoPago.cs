namespace FlowZapas.Domain.Entities;

public class TipoPago
{
    public int IdTipoPago { get; set; }
    public string NombrePago { get; set; } = string.Empty;
    /// <summary>
    /// Porcentaje de ajuste: positivo = recargo/interés (ej: +15%), negativo = descuento (ej: -10%), 0 = sin ajuste.
    /// </summary>
    public decimal RecargoPorcentaje { get; set; }

    public string DescripcionCombo
    {
        get
        {
            if (RecargoPorcentaje > 0) return $"{NombrePago} (+{RecargoPorcentaje:0.##}% interés)";
            if (RecargoPorcentaje < 0) return $"{NombrePago} ({RecargoPorcentaje:0.##}% desc.)";
            return NombrePago;
        }
    }

    public decimal CalcularMontoFinal(decimal montoBase)
        => Math.Round(montoBase * (1m + (RecargoPorcentaje / 100m)), 2);

    public override string ToString() => DescripcionCombo;
}
