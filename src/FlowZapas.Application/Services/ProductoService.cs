using FlowZapas.Application.Interfaces;
using FlowZapas.Application.Security;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Exceptions;
using FlowZapas.Domain.Security;

namespace FlowZapas.Application.Services;

public class ProductoService
{
    private readonly IProductoRepository _repo;
    private readonly SesionActual _sesion;

    public ProductoService(IProductoRepository repo, SesionActual sesion)
    {
        _repo = repo;
        _sesion = sesion;
    }

    public List<Producto> Listar(string? filtro = null, bool soloActivos = false)
    {
        _sesion.ObtenerUsuarioAutenticado();
        return _repo.Listar(filtro, soloActivos);
    }

    public Producto? ObtenerPorId(int idProducto)
    {
        _sesion.ObtenerUsuarioAutenticado();
        return _repo.ObtenerPorId(idProducto);
    }

    public int Crear(string? sku, string nombre, string marca, string? talle, string? color, decimal precioInicial)
    {
        _sesion.ExigirPermiso(Permisos.ProductoGestionar);
        var operador = _sesion.ObtenerUsuarioAutenticado();

        ValidarDatosObligatorios(nombre, marca);
        if (precioInicial <= 0)
            throw new DomainException("El precio de venta vigente debe ser mayor a cero.");

        string? skuNorm = NormalizarOpcional(sku)?.ToUpperInvariant();
        if (skuNorm != null && _repo.ExisteSku(skuNorm))
            throw new DomainException($"RN-01: Ya existe un producto registrado con el SKU '{skuNorm}'.");

        var producto = new Producto
        {
            Sku = skuNorm,
            Nombre = nombre.Trim(),
            Marca = marca.Trim(),
            Talle = NormalizarOpcional(talle),
            Color = NormalizarOpcional(color),
            Stock = 0,
            PrecioActual = Math.Round(precioInicial, 2),
            Activo = true,
            FechaAlta = DateTime.Now,
            UserResp = operador.IdUsuario
        };

        return _repo.CrearConPrecioInicial(producto);
    }

    public bool Actualizar(int idProducto, string? sku, string nombre, string marca, string? talle, string? color, decimal nuevoPrecio)
    {
        _sesion.ExigirPermiso(Permisos.ProductoGestionar);
        ValidarDatosObligatorios(nombre, marca);

        if (nuevoPrecio <= 0)
            throw new DomainException("El precio de venta debe ser mayor a cero.");

        var actual = _repo.ObtenerPorId(idProducto)
            ?? throw new DomainException("El producto seleccionado no existe.");

        string? skuNorm = NormalizarOpcional(sku)?.ToUpperInvariant();
        if (skuNorm != null && _repo.ExisteSku(skuNorm, idProducto))
            throw new DomainException($"RN-01: El SKU '{skuNorm}' ya pertenece a otro producto.");

        decimal precioRedondeado = Math.Round(nuevoPrecio, 2);
        bool cambioPrecio = actual.PrecioActual != precioRedondeado;

        if (cambioPrecio)
            _sesion.ExigirPermiso(Permisos.ProductoActualizarPrecio);

        _repo.ActualizarProductoConPrecio(new Producto
        {
            IdProducto = idProducto,
            Sku = skuNorm,
            Nombre = nombre.Trim(),
            Marca = marca.Trim(),
            Talle = NormalizarOpcional(talle),
            Color = NormalizarOpcional(color),
            PrecioActual = precioRedondeado
        }, cambioPrecio);

        return cambioPrecio;
    }

    public void CambiarEstadoActivo(int idProducto, bool activo)
    {
        _sesion.ExigirPermiso(Permisos.ProductoGestionar);
        var actual = _repo.ObtenerPorId(idProducto)
            ?? throw new DomainException("El producto seleccionado no existe.");
        _repo.CambiarEstadoActivo(actual.IdProducto, activo);
    }

    public void EliminarSiNoTieneHistorial(int idProducto)
    {
        _sesion.ExigirPermiso(Permisos.ProductoGestionar);
        var actual = _repo.ObtenerPorId(idProducto)
            ?? throw new DomainException("El producto seleccionado no existe.");

        if (_repo.TieneMovimientos(idProducto))
            throw new DomainException($"No se puede borrar físicamente '{actual.NombreDescriptivo}' porque ya posee historial. Use 'Dar de Baja / Reactivar'.");

        _repo.EliminarSinMovimientos(idProducto);
    }

    public List<ProductoH> ListarHistorialPrecios(int idProducto)
    {
        _sesion.ObtenerUsuarioAutenticado();
        return _repo.ListarHistorialPrecios(idProducto);
    }

    private static string? NormalizarOpcional(string? valor)
        => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    private static void ValidarDatosObligatorios(string nombre, string marca)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DomainException("El nombre o modelo del producto es obligatorio.");
        if (string.IsNullOrWhiteSpace(marca))
            throw new DomainException("La marca del producto es obligatoria.");
    }
}
