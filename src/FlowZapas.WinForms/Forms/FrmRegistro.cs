using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmRegistro : Form
{
    private readonly CompositionRoot _app;

    private readonly TextBox _txtNombre = new();
    private readonly TextBox _txtDniCuit = new();
    private readonly TextBox _txtTelefono = new();
    private readonly TextBox _txtEmail = new();
    private readonly TextBox _txtUsername = new();
    private readonly TextBox _txtPass = new();
    private readonly TextBox _txtPassConf = new();

    private readonly TextBox _txtCalle = new();
    private readonly TextBox _txtNumero = new();
    private readonly TextBox _txtPisoDepto = new();
    private readonly TextBox _txtBarrio = new();
    private readonly TextBox _txtLocalidad = new();
    private readonly TextBox _txtProvincia = new();
    private readonly TextBox _txtCp = new();

    public string? UsernameCreado { get; private set; }

    public FrmRegistro(CompositionRoot app)
    {
        _app = app;
        SuspendLayout();

        Text = "Flow Zapas – Registro de Nuevo Empleado";
        ClientSize = new Size(760, 560);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        ConstruirUI();
        UiTheme.FinalizarLayoutDpi(this);
    }

    private void ConstruirUI()
    {
        var header = UiTheme.CrearHeaderModulo(
            "Registro de Cuenta de Empleado",
            "Complete sus datos personales, credenciales y domicilio. La cuenta se crea con rol VENDEDOR (el Dueño puede ascenderla luego).");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = UiTheme.CanvasBg };

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Columna Izquierda: Datos personales y credenciales
        var cardLeft = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(16),
            AutoScroll = true,
            Margin = new Padding(0, 0, 12, 0)
        };
        var tlpL = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
        tlpL.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void AddL(string lbl, TextBox tb, string ph = "", bool pass = false)
        {
            tlpL.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpL.Controls.Add(new Label { Text = lbl, AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 0, 0, 2) });
            tb.Dock = DockStyle.Fill;
            tb.PlaceholderText = ph;
            tb.UseSystemPasswordChar = pass;
            tb.Margin = new Padding(0, 0, 0, 8);
            tlpL.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpL.Controls.Add(tb);
        }

        tlpL.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tlpL.Controls.Add(new Label { Text = "Datos Personales y Cuenta", Font = UiTheme.FontSubtitle, ForeColor = UiTheme.Primary, AutoSize = true, Margin = new Padding(0, 0, 0, 10) });

        AddL("Nombre completo (*):", _txtNombre, "Ej: Juan Pérez");
        AddL("DNI o CUIT (*):", _txtDniCuit, "Ej: 39123456 o 20-39123456-4");
        AddL("Teléfono (*):", _txtTelefono, "Ej: 381-5551234");
        AddL("Email (opcional):", _txtEmail, "Ej: juan@mail.com");
        AddL("Usuario de acceso (*):", _txtUsername, "Sin espacios (mín. 3 caracteres)");
        AddL("Contraseña (*):", _txtPass, "Mínimo 6 caracteres", pass: true);
        AddL("Confirmar contraseña (*):", _txtPassConf, "Repita la contraseña", pass: true);
        cardLeft.Controls.Add(tlpL);

        // Columna Derecha: Domicilio (DOMICILIO - tipo_persona = EMPLEADO)
        var cardRight = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(16),
            AutoScroll = true
        };
        var tlpR = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
        tlpR.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void AddR(string lbl, TextBox tb, string ph = "")
        {
            tlpR.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpR.Controls.Add(new Label { Text = lbl, AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 0, 0, 2) });
            tb.Dock = DockStyle.Fill;
            tb.PlaceholderText = ph;
            tb.Margin = new Padding(0, 0, 0, 8);
            tlpR.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpR.Controls.Add(tb);
        }

        tlpR.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tlpR.Controls.Add(new Label { Text = "Domicilio del Empleado", Font = UiTheme.FontSubtitle, ForeColor = UiTheme.Primary, AutoSize = true, Margin = new Padding(0, 0, 0, 10) });

        _txtLocalidad.Text = "San Miguel de Tucumán";
        _txtProvincia.Text = "Tucumán";

        AddR("Calle (*):", _txtCalle, "Ej: San Martín");
        AddR("Número (*):", _txtNumero, "Ej: 450 o S/N");
        AddR("Piso / Depto (opcional):", _txtPisoDepto, "Ej: 2° B");
        AddR("Barrio (opcional):", _txtBarrio, "Ej: Centro");
        AddR("Localidad (*):", _txtLocalidad, "Ej: San Miguel de Tucumán");
        AddR("Provincia (*):", _txtProvincia, "Ej: Tucumán");
        AddR("Código Postal (opcional):", _txtCp, "Ej: 4000");
        cardRight.Controls.Add(tlpR);

        grid.Controls.Add(cardLeft, 0, 0);
        grid.Controls.Add(cardRight, 1, 0);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(0, 10, 0, 0), BackColor = UiTheme.CanvasBg };
        var btnCancelar = UiTheme.CrearBoton("Cancelar", UiTheme.Secondary, 0, 36);
        btnCancelar.Dock = DockStyle.Left;
        btnCancelar.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        var btnCrear = UiTheme.CrearBoton("Crear Cuenta", UiTheme.Success, 0, 36);
        btnCrear.Dock = DockStyle.Right;
        btnCrear.Click += (_, _) => Registrar();

        footer.Controls.Add(btnCancelar);
        footer.Controls.Add(btnCrear);

        body.Controls.Add(grid);
        body.Controls.Add(footer);

        Controls.Add(body);
        Controls.Add(header);

        AcceptButton = btnCrear;
        CancelButton = btnCancelar;
    }

    private void Registrar()
    {
        try
        {
            var dom = new Domicilio
            {
                Calle = _txtCalle.Text,
                Numero = _txtNumero.Text,
                PisoDepto = _txtPisoDepto.Text,
                Barrio = _txtBarrio.Text,
                Localidad = _txtLocalidad.Text,
                Provincia = _txtProvincia.Text,
                CodigoPostal = _txtCp.Text,
                TipoPersona = TipoPersonaDomicilio.EMPLEADO
            };

            _app.AuthService.RegistrarEmpleado(
                _txtNombre.Text,
                _txtDniCuit.Text,
                _txtTelefono.Text,
                _txtEmail.Text,
                _txtUsername.Text,
                _txtPass.Text,
                _txtPassConf.Text,
                dom);

            UsernameCreado = _txtUsername.Text.Trim();
            MessageBox.Show(this,
                $"¡Cuenta creada con éxito!\nYa podés iniciar sesión con el usuario '{UsernameCreado}' (Rol: VENDEDOR).",
                "Registro Exitoso", MessageBoxButtons.OK, MessageBoxIcon.Information);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiTheme.MostrarError(this, ex);
        }
    }
}
