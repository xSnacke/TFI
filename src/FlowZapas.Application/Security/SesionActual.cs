using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Exceptions;

namespace FlowZapas.Application.Security;

public class SesionActual
{
    public Usuario? Usuario { get; private set; }
    public bool EstaAutenticado => Usuario != null;

    public void Iniciar(Usuario usuario)
    {
        Usuario = usuario;
    }

    public void Cerrar()
    {
        Usuario = null;
    }

    public Usuario ObtenerUsuarioAutenticado()
    {
        if (Usuario == null)
            throw new AuthorizationException("Debe iniciar sesión para ejecutar esta operación.");
        return Usuario;
    }

    public void ExigirPermiso(string permiso)
    {
        var user = ObtenerUsuarioAutenticado();
        if (!user.TienePermiso(permiso))
            throw new AuthorizationException($"Acceso denegado. No posee el permiso requerido: {permiso}.");
    }

    public bool TienePermiso(string permiso) => Usuario?.TienePermiso(permiso) ?? false;
}
