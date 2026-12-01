using System.Text;
using FlowZapas.Application.DTOs;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmReportesRentabilidad : Form
{
    private readonly CompositionRoot _app;
    private readonly CheckBox _chkFiltrarFechas = new();
    private readonly DateTimePicker _dtpDesde = new();
    private readonly DateTimePicker _dtpHasta = new();
    private readonly TextBox _txtBuscar = new();
    private readonly DataGridView _dgvRentabilidad = new();
    private readonly DataGridView _dgvCostos = new();
    private readonly Label _lblKpis = new();
    private List<RentabilidadSkuDto> _ultimosDatos = new();
    private List<HistorialCostoDto> _ultimosCostos = new();
    private List<RentabilidadSkuDto> _datosFiltrados = new();

    private class FilaRentabilidad
    {
        public string Sku { get; set; } = string.Empty;
        public string Producto { get; set; } = string.Empty;
        public int Stock { get; set; }
        public int Comprados { get; set; }
        public decimal Invertido { get; set; }
        public decimal CPP { get; set; }
        public int Vendidos { get; set; }
        public decimal Ingresos { get; set; }
        public decimal CostoVentas { get; set; }
        public decimal GananciaBruta { get; set; }
        public decimal MargenPct { get; set; }
        public decimal ValorStock { get; set; }
    }

    private class FilaHistorialCosto
    {
        public int Compra { get; set; }
        public DateTime Fecha { get; set; }
        public string Remito { get; set; } = string.Empty;
        public string Proveedor { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public string Producto { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal CostoUnitario { get; set; }
        public decimal Subtotal { get; set; }
        public string Operador { get; set; } = string.Empty;
    }

    public FrmReportesRentabilidad(CompositionRoot app)
    {
        _app = app;
        SuspendLayout();

        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        ConstruirUI();
        UiTheme.FinalizarLayoutDpi(this);
        CargarReportes();
    }

    private void ConstruirUI()
    {
        var header = UiTheme.CrearHeaderModulo(
            "Reportes de Rentabilidad Bruta (CPP) e Historial de Costos (RF-11)",
            "Busque por nombre, marca, SKU o proveedor, y haga clic en cualquier columna para ordenar ascendente o descendente.");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = UiTheme.CanvasBg };

        var bar = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(14, 10, 14, 10)
        };

        _lblKpis.Dock = DockStyle.Top;
        _lblKpis.AutoSize = true;
        _lblKpis.Font = UiTheme.FontBold;
        _lblKpis.ForeColor = UiTheme.SidebarBg;
        _lblKpis.Padding = new Padding(0, 8, 0, 2);

        var rowFilters = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true
        };

        _txtBuscar.Width = 240;
        _txtBuscar.PlaceholderText = "Buscar por producto, marca, SKU o proveedor...";
        _txtBuscar.Margin = new Padding(0, 3, 12, 4);
        _txtBuscar.TextChanged += (_, _) => AplicarBusquedaEnVivo();
        rowFilters.Controls.Add(_txtBuscar);

        _chkFiltrarFechas.Text = "Filtrar ventas por fecha:";
        _chkFiltrarFechas.AutoSize = true;
        _chkFiltrarFechas.Margin = new Padding(0, 7, 8, 4);
        _chkFiltrarFechas.CheckedChanged += (_, _) =>
        {
            _dtpDesde.Enabled = _dtpHasta.Enabled = _chkFiltrarFechas.Checked;
        };
        rowFilters.Controls.Add(_chkFiltrarFechas);

        _dtpDesde.Width = 115;
        _dtpDesde.Format = DateTimePickerFormat.Short;
        _dtpDesde.Value = DateTime.Today.AddMonths(-1);
        _dtpDesde.Enabled = false;
        _dtpDesde.Margin = new Padding(0, 3, 6, 4);
        rowFilters.Controls.Add(_dtpDesde);

        rowFilters.Controls.Add(new Label { Text = "a", AutoSize = true, Margin = new Padding(0, 7, 6, 4) });

        _dtpHasta.Width = 115;
        _dtpHasta.Format = DateTimePickerFormat.Short;
        _dtpHasta.Value = DateTime.Today;
        _dtpHasta.Enabled = false;
        _dtpHasta.Margin = new Padding(0, 3, 12, 4);
        rowFilters.Controls.Add(_dtpHasta);

        var btnCalc = UiTheme.CrearBoton("Calcular Reporte", UiTheme.Primary, 0, 32);
        btnCalc.Margin = new Padding(0, 0, 8, 4);
        btnCalc.Click += (_, _) => CargarReportes();
        rowFilters.Controls.Add(btnCalc);

        var btnCsv = UiTheme.CrearBoton("Exportar CSV", UiTheme.Success, 0, 32);
        btnCsv.Margin = new Padding(0, 0, 0, 4);
        btnCsv.Click += (_, _) => ExportarCsv();
        rowFilters.Controls.Add(btnCsv);

        bar.Controls.Add(_lblKpis);
        bar.Controls.Add(rowFilters);

        var sep = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.CanvasBg };

        var tabs = new TabControl { Dock = DockStyle.Fill };

        var tabRent = new TabPage("Rentabilidad y Valorización por Producto (CPP)");
        UiTheme.EstilizarGrid(_dgvRentabilidad);
        _dgvRentabilidad.Dock = DockStyle.Fill;
        tabRent.Controls.Add(_dgvRentabilidad);
        tabs.TabPages.Add(tabRent);

        var tabCostos = new TabPage("Historial de Costos por Producto / Proveedor (DETALLE_COMPRA)");
        UiTheme.EstilizarGrid(_dgvCostos);
        _dgvCostos.Dock = DockStyle.Fill;
        tabCostos.Controls.Add(_dgvCostos);
        tabs.TabPages.Add(tabCostos);

        body.Controls.Add(tabs);
        body.Controls.Add(sep);
        body.Controls.Add(bar);

        Controls.Add(body);
        Controls.Add(header);
    }

    private void CargarReportes()
    {
        try
        {
            DateTime? desde = _chkFiltrarFechas.Checked ? _dtpDesde.Value.Date : null;
            DateTime? hasta = _chkFiltrarFechas.Checked ? _dtpHasta.Value.Date : null;

            _ultimosDatos = _app.ReporteService.CalcularRentabilidadPorSku(desde, hasta);
            _ultimosCostos = _app.ReporteService.ObtenerHistorialCostos();
            AplicarBusquedaEnVivo();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void AplicarBusquedaEnVivo()
    {
        string q = _txtBuscar.Text.Trim();

        _datosFiltrados = string.IsNullOrWhiteSpace(q)
            ? _ultimosDatos
            : _ultimosDatos.Where(r =>
                r.Producto.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                r.Sku.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();

        var filasRent = _datosFiltrados.Select(r => new FilaRentabilidad
        {
            Sku = r.Sku,
            Producto = r.Producto,
            Stock = r.StockActual,
            Comprados = r.TotalParesComprados,
            Invertido = r.TotalInvertido,
            CPP = r.CostoPromedioPonderado,
            Vendidos = r.ParesVendidos,
            Ingresos = r.IngresosVentas,
            CostoVentas = r.CostoVentasCpp,
            GananciaBruta = r.GananciaBruta,
            MargenPct = r.MargenPorcentaje,
            ValorStock = r.ValorizacionStockCpp
        });

        _dgvRentabilidad.DataSource = new SortableBindingList<FilaRentabilidad>(filasRent);

        foreach (var col in new[] { "Invertido", "CPP", "Ingresos", "CostoVentas", "GananciaBruta", "ValorStock" })
        {
            if (_dgvRentabilidad.Columns[col] != null)
                _dgvRentabilidad.Columns[col]!.DefaultCellStyle.Format = "N2";
        }
        if (_dgvRentabilidad.Columns["GananciaBruta"] != null) _dgvRentabilidad.Columns["GananciaBruta"]!.HeaderText = "Ganancia Bruta";
        if (_dgvRentabilidad.Columns["CostoVentas"] != null) _dgvRentabilidad.Columns["CostoVentas"]!.HeaderText = "Costo Ventas";
        if (_dgvRentabilidad.Columns["ValorStock"] != null) _dgvRentabilidad.Columns["ValorStock"]!.HeaderText = "Valor Stock";
        if (_dgvRentabilidad.Columns["MargenPct"] != null)
        {
            _dgvRentabilidad.Columns["MargenPct"]!.HeaderText = "Margen %";
            _dgvRentabilidad.Columns["MargenPct"]!.DefaultCellStyle.Format = "0.00'%'";
        }

        var totalIngresos = _datosFiltrados.Sum(x => x.IngresosVentas);
        var totalGanancia = _datosFiltrados.Sum(x => x.GananciaBruta);
        var totalValorStock = _datosFiltrados.Sum(x => x.ValorizacionStockCpp);
        var totalInvertido = _datosFiltrados.Sum(x => x.TotalInvertido);

        _lblKpis.Text = $"Mostrando {_datosFiltrados.Count} prod.   |   Invertido: $ {totalInvertido:N2}   |   Ingresos: $ {totalIngresos:N2}   |   Ganancia Bruta: $ {totalGanancia:N2}   |   Valor Stock (CPP): $ {totalValorStock:N2}";

        var costosFiltrados = string.IsNullOrWhiteSpace(q)
            ? _ultimosCostos
            : _ultimosCostos.Where(h =>
                h.Producto.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                h.Sku.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                h.Proveedor.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();

        var filasCostos = costosFiltrados.Select(h => new FilaHistorialCosto
        {
            Compra = h.IdCompra,
            Fecha = h.FechaCompra,
            Remito = h.NumeroRemito,
            Proveedor = h.Proveedor,
            Sku = h.Sku,
            Producto = h.Producto,
            Cantidad = h.Cantidad,
            CostoUnitario = h.CostoUnitario,
            Subtotal = h.Subtotal,
            Operador = h.UsuarioOperador
        });

        _dgvCostos.DataSource = new SortableBindingList<FilaHistorialCosto>(filasCostos);

        if (_dgvCostos.Columns["Fecha"] != null) _dgvCostos.Columns["Fecha"]!.DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
        if (_dgvCostos.Columns["CostoUnitario"] != null)
        {
            _dgvCostos.Columns["CostoUnitario"]!.HeaderText = "Costo Unit.";
            _dgvCostos.Columns["CostoUnitario"]!.DefaultCellStyle.Format = "N2";
        }
        if (_dgvCostos.Columns["Subtotal"] != null) _dgvCostos.Columns["Subtotal"]!.DefaultCellStyle.Format = "N2";
    }

    private void ExportarCsv()
    {
        if (_datosFiltrados.Count == 0) return;
        using var sfd = new SaveFileDialog { Filter = "Archivo CSV (*.csv)|*.csv", FileName = $"Rentabilidad_FlowZapas_{DateTime.Today:yyyyMMdd}.csv" };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        var sb = new StringBuilder();
        sb.AppendLine("SKU;Producto;StockActual;ParesComprados;TotalInvertido;CPP;ParesVendidos;IngresosVentas;CostoVentasCPP;GananciaBruta;MargenPct;ValorizacionStockCPP");
        foreach (var r in _datosFiltrados)
        {
            sb.AppendLine($"{r.Sku};{r.Producto};{r.StockActual};{r.TotalParesComprados};{r.TotalInvertido:0.00};{r.CostoPromedioPonderado:0.00};{r.ParesVendidos};{r.IngresosVentas:0.00};{r.CostoVentasCpp:0.00};{r.GananciaBruta:0.00};{r.MargenPorcentaje:0.00};{r.ValorizacionStockCpp:0.00}");
        }
        File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
        MessageBox.Show(this, "Reporte exportado a CSV correctamente.", "Exportado", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
