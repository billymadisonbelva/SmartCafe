using System.Globalization;

namespace SmartCafe.Desktop.UI;

internal static class Theme
{
    public static readonly CultureInfo IdCulture = new("id-ID");

    // White & Dark Forest Green Palette
    public static readonly Color Espresso = Color.FromArgb(20, 61, 43);        // Hijau Tua Utama (#143D2B)
    public static readonly Color EspressoLight = Color.FromArgb(30, 86, 59);   // Hijau Tua Sekunder (#1E563B)
    public static readonly Color Accent = Color.FromArgb(27, 94, 62);          // Hijau Aksen (#1B5E3E)
    public static readonly Color AccentGreen = Color.FromArgb(46, 125, 50);    // Hijau Sukses (#2E7D32)
    public static readonly Color AccentAmber = Color.FromArgb(180, 115, 14);   // Amber Status Diproses
    public static readonly Color AccentRed = Color.FromArgb(185, 28, 28);      // Merah Habis / Hapus
    public static readonly Color Surface = Color.FromArgb(245, 248, 246);      // Putih Lembut (#F5F8F6)
    public static readonly Color Card = Color.White;                           // Putih Bersih (#FFFFFF)
    public static readonly Color Border = Color.FromArgb(216, 226, 220);       // Abu-Hijau Halus (#D8E2DC)
    public static readonly Color TextPrimary = Color.FromArgb(22, 36, 29);     // Hitam Kehijauan (#16241D)
    public static readonly Color TextMuted = Color.FromArgb(95, 117, 105);     // Teks Sekunder (#5F7569)
    public static readonly Color SelectionBg = Color.FromArgb(223, 238, 229);  // Sorot Baris Tabel (#DFEEE5)

    public static string FormatRupiah(decimal value) =>
        $"Rp {value.ToString("N0", IdCulture)}";

    public static void StylePrimaryButton(Button btn, Color? bgColor = null)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.BackColor = bgColor ?? Accent;
        btn.ForeColor = Color.White;
        btn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        btn.Cursor = Cursors.Hand;
        btn.Padding = new Padding(10, 4, 10, 4);
    }

    public static void StyleSecondaryButton(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderColor = Border;
        btn.FlatAppearance.BorderSize = 1;
        btn.BackColor = Color.White;
        btn.ForeColor = Espresso;
        btn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        btn.Cursor = Cursors.Hand;
        btn.Padding = new Padding(10, 4, 10, 4);
    }

    public static void StyleGrid(DataGridView grid)
    {
        grid.BackgroundColor = Card;
        grid.BorderStyle = BorderStyle.FixedSingle;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Espresso;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 8, 8, 8);
        grid.ColumnHeadersHeight = 40;
        grid.DefaultCellStyle.Font = new Font("Segoe UI", 9.5f);
        grid.DefaultCellStyle.ForeColor = TextPrimary;
        grid.DefaultCellStyle.SelectionBackColor = SelectionBg;
        grid.DefaultCellStyle.SelectionForeColor = TextPrimary;
        grid.DefaultCellStyle.Padding = new Padding(8, 4, 8, 4);
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 252, 250);
        grid.RowTemplate.Height = 34;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.ReadOnly = true;
        grid.MultiSelect = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.RowHeadersVisible = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
    }
}
