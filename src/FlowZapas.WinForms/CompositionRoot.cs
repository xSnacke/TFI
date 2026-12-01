using FlowZapas.Application.Security;
using FlowZapas.Application.Services;
using FlowZapas.Infrastructure.Config;
using FlowZapas.Infrastructure.Pdf;
using FlowZapas.Infrastructure.Repositories;
using FlowZapas.Infrastructure.Security;

namespace FlowZapas.WinForms;

public class CompositionRoot
{
    public DbSettingsManager SettingsManager { get; }
    public MySqlConnectionFactory ConnectionFactory { get; }
    public SesionActual Sesion { get; }
    public AuthService AuthService { get; }
    public UsuarioService UsuarioService { get; }
    public ClienteService ClienteService { get; }
    public ProveedorService ProveedorService { get; }
    public ProductoService ProductoService { get; }
    public CompraService CompraService { get; }
    public PedidoService PedidoService { get; }
    public ComprobanteService ComprobanteService { get; }
    public ReporteRentabilidadService ReporteService { get; }
    public ConfiguracionService ConfiguracionService { get; }

    public CompositionRoot()
    {
        SettingsManager = new DbSettingsManager();
        ConnectionFactory = new MySqlConnectionFactory(SettingsManager);
        Sesion = new SesionActual();

        var hasher = new Pbkdf2PasswordHasher();
        var pdfGenerator = new SimplePdfComprobanteGenerator(SettingsManager);

        var usuarioRepo = new UsuarioRepository(ConnectionFactory);
        var clienteRepo = new ClienteRepository(ConnectionFactory);
        var proveedorRepo = new ProveedorRepository(ConnectionFactory);
        var productoRepo = new ProductoRepository(ConnectionFactory);
        var compraRepo = new CompraRepository(ConnectionFactory);
        var pedidoRepo = new PedidoRepository(ConnectionFactory);
        var comprobanteRepo = new ComprobanteRepository(ConnectionFactory);
        var reporteRepo = new ReporteRepository(ConnectionFactory, SettingsManager);
        var tipoPagoRepo = new TipoPagoRepository(ConnectionFactory);

        AuthService = new AuthService(usuarioRepo, hasher, Sesion);
        UsuarioService = new UsuarioService(usuarioRepo, hasher, Sesion);
        ClienteService = new ClienteService(clienteRepo, Sesion);
        ProveedorService = new ProveedorService(proveedorRepo, Sesion);
        ProductoService = new ProductoService(productoRepo, Sesion);
        CompraService = new CompraService(compraRepo, proveedorRepo, Sesion);
        PedidoService = new PedidoService(pedidoRepo, clienteRepo, productoRepo, usuarioRepo, Sesion);
        ComprobanteService = new ComprobanteService(comprobanteRepo, pedidoRepo, pdfGenerator, Sesion);
        ReporteService = new ReporteRentabilidadService(reporteRepo, SettingsManager, Sesion);
        ConfiguracionService = new ConfiguracionService(tipoPagoRepo, SettingsManager, Sesion);
    }
}
