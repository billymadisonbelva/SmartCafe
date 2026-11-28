using SmartCafe.Core.Logic;
using SmartCafe.Core.Models;

namespace SmartCafe.Desktop.UI;

public class PosPaymentControl : UserControl
{
    private readonly OrderService _orderService;
    private readonly PosService _posService;

    private readonly ComboBox _cmbUnpaidOrders = new();
    private readonly Button _btnReloadOrders = new();
    private readonly DataGridView _gridItems = new();
    private readonly DataGridView _gridRecentTx = new();

    private readonly Label _lblOrderMeta = new();
    private readonly Label _lblSubtotalValue = new();
    private readonly NumericUpDown _numDiskon = new();
    private readonly NumericUpDown _numPajak = new();
    private readonly Label _lblTotalBayarValue = new();
    private readonly TextBox _txtUangDiterima = new();
    private readonly Label _lblKembalianValue = new();
    private readonly Button _btnPay = new();

    private List<Pesanan> _unpaidOrders = new();
    private Pesanan? _activeOrder;

    public PosPaymentControl(OrderService orderService, PosService posService)
    {
        _orderService = orderService;
        _posService = posService;
        InitializeLayout();
    }

    public async Task LoadDataAsync(string? selectOrderId = null)
    {
        try
        {
            _unpaidOrders = await _orderService.GetUnpaidOrdersAsync();

            _cmbUnpaidOrders.DataSource = null;
            _cmbUnpaidOrders.DataSource = _unpaidOrders;
            _cmbUnpaidOrders.DisplayMember = nameof(Pesanan.DisplayLabel);
            _cmbUnpaidOrders.ValueMember = nameof(Pesanan.IdPesanan);

            if (_unpaidOrders.Count == 0)
            {
                _activeOrder = null;
                _gridItems.DataSource = null;
                _lblOrderMeta.Text = "Tidak ada pesanan aktif yang menunggu pembayaran.";
                RecalculatePayment();
            }
            else if (!string.IsNullOrWhiteSpace(selectOrderId))
            {
                var match = _unpaidOrders.FirstOrDefault(o => o.IdPesanan == selectOrderId);
                if (match is not null)
                {
                    _cmbUnpaidOrders.SelectedItem = match;
                }
                await LoadActiveOrderDetailsAsync();
            }
            else
            {
                await LoadActiveOrderDetailsAsync();
            }

            var recentTx = await _posService.GetRecentTransactionsAsync(15);
            _gridRecentTx.DataSource = null;
            _gridRecentTx.DataSource = recentTx;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Gagal memuat data kasir: {ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void InitializeLayout()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Surface;
        Padding = new Padding(16);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));

        // Left side: Order selector + items + recent transactions
        var leftCol = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0, 0, 12, 0)
        };
        leftCol.RowStyles.Add(new RowStyle(SizeType.Percent, 64f));
        leftCol.RowStyles.Add(new RowStyle(SizeType.Percent, 36f));

        var orderCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Card,
            Padding = new Padding(14),
            Margin = new Padding(0, 0, 0, 10)
        };

        var selectorRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            ColumnCount = 3
        };
        selectorRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        selectorRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        selectorRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var lblSelect = new Label
        {
            Text = "Pilih Meja / Pesanan:",
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Padding = new Padding(0, 7, 8, 0)
        };

        _cmbUnpaidOrders.Dock = DockStyle.Fill;
        _cmbUnpaidOrders.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbUnpaidOrders.Font = new Font("Segoe UI", 9.5f);
        _cmbUnpaidOrders.SelectedIndexChanged += async (_, _) => await LoadActiveOrderDetailsAsync();

        _btnReloadOrders.Text = "Muat Ulang";
        _btnReloadOrders.Width = 100;
        _btnReloadOrders.Height = 30;
        _btnReloadOrders.Margin = new Padding(8, 0, 0, 0);
        Theme.StyleSecondaryButton(_btnReloadOrders);
        _btnReloadOrders.Click += async (_, _) => await LoadDataAsync();

        selectorRow.Controls.Add(lblSelect, 0, 0);
        selectorRow.Controls.Add(_cmbUnpaidOrders, 1, 0);
        selectorRow.Controls.Add(_btnReloadOrders, 2, 0);

        _lblOrderMeta.Dock = DockStyle.Top;
        _lblOrderMeta.Height = 26;
        _lblOrderMeta.Font = new Font("Segoe UI", 9f);
        _lblOrderMeta.ForeColor = Theme.TextMuted;
        _lblOrderMeta.Padding = new Padding(0, 4, 0, 4);

        Theme.StyleGrid(_gridItems);
        _gridItems.Dock = DockStyle.Fill;
        _gridItems.AutoGenerateColumns = false;
        _gridItems.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Menu",
            DataPropertyName = nameof(DetailPesanan.NamaMenu),
            FillWeight = 36
        });
        _gridItems.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Harga",
            DataPropertyName = nameof(DetailPesanan.HargaSatuan),
            FillWeight = 18,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _gridItems.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Qty",
            DataPropertyName = nameof(DetailPesanan.Qty),
            FillWeight = 10,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
        });
        _gridItems.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Subtotal",
            DataPropertyName = nameof(DetailPesanan.Subtotal),
            FillWeight = 18,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _gridItems.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Catatan",
            DataPropertyName = nameof(DetailPesanan.Catatan),
            FillWeight = 18
        });

        orderCard.Controls.Add(_gridItems);
        orderCard.Controls.Add(_lblOrderMeta);
        orderCard.Controls.Add(selectorRow);

        // Recent Transactions Card
        var historyCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Card,
            Padding = new Padding(12)
        };
        var historyTitle = new Label
        {
            Text = "Riwayat Transaksi Terakhir (Klik 2x untuk Pratinjau Struk)",
            Dock = DockStyle.Top,
            Height = 24,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Theme.Espresso
        };

        Theme.StyleGrid(_gridRecentTx);
        _gridRecentTx.Dock = DockStyle.Fill;
        _gridRecentTx.AutoGenerateColumns = false;
        _gridRecentTx.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "ID Transaksi",
            DataPropertyName = nameof(TransaksiKasir.IdTransaksi),
            FillWeight = 28
        });
        _gridRecentTx.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "ID Pesanan",
            DataPropertyName = nameof(TransaksiKasir.IdPesanan),
            FillWeight = 28
        });
        _gridRecentTx.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Total Bayar",
            DataPropertyName = nameof(TransaksiKasir.TotalBayar),
            FillWeight = 18,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _gridRecentTx.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Kembalian",
            DataPropertyName = nameof(TransaksiKasir.UangKembali),
            FillWeight = 14,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _gridRecentTx.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Waktu",
            DataPropertyName = nameof(TransaksiKasir.WaktuBayar),
            FillWeight = 12,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "HH:mm" }
        });
        _gridRecentTx.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0 && _gridRecentTx.Rows[e.RowIndex].DataBoundItem is TransaksiKasir tx)
            {
                await OpenReceiptForTransactionAsync(tx);
            }
        };

        historyCard.Controls.Add(_gridRecentTx);
        historyCard.Controls.Add(historyTitle);

        leftCol.Controls.Add(orderCard, 0, 0);
        leftCol.Controls.Add(historyCard, 0, 1);

        // Right Card: Payment Calculator
        var payCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Card,
            Padding = new Padding(18)
        };

        var payTitle = new Label
        {
            Text = "  Pembayaran Kasir (POS)",
            Dock = DockStyle.Top,
            Height = 40,
            TextAlign = ContentAlignment.MiddleLeft,
            BackColor = Theme.Espresso,
            Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
            ForeColor = Color.White
        };

        var summaryGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            Padding = new Padding(0, 12, 0, 12)
        };
        summaryGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48f));
        summaryGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52f));

        AddSummaryRow(summaryGrid, 0, "Subtotal Pesanan", _lblSubtotalValue, bold: true);

        _numDiskon.Maximum = 100;
        _numDiskon.Minimum = 0;
        _numDiskon.DecimalPlaces = 0;
        _numDiskon.Dock = DockStyle.Fill;
        _numDiskon.Font = new Font("Segoe UI", 10f);
        _numDiskon.ValueChanged += (_, _) => RecalculatePayment();
        AddInputRow(summaryGrid, 1, "Diskon (%)", _numDiskon);

        _numPajak.Maximum = 100;
        _numPajak.Minimum = 0;
        _numPajak.DecimalPlaces = 0;
        _numPajak.Dock = DockStyle.Fill;
        _numPajak.Font = new Font("Segoe UI", 10f);
        _numPajak.ValueChanged += (_, _) => RecalculatePayment();
        AddInputRow(summaryGrid, 2, "Pajak / PB1 (%)", _numPajak);

        _lblTotalBayarValue.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
        _lblTotalBayarValue.ForeColor = Theme.Accent;
        AddSummaryRow(summaryGrid, 3, "TOTAL BAYAR", _lblTotalBayarValue, bold: true);

        _txtUangDiterima.Dock = DockStyle.Fill;
        _txtUangDiterima.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
        _txtUangDiterima.TextAlign = HorizontalAlignment.Right;
        _txtUangDiterima.PlaceholderText = "0";
        _txtUangDiterima.TextChanged += (_, _) => RecalculatePayment();
        AddInputRow(summaryGrid, 4, "Uang Diterima (Rp)", _txtUangDiterima);

        _lblKembalianValue.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
        _lblKembalianValue.ForeColor = Theme.AccentGreen;
        AddSummaryRow(summaryGrid, 5, "Kembalian", _lblKembalianValue, bold: true);

        // Quick Cash Row
        var quickCashPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 4, 0, 8)
        };
        AddQuickCashButton(quickCashPanel, "Uang Pas", () =>
        {
            if (_activeOrder is null) return;
            var calc = GetCurrentCalculation();
            _txtUangDiterima.Text = calc.TotalBayar.ToString("0");
        });
        AddQuickCashButton(quickCashPanel, "50.000", () => _txtUangDiterima.Text = "50000");
        AddQuickCashButton(quickCashPanel, "100.000", () => _txtUangDiterima.Text = "100000");
        AddQuickCashButton(quickCashPanel, "200.000", () => _txtUangDiterima.Text = "200000");

        _btnPay.Text = "Proses Pembayaran && Cetak Struk";
        _btnPay.Dock = DockStyle.Top;
        _btnPay.Height = 46;
        Theme.StylePrimaryButton(_btnPay, Theme.AccentGreen);
        _btnPay.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
        _btnPay.Click += async (_, _) => await ProcessPaymentAsync();

        payCard.Controls.Add(_btnPay);
        payCard.Controls.Add(quickCashPanel);
        payCard.Controls.Add(summaryGrid);
        payCard.Controls.Add(payTitle);

        root.Controls.Add(leftCol, 0, 0);
        root.Controls.Add(payCard, 1, 0);
        Controls.Add(root);
    }

    private static void AddSummaryRow(TableLayoutPanel grid, int row, string caption, Label valueLabel, bool bold)
    {
        var lbl = new Label
        {
            Text = caption,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", bold ? 10.5f : 9.5f, bold ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = Theme.TextPrimary,
            Margin = new Padding(0, 6, 0, 6)
        };
        valueLabel.Dock = DockStyle.Fill;
        valueLabel.TextAlign = ContentAlignment.MiddleRight;
        if (valueLabel.Font.Size < 12f)
        {
            valueLabel.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
        }
        valueLabel.Margin = new Padding(0, 6, 0, 6);

        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.Controls.Add(lbl, 0, row);
        grid.Controls.Add(valueLabel, 1, row);
    }

    private static void AddInputRow(TableLayoutPanel grid, int row, string caption, Control input)
    {
        var lbl = new Label
        {
            Text = caption,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Theme.TextPrimary,
            Margin = new Padding(0, 6, 0, 6)
        };
        input.Margin = new Padding(0, 6, 0, 6);
        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.Controls.Add(lbl, 0, row);
        grid.Controls.Add(input, 1, row);
    }

    private static void AddQuickCashButton(FlowLayoutPanel panel, string text, Action onClick)
    {
        var btn = new Button
        {
            Text = text,
            Height = 30,
            AutoSize = true,
            Margin = new Padding(0, 0, 6, 0)
        };
        Theme.StyleSecondaryButton(btn);
        btn.Click += (_, _) => onClick();
        panel.Controls.Add(btn);
    }

    private async Task LoadActiveOrderDetailsAsync()
    {
        if (_cmbUnpaidOrders.SelectedItem is not Pesanan selected)
        {
            _activeOrder = null;
            _gridItems.DataSource = null;
            RecalculatePayment();
            return;
        }

        _activeOrder = await _orderService.GetOrderWithDetailsAsync(selected.IdPesanan);
        if (_activeOrder is null)
        {
            return;
        }

        _lblOrderMeta.Text = $"Pelanggan: {_activeOrder.NamaPelanggan} | Waktu: {_activeOrder.WaktuPesan:dd MMM yyyy HH:mm} | Status: {_activeOrder.StatusPesanan}";
        _gridItems.DataSource = null;
        _gridItems.DataSource = _activeOrder.Details;
        _txtUangDiterima.Clear();
        RecalculatePayment();
    }

    private PaymentCalculation GetCurrentCalculation()
    {
        var subtotal = _activeOrder?.TotalHarga ?? 0m;
        decimal.TryParse(_txtUangDiterima.Text.Trim(), out var uangBayar);
        return _posService.CalculatePayment(subtotal, _numDiskon.Value, _numPajak.Value, uangBayar);
    }

    private void RecalculatePayment()
    {
        var calc = GetCurrentCalculation();
        _lblSubtotalValue.Text = Theme.FormatRupiah(calc.Subtotal);
        _lblTotalBayarValue.Text = Theme.FormatRupiah(calc.TotalBayar);

        if (_activeOrder is null)
        {
            _lblKembalianValue.Text = "Rp 0";
            _btnPay.Enabled = false;
            return;
        }

        if (calc.UangBayar < calc.TotalBayar)
        {
            _lblKembalianValue.Text = "Kurang";
            _lblKembalianValue.ForeColor = Theme.AccentRed;
        }
        else
        {
            _lblKembalianValue.Text = Theme.FormatRupiah(calc.UangKembali);
            _lblKembalianValue.ForeColor = Theme.AccentGreen;
        }

        _btnPay.Enabled = _activeOrder is not null;
    }

    private async Task ProcessPaymentAsync()
    {
        if (_activeOrder is null)
        {
            MessageBox.Show("Pilih pesanan berdasarkan nomor meja terlebih dahulu.", "Info",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!decimal.TryParse(_txtUangDiterima.Text.Trim(), out var uangBayar))
        {
            MessageBox.Show("Masukkan nominal uang diterima dengan angka yang valid.", "Validasi",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _txtUangDiterima.Focus();
            return;
        }

        try
        {
            var calc = GetCurrentCalculation();
            var (tx, order) = await _posService.ProcessPaymentAsync(
                _activeOrder.IdPesanan,
                _numDiskon.Value,
                _numPajak.Value,
                uangBayar);

            using var receipt = new ReceiptPreviewForm(order, tx, calc);
            receipt.ShowDialog(this);

            _numDiskon.Value = 0;
            _numPajak.Value = 0;
            _txtUangDiterima.Clear();
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Pembayaran Gagal",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task OpenReceiptForTransactionAsync(TransaksiKasir tx)
    {
        var order = await _orderService.GetOrderWithDetailsAsync(tx.IdPesanan);
        if (order is null)
        {
            return;
        }

        var calc = new PaymentCalculation
        {
            Subtotal = order.TotalHarga,
            DiskonPersen = 0,
            DiskonNominal = 0,
            PajakPersen = 0,
            PajakNominal = Math.Max(0, tx.TotalBayar - order.TotalHarga),
            TotalBayar = tx.TotalBayar,
            UangBayar = tx.UangBayar,
            UangKembali = tx.UangKembali
        };

        using var receipt = new ReceiptPreviewForm(order, tx, calc);
        receipt.ShowDialog(this);
    }
}
