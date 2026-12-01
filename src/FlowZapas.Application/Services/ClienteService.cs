using FlowZapas.Application.Interfaces;
using FlowZapas.Application.Security;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.Domain.Exceptions;
using FlowZapas.Domain.Security;
using FlowZapas.Domain.Validation;

namespace FlowZapas.Application.Services;

public class ClienteService
{
    private readonly IClienteRepository _repo;
    private readonly SesionActual _sesion;

    public ClienteService(IClienteRepository repo, SesionActual sesion)
    {
        _repo = repo;
        _sesion = sesion;
    }

    public List<Cliente> Listar(bool soloActivos = false, string? filtro = null)
    {
        _sesion.ExigirPermiso(Permisos.ClienteGestionar);
        return _repo.Listar(soloActivos, filtro);
    }

    public Cliente ObtenerOCrearConsumidorFinal()
    {
        _sesion.ObtenerUsuarioAutenticado();
        return _repo.ObtenerOCrearConsumidorFinal();
    }

    public int Crear(string nombre, string apellido, string dniCuit, string? telefono, string? email, Domicilio? domicilio = null)
    {
        _sesion.ExigirPermiso(Permisos.ClienteGestionar);
        var operador = _sesion.ObtenerUsuarioAutenticado();

        if (string.IsNullOrWhiteSpace(nombre))
            throw new DomainException("El nombre del cliente es obligatorio.");
        if (string.IsNullOrWhiteSpace(apellido))
            throw new DomainException("El apellido del cliente es obligatorio.");
        if (dniCuit.Trim() == Cliente.DniConsumidorFinal)
            throw new DomainException("El DNI '00000000' está reservado internamente para Consumidor Final.");

        string dniVal = ValidadorNegocio.ValidarYFormatearDniOCuit(dniCuit, "el cliente", obligatorio: true);
        string? telVal = ValidadorNegocio.ValidarTelefono(telefono, obligatorio: false);
        string? emailVal = ValidadorNegocio.ValidarEmail(email, obligatorio: false);
        var domVal = ValidadorNegocio.ValidarYNormalizarDomicilio(domicilio, obligatorio: false);
        if (domVal != null) domVal.TipoPersona = TipoPersonaDomicilio.CLIENTE;

        if (_repo.ExisteDniCuit(dniVal))
            throw new DomainException($"Ya existe un cliente registrado con el DNI/CUIT '{dniVal}'.");

        return _repo.Crear(new Cliente
        {
            Nombre = nombre.Trim(),
            Apellido = apellido.Trim(),
            DniCuit = dniVal,
            Telefono = telVal,
            Email = emailVal,
            Activo = true,
            FechaAlta = DateTime.Now,
            UserResp = operador.IdUsuario,
            Domicilio = domVal
        });
    }

    public void Actualizar(int idCliente, string nombre, string apellido, string dniCuit, string? telefono, string? email, Domicilio? domicilio = null)
    {
        _sesion.ExigirPermiso(Permisos.ClienteGestionar);
        var existente = _repo.ObtenerPorId(idCliente)
            ?? throw new DomainException("El cliente no existe.");
        if (existente.EsConsumidorFinal)
            throw new DomainException("No se puede modificar el registro reservado de Consumidor Final.");

        if (string.IsNullOrWhiteSpace(nombre))
            throw new DomainException("El nombre del cliente es obligatorio.");
        if (string.IsNullOrWhiteSpace(apellido))
            throw new DomainException("El apellido del cliente es obligatorio.");

        string dniVal = ValidadorNegocio.ValidarYFormatearDniOCuit(dniCuit, "el cliente", obligatorio: true);
        string? telVal = ValidadorNegocio.ValidarTelefono(telefono, obligatorio: false);
        string? emailVal = ValidadorNegocio.ValidarEmail(email, obligatorio: false);
        var domVal = ValidadorNegocio.ValidarYNormalizarDomicilio(domicilio, obligatorio: false);
        if (domVal != null) domVal.TipoPersona = TipoPersonaDomicilio.CLIENTE;

        if (_repo.ExisteDniCuit(dniVal, idCliente))
            throw new DomainException($"Ya existe otro cliente con el DNI/CUIT '{dniVal}'.");

        _repo.Actualizar(new Cliente
        {
            IdCliente = idCliente,
            Nombre = nombre.Trim(),
            Apellido = apellido.Trim(),
            DniCuit = dniVal,
            Telefono = telVal,
            Email = emailVal,
            Domicilio = domVal
        });
    }

    public void CambiarEstadoActivo(int idCliente, bool activo)
    {
        _sesion.ExigirPermiso(Permisos.ClienteGestionar);
        var existente = _repo.ObtenerPorId(idCliente);
        if (existente != null && existente.EsConsumidorFinal && !activo)
            throw new DomainException("No se puede desactivar el cliente genérico 'Consumidor Final'.");

        _repo.CambiarEstadoActivo(idCliente, activo);
    }
}
