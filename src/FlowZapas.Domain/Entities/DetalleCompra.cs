using FlowZapas.Domain.Exceptions;

namespace FlowZapas.Domain.Entities;

public class DetalleCompra
{
    public int IdDetalleCompra { get; set; }
    public int IdCompra { get; set; }
    public int IdProducto { get; set; }
    public string? Sku { get; set; }
    public string? ProductoDescripcion { get; set; }
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
    public decimal Subtotal { get; private set; }

    public void CalcularSubtotal()
    {
        if (Cantidad <= 0)
            throw new DomainException("La cantidad comprada debe ser mayor a cero.");
        if (CostoUnitario <= 0)
            throw new DomainException("El costo unitario debe ser mayor a cero.");
        Subtotal = Math.Round(Cantidad * CostoUnitario, 2);
    }

    public void SetSubtotalDesdeDb(decimal subtotal) => Subtotal = subtotal;
}
