using FlowZapas.Application.DTOs;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmCobrarPedido : Form
{
    private readonly CompositionRoot _app;
    private readonly Pedido _pedido;
    private readonly ComboBox _cboTipoPago = new();
    private readonly ComboBox _cboTipoComprobante = new();
    private readonly NumericUpDown _numMonto = new();
    private readonly DataGridView _dgvPagos = new();
    private readonly Label _lblResumen = new();
    private readonly List<PagoInputDto> _pagos = new();

    public FrmCobrarPedido(CompositionRoot app, Pedido pedido)
    {
        _app = app;
        _pedido = pedido;
        SuspendLayout();

        Text = $"Registrar Pago Total – Pedido #{pedido.IdPedido}";
        ClientSize = new Size(760, 540);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        ConstruirUI();
        UiTheme.FinalizarLayoutDpi(this);
        CargarCombos();
    }

    private void ConstruirUI()
    {
        var header = UiTheme.CrearHeaderModulo(
            $"Cobro Total – Pedido #{_pedido.IdPedido}",
            $"Cliente: {_pedido.ClienteNombre} | Total a Cobrar (100% exacto - RN-07): $ {_pedido.TotalPedido:N2}");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = UiTheme.CanvasBg };

        var card = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 4,
            RowCount = 3,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(14, 10, 14, 12)
        };
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        // Fila 0: tipo de comprobante
        var rowComp = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 8) };
        rowComp.Controls.Add(new Label { Text = "Tipo de Comprobante Interno:", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 6, 10, 0) });
        _cboTipoComprobante.Width = 220;
        _cboTipoComprobante.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboTipoComprobante.DataSource = Enum.GetValues(typeof(TipoComprobante));
        rowComp.Controls.Add(_cboTipoComprobante);
        card.SetColumnSpan(rowComp, 4);
        card.Controls.Add(rowComp, 0, 0);

        // Fila 1: etiquetas
        card.Controls.Add(new Label { Text = "Medio de Pago:", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 0, 10, 4) }, 0, 1);
        card.Controls.Add(new Label { Text = "Monto ($):", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 0, 10, 4) }, 1, 1);

        // Fila 2: inputs
        _cboTipoPago.Dock = DockStyle.Fill;
        _cboTipoPago.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboTipoPago.Margin = new Padding(0, 0, 10, 0);
        card.Controls.Add(_cboTipoPago, 0, 2);

        _numMonto.Dock = DockStyle.Fill;
        _numMonto.Maximum = 99999999;
        _numMonto.DecimalPlaces = 2;
        _numMonto.ThousandsSeparator = true;
        _numMonto.Value = Math.Min(_numMonto.Maximum, _pedido.TotalPedido);
        _numMonto.Margin = new Padding(0, 0, 10, 0);
        card.Controls.Add(_numMonto, 1, 2);

        var btnAddPago = UiTheme.CrearBoton("+ Agregar Pago", UiTheme.Primary, 0, 30);
        btnAddPago.Margin = new Padding(0, 0, 8, 0);
        btnAddPago.Click += (_, _) => AgregarPago();
        card.Controls.Add(btnAddPago, 2, 2);

        var btnRestante = UiTheme.CrearBoton("Restante", UiTheme.Secondary, 0, 30);
        btnRestante.Click += (_, _) =>
        {
            var rest = Math.Max(0, _pedido.TotalPedido - _pagos.Sum(p => p.Monto));
            _numMonto.Value = Math.Min(_numMonto.Maximum, rest);
        };
        card.Controls.Add(btnRestante, 3, 2);

        var sep = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.CanvasBg };

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 54, Padding = new Padding(0, 10, 0, 0), BackColor = UiTheme.CanvasBg };
        var btnQuitar = UiTheme.CrearBoton("Quitar Pago", UiTheme.Danger, 0, 36);
        btnQuitar.Dock = DockStyle.Left;
        btnQuitar.Click += (_, _) => QuitarPago();

        var btnConfirmar = UiTheme.CrearBoton("Confirmar Cobro", UiTheme.Success, 0, 36);
        btnConfirmar.Dock = DockStyle.Right;
        btnConfirmar.Click += (_, _) => ConfirmarCobro();

        _lblResumen.Dock = DockStyle.Fill;
        _lblResumen.Font = UiTheme.FontBold;
        _lblResumen.TextAlign = ContentAlignment.MiddleCenter;

        footer.Controls.Add(_lblResumen);
        footer.Controls.Add(btnQuitar);
        footer.Controls.Add(btnConfirmar);

        UiTheme.EstilizarGrid(_dgvPagos);
        _dgvPagos.Dock = DockStyle.Fill;

        body.Controls.Add(_dgvPagos);
        body.Controls.Add(footer);
        body.Controls.Add(sep);
        body.Controls.Add(card);

        Controls.Add(body);
        Controls.Add(header);

        ActualizarResumen();
    }

    private void CargarCombos()
    {
        try
        {
            _cboTipoPago.DataSource = _app.PedidoService.ListarTiposPago();
            _cboTipoPago.DisplayMember = nameof(TipoPago.DescripcionCombo);
            _cboTipoPago.ValueMember = nameof(TipoPago.IdTipoPago);
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void AgregarPago()
    {
        if (_cboTipoPago.SelectedItem is not TipoPago tp) return;
        if (_numMonto.Value <= 0)
        {
            MessageBox.Show(this, "El monto debe ser mayor a cero.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _pagos.Add(new PagoInputDto
        {
            IdTipoPago = tp.IdTipoPago,
            NombreTipoPago = tp.NombrePago,
            Monto = _numMonto.Value,
            RecargoPorcentaje = tp.RecargoPorcentaje
        });

        RefrescarGrilla();
        var rest = Math.Max(0, _pedido.TotalPedido - _pagos.Sum(p => p.Monto));
        _numMonto.Value = Math.Min(_numMonto.Maximum, rest);
    }

    private void QuitarPago()
    {
        if (_dgvPagos.CurrentRow == null) return;
        int idx = _dgvPagos.CurrentRow.Index;
        if (idx >= 0 && idx < _pagos.Count)
        {
            _pagos.RemoveAt(idx);
            RefrescarGrilla();
        }
    }

    private void RefrescarGrilla()
    {
        _dgvPagos.DataSource = null;
        _dgvPagos.DataSource = _pagos.Select(p => new
        {
            MedioPago = p.NombreTipoPago,
            Base = p.Monto,
            TasaPct = p.RecargoPorcentaje,
            ACobrar = p.MontoFinal
        }).ToList();
        if (_dgvPagos.Columns["Base"] != null) _dgvPagos.Columns["Base"]!.DefaultCellStyle.Format = "N2";
        if (_dgvPagos.Columns["TasaPct"] != null)
        {
            _dgvPagos.Columns["TasaPct"]!.HeaderText = "Tasa %";
            _dgvPagos.Columns["TasaPct"]!.DefaultCellStyle.Format = "+0.##'%';-0.##'%';0'%'";
        }
        if (_dgvPagos.Columns["ACobrar"] != null)
        {
            _dgvPagos.Columns["ACobrar"]!.HeaderText = "A Cobrar ($)";
            _dgvPagos.Columns["ACobrar"]!.DefaultCellStyle.Format = "N2";
        }
        ActualizarResumen();
    }

    private void ActualizarResumen()
    {
        var baseCubierta = _pagos.Sum(p => p.Monto);
        var totalFinal = _pagos.Sum(p => p.MontoFinal);
        var dif = _pedido.TotalPedido - baseCubierta;
        _lblResumen.ForeColor = dif == 0 ? UiTheme.Success : UiTheme.Danger;
        _lblResumen.Text = $"Base: $ {baseCubierta:N2} (Falta: $ {dif:N2})  |  A Cobrar: $ {totalFinal:N2}";
    }

    private void ConfirmarCobro()
    {
        try
        {
            var tipoComp = (TipoComprobante)_cboTipoComprobante.SelectedItem!;
            var comp = _app.PedidoService.RegistrarPagoTotal(_pedido.IdPedido, tipoComp, _pagos);
            MessageBox.Show(this,
                $"Pago total registrado con éxito.\nEl Pedido #{_pedido.IdPedido} pasó a estado PAGADO.\nComprobante interno N° {comp.NumeroComprobante} generado y listo para exportar a PDF.",
                "Cobro Completado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }
}
