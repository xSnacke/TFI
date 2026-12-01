using FlowZapas.Application.Interfaces;
using FlowZapas.Application.Security;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.Domain.Exceptions;
using FlowZapas.Domain.Validation;

namespace FlowZapas.Application.Services;

public class AuthService
{
    private readonly IUsuarioRepository _usuarioRepo;
    private readonly IPasswordHasher _hasher;
    private readonly SesionActual _sesion;

    public AuthService(IUsuarioRepository usuarioRepo, IPasswordHasher hasher, SesionActual sesion)
    {
        _usuarioRepo = usuarioRepo;
        _hasher = hasher;
        _sesion = sesion;
    }

    public Usuario IniciarSesion(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            throw new DomainException("Debe ingresar usuario y contraseña.");

        var usuario = _usuarioRepo.ObtenerPorUsername(username.Trim());
        if (usuario == null || string.IsNullOrWhiteSpace(usuario.PasswordHash) || !_hasher.Verify(password, usuario.PasswordHash))
            throw new DomainException("Usuario o contraseña incorrectos.");

        if (!usuario.Activo)
            throw new DomainException("Esta cuenta de empleado se encuentra inactiva (baja lógica). Contacte al Dueño.");

        if (usuario.Roles.Count == 0)
            throw new DomainException("La cuenta no tiene ningún rol asignado.");

        _sesion.Iniciar(usuario);
        return usuario;
    }

    public int RegistrarEmpleado(
        string nombre,
        string? dniCuit,
        string? telefono,
        string? email,
        string username,
        string password,
        string confirmarPassword,
        Domicilio? domicilio)
    {
        nombre = (nombre ?? "").Trim();
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DomainException("El nombre completo es obligatorio.");

        string? dniVal = string.IsNullOrWhiteSpace(dniCuit)
            ? null
            : ValidadorNegocio.ValidarYFormatearDniOCuit(dniCuit, "el empleado", obligatorio: true);
        string? telVal = ValidadorNegocio.ValidarTelefono(telefono, obligatorio: true);
        string? emailVal = ValidadorNegocio.ValidarEmail(email, obligatorio: false);
        string userVal = ValidadorNegocio.ValidarUsername(username);
        ValidadorNegocio.ValidarPassword(password);

        if (password != confirmarPassword)
            throw new DomainException("Las contraseñas no coinciden.");

        if (_usuarioRepo.ExisteUsername(userVal))
            throw new DomainException($"El usuario '{userVal}' ya está registrado. Elija otro.");
        if (emailVal != null && _usuarioRepo.ExisteEmail(emailVal))
            throw new DomainException($"El correo electrónico '{emailVal}' ya pertenece a otra cuenta.");

        var domVal = ValidadorNegocio.ValidarYNormalizarDomicilio(domicilio, obligatorio: true);
        if (domVal != null)
            domVal.TipoPersona = TipoPersonaDomicilio.EMPLEADO;

        var rolVendedor = _usuarioRepo.ObtenerRolPorNombre("VENDEDOR")
            ?? throw new DomainException("No se encontró el rol VENDEDOR en la base de datos.");

        var nuevo = new Usuario
        {
            Username = userVal,
            PasswordHash = _hasher.Hash(password),
            Nombre = nombre,
            DniCuit = dniVal,
            Telefono = telVal,
            Email = emailVal,
            Activo = true,
            FechaAlta = DateTime.Now,
            UserResp = null,
            Domicilio = domVal
        };

        return _usuarioRepo.CrearConRol(nuevo, rolVendedor.IdRol);
    }

    public void CerrarSesion() => _sesion.Cerrar();
}
