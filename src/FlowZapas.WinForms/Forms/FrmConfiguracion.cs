using FlowZapas.Application.DTOs;
using FlowZapas.Domain.Entities;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmConfiguracion : Form
{
    private readonly CompositionRoot _app;

    // Tab 1: Medios de Pago, Intereses y Descuentos
    private readonly DataGridView _dgvMedios = new();
    private readonly TextBox _txtNombreMedio = new();
    private readonly NumericUpDown _numRecargo = new();
    private readonly Label _lblEjemplo = new();
    private List<TipoPago> _mediosCache = new();
    private int? _idMedioSeleccionado;

    // Tab 2: Datos del Local (PDF) y Umbral de Stock Bajo
    private readonly TextBox _txtNombreLocal = new();
    private readonly TextBox _txtDireccion = new();
    private readonly TextBox _txtContacto = new();
    private readonly TextBox _txtPiePdf = new();
    private readonly NumericUpDown _numUmbralStock = new();

    public FrmConfiguracion(CompositionRoot app)
    {
        _app = app;
        SuspendLayout();

        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        ConstruirUI();
        UiTheme.FinalizarLayoutDpi(this);
        CargarMedios();
        CargarDatosLocal();
    }

    private void ConstruirUI()
    {
        var header = UiTheme.CrearHeaderModulo(
            "Configuración Comercial (RF-13)",
            "Exclusivo Dueño: tasas de interés con tarjeta, descuentos en efectivo, planes de cuotas, datos del local en PDF y alerta de stock bajo.");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = UiTheme.CanvasBg };
        var tabs = new TabControl { Dock = DockStyle.Fill };

        // ==================== TAB 1: MEDIOS DE PAGO E INTERESES ====================
        var tabPagos = new TabPage("Medios de Pago, Intereses y Cuotas") { BackColor = UiTheme.CanvasBg, Padding = new Padding(10) };

        var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var pnlForm = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(16),
            AutoScroll = true,
            Margin = new Padding(0, 0, 14, 0)
        };

        var tlp = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
        tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void AddCtrl(Control c, int bottom = 8)
        {
            c.Margin = new Padding(0, 0, 0, bottom);
            tlp.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlp.Controls.Add(c);
        }

        AddCtrl(new Label { Text = "Medio de Pago / Plan de Cuotas", Font = UiTheme.FontSubtitle, ForeColor = UiTheme.TextDark, AutoSize = true }, 10);

        AddCtrl(new Label { Text = "Nombre (ej: Crédito 3 cuotas, Efectivo):", AutoSize = true, Font = UiTheme.FontBold }, 3);
        _txtNombreMedio.Dock = DockStyle.Fill;
        _txtNombreMedio.PlaceholderText = "Ej: Tarjeta de Crédito (3 cuotas)";
        AddCtrl(_txtNombreMedio, 10);

        AddCtrl(new Label { Text = "Recargo (+) o Descuento (-) en %:", AutoSize = true, Font = UiTheme.FontBold }, 3);
        _numRecargo.Dock = DockStyle.Fill;
        _numRecargo.Minimum = -90;
        _numRecargo.Maximum = 300;
        _numRecargo.DecimalPlaces = 2;
        _numRecargo.ValueChanged += (_, _) => ActualizarEjemplo();
        AddCtrl(_numRecargo, 6);

        _lblEjemplo.AutoSize = true;
        _lblEjemplo.Font = UiTheme.FontSmall;
        _lblEjemplo.ForeColor = UiTheme.Primary;
        _lblEjemplo.MaximumSize = new Size(315, 0);
        AddCtrl(_lblEjemplo, 12);

        var flowBtns = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        var btnGuardarMedio = UiTheme.CrearBoton("Guardar Medio", UiTheme.Primary, 0, 34);
        btnGuardarMedio.Margin = new Padding(0, 0, 8, 6);
        btnGuardarMedio.Click += (_, _) => GuardarMedio();
        flowBtns.Controls.Add(btnGuardarMedio);

        var btnNuevoMedio = UiTheme.CrearBoton("Nuevo / Limpiar", UiTheme.Secondary, 0, 34);
        btnNuevoMedio.Margin = new Padding(0, 0, 0, 6);
        btnNuevoMedio.Click += (_, _) => LimpiarMedio();
        flowBtns.Controls.Add(btnNuevoMedio);
        AddCtrl(flowBtns, 6);

        var btnBorrarMedio = UiTheme.CrearBoton("Borrar Medio (Sin Movimientos)", UiTheme.Danger, 0, 34);
        btnBorrarMedio.Dock = DockStyle.Fill;
        btnBorrarMedio.Click += (_, _) => BorrarMedio();
        AddCtrl(btnBorrarMedio, 12);

        AddCtrl(new Label
        {
            Text = "Cómo funciona:\n• Positivo (+15): suma 15% de interés automático al cobrar.\n• Negativo (-10): aplica 10% de descuento automático.\n• Cero (0): mantiene el precio de lista sin cambios.",
            Font = UiTheme.FontSmall,
            ForeColor = UiTheme.TextMuted,
            AutoSize = true,
            MaximumSize = new Size(315, 0)
        }, 4);

        pnlForm.Controls.Add(tlp);

        var pnlGrid = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.CardBg, Padding = new Padding(12) };
        UiTheme.EstilizarGrid(_dgvMedios);
        _dgvMedios.Dock = DockStyle.Fill;
        _dgvMedios.SelectionChanged += (_, _) => SeleccionarMedio();
        pnlGrid.Controls.Add(_dgvMedios);

        split.Controls.Add(pnlForm, 0, 0);
        split.Controls.Add(pnlGrid, 1, 0);
        tabPagos.Controls.Add(split);
        tabs.TabPages.Add(tabPagos);

        // ==================== TAB 2: DATOS DEL LOCAL (PDF) Y STOCK BAJO ====================
        var tabLocal = new TabPage("Datos del Local (PDF) y Alerta de Stock") { BackColor = UiTheme.CanvasBg, Padding = new Padding(14) };

        var cardLocal = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(22)
        };

        var tlpLoc = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2
        };
        tlpLoc.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
        tlpLoc.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void AddRowLoc(string lbl, Control ctrl, int bottom = 10)
        {
            tlpLoc.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            int r = tlpLoc.RowStyles.Count - 1;
            tlpLoc.Controls.Add(new Label
            {
                Text = lbl,
                AutoSize = true,
                Font = UiTheme.FontBold,
                ForeColor = UiTheme.TextDark,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 6, 12, bottom)
            }, 0, r);
            ctrl.Dock = DockStyle.Fill;
            ctrl.Margin = new Padding(0, 3, 0, bottom);
            tlpLoc.Controls.Add(ctrl, 1, r);
        }

        _txtNombreLocal.PlaceholderText = "Ej: FLOW ZAPAS";
        _txtDireccion.PlaceholderText = "Ej: San Martín 450, San Miguel de Tucumán";
        _txtContacto.PlaceholderText = "Ej: WhatsApp 381-5551234 | IG: @flowzapas";
        _txtPiePdf.PlaceholderText = "Ej: Cambios dentro de los 15 días presentando este comprobante.";
        _numUmbralStock.Minimum = 0;
        _numUmbralStock.Maximum = 500;
        _numUmbralStock.Width = 120;

        AddRowLoc("Nombre Comercial del Local:", _txtNombreLocal);
        AddRowLoc("Dirección (pie de PDF):", _txtDireccion);
        AddRowLoc("Teléfono / Instagram (PDF):", _txtContacto);
        AddRowLoc("Leyenda al pie del Comprobante:", _txtPiePdf);
        AddRowLoc("Umbral Alerta de Stock Bajo (<=):", _numUmbralStock, 16);

        var btnGuardarLocal = UiTheme.CrearBoton("Guardar Configuración del Local", UiTheme.Success, 0, 38);
        btnGuardarLocal.Margin = new Padding(0, 8, 0, 0);
        btnGuardarLocal.Click += (_, _) => GuardarDatosLocal();
        tlpLoc.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tlpLoc.Controls.Add(btnGuardarLocal, 1, tlpLoc.RowStyles.Count - 1);

        cardLocal.Controls.Add(tlpLoc);
        tabLocal.Controls.Add(cardLocal);
        tabs.TabPages.Add(tabLocal);

        body.Controls.Add(tabs);
        Controls.Add(body);
        Controls.Add(header);

        ActualizarEjemplo();
    }

    private void ActualizarEjemplo()
    {
        decimal pct = _numRecargo.Value;
        decimal baseEjemplo = 100000m;
        decimal final = Math.Round(baseEjemplo * (1m + pct / 100m), 2);
        if (pct > 0)
            _lblEjemplo.Text = $"Ejemplo: sobre $100.000 se cobrarán $ {final:N2} (+{pct:0.##}% interés).";
        else if (pct < 0)
            _lblEjemplo.Text = $"Ejemplo: sobre $100.000 se cobrarán $ {final:N2} ({pct:0.##}% descuento).";
        else
            _lblEjemplo.Text = "Ejemplo: sobre $100.000 se cobrarán exactamente $ 100.000,00 (0%).";
    }

    private void CargarMedios()
    {
        try
        {
            _mediosCache = _app.ConfiguracionService.ListarMediosPago();
            _dgvMedios.DataSource = _mediosCache.Select(m => new
            {
                ID = m.IdTipoPago,
                MedioPago = m.NombrePago,
                Porcentaje = m.RecargoPorcentaje,
                Tipo = m.RecargoPorcentaje > 0 ? "Interés / Recargo" : (m.RecargoPorcentaje < 0 ? "Descuento" : "Sin ajuste")
            }).ToList();

            if (_dgvMedios.Columns["MedioPago"] != null) _dgvMedios.Columns["MedioPago"]!.HeaderText = "Medio de Pago / Plan";
            if (_dgvMedios.Columns["Porcentaje"] != null)
            {
                _dgvMedios.Columns["Porcentaje"]!.HeaderText = "Tasa %";
                _dgvMedios.Columns["Porcentaje"]!.DefaultCellStyle.Format = "+0.00'%';-0.00'%';0.00'%'";
            }
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void SeleccionarMedio()
    {
        if (_dgvMedios.CurrentRow == null) return;
        _idMedioSeleccionado = Convert.ToInt32(_dgvMedios.CurrentRow.Cells["ID"].Value);
        var m = _mediosCache.FirstOrDefault(x => x.IdTipoPago == _idMedioSeleccionado);
        if (m == null) return;

        _txtNombreMedio.Text = m.NombrePago;
        _numRecargo.Value = Math.Min(_numRecargo.Maximum, Math.Max(_numRecargo.Minimum, m.RecargoPorcentaje));
        ActualizarEjemplo();
    }

    private void LimpiarMedio()
    {
        _idMedioSeleccionado = null;
        _txtNombreMedio.Clear();
        _numRecargo.Value = 0;
        _dgvMedios.ClearSelection();
        _txtNombreMedio.Focus();
        ActualizarEjemplo();
    }

    private void GuardarMedio()
    {
        try
        {
            if (_idMedioSeleccionado == null)
            {
                _app.ConfiguracionService.CrearMedioPago(_txtNombreMedio.Text, _numRecargo.Value);
                MessageBox.Show(this, "Medio de pago creado correctamente.", "Guardado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                _app.ConfiguracionService.ActualizarMedioPago(_idMedioSeleccionado.Value, _txtNombreMedio.Text, _numRecargo.Value);
                MessageBox.Show(this, "Medio de pago y tasa actualizados. Ya aplica automáticamente en VENTA Rápida y Cobros.",
                    "Actualizado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            CargarMedios();
            LimpiarMedio();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void BorrarMedio()
    {
        if (_idMedioSeleccionado == null) return;
        if (MessageBox.Show(this, "¿Borrar este medio de pago? Solo se permite si nunca fue usado en cobros ni devoluciones.",
                "Borrar Medio de Pago", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            _app.ConfiguracionService.EliminarMedioPagoSinMovimientos(_idMedioSeleccionado.Value);
            CargarMedios();
            LimpiarMedio();
            MessageBox.Show(this, "Medio de pago eliminado.", "Eliminado", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void CargarDatosLocal()
    {
        var s = _app.ConfiguracionService.ObtenerDatosLocal();
        _txtNombreLocal.Text = s.NombreLocal;
        _txtDireccion.Text = s.Direccion;
        _txtContacto.Text = s.TelefonoContacto;
        _txtPiePdf.Text = s.PieComprobante;
        _numUmbralStock.Value = Math.Min(_numUmbralStock.Maximum, Math.Max(_numUmbralStock.Minimum, s.UmbralStockBajo));
    }

    private void GuardarDatosLocal()
    {
        try
        {
            _app.ConfiguracionService.GuardarDatosLocal(new LocalSettingsDto
            {
                NombreLocal = _txtNombreLocal.Text,
                Direccion = _txtDireccion.Text,
                TelefonoContacto = _txtContacto.Text,
                PieComprobante = _txtPiePdf.Text,
                UmbralStockBajo = (int)_numUmbralStock.Value
            });
            MessageBox.Show(this, "Configuración del local guardada.\nLos próximos comprobantes PDF y las alertas de stock bajo ya usarán estos valores.",
                "Configuración Guardada", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }
}
