using System.Diagnostics;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.Domain.Security;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmPedidos : Form
{
    private readonly CompositionRoot _app;
    private readonly ComboBox _cboEstado = new();
    private readonly TextBox _txtBuscar = new();
    private readonly CheckBox _chkFiltrarFecha = new();
    private readonly DateTimePicker _dtpDesde = new();
    private readonly DateTimePicker _dtpHasta = new();
    private readonly Label _lblResumenFiltro = new();
    private readonly DataGridView _dgvPedidos = new();
    private readonly DataGridView _dgvDetalles = new();
    private readonly DataGridView _dgvPagos = new();
    private List<Pedido> _cache = new();

    private class FilaPedidoGrid
    {
        public int IdPedido { get; set; }
        public DateTime FechaOrden { get; set; }
        public string FechaHora { get; set; } = string.Empty;
        public string Cliente { get; set; } = string.Empty;
        public string DniCuit { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public string Comprobante { get; set; } = string.Empty;
        public string Vendedor { get; set; } = string.Empty;
        public string Responsable { get; set; } = string.Empty;
    }

    public FrmPedidos(CompositionRoot app)
    {
        _app = app;
        SuspendLayout();

        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        ConstruirUI();
        UiTheme.FinalizarLayoutDpi(this);
        CargarPedidos();
    }

    private void ConstruirUI()
    {
        var header = UiTheme.CrearHeaderModulo(
            "Pedidos y Ventas",
            "Historial y gestión de pedidos: BORRADOR -> CONFIRMADO (descuenta stock, admite negativo) -> PAGADO (cobro 100% + PDF) / CANCELADO.");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = UiTheme.CanvasBg };

        var toolbar = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(12, 10, 12, 10)
        };

        _lblResumenFiltro.Dock = DockStyle.Top;
        _lblResumenFiltro.AutoSize = true;
        _lblResumenFiltro.Font = UiTheme.FontBold;
        _lblResumenFiltro.ForeColor = UiTheme.SidebarBg;
        _lblResumenFiltro.Padding = new Padding(0, 6, 0, 0);

        var rowActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = new Padding(0, 8, 0, 0)
        };

        void AddAction(string txt, Color color, Action handler, bool visible = true)
        {
            if (!visible) return;
            var b = UiTheme.CrearBoton(txt, color, 0, 34);
            b.Margin = new Padding(0, 0, 8, 6);
            b.Click += (_, _) => handler();
            rowActions.Controls.Add(b);
        }

        AddAction("+ Nuevo Borrador", UiTheme.Primary, NuevoBorrador);
        AddAction("Editar Borrador", UiTheme.Secondary, EditarBorrador);
        AddAction("Confirmar (Stock)", UiTheme.Warning, ConfirmarPedido);
        AddAction("Cobrar Total (100%)", UiTheme.Success, CobrarPedido);
        AddAction("Exportar Comprobante PDF", UiTheme.SidebarBg, ExportarComprobantePdf);
        AddAction("Anular / Devolver Pedido", UiTheme.Danger, CancelarPedido);
        AddAction("Borrar Cancelado", Color.FromArgb(127, 29, 29), BorrarCancelado,
            visible: _app.Sesion.TienePermiso(Permisos.PedidoCancelarConPago));

        var rowFilters = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true
        };

        rowFilters.Controls.Add(new Label { Text = "Estado:", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 7, 6, 0) });

        _cboEstado.Width = 135;
        _cboEstado.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboEstado.Items.AddRange(new object[] { "TODOS", "BORRADOR", "CONFIRMADO", "PAGADO", "CANCELADO" });
        _cboEstado.SelectedIndex = 0;
        _cboEstado.Margin = new Padding(0, 3, 12, 4);
        _cboEstado.SelectedIndexChanged += (_, _) => CargarPedidos();
        rowFilters.Controls.Add(_cboEstado);

        _txtBuscar.PlaceholderText = "Buscar N°, cliente, DNI o vendedor...";
        _txtBuscar.Width = 235;
        _txtBuscar.Margin = new Padding(0, 3, 12, 4);
        _txtBuscar.TextChanged += (_, _) => CargarPedidos();
        rowFilters.Controls.Add(_txtBuscar);

        _chkFiltrarFecha.Text = "Filtrar fecha:";
        _chkFiltrarFecha.AutoSize = true;
        _chkFiltrarFecha.Font = UiTheme.FontBold;
        _chkFiltrarFecha.Margin = new Padding(0, 6, 6, 4);
        _chkFiltrarFecha.CheckedChanged += (_, _) =>
        {
            _dtpDesde.Enabled = _dtpHasta.Enabled = _chkFiltrarFecha.Checked;
            CargarPedidos();
        };
        rowFilters.Controls.Add(_chkFiltrarFecha);

        _dtpDesde.Width = 115;
        _dtpDesde.Format = DateTimePickerFormat.Short;
        _dtpDesde.Value = DateTime.Today.AddMonths(-1);
        _dtpDesde.Enabled = false;
        _dtpDesde.Margin = new Padding(0, 3, 6, 4);
        _dtpDesde.ValueChanged += (_, _) => { if (_chkFiltrarFecha.Checked) CargarPedidos(); };
        rowFilters.Controls.Add(_dtpDesde);

        rowFilters.Controls.Add(new Label { Text = "a", AutoSize = true, Margin = new Padding(0, 7, 6, 0) });

        _dtpHasta.Width = 115;
        _dtpHasta.Format = DateTimePickerFormat.Short;
        _dtpHasta.Value = DateTime.Today;
        _dtpHasta.Enabled = false;
        _dtpHasta.Margin = new Padding(0, 3, 10, 4);
        _dtpHasta.ValueChanged += (_, _) => { if (_chkFiltrarFecha.Checked) CargarPedidos(); };
        rowFilters.Controls.Add(_dtpHasta);

        var btnRefrescar = UiTheme.CrearBoton("Actualizar", UiTheme.Secondary, 0, 30);
        btnRefrescar.Margin = new Padding(0, 1, 0, 4);
        btnRefrescar.Click += (_, _) => CargarPedidos();
        rowFilters.Controls.Add(btnRefrescar);

        toolbar.Controls.Add(_lblResumenFiltro);
        toolbar.Controls.Add(rowActions);
        toolbar.Controls.Add(rowFilters);

        var sep = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.CanvasBg };

        var splitMain = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 240
        };

        UiTheme.EstilizarGrid(_dgvPedidos);
        _dgvPedidos.Dock = DockStyle.Fill;
        _dgvPedidos.SelectionChanged += (_, _) => CargarDetallesYPagos();
        splitMain.Panel1.Controls.Add(_dgvPedidos);

        var splitBottom = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 560
        };
        splitMain.Panel2.Controls.Add(splitBottom);

        var lblDet = new Label
        {
            Text = "Ítems del Pedido (DETALLE_PEDIDO – precio congelado RN-03):",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = UiTheme.FontBold,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(6, 5, 6, 5)
        };
        UiTheme.EstilizarGrid(_dgvDetalles);
        _dgvDetalles.Dock = DockStyle.Fill;
        splitBottom.Panel1.Controls.Add(_dgvDetalles);
        splitBottom.Panel1.Controls.Add(lblDet);

        var lblPag = new Label
        {
            Text = "Movimientos Financieros (COMPROBANTE / DETALLE_PAGO):",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = UiTheme.FontBold,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(6, 5, 6, 5)
        };
        UiTheme.EstilizarGrid(_dgvPagos);
        _dgvPagos.Dock = DockStyle.Fill;
        splitBottom.Panel2.Controls.Add(_dgvPagos);
        splitBottom.Panel2.Controls.Add(lblPag);

        body.Controls.Add(splitMain);
        body.Controls.Add(sep);
        body.Controls.Add(toolbar);

        Controls.Add(body);
        Controls.Add(header);
    }

    private Pedido? ObtenerSeleccionado()
    {
        if (_dgvPedidos.CurrentRow == null) return null;
        int id = Convert.ToInt32(_dgvPedidos.CurrentRow.Cells["IdPedido"].Value);
        return _cache.FirstOrDefault(p => p.IdPedido == id);
    }

    private void CargarPedidos()
    {
        try
        {
            EstadoPedido? est = _cboEstado.SelectedIndex > 0
                ? Enum.Parse<EstadoPedido>(_cboEstado.SelectedItem!.ToString()!)
                : null;

            DateTime? desde = _chkFiltrarFecha.Checked ? _dtpDesde.Value.Date : null;
            DateTime? hasta = _chkFiltrarFecha.Checked ? _dtpHasta.Value.Date : null;

            _cache = _app.PedidoService.Listar(est, _txtBuscar.Text, desde, hasta);
            var filas = _cache.Select(p => new FilaPedidoGrid
            {
                IdPedido = p.IdPedido,
                FechaOrden = p.Fecha.Add(p.Hora),
                FechaHora = p.FechaHoraTexto,
                Cliente = p.ClienteNombre ?? "",
                DniCuit = p.ClienteDniCuit ?? "",
                Estado = p.Estado.ToString(),
                Total = p.TotalPedido,
                Comprobante = p.NumeroComprobante ?? "—",
                Vendedor = p.UsuarioNombre ?? "",
                Responsable = p.UserRespNombre ?? p.UsuarioNombre ?? "—"
            });

            _dgvPedidos.DataSource = new SortableBindingList<FilaPedidoGrid>(filas);

            if (_dgvPedidos.Columns["IdPedido"] != null) _dgvPedidos.Columns["IdPedido"]!.HeaderText = "N°";
            if (_dgvPedidos.Columns["FechaOrden"] != null) _dgvPedidos.Columns["FechaOrden"]!.Visible = false;
            if (_dgvPedidos.Columns["Total"] != null) _dgvPedidos.Columns["Total"]!.DefaultCellStyle.Format = "N2";

            decimal totalPagado = _cache.Where(p => p.Estado == EstadoPedido.PAGADO).Sum(p => p.TotalPedido);
            decimal totalMostrado = _cache.Sum(p => p.TotalPedido);
            _lblResumenFiltro.Text = $"Registros mostrados: {_cache.Count}   |   Total listado: $ {totalMostrado:N2}   |   Total en estado PAGADO: $ {totalPagado:N2}";
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void CargarDetallesYPagos()
    {
        var sel = ObtenerSeleccionado();
        if (sel == null)
        {
            _dgvDetalles.DataSource = null;
            _dgvPagos.DataSource = null;
            return;
        }
        try
        {
            var completo = _app.PedidoService.ObtenerConDetalles(sel.IdPedido);
            if (completo != null)
            {
                _dgvDetalles.DataSource = completo.Detalles.Select(d => new
                {
                    d.Sku,
                    Producto = d.ProductoDescripcion,
                    d.Cantidad,
                    PrecioUnitario = d.PrecioUnitarioPedido,
                    d.Subtotal
                }).ToList();
                if (_dgvDetalles.Columns["PrecioUnitario"] != null) _dgvDetalles.Columns["PrecioUnitario"]!.DefaultCellStyle.Format = "N2";
                if (_dgvDetalles.Columns["Subtotal"] != null) _dgvDetalles.Columns["Subtotal"]!.DefaultCellStyle.Format = "N2";
            }

            var comp = _app.ComprobanteService.ObtenerPorPedido(sel.IdPedido);
            if (comp != null)
            {
                _dgvPagos.DataSource = comp.MovimientosPago.Select(m => new
                {
                    Movimiento = m.TipoMovimiento.ToString(),
                    Medio = m.NombreTipoPago,
                    m.Monto,
                    Fecha = m.FechaPago.ToString("dd/MM/yyyy HH:mm")
                }).ToList();
                if (_dgvPagos.Columns["Monto"] != null) _dgvPagos.Columns["Monto"]!.DefaultCellStyle.Format = "N2";
            }
            else
            {
                _dgvPagos.DataSource = null;
            }
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void NuevoBorrador()
    {
        using var frm = new FrmPedidoEditor(_app);
        if (frm.ShowDialog(this) == DialogResult.OK) CargarPedidos();
    }

    private void EditarBorrador()
    {
        var sel = ObtenerSeleccionado();
        if (sel == null) return;
        if (sel.Estado != EstadoPedido.BORRADOR)
        {
            MessageBox.Show(this, "Solo se pueden editar pedidos en estado BORRADOR.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        using var frm = new FrmPedidoEditor(_app, sel.IdPedido);
        if (frm.ShowDialog(this) == DialogResult.OK) CargarPedidos();
    }

    private void ConfirmarPedido()
    {
        var sel = ObtenerSeleccionado();
        if (sel == null) return;
        if (MessageBox.Show(this, $"¿Confirmar Pedido #{sel.IdPedido}?\nSe descontará el stock de forma atómica (RN-05 / RN-06, admite stock negativo si el inventario no está actualizado).",
                "Confirmar Pedido", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        try
        {
            _app.PedidoService.ConfirmarPedido(sel.IdPedido);
            MessageBox.Show(this, $"Pedido #{sel.IdPedido} confirmado con éxito. Stock descontado.", "Confirmado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            CargarPedidos();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void CobrarPedido()
    {
        var sel = ObtenerSeleccionado();
        if (sel == null) return;
        if (sel.Estado != EstadoPedido.CONFIRMADO)
        {
            MessageBox.Show(this, "RN-07: Solo se pueden cobrar pedidos en estado CONFIRMADO.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        using var frm = new FrmCobrarPedido(_app, sel);
        if (frm.ShowDialog(this) == DialogResult.OK) CargarPedidos();
    }

    private void ExportarComprobantePdf()
    {
        var sel = ObtenerSeleccionado();
        if (sel == null) return;

        using var sfd = new SaveFileDialog
        {
            Filter = "Archivo PDF (*.pdf)|*.pdf",
            FileName = $"Comprobante_Pedido_{sel.IdPedido}.pdf",
            Title = "Guardar Comprobante Comercial Interno (PDF)"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            var comp = _app.ComprobanteService.EmitirYExportarPdf(sel.IdPedido, TipoComprobante.NOTA_VENTA, sfd.FileName);
            CargarPedidos();
            if (MessageBox.Show(this, $"Comprobante N° {comp.NumeroComprobante} exportado correctamente.\n¿Desea abrir el PDF ahora?",
                    "PDF Generado", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            {
                Process.Start(new ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
            }
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void CancelarPedido()
    {
        var sel = ObtenerSeleccionado();
        if (sel == null) return;

        string aviso = sel.Estado switch
        {
            EstadoPedido.BORRADOR => "Se descartará el borrador sin afectar el stock (RN-09).",
            EstadoPedido.CONFIRMADO => "Se cancelará el pedido impago y se restituirá inmediatamente el stock reservado (RN-09).",
            EstadoPedido.PAGADO => "ATENCIÓN (Dueño / Encargado - RN-10): Se anulará la venta completa, se registrará DEVOLUCION en DETALLE_PAGO, se restituirá todo el stock y el pedido pasará a CANCELADO conservando el historial.",
            _ => "El pedido ya se encuentra CANCELADO."
        };

        if (MessageBox.Show(this, $"¿Cancelar Pedido #{sel.IdPedido}?\n\n{aviso}",
                "Confirmar Cancelación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            _app.PedidoService.CancelarPedido(sel.IdPedido);
            MessageBox.Show(this, $"Pedido #{sel.IdPedido} cancelado correctamente.", "Pedido Cancelado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            CargarPedidos();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void BorrarCancelado()
    {
        var sel = ObtenerSeleccionado();
        if (sel == null) return;

        if (sel.Estado != EstadoPedido.CANCELADO)
        {
            MessageBox.Show(this, "Solo se pueden borrar pedidos que ya se encuentren en estado CANCELADO (y sin devolución).",
                "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (MessageBox.Show(this,
                $"¿Borrar definitivamente del historial el Pedido #{sel.IdPedido}?\n\nNota: Solo se permite si el pedido cancelado NO tuvo pagos ni devolución (RNF-05).",
                "Borrar Pedido Cancelado", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            _app.PedidoService.EliminarCanceladoSinDevolucion(sel.IdPedido);
            MessageBox.Show(this, $"Pedido cancelado #{sel.IdPedido} borrado del historial.", "Borrado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            CargarPedidos();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }
}
