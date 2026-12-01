using FlowZapas.Application.DTOs;
using FlowZapas.Application.Interfaces;
using FlowZapas.Application.Security;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Exceptions;
using FlowZapas.Domain.Security;
using FlowZapas.Domain.Validation;

namespace FlowZapas.Application.Services;

public class CompraService
{
    private readonly ICompraRepository _compraRepo;
    private readonly IProveedorRepository _proveedorRepo;
    private readonly SesionActual _sesion;

    public CompraService(ICompraRepository compraRepo, IProveedorRepository proveedorRepo, SesionActual sesion)
    {
        _compraRepo = compraRepo;
        _proveedorRepo = proveedorRepo;
        _sesion = sesion;
    }

    public List<Compra> Listar(DateTime? desde = null, DateTime? hasta = null)
    {
        _sesion.ExigirPermiso(Permisos.CompraRegistrar);
        ValidadorNegocio.ValidarRangoFechas(desde, hasta);
        return _compraRepo.Listar(desde, hasta);
    }

    public Compra? ObtenerConDetalles(int idCompra)
    {
        _sesion.ExigirPermiso(Permisos.CompraRegistrar);
        return _compraRepo.ObtenerPorIdConDetalles(idCompra);
    }

    public int RegistrarCompra(int idProveedor, string numeroRemito, List<ItemCompraInputDto> items)
    {
        _sesion.ExigirPermiso(Permisos.CompraRegistrar);
        var usuario = _sesion.ObtenerUsuarioAutenticado();

        if (idProveedor <= 0)
            throw new DomainException("Debe seleccionar un proveedor activo.");
        var proveedor = _proveedorRepo.ObtenerPorId(idProveedor)
            ?? throw new DomainException("El proveedor seleccionado no existe.");
        if (!proveedor.Activo)
            throw new DomainException("No se pueden registrar compras a un proveedor inactivo.");

        if (string.IsNullOrWhiteSpace(numeroRemito))
            throw new DomainException("Debe ingresar el número de remito o comprobante del proveedor.");
        if (items == null || items.Count == 0)
            throw new DomainException("Debe agregar al menos un producto a la compra.");

        var compra = new Compra
        {
            Fecha = DateTime.Now,
            NumeroRemito = numeroRemito.Trim(),
            IdProveedor = idProveedor,
            IdUsuario = usuario.IdUsuario,
            UserResp = usuario.IdUsuario,
            Detalles = items.Select(i => new DetalleCompra
            {
                IdProducto = i.IdProducto,
                Cantidad = i.Cantidad,
                CostoUnitario = Math.Round(i.CostoUnitario, 2)
            }).ToList()
        };

        compra.RecalcularTotal();
        return _compraRepo.RegistrarCompraAtomica(compra);
    }
}
