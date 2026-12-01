namespace FlowZapas.Application.Interfaces;

public interface IDbConnectionTester
{
    (bool Exito, string Mensaje) ProbarConexion();
}
