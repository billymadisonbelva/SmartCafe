using SmartCafe.Core.Logic;
using SmartCafe.Core.Models;

namespace SmartCafe.Desktop.UI;

public class OrderQueueControl : UserControl
{
    private readonly OrderService _orderService;

    private readonly ComboBox _cmbStatusFilter = new();
    private readonly CheckBox _chkAutoRefresh = new();
    private readonly Button _btnRefresh = new();
    private readonly Label _lblCount = new();

    private readonly DataGridView _gridOrders = new();
    private readonly DataGridView _gridDetails = new();

    private readonly Label _lblSelectedOrder = new();
    private readonly Button _btnMarkDiproses = new();
    private readonly Button _btnMarkSelesai = new();
    private readonly Button _btnOpenKasir = new();

    private readonly System.Windows.Forms.Timer _autoRefreshTimer = new();
    private List<Pesanan> _orders = new();
    private Pesanan? _selectedOrder;
    private bool _isSuppressingSelection;

    public event EventHandler<string>? PayOrderRequested;

    public OrderQueueControl(OrderService orderService)
    {
        _orderService = orderService;
        InitializeLayout();

        _autoRefreshTimer.Interval = 5000;
        _autoRefreshTimer.Tick += async (_, _) =>
        {
            if (Visible && _chkAutoRefresh.Checked)
            {
                await LoadOrdersAsync();
            }
        };
    }

    public async Task LoadOrdersAsync()
    {
        var previousSelectedId = _selectedOrder?.IdPesanan;
        try
        {
            var filter = _cmbStatusFilter.SelectedItem?.ToString();
            _orders = await _orderService.GetOrderQueueAsync(filter);

            _isSuppressingSelection = true;
            _gridOrders.DataSource = null;
            _gridOrders.DataSource = _orders;

            _lblCount.Text = $"Total Antrean: {_orders.Count} pesanan";

            if (_orders.Count == 0)
            {
                _selectedOrder = null;
                _gridDetails.DataSource = null;
                UpdateActionState();
                return;
            }

            var targetRowIndex = 0;
            if (!string.IsNullOrWhiteSpace(previousSelectedId))
            {
                var foundIndex = _orders.FindIndex(o => o.IdPesanan == previousSelectedId);
                if (foundIndex >= 0)
                {
                    targetRowIndex = foundIndex;
                }
            }

            _gridOrders.Rows[targetRowIndex].Selected = true;
            _isSuppressingSelection = false;
            await LoadSelectedOrderDetailsAsync(_orders[targetRowIndex]);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Gagal memuat antrean pesanan: {ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _isSuppressingSelection = false;
        }
    }

    private void InitializeLayout()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Surface;
        Padding = new Padding(16);

        var topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            BackColor = Theme.Card,
            Padding = new Padding(12, 8, 12, 8),
            Margin = new Padding(0, 0, 0, 12)
        };

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 650,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _cmbStatusFilter.Items.AddRange(new object[]
        {
            "Semua", "Menunggu", "Diproses", "Selesai", "Selesai/Lunas"
        });
        _cmbStatusFilter.SelectedIndex = 0;
        _cmbStatusFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbStatusFilter.Width = 140;
        _cmbStatusFilter.Font = new Font("Segoe UI", 9.5f);
        _cmbStatusFilter.SelectedIndexChanged += async (_, _) => await LoadOrdersAsync();

        _btnRefresh.Text = "Refresh Antrean";
        _btnRefresh.Width = 130;
        _btnRefresh.Height = 32;
        Theme.StylePrimaryButton(_btnRefresh, Theme.Espresso);
        _btnRefresh.Click += async (_, _) => await LoadOrdersAsync();

        _chkAutoRefresh.Text = "Auto-Refresh (5 dtk)";
        _chkAutoRefresh.AutoSize = true;
        _chkAutoRefresh.Font = new Font("Segoe UI", 9.5f);
        _chkAutoRefresh.Padding = new Padding(8, 6, 0, 0);
        _chkAutoRefresh.Checked = true;
        _chkAutoRefresh.CheckedChanged += (_, _) =>
        {
            _autoRefreshTimer.Enabled = _chkAutoRefresh.Checked;
        };
        _autoRefreshTimer.Start();

        flow.Controls.Add(new Label
        {
            Text = "Status:",
            AutoSize = true,
            Padding = new Padding(0, 7, 6, 0),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        });
        flow.Controls.Add(_cmbStatusFilter);
        flow.Controls.Add(_btnRefresh);
        flow.Controls.Add(_chkAutoRefresh);

        _lblCount.Dock = DockStyle.Right;
        _lblCount.Width = 220;
        _lblCount.TextAlign = ContentAlignment.MiddleRight;
        _lblCount.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        _lblCount.ForeColor = Theme.TextMuted;

        topBar.Controls.Add(_lblCount);
        topBar.Controls.Add(flow);

        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0, 12, 0, 0)
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));

        // Left: Orders Grid
        var leftCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Card,
            Padding = new Padding(12),
            Margin = new Padding(0, 0, 12, 0)
        };

        var leftTitle = new Label
        {
            Text = "Daftar Pesanan Masuk (Dari Mobile Self-Order)",
            Dock = DockStyle.Top,
            Height = 28,
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            ForeColor = Theme.Espresso
        };

        Theme.StyleGrid(_gridOrders);
        _gridOrders.Dock = DockStyle.Fill;
        _gridOrders.AutoGenerateColumns = false;
        _gridOrders.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "NomorMeja",
            HeaderText = "Meja",
            DataPropertyName = nameof(Pesanan.NomorMeja),
            FillWeight = 14
        });
        _gridOrders.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "NamaPelanggan",
            HeaderText = "Pelanggan",
            DataPropertyName = nameof(Pesanan.NamaPelanggan),
            FillWeight = 24
        });
        _gridOrders.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "WaktuPesan",
            HeaderText = "Waktu",
            DataPropertyName = nameof(Pesanan.WaktuPesan),
            FillWeight = 18,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "HH:mm:ss" }
        });
        _gridOrders.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "TotalHarga",
            HeaderText = "Total",
            DataPropertyName = nameof(Pesanan.TotalHarga),
            FillWeight = 18,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _gridOrders.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "StatusPesanan",
            HeaderText = "Status",
            DataPropertyName = nameof(Pesanan.StatusPesanan),
            FillWeight = 20
        });
        _gridOrders.SelectionChanged += GridOrders_SelectionChanged;
        _gridOrders.CellFormatting += GridOrders_CellFormatting;

        leftCard.Controls.Add(_gridOrders);
        leftCard.Controls.Add(leftTitle);

        // Right: Order Details + Status Actions
        var rightCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Card,
            Padding = new Padding(12)
        };

        _lblSelectedOrder.Text = "Pilih pesanan untuk melihat detail item";
        _lblSelectedOrder.Dock = DockStyle.Top;
        _lblSelectedOrder.Height = 42;
        _lblSelectedOrder.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        _lblSelectedOrder.ForeColor = Theme.Espresso;

        Theme.StyleGrid(_gridDetails);
        _gridDetails.Dock = DockStyle.Fill;
        _gridDetails.AutoGenerateColumns = false;
        _gridDetails.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Menu",
            DataPropertyName = nameof(DetailPesanan.NamaMenu),
            FillWeight = 40
        });
        _gridDetails.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Qty",
            DataPropertyName = nameof(DetailPesanan.Qty),
            FillWeight = 12,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
        });
        _gridDetails.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Subtotal",
            DataPropertyName = nameof(DetailPesanan.Subtotal),
            FillWeight = 22,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _gridDetails.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Catatan",
            DataPropertyName = nameof(DetailPesanan.Catatan),
            FillWeight = 26
        });

        var actionPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 52,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 10, 0, 0)
        };

        _btnMarkDiproses.Text = "Proses (Dapur)";
        _btnMarkDiproses.Height = 36;
        _btnMarkDiproses.Width = 125;
        Theme.StylePrimaryButton(_btnMarkDiproses, Theme.AccentAmber);
        _btnMarkDiproses.Click += async (_, _) => await UpdateOrderStatusAsync("Diproses");

        _btnMarkSelesai.Text = "Siap Disajikan";
        _btnMarkSelesai.Height = 36;
        _btnMarkSelesai.Width = 125;
        Theme.StylePrimaryButton(_btnMarkSelesai, Theme.AccentGreen);
        _btnMarkSelesai.Click += async (_, _) => await UpdateOrderStatusAsync("Selesai");

        _btnOpenKasir.Text = "Bayar di Kasir";
        _btnOpenKasir.Height = 36;
        _btnOpenKasir.Width = 130;
        Theme.StylePrimaryButton(_btnOpenKasir, Theme.Accent);
        _btnOpenKasir.Click += (_, _) =>
        {
            if (_selectedOrder is not null)
            {
                PayOrderRequested?.Invoke(this, _selectedOrder.IdPesanan);
            }
        };

        actionPanel.Controls.Add(_btnMarkDiproses);
        actionPanel.Controls.Add(_btnMarkSelesai);
        actionPanel.Controls.Add(_btnOpenKasir);

        rightCard.Controls.Add(_gridDetails);
        rightCard.Controls.Add(actionPanel);
        rightCard.Controls.Add(_lblSelectedOrder);

        split.Controls.Add(leftCard, 0, 0);
        split.Controls.Add(rightCard, 1, 0);

        Controls.Add(split);
        Controls.Add(topBar);
        UpdateActionState();
    }

    private async void GridOrders_SelectionChanged(object? sender, EventArgs e)
    {
        if (_isSuppressingSelection || _gridOrders.SelectedRows.Count == 0)
        {
            return;
        }

        if (_gridOrders.SelectedRows[0].DataBoundItem is Pesanan order)
        {
            await LoadSelectedOrderDetailsAsync(order);
        }
    }

    private async Task LoadSelectedOrderDetailsAsync(Pesanan order)
    {
        _selectedOrder = order;
        _lblSelectedOrder.Text = $"{order.NomorMeja} • {order.NamaPelanggan}\r\nID: {order.IdPesanan} ({order.StatusPesanan})";

        var details = await _orderService.GetOrderDetailsAsync(order.IdPesanan);
        _gridDetails.DataSource = null;
        _gridDetails.DataSource = details;
        UpdateActionState();
    }

    private void GridOrders_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (_gridOrders.Columns[e.ColumnIndex].Name != "StatusPesanan" || e.Value is not string status)
        {
            return;
        }

        e.CellStyle!.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        e.CellStyle.ForeColor = status switch
        {
            "Menunggu" => Theme.AccentRed,
            "Diproses" => Theme.AccentAmber,
            "Selesai" => Theme.Accent,
            _ => Theme.AccentGreen
        };
    }

    private async Task UpdateOrderStatusAsync(string newStatus)
    {
        if (_selectedOrder is null)
        {
            return;
        }

        try
        {
            await _orderService.UpdateStatusAsync(_selectedOrder.IdPesanan, newStatus);
            await LoadOrdersAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Gagal mengubah status: {ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void UpdateActionState()
    {
        var hasOrder = _selectedOrder is not null;
        var isPaid = string.Equals(_selectedOrder?.StatusPesanan, "Selesai/Lunas", StringComparison.OrdinalIgnoreCase);

        _btnMarkDiproses.Enabled = hasOrder && !isPaid;
        _btnMarkSelesai.Enabled = hasOrder && !isPaid;
        _btnOpenKasir.Enabled = hasOrder && !isPaid;
    }
}
