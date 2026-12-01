using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmLogin : Form
{
    private readonly CompositionRoot _app;
    private readonly TextBox _txtUser = new();
    private readonly TextBox _txtPass = new();
    private readonly CheckBox _chkMostrar = new();

    public FrmLogin(CompositionRoot app)
    {
        _app = app;
        SuspendLayout();

        Text = "Flow Zapas – Iniciar Sesión";
        ClientSize = new Size(470, 500);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        ConstruirUI();
        UiTheme.FinalizarLayoutDpi(this);
    }

    private void ConstruirUI()
    {
        var banner = new Panel
        {
            Dock = DockStyle.Top,
            Height = 92,
            BackColor = UiTheme.SidebarBg,
            Padding = new Padding(24, 14, 24, 12)
        };
        var lblSub = new Label
        {
            Text = "Sistema Interno de Gestión de Stock, Ventas y Pedidos",
            Font = UiTheme.FontSmall,
            ForeColor = Color.FromArgb(148, 163, 184),
            AutoSize = true,
            Dock = DockStyle.Top,
            Padding = new Padding(0, 4, 0, 0)
        };
        var lblTitle = new Label
        {
            Text = "FLOW ZAPAS",
            Font = new Font("Segoe UI", 18F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Dock = DockStyle.Top
        };
        banner.Controls.Add(lblSub);
        banner.Controls.Add(lblTitle);

        var body = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(22, 16, 22, 16),
            BackColor = UiTheme.CanvasBg
        };

        var card = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(20, 16, 20, 16)
        };
        body.Controls.Add(card);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 10
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 10; i++)
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        card.Controls.Add(layout);

        layout.Controls.Add(new Label
        {
            Text = "Ingreso al Sistema (Dueño, Encargado y Vendedores)",
            AutoSize = true,
            Font = UiTheme.FontSubtitle,
            ForeColor = UiTheme.TextDark,
            Margin = new Padding(0, 0, 0, 8)
        }, 0, 0);

        layout.Controls.Add(new Label { Text = "Usuario:", AutoSize = true, Font = UiTheme.FontBold, ForeColor = UiTheme.TextDark, Margin = new Padding(0, 2, 0, 3) }, 0, 1);
        _txtUser.Dock = DockStyle.Fill;
        _txtUser.Font = new Font("Segoe UI", 10F);
        _txtUser.PlaceholderText = "Ej: admin, encargado o vendedor";
        _txtUser.Margin = new Padding(0, 0, 0, 8);
        layout.Controls.Add(_txtUser, 0, 2);

        layout.Controls.Add(new Label { Text = "Contraseña:", AutoSize = true, Font = UiTheme.FontBold, ForeColor = UiTheme.TextDark, Margin = new Padding(0, 2, 0, 3) }, 0, 3);
        _txtPass.Dock = DockStyle.Fill;
        _txtPass.Font = new Font("Segoe UI", 10F);
        _txtPass.UseSystemPasswordChar = true;
        _txtPass.Margin = new Padding(0, 0, 0, 6);
        layout.Controls.Add(_txtPass, 0, 4);

        _chkMostrar.Text = "Mostrar contraseña";
        _chkMostrar.AutoSize = true;
        _chkMostrar.Margin = new Padding(0, 0, 0, 12);
        _chkMostrar.CheckedChanged += (_, _) => _txtPass.UseSystemPasswordChar = !_chkMostrar.Checked;
        layout.Controls.Add(_chkMostrar, 0, 5);

        var btnIngresar = UiTheme.CrearBoton("Iniciar Sesión", UiTheme.Primary, 0, 38);
        btnIngresar.Dock = DockStyle.Fill;
        btnIngresar.Margin = new Padding(0, 0, 0, 12);
        btnIngresar.Click += (_, _) => IntentarLogin();
        layout.Controls.Add(btnIngresar, 0, 6);
        AcceptButton = btnIngresar;

        var sep = new Panel
        {
            Height = 1,
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(226, 232, 240),
            Margin = new Padding(0, 4, 0, 10)
        };
        layout.Controls.Add(sep, 0, 7);

        var lblReg = new Label
        {
            Text = "¿Sos empleado nuevo y aún no tenés cuenta? Registrate como Vendedor:",
            AutoSize = true,
            Font = UiTheme.FontSmall,
            ForeColor = UiTheme.TextMuted,
            Margin = new Padding(0, 0, 0, 6)
        };
        layout.Controls.Add(lblReg, 0, 8);

        var btnRegistrarse = UiTheme.CrearBoton("Registrarse", UiTheme.Success, 0, 38);
        btnRegistrarse.Dock = DockStyle.Fill;
        btnRegistrarse.Click += (_, _) => AbrirRegistro();
        layout.Controls.Add(btnRegistrarse, 0, 9);

        Controls.Add(body);
        Controls.Add(banner);
    }

    private void IntentarLogin()
    {
        try
        {
            _app.AuthService.IniciarSesion(_txtUser.Text, _txtPass.Text);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiTheme.MostrarError(this, ex);
        }
    }

    private void AbrirRegistro()
    {
        try
        {
            using var frm = new FrmRegistro(_app);
            if (frm.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(frm.UsernameCreado))
            {
                _txtUser.Text = frm.UsernameCreado;
                _txtPass.Clear();
                _txtPass.Focus();
            }
        }
        catch (Exception ex)
        {
            UiTheme.MostrarError(this, ex);
        }
    }
}
