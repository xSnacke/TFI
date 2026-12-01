using FlowZapas.Application.Interfaces;
using FlowZapas.Application.Security;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.Domain.Exceptions;
using FlowZapas.Domain.Security;

namespace FlowZapas.Application.Services;

public class ComprobanteService
{
    private readonly IComprobanteRepository _comprobanteRepo;
    private readonly IPedidoRepository _pedidoRepo;
    private readonly IPdfComprobanteGenerator _pdfGenerator;
    private readonly SesionActual _sesion;

    public ComprobanteService(
        IComprobanteRepository comprobanteRepo,
        IPedidoRepository pedidoRepo,
        IPdfComprobanteGenerator pdfGenerator,
        SesionActual sesion)
    {
        _comprobanteRepo = comprobanteRepo;
        _pedidoRepo = pedidoRepo;
        _pdfGenerator = pdfGenerator;
        _sesion = sesion;
    }

    public Comprobante? ObtenerPorPedido(int idPedido)
    {
        _sesion.ObtenerUsuarioAutenticado();
        return _comprobanteRepo.ObtenerPorPedidoId(idPedido);
    }

    // RN-11, RF-10, HU-06
    public Comprobante EmitirYExportarPdf(int idPedido, TipoComprobante tipoSiNoExiste, string rutaDestinoPdf)
    {
        _sesion.ExigirPermiso(Permisos.ComprobanteEmitir);

        var pedido = _pedidoRepo.ObtenerPorIdConDetalles(idPedido)
            ?? throw new DomainException("El pedido no existe.");

        if (pedido.Estado != EstadoPedido.PAGADO)
            throw new DomainException("Solo se pueden emitir comprobantes internos para pedidos en estado PAGADO.");

        // HU-06 Escenario 3: Si ya existe el registro en COMPROBANTE (1:0..1), no lo duplica y exporta el existente
        var comprobante = _comprobanteRepo.CrearSiNoExisteParaPedidoPagado(idPedido, tipoSiNoExiste);
        comprobante.Pedido = pedido;

        _pdfGenerator.GenerarPdf(comprobante, rutaDestinoPdf);
        return comprobante;
    }
}
