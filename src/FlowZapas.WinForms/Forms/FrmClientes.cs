using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmClientes : Form
{
    private readonly CompositionRoot _app;
    private readonly DataGridView _dgv = new();
    private readonly TextBox _txtBuscar = new();
    private readonly TextBox _txtNombre = new();
    private readonly TextBox _txtApellido = new();
    private readonly TextBox _txtDni = new();
    private readonly TextBox _txtTel = new();
    private readonly TextBox _txtEmail = new();

    private readonly TextBox _txtCalle = new();
    private readonly TextBox _txtNumero = new();
    private readonly TextBox _txtPisoDepto = new();
    private readonly TextBox _txtBarrio = new();
    private readonly TextBox _txtLocalidad = new();
    private readonly TextBox _txtProvincia = new();
    private readonly TextBox _txtCp = new();

    private List<Cliente> _cache = new();
    private int? _idSeleccionado;

    public FrmClientes(CompositionRoot app)
    {
        _app = app;
        SuspendLayout();

        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        ConstruirUI();
        UiTheme.FinalizarLayoutDpi(this);
        CargarDatos();
    }

    private void ConstruirUI()
    {
        var header = UiTheme.CrearHeaderModulo(
            "Gestión de Clientes (RF-06)",
            "Alta, modificación, domicilio normalizado (tabla DOMICILIO), validación de DNI/CUIT y teléfono, fecha de alta y baja lógica.");

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(16)
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 355));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var panelForm = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(14),
            AutoScroll = true,
            Margin = new Padding(0, 0, 14, 0)
        };

        var tlp = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
        tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void AddCtrl(Control c, int bottom = 6)
        {
            c.Margin = new Padding(0, 0, 0, bottom);
            tlp.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlp.Controls.Add(c);
        }

        AddCtrl(new Label { Text = "Datos del Cliente", Font = UiTheme.FontSubtitle, ForeColor = UiTheme.Primary, AutoSize = true }, 8);

        void AddField(string lbl, TextBox tb, string ph = "")
        {
            AddCtrl(new Label { Text = lbl, AutoSize = true, Font = UiTheme.FontBold }, 2);
            tb.Dock = DockStyle.Fill;
            tb.PlaceholderText = ph;
            AddCtrl(tb, 6);
        }

        AddField("Nombre (*):", _txtNombre);
        AddField("Apellido (*):", _txtApellido);
        AddField("DNI (7-8 díg.) o CUIT válido (*):", _txtDni, "Ej: 35123456 o 20-40111222-8");
        AddField("Teléfono (7-15 dígitos):", _txtTel, "Ej: 381-5551234");
        AddField("Email:", _txtEmail, "Ej: cliente@mail.com");

        AddCtrl(new Label { Text = "Domicilio (Tabla DOMICILIO)", Font = UiTheme.FontSubtitle, ForeColor = UiTheme.Primary, AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 6);
        AddField("Calle:", _txtCalle, "Ej: San Martín");
        AddField("Número:", _txtNumero, "Ej: 450 o S/N");
        AddField("Piso / Depto:", _txtPisoDepto, "Opcional");
        AddField("Barrio:", _txtBarrio, "Opcional");
        AddField("Localidad:", _txtLocalidad, "Ej: San Miguel de Tucumán");
        AddField("Provincia:", _txtProvincia, "Ej: Tucumán");
        AddField("Código Postal:", _txtCp, "Ej: 4000");

        var rowBtns = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        var btnGuardar = UiTheme.CrearBoton("Guardar", UiTheme.Primary, 0, 34);
        btnGuardar.Margin = new Padding(0, 4, 8, 6);
        btnGuardar.Click += (_, _) => Guardar();
        rowBtns.Controls.Add(btnGuardar);

        var btnNuevo = UiTheme.CrearBoton("Nuevo / Limpiar", UiTheme.Secondary, 0, 34);
        btnNuevo.Margin = new Padding(0, 4, 0, 6);
        btnNuevo.Click += (_, _) => Limpiar();
        rowBtns.Controls.Add(btnNuevo);
        AddCtrl(rowBtns, 6);

        var btnEstado = UiTheme.CrearBoton("Activar / Baja Lógica", UiTheme.Warning, 0, 34);
        btnEstado.Dock = DockStyle.Fill;
        btnEstado.Click += (_, _) => CambiarEstado();
        AddCtrl(btnEstado, 4);

        panelForm.Controls.Add(tlp);

        var panelGrid = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.CardBg, Padding = new Padding(12) };
        var topBar = new Panel { Dock = DockStyle.Top, Height = 38, Padding = new Padding(0, 0, 0, 8) };
        _txtBuscar.PlaceholderText = "Buscar por nombre, apellido, DNI/CUIT o calle...";
        _txtBuscar.Dock = DockStyle.Left;
        _txtBuscar.Width = 360;
        _txtBuscar.TextChanged += (_, _) => CargarDatos();
        topBar.Controls.Add(_txtBuscar);

        UiTheme.EstilizarGrid(_dgv);
        _dgv.Dock = DockStyle.Fill;
        _dgv.SelectionChanged += (_, _) => SeleccionarFila();

        panelGrid.Controls.Add(_dgv);
        panelGrid.Controls.Add(topBar);

        body.Controls.Add(panelForm, 0, 0);
        body.Controls.Add(panelGrid, 1, 0);

        Controls.Add(body);
        Controls.Add(header);
    }

    private void CargarDatos()
    {
        try
        {
            _cache = _app.ClienteService.Listar(false, _txtBuscar.Text);
            _dgv.DataSource = _cache.Select(c => new
            {
                ID = c.IdCliente,
                c.Apellido,
                c.Nombre,
                DniCuit = c.DniCuit,
                c.Telefono,
                Domicilio = c.DomicilioTexto,
                FechaAlta = c.FechaAlta.ToString("dd/MM/yyyy"),
                Responsable = c.UserRespNombre ?? "—",
                Estado = c.Activo ? "ACTIVO" : "INACTIVO"
            }).ToList();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void SeleccionarFila()
    {
        try
        {
            if (_dgv.CurrentRow == null) return;
            _idSeleccionado = Convert.ToInt32(_dgv.CurrentRow.Cells["ID"].Value);
            var c = _cache.FirstOrDefault(x => x.IdCliente == _idSeleccionado);
            if (c == null) return;

            _txtNombre.Text = c.Nombre;
            _txtApellido.Text = c.Apellido;
            _txtDni.Text = c.DniCuit;
            _txtTel.Text = c.Telefono ?? "";
            _txtEmail.Text = c.Email ?? "";

            _txtCalle.Text = c.Domicilio?.Calle ?? "";
            _txtNumero.Text = c.Domicilio?.Numero ?? "";
            _txtPisoDepto.Text = c.Domicilio?.PisoDepto ?? "";
            _txtBarrio.Text = c.Domicilio?.Barrio ?? "";
            _txtLocalidad.Text = c.Domicilio?.Localidad ?? "";
            _txtProvincia.Text = c.Domicilio?.Provincia ?? "";
            _txtCp.Text = c.Domicilio?.CodigoPostal ?? "";
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void Limpiar()
    {
        try
        {
            _idSeleccionado = null;
            _txtNombre.Clear();
            _txtApellido.Clear();
            _txtDni.Clear();
            _txtTel.Clear();
            _txtEmail.Clear();
            _txtCalle.Clear();
            _txtNumero.Clear();
            _txtPisoDepto.Clear();
            _txtBarrio.Clear();
            _txtLocalidad.Clear();
            _txtProvincia.Clear();
            _txtCp.Clear();
            _dgv.ClearSelection();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private Domicilio ConstruirDomicilio() => new()
    {
        Calle = _txtCalle.Text,
        Numero = _txtNumero.Text,
        PisoDepto = _txtPisoDepto.Text,
        Barrio = _txtBarrio.Text,
        Localidad = _txtLocalidad.Text,
        Provincia = _txtProvincia.Text,
        CodigoPostal = _txtCp.Text,
        TipoPersona = TipoPersonaDomicilio.CLIENTE
    };

    private void Guardar()
    {
        try
        {
            var dom = ConstruirDomicilio();
            if (_idSeleccionado == null)
                _app.ClienteService.Crear(_txtNombre.Text, _txtApellido.Text, _txtDni.Text, _txtTel.Text, _txtEmail.Text, dom);
            else
                _app.ClienteService.Actualizar(_idSeleccionado.Value, _txtNombre.Text, _txtApellido.Text, _txtDni.Text, _txtTel.Text, _txtEmail.Text, dom);

            CargarDatos();
            Limpiar();
            MessageBox.Show(this, "Cliente y domicilio guardados correctamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void CambiarEstado()
    {
        try
        {
            if (_idSeleccionado == null || _dgv.CurrentRow == null) return;
            bool activo = Convert.ToString(_dgv.CurrentRow.Cells["Estado"].Value) == "ACTIVO";
            _app.ClienteService.CambiarEstadoActivo(_idSeleccionado.Value, !activo);
            CargarDatos();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }
}
