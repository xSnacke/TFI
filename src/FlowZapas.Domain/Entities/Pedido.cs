using FlowZapas.Domain.Enums;
using FlowZapas.Domain.Exceptions;

namespace FlowZapas.Domain.Entities;

public class Pedido
{
    public int IdPedido { get; set; }
    public DateTime Fecha { get; set; }
    public TimeSpan Hora { get; set; }
    public EstadoPedido Estado { get; set; } = EstadoPedido.BORRADOR;
    public decimal TotalPedido { get; private set; }
    public int IdCliente { get; set; }
    public string? ClienteNombre { get; set; }
    public string? ClienteDniCuit { get; set; }
    public int IdUsuario { get; set; }
    public string? UsuarioNombre { get; set; }
    public int? UserResp { get; set; }
    public string? UserRespNombre { get; set; }
    public bool TieneComprobante { get; set; }
    public string? NumeroComprobante { get; set; }
    public List<DetallePedido> Detalles { get; set; } = new();

    public string FechaHoraTexto => $"{Fecha:dd/MM/yyyy} {Hora:hh\\:mm}";

    public void RecalcularTotal()
    {
        if (IdCliente <= 0)
            throw new DomainException("RN-04: Todo pedido debe asociarse obligatoriamente a un cliente registrado.");
        if (Detalles.Count == 0)
            throw new DomainException("RN-04: El pedido debe contener al menos una línea de producto con cantidad > 0.");

        foreach (var d in Detalles)
            d.CalcularSubtotal();

        TotalPedido = Math.Round(Detalles.Sum(d => d.Subtotal), 2);
    }

    public void ValidarPagoTotal(decimal montoTotalAbonado)
    {
        if (Estado != EstadoPedido.CONFIRMADO)
            throw new DomainException("RN-07: Solo se pueden cobrar pedidos en estado CONFIRMADO.");

        if (Math.Round(montoTotalAbonado, 2) != Math.Round(TotalPedido, 2))
            throw new DomainException($"El monto abonado (${montoTotalAbonado:N2}) debe ser exactamente igual al total del pedido (${TotalPedido:N2}).");
    }

    public void SetTotalDesdeDb(decimal total) => TotalPedido = total;
}
