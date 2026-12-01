using FlowZapas.Domain.Security;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmDashboard : Form
{
    private readonly CompositionRoot _app;
    private readonly Action<string> _navegarA;
    private readonly FlowLayoutPanel _cardsPanel = new();

    public FrmDashboard(CompositionRoot app, Action<string> navegarA)
    {
        _app = app;
        _navegarA = navegarA;
        SuspendLayout();

        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        var user = _app.Sesion.ObtenerUsuarioAutenticado();
        var header = UiTheme.CrearHeaderModulo(
            $"Bienvenido, {user.Nombre}",
            $"Panel operativo interno – Usuario: @{user.Username} | Rol: {user.RolesTexto} | Fecha: {DateTime.Now:dd/MM/yyyy}");

        var body = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(20, 16, 20, 20),
            BackColor = UiTheme.CanvasBg
        };

        var pnlAcciones = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(16, 14, 16, 16),
            Margin = new Padding(0, 16, 0, 0)
        };

        var flowQuick = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = new Padding(0, 10, 0, 0)
        };

        void AddQuick(string txt, Color color, string target, string? perm)
        {
            if (perm != null && !_app.Sesion.TienePermiso(perm)) return;
            var btn = UiTheme.CrearBoton(txt, color, 0, 38);
            btn.Margin = new Padding(0, 0, 12, 8);
            btn.Click += (_, _) => _navegarA(target);
            flowQuick.Controls.Add(btn);
        }

        AddQuick("+ VENTA Rápida", UiTheme.Success, "VENTA Rápida", Permisos.PedidoCrearConfirmar);
        AddQuick("Gestionar Pedidos", UiTheme.Primary, "Pedidos y Ventas", Permisos.PedidoCrearConfirmar);
        AddQuick("Catálogo de Productos", UiTheme.Secondary, "Catálogo de Productos", null);
        AddQuick("Registrar Compra", UiTheme.SidebarBg, "Compras a Proveedores", Permisos.CompraRegistrar);
        AddQuick("Reportes Rentabilidad", UiTheme.Warning, "Reportes Rentabilidad (CPP)", Permisos.ReporteRentabilidadVer);
        AddQuick("Toma de Decisiones", Color.FromArgb(124, 58, 237), "Toma de Decisiones", Permisos.ReporteRentabilidadVer);

        var lblAcc = new Label
        {
            Text = "Accesos Rápidos",
            Font = UiTheme.FontSubtitle,
            ForeColor = UiTheme.TextDark,
            AutoSize = true,
            Dock = DockStyle.Top
        };

        pnlAcciones.Controls.Add(flowQuick);
        pnlAcciones.Controls.Add(lblAcc);

        _cardsPanel.Dock = DockStyle.Top;
        _cardsPanel.AutoSize = true;
        _cardsPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _cardsPanel.WrapContents = true;
        _cardsPanel.Padding = new Padding(0, 0, 0, 12);

        body.Controls.Add(pnlAcciones);
        body.Controls.Add(_cardsPanel);

        Controls.Add(body);
        Controls.Add(header);

        UiTheme.FinalizarLayoutDpi(this);
        CargarKpis();
    }

    private void CargarKpis()
    {
        _cardsPanel.Controls.Clear();
        try
        {
            var r = _app.ReporteService.ObtenerResumenDashboard();
            AddKpi("Ventas Pagadas Hoy", $"{r.VentasPagadasHoy} ventas", $"Total: ${r.MontoVendidoHoy:N2}", UiTheme.Success);
            AddKpi("Pendientes de Cobro", $"{r.PedidosConfirmadosPendientesCobro}", "Pedidos en estado CONFIRMADO", UiTheme.Warning);
            AddKpi("Borradores Activos", $"{r.PedidosBorrador}", "Pedidos sin confirmar stock", UiTheme.Primary);
            int umbral = _app.ConfiguracionService.ObtenerDatosLocal().UmbralStockBajo;

            AddKpi("Catálogo Activo", $"{r.ProductosTotales} productos", $"Stock bajo/negativo (<={umbral}): {r.ProductosStockBajo}", r.ProductosStockBajo > 0 ? UiTheme.Danger : UiTheme.Secondary);

            if (_app.Sesion.TienePermiso(Permisos.ReporteRentabilidadVer))
                AddKpi("Valorización Inventario", $"${r.ValorizacionInventarioCpp:N2}", "Calculado por Costo Promedio (CPP)", UiTheme.SidebarBg);
        }
        catch (Exception ex)
        {
            UiTheme.MostrarError(this, ex);
        }
    }

    private void AddKpi(string titulo, string valor, string detalle, Color acento)
    {
        int cardW = UiTheme.Escalar(this, 245);
        int pad = UiTheme.Escalar(this, 14);
        int barH = UiTheme.Escalar(this, 5);
        int margin = UiTheme.Escalar(this, 14);

        var card = new Panel
        {
            Width = cardW,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(cardW, UiTheme.Escalar(this, 120)),
            BackColor = UiTheme.CardBg,
            Margin = new Padding(0, 0, margin, margin)
        };

        var inner = new Panel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(pad, pad - 2, pad, pad),
            BackColor = UiTheme.CardBg
        };

        var lblDet = new Label
        {
            Text = detalle,
            Font = UiTheme.FontSmall,
            ForeColor = acento,
            AutoSize = true,
            MaximumSize = new Size(cardW - pad * 2, 0),
            Dock = DockStyle.Top,
            Padding = new Padding(0, 6, 0, 0)
        };
        var lblVal = new Label
        {
            Text = valor,
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            ForeColor = UiTheme.TextDark,
            AutoSize = true,
            Dock = DockStyle.Top,
            Padding = new Padding(0, 4, 0, 0)
        };
        var lblTit = new Label
        {
            Text = titulo,
            Font = UiTheme.FontBold,
            ForeColor = UiTheme.TextMuted,
            AutoSize = true,
            Dock = DockStyle.Top
        };

        inner.Controls.Add(lblDet);
        inner.Controls.Add(lblVal);
        inner.Controls.Add(lblTit);

        var topBar = new Panel { Dock = DockStyle.Top, Height = barH, BackColor = acento };
        card.Controls.Add(inner);
        card.Controls.Add(topBar);

        _cardsPanel.Controls.Add(card);
    }
}
