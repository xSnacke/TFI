using System.Text;
using FlowZapas.Application.DTOs;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmTomaDecisiones : Form
{
    private readonly CompositionRoot _app;

    private readonly CheckBox _chkFiltrarFechas = new();
    private readonly DateTimePicker _dtpDesde = new();
    private readonly DateTimePicker _dtpHasta = new();
    private readonly TabControl _tabs = new();

    // Tab 1: Ranking de Vendedores
    private readonly Label _lblKpiVendedores = new();
    private readonly DataGridView _dgvVendedores = new();
    private List<RankingVendedorDto> _cacheVendedores = new();

    // Tab 2: Cierre de Caja
    private readonly Label _lblKpiCaja = new();
    private readonly DataGridView _dgvCaja = new();
    private List<CierreCajaMedioPagoDto> _cacheCaja = new();

    // Tab 3: Alertas de Reposición y Capital Inmovilizado
    private readonly ComboBox _cboFiltroAlerta = new();
    private readonly TextBox _txtBuscarAlerta = new();
    private readonly Label _lblKpiAlertas = new();
    private readonly DataGridView _dgvAlertas = new();
    private List<AlertaStockRotacionDto> _cacheAlertas = new();

    // Tab 4: Comparativa de Proveedores
    private readonly TextBox _txtBuscarComp = new();
    private readonly CheckBox _chkSoloMultiProv = new();
    private readonly Label _lblKpiComp = new();
    private readonly DataGridView _dgvComparativa = new();
    private List<ComparativaProveedorDto> _cacheComparativa = new();

    private class FilaVendedor
    {
        public string Vendedor { get; set; } = string.Empty;
        public int Ventas { get; set; }
        public int Unidades { get; set; }
        public decimal TotalFacturado { get; set; }
        public decimal TicketPromedio { get; set; }
        public decimal ParticipacionPct { get; set; }
    }

    private class FilaCaja
    {
        public string MedioPago { get; set; } = string.Empty;
        public int Cobros { get; set; }
        public decimal TotalCobrado { get; set; }
        public int Devoluciones { get; set; }
        public decimal TotalDevoluciones { get; set; }
        public decimal NetoEnCaja { get; set; }
        public decimal ParticipacionPct { get; set; }
    }

    private class FilaAlerta
    {
        public string Alerta { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public string Producto { get; set; } = string.Empty;
        public int Stock { get; set; }
        public int Vendidos { get; set; }
        public string UltimaVenta { get; set; } = string.Empty;
        public int DiasSinVenta { get; set; }
        public decimal CPP { get; set; }
        public decimal CapitalInmovilizado { get; set; }
    }

    private class FilaComparativa
    {
        public string Sku { get; set; } = string.Empty;
        public string Producto { get; set; } = string.Empty;
        public string Proveedor { get; set; } = string.Empty;
        public string Evaluacion { get; set; } = string.Empty;
        public int Compras { get; set; }
        public int Unidades { get; set; }
        public decimal PrimerCosto { get; set; }
        public decimal UltimoCosto { get; set; }
        public decimal VariacionPct { get; set; }
        public decimal CostoPromedio { get; set; }
        public decimal DifVsMejor { get; set; }
        public DateTime UltimaCompra { get; set; }
    }

    public FrmTomaDecisiones(CompositionRoot app)
    {
        _app = app;
        SuspendLayout();

        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        ConstruirUI();
        UiTheme.FinalizarLayoutDpi(this);
        CargarTodo();
    }

    private void ConstruirUI()
    {
        var header = UiTheme.CrearHeaderModulo(
            "Toma de Decisiones (RF-12)",
            "Tablero gerencial exclusivo Dueño: Ranking de Vendedores, Cierre de Caja, Alertas de Stock / Capital Inmovilizado y Comparativa de Proveedores.");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = UiTheme.CanvasBg };

        // Barra superior de filtros de fecha + accesos rápidos
        var topBar = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(14, 10, 14, 10)
        };

        var flowTop = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true
        };

        _chkFiltrarFechas.Text = "Filtrar período:";
        _chkFiltrarFechas.AutoSize = true;
        _chkFiltrarFechas.Font = UiTheme.FontBold;
        _chkFiltrarFechas.Margin = new Padding(0, 7, 8, 4);
        _chkFiltrarFechas.CheckedChanged += (_, _) =>
        {
            _dtpDesde.Enabled = _dtpHasta.Enabled = _chkFiltrarFechas.Checked;
        };
        flowTop.Controls.Add(_chkFiltrarFechas);

        _dtpDesde.Width = 115;
        _dtpDesde.Format = DateTimePickerFormat.Short;
        _dtpDesde.Value = DateTime.Today.AddDays(-30);
        _dtpDesde.Enabled = false;
        _dtpDesde.Margin = new Padding(0, 3, 6, 4);
        flowTop.Controls.Add(_dtpDesde);

        flowTop.Controls.Add(new Label { Text = "a", AutoSize = true, Margin = new Padding(0, 7, 6, 4) });

        _dtpHasta.Width = 115;
        _dtpHasta.Format = DateTimePickerFormat.Short;
        _dtpHasta.Value = DateTime.Today;
        _dtpHasta.Enabled = false;
        _dtpHasta.Margin = new Padding(0, 3, 10, 4);
        flowTop.Controls.Add(_dtpHasta);

        void AddPreset(string texto, Color color, Action accion)
        {
            var b = UiTheme.CrearBoton(texto, color, 0, 30);
            b.Margin = new Padding(0, 1, 6, 4);
            b.Click += (_, _) => accion();
            flowTop.Controls.Add(b);
        }

        AddPreset("Hoy", UiTheme.Secondary, () => AplicarRango(DateTime.Today, DateTime.Today));
        AddPreset("Últimos 30 días", UiTheme.Secondary, () => AplicarRango(DateTime.Today.AddDays(-30), DateTime.Today));
        AddPreset("Este Mes", UiTheme.Secondary, () => AplicarRango(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), DateTime.Today));
        AddPreset("Todo", UiTheme.Secondary, () =>
        {
            _chkFiltrarFechas.Checked = false;
            CargarTodo();
        });
        AddPreset("Actualizar", UiTheme.Primary, CargarTodo);
        AddPreset("Exportar CSV", UiTheme.Success, ExportarPestanaActualCsv);

        topBar.Controls.Add(flowTop);

        var sep = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.CanvasBg };

        _tabs.Dock = DockStyle.Fill;

        // ==================== TAB 1: RANKING DE VENDEDORES ====================
        var tabVend = new TabPage("Ranking de Vendedores") { BackColor = UiTheme.CardBg, Padding = new Padding(10) };
        _lblKpiVendedores.Dock = DockStyle.Top;
        _lblKpiVendedores.AutoSize = true;
        _lblKpiVendedores.Font = UiTheme.FontBold;
        _lblKpiVendedores.ForeColor = UiTheme.SidebarBg;
        _lblKpiVendedores.Padding = new Padding(4, 4, 4, 10);

        UiTheme.EstilizarGrid(_dgvVendedores);
        _dgvVendedores.Dock = DockStyle.Fill;
        tabVend.Controls.Add(_dgvVendedores);
        tabVend.Controls.Add(_lblKpiVendedores);
        _tabs.TabPages.Add(tabVend);

        // ==================== TAB 2: CIERRE DE CAJA ====================
        var tabCaja = new TabPage("Cierre de Caja (Medios de Pago)") { BackColor = UiTheme.CardBg, Padding = new Padding(10) };
        _lblKpiCaja.Dock = DockStyle.Top;
        _lblKpiCaja.AutoSize = true;
        _lblKpiCaja.Font = UiTheme.FontBold;
        _lblKpiCaja.ForeColor = UiTheme.SidebarBg;
        _lblKpiCaja.Padding = new Padding(4, 4, 4, 10);

        UiTheme.EstilizarGrid(_dgvCaja);
        _dgvCaja.Dock = DockStyle.Fill;
        tabCaja.Controls.Add(_dgvCaja);
        tabCaja.Controls.Add(_lblKpiCaja);
        _tabs.TabPages.Add(tabCaja);

        // ==================== TAB 3: ALERTAS DE STOCK Y CAPITAL INMOVILIZADO ====================
        var tabAlertas = new TabPage("Alertas de Reposición y Capital Inmovilizado") { BackColor = UiTheme.CardBg, Padding = new Padding(10) };

        var barAlertas = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = new Padding(0, 0, 0, 6)
        };
        barAlertas.Controls.Add(new Label { Text = "Mostrar:", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 6, 6, 0) });

        _cboFiltroAlerta.Width = 240;
        _cboFiltroAlerta.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboFiltroAlerta.Items.AddRange(new object[]
        {
            "Todos los productos",
            "Reposición Urgente / Stock Negativo",
            "Stock Bajo (<= 2 unidades)",
            "Sin Rotación / Capital Inmovilizado",
            "Saludables"
        });
        _cboFiltroAlerta.SelectedIndex = 0;
        _cboFiltroAlerta.Margin = new Padding(0, 2, 12, 0);
        _cboFiltroAlerta.SelectedIndexChanged += (_, _) => AplicarFiltroAlertas();
        barAlertas.Controls.Add(_cboFiltroAlerta);

        _txtBuscarAlerta.Width = 250;
        _txtBuscarAlerta.PlaceholderText = "Buscar producto o SKU...";
        _txtBuscarAlerta.Margin = new Padding(0, 2, 10, 0);
        _txtBuscarAlerta.TextChanged += (_, _) => AplicarFiltroAlertas();
        barAlertas.Controls.Add(_txtBuscarAlerta);

        _lblKpiAlertas.Dock = DockStyle.Top;
        _lblKpiAlertas.AutoSize = true;
        _lblKpiAlertas.Font = UiTheme.FontBold;
        _lblKpiAlertas.ForeColor = UiTheme.SidebarBg;
        _lblKpiAlertas.Padding = new Padding(4, 2, 4, 8);

        UiTheme.EstilizarGrid(_dgvAlertas);
        _dgvAlertas.Dock = DockStyle.Fill;
        _dgvAlertas.CellFormatting += DgvAlertas_CellFormatting;

        tabAlertas.Controls.Add(_dgvAlertas);
        tabAlertas.Controls.Add(_lblKpiAlertas);
        tabAlertas.Controls.Add(barAlertas);
        _tabs.TabPages.Add(tabAlertas);

        // ==================== TAB 4: COMPARATIVA DE PROVEEDORES ====================
        var tabComp = new TabPage("Comparativa de Proveedores por Producto") { BackColor = UiTheme.CardBg, Padding = new Padding(10) };

        var barComp = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Padding = new Padding(0, 0, 0, 6)
        };

        _txtBuscarComp.Width = 280;
        _txtBuscarComp.PlaceholderText = "Buscar por producto, SKU o proveedor...";
        _txtBuscarComp.Margin = new Padding(0, 2, 14, 0);
        _txtBuscarComp.TextChanged += (_, _) => AplicarFiltroComparativa();
        barComp.Controls.Add(_txtBuscarComp);

        _chkSoloMultiProv.Text = "Solo productos comprados a más de 1 proveedor";
        _chkSoloMultiProv.AutoSize = true;
        _chkSoloMultiProv.Font = UiTheme.FontBold;
        _chkSoloMultiProv.Margin = new Padding(0, 5, 0, 0);
        _chkSoloMultiProv.CheckedChanged += (_, _) => AplicarFiltroComparativa();
        barComp.Controls.Add(_chkSoloMultiProv);

        _lblKpiComp.Dock = DockStyle.Top;
        _lblKpiComp.AutoSize = true;
        _lblKpiComp.Font = UiTheme.FontBold;
        _lblKpiComp.ForeColor = UiTheme.SidebarBg;
        _lblKpiComp.Padding = new Padding(4, 2, 4, 8);

        UiTheme.EstilizarGrid(_dgvComparativa);
        _dgvComparativa.Dock = DockStyle.Fill;
        _dgvComparativa.CellFormatting += DgvComparativa_CellFormatting;

        tabComp.Controls.Add(_dgvComparativa);
        tabComp.Controls.Add(_lblKpiComp);
        tabComp.Controls.Add(barComp);
        _tabs.TabPages.Add(tabComp);

        body.Controls.Add(_tabs);
        body.Controls.Add(sep);
        body.Controls.Add(topBar);

        Controls.Add(body);
        Controls.Add(header);
    }

    private void AplicarRango(DateTime desde, DateTime hasta)
    {
        _chkFiltrarFechas.Checked = true;
        _dtpDesde.Value = desde;
        _dtpHasta.Value = hasta;
        CargarTodo();
    }

    private void CargarTodo()
    {
        try
        {
            DateTime? desde = _chkFiltrarFechas.Checked ? _dtpDesde.Value.Date : null;
            DateTime? hasta = _chkFiltrarFechas.Checked ? _dtpHasta.Value.Date : null;

            CargarRankingVendedores(desde, hasta);
            CargarCierreCaja(desde, hasta);
            CargarAlertasStock(desde, hasta);
            CargarComparativaProveedores(desde, hasta);
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void CargarRankingVendedores(DateTime? desde, DateTime? hasta)
    {
        _cacheVendedores = _app.ReporteService.ObtenerRankingVendedores(desde, hasta);
        var filas = _cacheVendedores.Select(v => new FilaVendedor
        {
            Vendedor = v.Vendedor,
            Ventas = v.CantidadVentas,
            Unidades = v.UnidadesVendidas,
            TotalFacturado = v.TotalFacturado,
            TicketPromedio = v.TicketPromedio,
            ParticipacionPct = v.ParticipacionPorcentaje
        });

        _dgvVendedores.DataSource = new SortableBindingList<FilaVendedor>(filas);
        if (_dgvVendedores.Columns["TotalFacturado"] != null)
        {
            _dgvVendedores.Columns["TotalFacturado"]!.HeaderText = "Total Facturado ($)";
            _dgvVendedores.Columns["TotalFacturado"]!.DefaultCellStyle.Format = "N2";
        }
        if (_dgvVendedores.Columns["TicketPromedio"] != null)
        {
            _dgvVendedores.Columns["TicketPromedio"]!.HeaderText = "Ticket Promedio ($)";
            _dgvVendedores.Columns["TicketPromedio"]!.DefaultCellStyle.Format = "N2";
        }
        if (_dgvVendedores.Columns["ParticipacionPct"] != null)
        {
            _dgvVendedores.Columns["ParticipacionPct"]!.HeaderText = "Participación %";
            _dgvVendedores.Columns["ParticipacionPct"]!.DefaultCellStyle.Format = "0.00'%'";
        }

        int totalVtas = _cacheVendedores.Sum(x => x.CantidadVentas);
        decimal totalFact = _cacheVendedores.Sum(x => x.TotalFacturado);
        decimal ticketGlobal = totalVtas > 0 ? totalFact / totalVtas : 0m;
        var lider = _cacheVendedores.FirstOrDefault(x => x.TotalFacturado > 0);
        string liderTxt = lider != null ? $"{lider.Vendedor} ($ {lider.TotalFacturado:N2})" : "Sin ventas en el período";

        _lblKpiVendedores.Text = $"Líder de Ventas: {liderTxt}   |   Ventas Pagadas: {totalVtas}   |   Total Facturado: $ {totalFact:N2}   |   Ticket Promedio: $ {ticketGlobal:N2}";
    }

    private void CargarCierreCaja(DateTime? desde, DateTime? hasta)
    {
        _cacheCaja = _app.ReporteService.ObtenerCierreCaja(desde, hasta);
        var filas = _cacheCaja.Select(c => new FilaCaja
        {
            MedioPago = c.MedioPago,
            Cobros = c.CantidadCobros,
            TotalCobrado = c.TotalCobrado,
            Devoluciones = c.CantidadDevoluciones,
            TotalDevoluciones = c.TotalDevoluciones,
            NetoEnCaja = c.NetoEnCaja,
            ParticipacionPct = c.ParticipacionPorcentaje
        });

        _dgvCaja.DataSource = new SortableBindingList<FilaCaja>(filas);
        if (_dgvCaja.Columns["MedioPago"] != null) _dgvCaja.Columns["MedioPago"]!.HeaderText = "Medio de Pago";
        if (_dgvCaja.Columns["TotalCobrado"] != null)
        {
            _dgvCaja.Columns["TotalCobrado"]!.HeaderText = "Total Cobrado ($)";
            _dgvCaja.Columns["TotalCobrado"]!.DefaultCellStyle.Format = "N2";
        }
        if (_dgvCaja.Columns["TotalDevoluciones"] != null)
        {
            _dgvCaja.Columns["TotalDevoluciones"]!.HeaderText = "Devoluciones ($)";
            _dgvCaja.Columns["TotalDevoluciones"]!.DefaultCellStyle.Format = "N2";
        }
        if (_dgvCaja.Columns["NetoEnCaja"] != null)
        {
            _dgvCaja.Columns["NetoEnCaja"]!.HeaderText = "Neto Real ($)";
            _dgvCaja.Columns["NetoEnCaja"]!.DefaultCellStyle.Format = "N2";
        }
        if (_dgvCaja.Columns["ParticipacionPct"] != null)
        {
            _dgvCaja.Columns["ParticipacionPct"]!.HeaderText = "Participación %";
            _dgvCaja.Columns["ParticipacionPct"]!.DefaultCellStyle.Format = "0.00'%'";
        }

        decimal cobrado = _cacheCaja.Sum(x => x.TotalCobrado);
        decimal devuelto = _cacheCaja.Sum(x => x.TotalDevoluciones);
        decimal neto = _cacheCaja.Sum(x => x.NetoEnCaja);
        _lblKpiCaja.Text = $"Ingresos Cobrados: $ {cobrado:N2}   |   Devoluciones: $ {devuelto:N2}   |   NETO REAL EN CAJA / BANCO: $ {neto:N2}";
    }

    private void CargarAlertasStock(DateTime? desde, DateTime? hasta)
    {
        _cacheAlertas = _app.ReporteService.ObtenerAlertasStockYRotacion(desde, hasta);
        AplicarFiltroAlertas();
    }

    private void AplicarFiltroAlertas()
    {
        IEnumerable<AlertaStockRotacionDto> query = _cacheAlertas;

        switch (_cboFiltroAlerta.SelectedIndex)
        {
            case 1:
                query = query.Where(x => x.NivelAlerta == "STOCK NEGATIVO" || x.NivelAlerta == "REPOSICIÓN URGENTE");
                break;
            case 2:
                query = query.Where(x => x.StockActual <= 2);
                break;
            case 3:
                query = query.Where(x => x.NivelAlerta == "SIN ROTACIÓN (HUESO)");
                break;
            case 4:
                query = query.Where(x => x.NivelAlerta == "SALUDABLE");
                break;
        }

        string q = _txtBuscarAlerta.Text.Trim();
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(x =>
                x.Producto.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                x.Sku.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        var filtrados = query.ToList();
        var filas = filtrados.Select(a => new FilaAlerta
        {
            Alerta = a.NivelAlerta,
            Sku = a.Sku,
            Producto = a.Producto,
            Stock = a.StockActual,
            Vendidos = a.VendidosPeriodo,
            UltimaVenta = a.UltimaVenta.HasValue ? a.UltimaVenta.Value.ToString("dd/MM/yyyy") : "Nunca",
            DiasSinVenta = a.DiasSinVenta ?? 9999,
            CPP = a.CostoPromedioCpp,
            CapitalInmovilizado = a.CapitalInmovilizado
        });

        _dgvAlertas.DataSource = new SortableBindingList<FilaAlerta>(filas);
        if (_dgvAlertas.Columns["Alerta"] != null) _dgvAlertas.Columns["Alerta"]!.HeaderText = "Estado / Alerta";
        if (_dgvAlertas.Columns["UltimaVenta"] != null) _dgvAlertas.Columns["UltimaVenta"]!.HeaderText = "Última Venta";
        if (_dgvAlertas.Columns["DiasSinVenta"] != null) _dgvAlertas.Columns["DiasSinVenta"]!.HeaderText = "Días s/ Venta";
        if (_dgvAlertas.Columns["CPP"] != null) _dgvAlertas.Columns["CPP"]!.DefaultCellStyle.Format = "N2";
        if (_dgvAlertas.Columns["CapitalInmovilizado"] != null)
        {
            _dgvAlertas.Columns["CapitalInmovilizado"]!.HeaderText = "Capital Inmov. ($)";
            _dgvAlertas.Columns["CapitalInmovilizado"]!.DefaultCellStyle.Format = "N2";
        }

        int urgentes = _cacheAlertas.Count(x => x.StockActual <= 2);
        int sinRotacion = _cacheAlertas.Count(x => x.NivelAlerta == "SIN ROTACIÓN (HUESO)");
        decimal capHuesos = _cacheAlertas.Where(x => x.NivelAlerta == "SIN ROTACIÓN (HUESO)").Sum(x => x.CapitalInmovilizado);

        int umbral = _app.ConfiguracionService.ObtenerDatosLocal().UmbralStockBajo;
        int urgentesU = _cacheAlertas.Count(x => x.StockActual <= umbral);
        _lblKpiAlertas.Text = $"Reposición / Stock Bajo (<={umbral} o neg.): {urgentesU}   |   Sin Rotación (Huesos): {sinRotacion}   |   Capital Inmovilizado en Sin Rotación: $ {capHuesos:N2}";
    }

    private void CargarComparativaProveedores(DateTime? desde, DateTime? hasta)
    {
        _cacheComparativa = _app.ReporteService.ObtenerComparativaProveedores(desde, hasta);
        AplicarFiltroComparativa();
    }

    private void AplicarFiltroComparativa()
    {
        IEnumerable<ComparativaProveedorDto> query = _cacheComparativa;

        if (_chkSoloMultiProv.Checked)
        {
            var multiIds = _cacheComparativa
                .GroupBy(x => x.IdProducto)
                .Where(g => g.Select(x => x.IdProveedor).Distinct().Count() > 1)
                .Select(g => g.Key)
                .ToHashSet();
            query = query.Where(x => multiIds.Contains(x.IdProducto));
        }

        string q = _txtBuscarComp.Text.Trim();
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(x =>
                x.Producto.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                x.Sku.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                x.Proveedor.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        var filtrados = query.ToList();
        var filas = filtrados.Select(c => new FilaComparativa
        {
            Sku = c.Sku,
            Producto = c.Producto,
            Proveedor = c.Proveedor,
            Evaluacion = c.EstadoComparativa,
            Compras = c.CantidadCompras,
            Unidades = c.UnidadesCompradas,
            PrimerCosto = c.PrimerCosto,
            UltimoCosto = c.UltimoCosto,
            VariacionPct = c.VariacionPorcentaje,
            CostoPromedio = c.CostoPromedio,
            DifVsMejor = c.DiferenciaVsMejor,
            UltimaCompra = c.UltimaFechaCompra
        });

        _dgvComparativa.DataSource = new SortableBindingList<FilaComparativa>(filas);
        if (_dgvComparativa.Columns["Evaluacion"] != null) _dgvComparativa.Columns["Evaluacion"]!.HeaderText = "Comparativa";
        if (_dgvComparativa.Columns["PrimerCosto"] != null)
        {
            _dgvComparativa.Columns["PrimerCosto"]!.HeaderText = "1er Costo ($)";
            _dgvComparativa.Columns["PrimerCosto"]!.DefaultCellStyle.Format = "N2";
        }
        if (_dgvComparativa.Columns["UltimoCosto"] != null)
        {
            _dgvComparativa.Columns["UltimoCosto"]!.HeaderText = "Últ. Costo ($)";
            _dgvComparativa.Columns["UltimoCosto"]!.DefaultCellStyle.Format = "N2";
        }
        if (_dgvComparativa.Columns["VariacionPct"] != null)
        {
            _dgvComparativa.Columns["VariacionPct"]!.HeaderText = "Inflación %";
            _dgvComparativa.Columns["VariacionPct"]!.DefaultCellStyle.Format = "+0.00'%';-0.00'%';0.00'%'";
        }
        if (_dgvComparativa.Columns["CostoPromedio"] != null)
        {
            _dgvComparativa.Columns["CostoPromedio"]!.HeaderText = "Costo Prom. ($)";
            _dgvComparativa.Columns["CostoPromedio"]!.DefaultCellStyle.Format = "N2";
        }
        if (_dgvComparativa.Columns["DifVsMejor"] != null)
        {
            _dgvComparativa.Columns["DifVsMejor"]!.HeaderText = "Dif. vs Mejor ($)";
            _dgvComparativa.Columns["DifVsMejor"]!.DefaultCellStyle.Format = "N2";
        }
        if (_dgvComparativa.Columns["UltimaCompra"] != null)
        {
            _dgvComparativa.Columns["UltimaCompra"]!.HeaderText = "Última Compra";
            _dgvComparativa.Columns["UltimaCompra"]!.DefaultCellStyle.Format = "dd/MM/yyyy";
        }

        int prodsEvaluados = filtrados.Select(x => x.IdProducto).Distinct().Count();
        int provsDistintos = filtrados.Select(x => x.IdProveedor).Distinct().Count();
        int conAumento = filtrados.Count(x => x.VariacionPorcentaje > 0);
        _lblKpiComp.Text = $"Productos con compras: {prodsEvaluados}   |   Proveedores evaluados: {provsDistintos}   |   Con suba de costos registrada: {conAumento}";
    }

    private void DgvAlertas_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0) return;
        var colName = _dgvAlertas.Columns[e.ColumnIndex].Name;

        if (colName == "DiasSinVenta" && e.Value is int dias && dias >= 9999)
        {
            e.Value = "Nunca";
            e.FormattingApplied = true;
            return;
        }

        if (colName == "Alerta" && e.Value is string alerta)
        {
            e.CellStyle!.Font = UiTheme.FontBold;
            if (alerta == "STOCK NEGATIVO" || alerta == "REPOSICIÓN URGENTE")
            {
                e.CellStyle.BackColor = Color.FromArgb(254, 226, 226);
                e.CellStyle.ForeColor = Color.FromArgb(185, 28, 28);
            }
            else if (alerta == "STOCK BAJO")
            {
                e.CellStyle.BackColor = Color.FromArgb(254, 243, 199);
                e.CellStyle.ForeColor = Color.FromArgb(180, 83, 9);
            }
            else if (alerta == "SIN ROTACIÓN (HUESO)")
            {
                e.CellStyle.BackColor = Color.FromArgb(243, 232, 255);
                e.CellStyle.ForeColor = Color.FromArgb(107, 33, 168);
            }
            else
            {
                e.CellStyle.BackColor = Color.FromArgb(220, 252, 231);
                e.CellStyle.ForeColor = Color.FromArgb(21, 128, 61);
            }
        }
    }

    private void DgvComparativa_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0) return;
        var colName = _dgvComparativa.Columns[e.ColumnIndex].Name;

        if (colName == "Evaluacion" && e.Value is string ev)
        {
            e.CellStyle!.Font = UiTheme.FontBold;
            if (ev.Contains("MEJOR COSTO"))
            {
                e.CellStyle.BackColor = Color.FromArgb(220, 252, 231);
                e.CellStyle.ForeColor = Color.FromArgb(21, 128, 61);
            }
            else
            {
                e.CellStyle.BackColor = Color.FromArgb(254, 243, 199);
                e.CellStyle.ForeColor = Color.FromArgb(180, 83, 9);
            }
        }
        else if (colName == "VariacionPct" && e.Value is decimal v)
        {
            e.CellStyle!.Font = UiTheme.FontBold;
            if (v > 0) e.CellStyle.ForeColor = UiTheme.Danger;
            else if (v < 0) e.CellStyle.ForeColor = UiTheme.Success;
        }
    }

    private void ExportarPestanaActualCsv()
    {
        DataGridView dgvActivo;
        string prefijo;

        switch (_tabs.SelectedIndex)
        {
            case 0: dgvActivo = _dgvVendedores; prefijo = "Ranking_Vendedores"; break;
            case 1: dgvActivo = _dgvCaja; prefijo = "Cierre_Caja_MediosPago"; break;
            case 2: dgvActivo = _dgvAlertas; prefijo = "Alertas_Reposicion_CapitalInmovilizado"; break;
            default: dgvActivo = _dgvComparativa; prefijo = "Comparativa_Proveedores"; break;
        }

        if (dgvActivo.Rows.Count == 0)
        {
            MessageBox.Show(this, "No hay datos para exportar en esta pestaña.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var sfd = new SaveFileDialog
        {
            Filter = "Archivo CSV (*.csv)|*.csv",
            FileName = $"{prefijo}_FlowZapas_{DateTime.Today:yyyyMMdd}.csv"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        var sb = new StringBuilder();
        var headers = dgvActivo.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).Select(c => c.HeaderText);
        sb.AppendLine(string.Join(";", headers));

        foreach (DataGridViewRow row in dgvActivo.Rows)
        {
            var vals = dgvActivo.Columns.Cast<DataGridViewColumn>()
                .Where(c => c.Visible)
                .Select(c => (row.Cells[c.Index].FormattedValue?.ToString() ?? "").Replace(";", ","));
            sb.AppendLine(string.Join(";", vals));
        }

        File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
        MessageBox.Show(this, "Datos exportados a CSV correctamente.", "Exportado", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
