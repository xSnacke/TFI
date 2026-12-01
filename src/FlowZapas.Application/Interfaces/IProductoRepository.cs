using FlowZapas.Domain.Entities;

namespace FlowZapas.Application.Interfaces;

public interface IProductoRepository
{
    List<Producto> Listar(string? filtro = null, bool soloActivos = false);
    Producto? ObtenerPorId(int idProducto);
    bool ExisteSku(string sku, int? excluirId = null);
    bool TieneMovimientos(int idProducto);
    int CrearConPrecioInicial(Producto producto);
    void ActualizarDatosDescriptivos(Producto producto);
    void ActualizarProductoConPrecio(Producto producto, bool actualizarPrecio);
    void ActualizarPrecioConHistorial(int idProducto, decimal nuevoPrecio);
    void CambiarEstadoActivo(int idProducto, bool activo);
    void EliminarSinMovimientos(int idProducto);
    List<ProductoH> ListarHistorialPrecios(int idProducto);
}
