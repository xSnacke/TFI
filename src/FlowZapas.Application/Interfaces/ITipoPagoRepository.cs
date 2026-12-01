using FlowZapas.Domain.Entities;

namespace FlowZapas.Application.Interfaces;

public interface ITipoPagoRepository
{
    List<TipoPago> ListarTodos();
    TipoPago? ObtenerPorId(int idTipoPago);
    bool ExisteNombre(string nombrePago, int? excluirId = null);
    int Crear(TipoPago tipoPago);
    void Actualizar(TipoPago tipoPago);
    bool TieneMovimientos(int idTipoPago);
    void EliminarSinMovimientos(int idTipoPago);
}
