using FlowZapas.Domain.Security;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmPrincipal : Form
{
    private readonly CompositionRoot _app;
    private readonly Panel _panelContenido = new();
    private readonly Panel _sidebar = new();
    private readonly List<Button> _menuButtons = new();
    private Form? _formularioActivo;

    public bool CerroSesionManualmente { get; private set; }

    public FrmPrincipal(CompositionRoot app)
    {
        _app = app;
        SuspendLayout();

        var user = _app.Sesion.ObtenerUsuarioAutenticado();
        Text = $"Flow Zapas – Gestión Interna | {user.Nombre} ({user.RolesTexto})";
        ClientSize = new Size(1280, 760);
        MinimumSize = new Size(1024, 640);
        WindowState = FormWindowState.Maximized;
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        ConstruirLayout();
        UiTheme.FinalizarLayoutDpi(this);

        AbrirModulo(new FrmDashboard(_app, NavegarA), _menuButtons.FirstOrDefault());
    }

    private void ConstruirLayout()
    {
        var user = _app.Sesion.ObtenerUsuarioAutenticado();

        _sidebar.Dock = DockStyle.Left;
        _sidebar.Width = 250;
        _sidebar.BackColor = UiTheme.SidebarBg;

        var pnlTop = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(18, 16, 14, 12),
            BackColor = UiTheme.SidebarBg
        };
        var sep = new Panel
        {
            Dock = DockStyle.Top,
            Height = 1,
            BackColor = Color.FromArgb(51, 65, 85),
            Margin = new Padding(0, 10, 0, 0)
        };
        var lblUser = new Label
        {
            Text = $"{user.Nombre}\n@{user.Username} | Rol: {user.RolesTexto}",
            Font = UiTheme.FontSmall,
            ForeColor = Color.FromArgb(148, 163, 184),
            AutoSize = true,
            Dock = DockStyle.Top,
            Padding = new Padding(0, 6, 0, 10)
        };
        var lblBrand = new Label
        {
            Text = "FLOW ZAPAS",
            Font = new Font("Segoe UI", 15F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Dock = DockStyle.Top
        };
        pnlTop.Controls.Add(sep);
        pnlTop.Controls.Add(lblUser);
        pnlTop.Controls.Add(lblBrand);

        var pnlBottom = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            Padding = new Padding(12, 8, 12, 10),
            BackColor = UiTheme.SidebarBg
        };
        var btnSalir = UiTheme.CrearBoton("Cerrar Sesión", UiTheme.Danger, 0, 36);
        btnSalir.Dock = DockStyle.Fill;
        btnSalir.Click += (_, _) =>
        {
            try
            {
                _app.AuthService.CerrarSesion();
                CerroSesionManualmente = true;
                Close();
            }
            catch (Exception ex) { UiTheme.MostrarError(this, ex); }
        };
        pnlBottom.Controls.Add(btnSalir);

        var pnlNav = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(10, 8, 10, 8),
            BackColor = UiTheme.SidebarBg
        };

        var navItems = new List<(string Texto, string? Permiso, Func<Form> Factory)>
        {
            ("Inicio / Dashboard", null, () => new FrmDashboard(_app, NavegarA)),
            ("VENTA Rápida", Permisos.PedidoCrearConfirmar, () => new FrmVentaMinorista(_app)),
            ("Pedidos y Ventas", Permisos.PedidoCrearConfirmar, () => new FrmPedidos(_app)),
            ("Catálogo de Productos", null, () => new FrmProductos(_app)),
            ("Clientes", Permisos.ClienteGestionar, () => new FrmClientes(_app)),
            ("Proveedores", Permisos.ProveedorGestionar, () => new FrmProveedores(_app)),
            ("Compras a Proveedores", Permisos.CompraRegistrar, () => new FrmCompras(_app)),
            ("Reportes Rentabilidad (CPP)", Permisos.ReporteRentabilidadVer, () => new FrmReportesRentabilidad(_app)),
            ("Toma de Decisiones", Permisos.ReporteRentabilidadVer, () => new FrmTomaDecisiones(_app)),
            ("Empleados y Usuarios", Permisos.UsuarioGestionar, () => new FrmUsuarios(_app)),
            ("Configuración", Permisos.ConfiguracionGestionar, () => new FrmConfiguracion(_app))
        };

        var permitidos = navItems
            .Where(item => item.Permiso == null || _app.Sesion.TienePermiso(item.Permiso))
            .ToList();

        foreach (var item in permitidos)
        {
            var btn = new Button
            {
                Text = "  " + item.Texto,
                Tag = item.Texto,
                Dock = DockStyle.Top,
                Height = 42,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = UiTheme.SidebarBg,
                Font = UiTheme.FontBold,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                Padding = new Padding(6, 0, 6, 0)
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;
            var factory = item.Factory;
            btn.Click += (_, _) =>
            {
                try { AbrirModulo(factory(), btn); }
                catch (Exception ex) { UiTheme.MostrarError(this, ex); }
            };
            _menuButtons.Add(btn);
        }

        for (int i = _menuButtons.Count - 1; i >= 0; i--)
            pnlNav.Controls.Add(_menuButtons[i]);

        _sidebar.Controls.Add(pnlNav);
        _sidebar.Controls.Add(pnlBottom);
        _sidebar.Controls.Add(pnlTop);

        _panelContenido.Dock = DockStyle.Fill;
        _panelContenido.BackColor = UiTheme.CanvasBg;

        Controls.Add(_panelContenido);
        Controls.Add(_sidebar);
    }

    private void NavegarA(string nombreModulo)
    {
        try
        {
            var btn = _menuButtons.FirstOrDefault(b => string.Equals(b.Tag?.ToString(), nombreModulo, StringComparison.OrdinalIgnoreCase));
            btn?.PerformClick();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void AbrirModulo(Form form, Button? botonActivo)
    {
        try
        {
            if (_formularioActivo != null)
            {
                _formularioActivo.Close();
                _formularioActivo.Dispose();
            }

            foreach (var b in _menuButtons)
                b.BackColor = UiTheme.SidebarBg;
            if (botonActivo != null)
                botonActivo.BackColor = UiTheme.SidebarActive;

            _formularioActivo = form;
            form.TopLevel = false;
            form.FormBorderStyle = FormBorderStyle.None;
            form.Dock = DockStyle.Fill;
            _panelContenido.Controls.Clear();
            _panelContenido.Controls.Add(form);
            form.Show();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }
}
