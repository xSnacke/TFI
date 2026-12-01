using FlowZapas.Domain.Entities;

namespace FlowZapas.Application.Interfaces;

public interface IPdfComprobanteGenerator
{
    void GenerarPdf(Comprobante comprobante, string rutaDestino);
}
