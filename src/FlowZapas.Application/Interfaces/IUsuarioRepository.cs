using FlowZapas.Domain.Entities;

namespace FlowZapas.Application.Interfaces;

public interface IUsuarioRepository
{
    Usuario? ObtenerPorUsername(string username);
    Usuario? ObtenerPorId(int idUsuario);
    List<Usuario> ListarTodos();
    List<Usuario> ListarVendedoresActivos();
    List<Rol> ListarRoles();
    Rol? ObtenerRolPorNombre(string nombreRol);
    HashSet<string> ObtenerPermisosDeRol(string nombreRol);
    bool ExisteUsername(string username, int? excluirIdUsuario = null);
    bool ExisteEmail(string email, int? excluirIdUsuario = null);
    int CrearConRol(Usuario usuario, int idRol);
    void ActualizarConRol(Usuario usuario, int idRol);
    void ActualizarPassword(int idUsuario, string nuevoPasswordHash);
    void CambiarEstadoActivo(int idUsuario, bool activo);
}
