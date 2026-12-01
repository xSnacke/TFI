using FlowZapas.Application.Interfaces;
using FlowZapas.Application.Security;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.Domain.Exceptions;
using FlowZapas.Domain.Security;
using FlowZapas.Domain.Validation;

namespace FlowZapas.Application.Services;

public class ProveedorService
{
    private readonly IProveedorRepository _repo;
    private readonly SesionActual _sesion;

    public ProveedorService(IProveedorRepository repo, SesionActual sesion)
    {
        _repo = repo;
        _sesion = sesion;
    }

    public List<Proveedor> Listar(bool soloActivos = false, string? filtro = null)
    {
        _sesion.ExigirPermiso(Permisos.ProveedorGestionar);
        return _repo.Listar(soloActivos, filtro);
    }

    public int Crear(string razonSocial, string cuit, string? telefono, Domicilio? domicilio = null)
    {
        _sesion.ExigirPermiso(Permisos.ProveedorGestionar);
        var operador = _sesion.ObtenerUsuarioAutenticado();

        if (string.IsNullOrWhiteSpace(razonSocial))
            throw new DomainException("La razón social del proveedor es obligatoria.");

        string cuitVal = ValidadorNegocio.ValidarYFormatearCuit(cuit, "el proveedor");
        string? telVal = ValidadorNegocio.ValidarTelefono(telefono, obligatorio: false);
        var domVal = ValidadorNegocio.ValidarYNormalizarDomicilio(domicilio, obligatorio: false);
        if (domVal != null) domVal.TipoPersona = TipoPersonaDomicilio.PROVEEDOR;

        if (_repo.ExisteCuit(cuitVal))
            throw new DomainException($"Ya existe un proveedor con el CUIT '{cuitVal}'.");

        return _repo.Crear(new Proveedor
        {
            RazonSocial = razonSocial.Trim(),
            Cuit = cuitVal,
            Telefono = telVal,
            Activo = true,
            FechaAlta = DateTime.Now,
            UserResp = operador.IdUsuario,
            Domicilio = domVal
        });
    }

    public void Actualizar(int idProveedor, string razonSocial, string cuit, string? telefono, Domicilio? domicilio = null)
    {
        _sesion.ExigirPermiso(Permisos.ProveedorGestionar);

        if (string.IsNullOrWhiteSpace(razonSocial))
            throw new DomainException("La razón social del proveedor es obligatoria.");

        string cuitVal = ValidadorNegocio.ValidarYFormatearCuit(cuit, "el proveedor");
        string? telVal = ValidadorNegocio.ValidarTelefono(telefono, obligatorio: false);
        var domVal = ValidadorNegocio.ValidarYNormalizarDomicilio(domicilio, obligatorio: false);
        if (domVal != null) domVal.TipoPersona = TipoPersonaDomicilio.PROVEEDOR;

        if (_repo.ExisteCuit(cuitVal, idProveedor))
            throw new DomainException($"Ya existe otro proveedor con el CUIT '{cuitVal}'.");

        _repo.Actualizar(new Proveedor
        {
            IdProveedor = idProveedor,
            RazonSocial = razonSocial.Trim(),
            Cuit = cuitVal,
            Telefono = telVal,
            Domicilio = domVal
        });
    }

    public void CambiarEstadoActivo(int idProveedor, bool activo)
    {
        _sesion.ExigirPermiso(Permisos.ProveedorGestionar);
        _repo.CambiarEstadoActivo(idProveedor, activo);
    }
}
