using FlowZapas.Domain.Entities;

namespace FlowZapas.Application.Interfaces;

public interface IClienteRepository
{
    List<Cliente> Listar(bool soloActivos = false, string? filtro = null);
    Cliente? ObtenerPorId(int idCliente);
    Cliente ObtenerOCrearConsumidorFinal();
    bool ExisteDniCuit(string dniCuit, int? excluirId = null);
    int Crear(Cliente cliente);
    void Actualizar(Cliente cliente);
    void CambiarEstadoActivo(int idCliente, bool activo);
}
