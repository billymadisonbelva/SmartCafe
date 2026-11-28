using System.Drawing.Printing;
using System.Text;
using SmartCafe.Core.Models;

namespace SmartCafe.Desktop.UI;

public class ReceiptPreviewForm : Form
{
    private readonly string _receiptText;
    private readonly TextBox _txtPreview = new();

    public ReceiptPreviewForm(Pesanan order, TransaksiKasir transaksi, PaymentCalculation calc)
    {
        Text = $"Pratinjau Struk - {transaksi.IdTransaksi}";
        Size = new Size(440, 620);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = Theme.Surface;

        _receiptText = BuildReceiptText(order, transaksi, calc);

        _txtPreview.Multiline = true;
        _txtPreview.ReadOnly = true;
        _txtPreview.ScrollBars = ScrollBars.Vertical;
        _txtPreview.Dock = DockStyle.Fill;
        _txtPreview.Font = new Font("Consolas", 10f);
        _txtPreview.BackColor = Color.White;
        _txtPreview.ForeColor = Theme.TextPrimary;
        _txtPreview.Text = _receiptText;
        _txtPreview.SelectionLength = 0;

        var container = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14)
        };
        container.Controls.Add(_txtPreview);

        var buttonBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 52,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(14, 8, 14, 10),
            BackColor = Theme.Card
        };

        var btnClose = new Button { Text = "Tutup", Height = 34, Width = 90 };
        Theme.StyleSecondaryButton(btnClose);
        btnClose.Click += (_, _) => Close();

        var btnSave = new Button { Text = "Simpan TXT", Height = 34, Width = 110 };
        Theme.StyleSecondaryButton(btnSave);
        btnSave.Click += (_, _) => SaveReceiptToFile(transaksi.IdTransaksi);

        var btnPrint = new Button { Text = "Cetak / Print", Height = 34, Width = 125 };
        Theme.StylePrimaryButton(btnPrint, Theme.Accent);
        btnPrint.Click += (_, _) => PrintReceipt();

        buttonBar.Controls.Add(btnClose);
        buttonBar.Controls.Add(btnSave);
        buttonBar.Controls.Add(btnPrint);

        Controls.Add(container);
        Controls.Add(buttonBar);
    }

    private static string BuildReceiptText(Pesanan order, TransaksiKasir tx, PaymentCalculation calc)
    {
        var sb = new StringBuilder();
        sb.AppendLine("========================================");
        sb.AppendLine("           SMART CAFE ECOSYSTEM         ");
        sb.AppendLine("    Jl. Raya Serang No. 01, Kota Serang ");
        sb.AppendLine("========================================");
        sb.AppendLine($"No. Transaksi : {tx.IdTransaksi}");
        sb.AppendLine($"No. Pesanan   : {order.IdPesanan}");
        sb.AppendLine($"Waktu Bayar   : {tx.WaktuBayar:dd/MM/yyyy HH:mm:ss}");
        sb.AppendLine($"Meja          : {order.NomorMeja}");
        sb.AppendLine($"Pelanggan     : {order.NamaPelanggan}");
        sb.AppendLine("----------------------------------------");

        foreach (var item in order.Details)
        {
            sb.AppendLine(item.NamaMenu);
            sb.AppendLine($"  {item.Qty} x {item.HargaSatuan,10:N0}   = {item.Subtotal,12:N0}");
            if (!string.IsNullOrWhiteSpace(item.Catatan))
            {
                sb.AppendLine($"  *Catatan: {item.Catatan}");
            }
        }

        sb.AppendLine("----------------------------------------");
        sb.AppendLine($"Subtotal          : {calc.Subtotal,16:N0}");
        if (calc.DiskonNominal > 0)
        {
            sb.AppendLine($"Diskon ({calc.DiskonPersen:0}%)      : -{calc.DiskonNominal,15:N0}");
        }
        if (calc.PajakNominal > 0)
        {
            sb.AppendLine($"Pajak ({calc.PajakPersen:0}%)       : {calc.PajakNominal,16:N0}");
        }
        sb.AppendLine($"TOTAL BAYAR       : {tx.TotalBayar,16:N0}");
        sb.AppendLine($"Uang Diterima     : {tx.UangBayar,16:N0}");
        sb.AppendLine($"Kembalian         : {tx.UangKembali,16:N0}");
        sb.AppendLine("========================================");
        sb.AppendLine("   Terima kasih atas kunjungan Anda!    ");
        sb.AppendLine("      Status Pesanan: Selesai/Lunas     ");
        sb.AppendLine("========================================");
        return sb.ToString();
    }

    private void PrintReceipt()
    {
        using var doc = new PrintDocument();
        doc.DocumentName = "Struk Smart Cafe";
        doc.PrintPage += (_, e) =>
        {
            using var font = new Font("Consolas", 10f);
            e.Graphics?.DrawString(_receiptText, font, Brushes.Black, new PointF(20, 20));
        };

        using var preview = new PrintPreviewDialog
        {
            Document = doc,
            Width = 600,
            Height = 720
        };
        preview.ShowDialog(this);
    }

    private void SaveReceiptToFile(string idTransaksi)
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "Text Files (*.txt)|*.txt",
            FileName = $"Struk_{idTransaksi}.txt"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            File.WriteAllText(dialog.FileName, _receiptText, Encoding.UTF8);
            MessageBox.Show("Struk berhasil disimpan.", "Info",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
