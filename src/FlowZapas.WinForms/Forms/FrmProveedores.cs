using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmProveedores : Form
{
    private readonly CompositionRoot _app;
    private readonly DataGridView _dgv = new();
    private readonly TextBox _txtBuscar = new();
    private readonly TextBox _txtRazon = new();
    private readonly TextBox _txtCuit = new();
    private readonly TextBox _txtTel = new();

    private readonly TextBox _txtCalle = new();
    private readonly TextBox _txtNumero = new();
    private readonly TextBox _txtPisoDepto = new();
    private readonly TextBox _txtBarrio = new();
    private readonly TextBox _txtLocalidad = new();
    private readonly TextBox _txtProvincia = new();
    private readonly TextBox _txtCp = new();

    private List<Proveedor> _cache = new();
    private int? _idSeleccionado;

    public FrmProveedores(CompositionRoot app)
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
            "Gestión de Proveedores (RF-04)",
            "Dueño / Encargado: alta, validación de CUIT (módulo 11) y teléfono, domicilio unificado (DOMICILIO), fecha de alta y baja lógica.");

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

        AddCtrl(new Label { Text = "Datos del Proveedor", Font = UiTheme.FontSubtitle, ForeColor = UiTheme.Primary, AutoSize = true }, 8);

        void AddField(string lbl, TextBox tb, string ph = "")
        {
            AddCtrl(new Label { Text = lbl, AutoSize = true, Font = UiTheme.FontBold }, 2);
            tb.Dock = DockStyle.Fill;
            tb.PlaceholderText = ph;
            AddCtrl(tb, 6);
        }

        AddField("Razón Social (*):", _txtRazon);
        AddField("CUIT válido ARCA/AFIP (*):", _txtCuit, "Ej: 30-71234567-1");
        AddField("Teléfono (7-15 dígitos):", _txtTel, "Ej: 381-4221100");

        AddCtrl(new Label { Text = "Domicilio (Tabla DOMICILIO)", Font = UiTheme.FontSubtitle, ForeColor = UiTheme.Primary, AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 6);
        AddField("Calle:", _txtCalle, "Ej: Av. Colón");
        AddField("Número:", _txtNumero, "Ej: 845");
        AddField("Piso / Local:", _txtPisoDepto, "Opcional");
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
        _txtBuscar.PlaceholderText = "Buscar por razón social, CUIT o calle...";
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
            _cache = _app.ProveedorService.Listar(false, _txtBuscar.Text);
            _dgv.DataSource = _cache.Select(p => new
            {
                ID = p.IdProveedor,
                p.RazonSocial,
                p.Cuit,
                p.Telefono,
                Domicilio = p.DomicilioTexto,
                FechaAlta = p.FechaAlta.ToString("dd/MM/yyyy"),
                Responsable = p.UserRespNombre ?? "—",
                Estado = p.Activo ? "ACTIVO" : "INACTIVO"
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
            var p = _cache.FirstOrDefault(x => x.IdProveedor == _idSeleccionado);
            if (p == null) return;

            _txtRazon.Text = p.RazonSocial;
            _txtCuit.Text = p.Cuit;
            _txtTel.Text = p.Telefono ?? "";

            _txtCalle.Text = p.Domicilio?.Calle ?? "";
            _txtNumero.Text = p.Domicilio?.Numero ?? "";
            _txtPisoDepto.Text = p.Domicilio?.PisoDepto ?? "";
            _txtBarrio.Text = p.Domicilio?.Barrio ?? "";
            _txtLocalidad.Text = p.Domicilio?.Localidad ?? "";
            _txtProvincia.Text = p.Domicilio?.Provincia ?? "";
            _txtCp.Text = p.Domicilio?.CodigoPostal ?? "";
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void Limpiar()
    {
        try
        {
            _idSeleccionado = null;
            _txtRazon.Clear();
            _txtCuit.Clear();
            _txtTel.Clear();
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
        TipoPersona = TipoPersonaDomicilio.PROVEEDOR
    };

    private void Guardar()
    {
        try
        {
            var dom = ConstruirDomicilio();
            if (_idSeleccionado == null)
                _app.ProveedorService.Crear(_txtRazon.Text, _txtCuit.Text, _txtTel.Text, dom);
            else
                _app.ProveedorService.Actualizar(_idSeleccionado.Value, _txtRazon.Text, _txtCuit.Text, _txtTel.Text, dom);

            CargarDatos();
            Limpiar();
            MessageBox.Show(this, "Proveedor y domicilio guardados correctamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void CambiarEstado()
    {
        try
        {
            if (_idSeleccionado == null || _dgv.CurrentRow == null) return;
            bool activo = Convert.ToString(_dgv.CurrentRow.Cells["Estado"].Value) == "ACTIVO";
            _app.ProveedorService.CambiarEstadoActivo(_idSeleccionado.Value, !activo);
            CargarDatos();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }
}
