using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;

namespace FlowZapas.Application.Interfaces;

public interface IComprobanteRepository
{
    Comprobante? ObtenerPorPedidoId(int idPedido);
    Comprobante CrearSiNoExisteParaPedidoPagado(int idPedido, TipoComprobante tipoComprobante);
}
