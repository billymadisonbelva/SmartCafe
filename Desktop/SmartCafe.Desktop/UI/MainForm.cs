using SmartCafe.Core.Data;
using SmartCafe.Core.Logic;

namespace SmartCafe.Desktop.UI;

public class MainForm : Form
{
    private readonly DbConnectionFactory _dbFactory;
    private readonly MenuManagementControl _menuControl;
    private readonly OrderQueueControl _queueControl;
    private readonly PosPaymentControl _posControl;

    private readonly Panel _contentHost = new();
    private readonly Label _lblHeaderTitle = new();
    private readonly Label _lblDbStatus = new();

    private readonly Button _navQueue = new();
    private readonly Button _navPos = new();
    private readonly Button _navMenu = new();

    public MainForm(
        DbConnectionFactory dbFactory,
        MenuService menuService,
        OrderService orderService,
        PosService posService)
    {
        _dbFactory = dbFactory;
        _menuControl = new MenuManagementControl(menuService);
        _queueControl = new OrderQueueControl(orderService);
        _posControl = new PosPaymentControl(orderService, posService);

        _queueControl.PayOrderRequested += async (_, orderId) =>
        {
            await ShowPosAsync(orderId);
        };

        InitializeShell();
        Shown += async (_, _) => await OnFormShownAsync();
    }

    private void InitializeShell()
    {
        Text = "Smart Café Ecosystem — Back-Office & POS";
        MinimumSize = new Size(1120, 680);
        Size = new Size(1260, 760);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Surface;

        // Top Dark-Green Brand Bar
        var topBanner = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            BackColor = Theme.Espresso,
            Padding = new Padding(22, 0, 22, 0)
        };

        var brandPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 460,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 14, 0, 0)
        };

        var brandTitle = new Label
        {
            Text = "SMART CAFÉ",
            AutoSize = true,
            Font = new Font("Segoe UI", 15f, FontStyle.Bold),
            ForeColor = Color.White,
            Margin = new Padding(0, 0, 12, 0)
        };

        var brandSub = new Label
        {
            Text = "|  Back-Office POS & Self-Order Monitor",
            AutoSize = true,
            Font = new Font("Segoe UI", 10f),
            ForeColor = Color.FromArgb(203, 224, 212),
            Padding = new Padding(0, 5, 0, 0)
        };

        brandPanel.Controls.Add(brandTitle);
        brandPanel.Controls.Add(brandSub);

        _lblDbStatus.Text = "Memeriksa koneksi SQL Server...";
        _lblDbStatus.Dock = DockStyle.Right;
        _lblDbStatus.Width = 400;
        _lblDbStatus.TextAlign = ContentAlignment.MiddleRight;
        _lblDbStatus.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        _lblDbStatus.ForeColor = Color.FromArgb(203, 224, 212);

        topBanner.Controls.Add(_lblDbStatus);
        topBanner.Controls.Add(brandPanel);

        // White Navigation Tab Strip
        var navStrip = new Panel
        {
            Dock = DockStyle.Top,
            Height = 54,
            BackColor = Theme.Card,
            Padding = new Padding(22, 8, 22, 8)
        };

        var navButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 650,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        ConfigureNavButton(_navQueue, "Antrean Pesanan", async () => await ShowQueueAsync());
        ConfigureNavButton(_navPos, "Kasir & Pembayaran", async () => await ShowPosAsync());
        ConfigureNavButton(_navMenu, "Master Menu (CRUD)", async () => await ShowMenuAsync());

        navButtons.Controls.Add(_navQueue);
        navButtons.Controls.Add(_navPos);
        navButtons.Controls.Add(_navMenu);

        _lblHeaderTitle.Text = "Monitor Antrean Pesanan Masuk";
        _lblHeaderTitle.Dock = DockStyle.Right;
        _lblHeaderTitle.Width = 420;
        _lblHeaderTitle.TextAlign = ContentAlignment.MiddleRight;
        _lblHeaderTitle.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
        _lblHeaderTitle.ForeColor = Theme.Espresso;

        var divider = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 1,
            BackColor = Theme.Border
        };

        navStrip.Controls.Add(_lblHeaderTitle);
        navStrip.Controls.Add(navButtons);
        navStrip.Controls.Add(divider);

        _contentHost.Dock = DockStyle.Fill;

        Controls.Add(_contentHost);
        Controls.Add(navStrip);
        Controls.Add(topBanner);
    }

    private static void ConfigureNavButton(Button btn, string text, Func<Task> onClick)
    {
        btn.Text = text;
        btn.Height = 36;
        btn.Width = 175;
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 1;
        btn.FlatAppearance.BorderColor = Theme.Border;
        btn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        btn.Cursor = Cursors.Hand;
        btn.Margin = new Padding(0, 0, 10, 0);
        btn.Click += async (_, _) => await onClick();
    }

    private async Task OnFormShownAsync()
    {
        await CheckDatabaseStatusAsync();
        await ShowQueueAsync();
    }

    private async Task CheckDatabaseStatusAsync()
    {
        try
        {
            await using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();
            _lblDbStatus.Text = $"● Terhubung: {conn.DataSource} ({conn.Database})";
            _lblDbStatus.ForeColor = Color.FromArgb(167, 243, 208);
        }
        catch (Exception ex)
        {
            _lblDbStatus.Text = $"● DB Error: {ex.Message}";
            _lblDbStatus.ForeColor = Color.FromArgb(254, 202, 202);
        }
    }

    private void SetActiveNav(Button activeBtn, string title, Control control)
    {
        foreach (var b in new[] { _navQueue, _navPos, _navMenu })
        {
            var isActive = b == activeBtn;
            b.BackColor = isActive ? Theme.Espresso : Color.White;
            b.ForeColor = isActive ? Color.White : Theme.Espresso;
            b.FlatAppearance.BorderColor = isActive ? Theme.Espresso : Theme.Border;
        }

        _lblHeaderTitle.Text = title;
        _contentHost.Controls.Clear();
        _contentHost.Controls.Add(control);
    }

    private async Task ShowQueueAsync()
    {
        SetActiveNav(_navQueue, "Monitor Antrean Pesanan Masuk", _queueControl);
        await _queueControl.LoadOrdersAsync();
    }

    private async Task ShowPosAsync(string? orderId = null)
    {
        SetActiveNav(_navPos, "Kasir & Pembayaran Transaksi (POS)", _posControl);
        await _posControl.LoadDataAsync(orderId);
    }

    private async Task ShowMenuAsync()
    {
        SetActiveNav(_navMenu, "Manajemen Master Menu & Kategori", _menuControl);
        await _menuControl.LoadInitialDataAsync();
    }
}
