using FlowZapas.Domain.Entities;

namespace FlowZapas.Application.Interfaces;

public interface IProveedorRepository
{
    List<Proveedor> Listar(bool soloActivos = false, string? filtro = null);
    Proveedor? ObtenerPorId(int idProveedor);
    bool ExisteCuit(string cuit, int? excluirId = null);
    int Crear(Proveedor proveedor);
    void Actualizar(Proveedor proveedor);
    void CambiarEstadoActivo(int idProveedor, bool activo);
}
