using FlowZapas.Application.Interfaces;
using FlowZapas.Application.Security;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.Domain.Exceptions;
using FlowZapas.Domain.Security;
using FlowZapas.Domain.Validation;

namespace FlowZapas.Application.Services;

public class UsuarioService
{
    private readonly IUsuarioRepository _repo;
    private readonly IPasswordHasher _hasher;
    private readonly SesionActual _sesion;

    public UsuarioService(IUsuarioRepository repo, IPasswordHasher hasher, SesionActual sesion)
    {
        _repo = repo;
        _hasher = hasher;
        _sesion = sesion;
    }

    public List<Usuario> ListarTodos()
    {
        _sesion.ExigirPermiso(Permisos.UsuarioGestionar);
        return _repo.ListarTodos();
    }

    public List<Usuario> ListarVendedoresActivos()
    {
        _sesion.ObtenerUsuarioAutenticado();
        return _repo.ListarVendedoresActivos();
    }

    public List<Rol> ListarRoles()
    {
        _sesion.ExigirPermiso(Permisos.UsuarioGestionar);
        return _repo.ListarRoles();
    }

    public int CrearEmpleado(
        string username,
        string password,
        string nombre,
        string? dniCuit,
        string? telefono,
        string? email,
        int idRol,
        Domicilio? domicilio)
    {
        _sesion.ExigirPermiso(Permisos.UsuarioGestionar);
        var operador = _sesion.ObtenerUsuarioAutenticado();

        nombre = (nombre ?? "").Trim();
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DomainException("Debe ingresar el nombre completo del empleado.");
        if (idRol <= 0)
            throw new DomainException("Debe seleccionar un rol (DUENO, ENCARGADO o VENDEDOR).");

        var rol = _repo.ListarRoles().FirstOrDefault(r => r.IdRol == idRol)
            ?? throw new DomainException("El rol seleccionado no existe.");

        string userVal = ValidadorNegocio.ValidarUsername(username);
        ValidadorNegocio.ValidarPassword(password);
        string? dniVal = string.IsNullOrWhiteSpace(dniCuit)
            ? null
            : ValidadorNegocio.ValidarYFormatearDniOCuit(dniCuit, "el empleado", obligatorio: false);
        string? telVal = ValidadorNegocio.ValidarTelefono(telefono, obligatorio: false);
        string? emailVal = ValidadorNegocio.ValidarEmail(email, obligatorio: false);
        var domVal = ValidadorNegocio.ValidarYNormalizarDomicilio(domicilio, obligatorio: false);
        if (domVal != null) domVal.TipoPersona = TipoPersonaDomicilio.EMPLEADO;

        if (_repo.ExisteUsername(userVal))
            throw new DomainException($"El usuario '{userVal}' ya existe.");
        if (emailVal != null && _repo.ExisteEmail(emailVal))
            throw new DomainException($"El correo '{emailVal}' ya está registrado.");

        var usuario = new Usuario
        {
            Username = userVal,
            PasswordHash = _hasher.Hash(password),
            Nombre = nombre,
            DniCuit = dniVal,
            Telefono = telVal,
            Email = emailVal,
            Activo = true,
            FechaAlta = DateTime.Now,
            UserResp = operador.IdUsuario,
            Domicilio = domVal
        };

        return _repo.CrearConRol(usuario, rol.IdRol);
    }

    public void ActualizarEmpleado(
        int idUsuario,
        string username,
        string nombre,
        string? dniCuit,
        string? telefono,
        string? email,
        int idRol,
        Domicilio? domicilio)
    {
        _sesion.ExigirPermiso(Permisos.UsuarioGestionar);

        nombre = (nombre ?? "").Trim();
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DomainException("Debe ingresar el nombre completo del empleado.");

        var rol = _repo.ListarRoles().FirstOrDefault(r => r.IdRol == idRol)
            ?? throw new DomainException("El rol seleccionado no existe.");

        bool esDueno = rol.NombreRol.Equals("DUENO", StringComparison.OrdinalIgnoreCase);
        var actualSesion = _sesion.ObtenerUsuarioAutenticado();
        if (actualSesion.IdUsuario == idUsuario && !esDueno)
            throw new DomainException("No puede quitarse a sí mismo el rol DUENO mientras tiene la sesión iniciada.");

        string userVal = ValidadorNegocio.ValidarUsername(username);
        string? dniVal = string.IsNullOrWhiteSpace(dniCuit)
            ? null
            : ValidadorNegocio.ValidarYFormatearDniOCuit(dniCuit, "el empleado", obligatorio: false);
        string? telVal = ValidadorNegocio.ValidarTelefono(telefono, obligatorio: false);
        string? emailVal = ValidadorNegocio.ValidarEmail(email, obligatorio: false);
        var domVal = ValidadorNegocio.ValidarYNormalizarDomicilio(domicilio, obligatorio: false);
        if (domVal != null) domVal.TipoPersona = TipoPersonaDomicilio.EMPLEADO;

        if (_repo.ExisteUsername(userVal, idUsuario))
            throw new DomainException($"El usuario '{userVal}' ya pertenece a otra cuenta.");
        if (emailVal != null && _repo.ExisteEmail(emailVal, idUsuario))
            throw new DomainException($"El correo '{emailVal}' ya pertenece a otra cuenta.");

        _repo.ActualizarConRol(new Usuario
        {
            IdUsuario = idUsuario,
            Username = userVal,
            Nombre = nombre,
            DniCuit = dniVal,
            Telefono = telVal,
            Email = emailVal,
            Domicilio = domVal
        }, idRol);
    }

    public void RestablecerPassword(int idUsuario, string nuevaPassword)
    {
        _sesion.ExigirPermiso(Permisos.UsuarioGestionar);
        var u = _repo.ObtenerPorId(idUsuario)
            ?? throw new DomainException("Empleado no encontrado.");

        ValidadorNegocio.ValidarPassword(nuevaPassword);
        _repo.ActualizarPassword(u.IdUsuario, _hasher.Hash(nuevaPassword));
    }

    public void CambiarEstadoActivo(int idUsuario, bool activo)
    {
        _sesion.ExigirPermiso(Permisos.UsuarioGestionar);
        var actual = _sesion.ObtenerUsuarioAutenticado();
        if (actual.IdUsuario == idUsuario && !activo)
            throw new DomainException("No puede dar de baja su propia cuenta mientras tiene la sesión iniciada.");

        _repo.CambiarEstadoActivo(idUsuario, activo);
    }
}
