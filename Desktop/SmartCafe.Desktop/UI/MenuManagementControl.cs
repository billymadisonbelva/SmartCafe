using SmartCafe.Core.Logic;
using SmartCafe.Core.Models;

namespace SmartCafe.Desktop.UI;

public class MenuManagementControl : UserControl
{
    private readonly MenuService _menuService;

    private readonly TextBox _txtSearch = new();
    private readonly ComboBox _cmbFilterKategori = new();
    private readonly Button _btnRefresh = new();
    private readonly DataGridView _gridMenus = new();

    private readonly TextBox _txtIdMenu = new();
    private readonly TextBox _txtNamaMenu = new();
    private readonly ComboBox _cmbKategori = new();
    private readonly TextBox _txtHarga = new();
    private readonly ComboBox _cmbStok = new();

    private readonly Button _btnAdd = new();
    private readonly Button _btnUpdate = new();
    private readonly Button _btnDelete = new();
    private readonly Button _btnReset = new();
    private readonly Label _lblMode = new();

    private List<KategoriMenu> _categories = new();
    private List<MenuItemModel> _menus = new();
    private bool _isSuppressingSelection;

    public MenuManagementControl(MenuService menuService)
    {
        _menuService = menuService;
        InitializeLayout();
    }

    public async Task LoadInitialDataAsync()
    {
        await LoadCategoriesAsync();
        await LoadMenusAsync();
        ResetForm();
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
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66f));

        // Right Card: Search + Grid
        var leftCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Card,
            Padding = new Padding(14),
            Margin = new Padding(12, 0, 0, 0)
        };

        var filterBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 8)
        };

        _txtSearch.Width = 210;
        _txtSearch.PlaceholderText = "Cari kode / nama menu...";
        _txtSearch.Font = new Font("Segoe UI", 9.5f);
        _txtSearch.TextChanged += async (_, _) => await LoadMenusAsync();

        _cmbFilterKategori.Width = 150;
        _cmbFilterKategori.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbFilterKategori.Font = new Font("Segoe UI", 9.5f);
        _cmbFilterKategori.SelectedIndexChanged += async (_, _) => await LoadMenusAsync();

        _btnRefresh.Text = "Refresh";
        _btnRefresh.Height = 30;
        _btnRefresh.Width = 90;
        Theme.StyleSecondaryButton(_btnRefresh);
        _btnRefresh.Click += async (_, _) => await LoadMenusAsync();

        filterBar.Controls.Add(new Label
        {
            Text = "Filter:",
            AutoSize = true,
            Padding = new Padding(0, 6, 6, 0),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Theme.TextPrimary
        });
        filterBar.Controls.Add(_txtSearch);
        filterBar.Controls.Add(_cmbFilterKategori);
        filterBar.Controls.Add(_btnRefresh);

        Theme.StyleGrid(_gridMenus);
        _gridMenus.Dock = DockStyle.Fill;
        _gridMenus.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "IdMenu",
            HeaderText = "Kode",
            DataPropertyName = nameof(MenuItemModel.IdMenu),
            FillWeight = 16
        });
        _gridMenus.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "NamaMenu",
            HeaderText = "Nama Menu",
            DataPropertyName = nameof(MenuItemModel.NamaMenu),
            FillWeight = 36
        });
        _gridMenus.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "NamaKategori",
            HeaderText = "Kategori",
            DataPropertyName = nameof(MenuItemModel.NamaKategori),
            FillWeight = 18
        });
        _gridMenus.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Harga",
            HeaderText = "Harga",
            DataPropertyName = nameof(MenuItemModel.Harga),
            FillWeight = 16,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _gridMenus.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "StatusStok",
            HeaderText = "Stok",
            DataPropertyName = nameof(MenuItemModel.StatusStok),
            FillWeight = 14
        });
        _gridMenus.AutoGenerateColumns = false;
        _gridMenus.SelectionChanged += GridMenus_SelectionChanged;
        _gridMenus.CellFormatting += GridMenus_CellFormatting;

        leftCard.Controls.Add(_gridMenus);
        leftCard.Controls.Add(filterBar);

        // Right Card: Form CRUD
        var rightCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Card,
            Padding = new Padding(16)
        };

        var formTitle = new Label
        {
            Text = "Form Master Menu",
            Dock = DockStyle.Top,
            Height = 30,
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            ForeColor = Theme.Espresso
        };

        _lblMode.Text = "Mode: Tambah Menu Baru";
        _lblMode.Dock = DockStyle.Top;
        _lblMode.Height = 22;
        _lblMode.Font = new Font("Segoe UI", 8.5f, FontStyle.Italic);
        _lblMode.ForeColor = Theme.TextMuted;

        var formPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            Padding = new Padding(0, 10, 0, 10)
        };

        AddField(formPanel, "Kode Menu (Unik, contoh: MN012)", _txtIdMenu);
        AddField(formPanel, "Nama Menu", _txtNamaMenu);

        _cmbKategori.DropDownStyle = ComboBoxStyle.DropDownList;
        AddField(formPanel, "Kategori", _cmbKategori);

        AddField(formPanel, "Harga (Rp)", _txtHarga);

        _cmbStok.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbStok.Items.AddRange(new object[] { "Tersedia", "Habis" });
        AddField(formPanel, "Status Stok", _cmbStok);

        var buttonGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 92,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(0, 8, 0, 0)
        };
        buttonGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        buttonGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        buttonGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
        buttonGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

        _btnAdd.Text = "Tambah";
        _btnAdd.Dock = DockStyle.Fill;
        _btnAdd.Margin = new Padding(0, 0, 6, 6);
        Theme.StylePrimaryButton(_btnAdd, Theme.AccentGreen);
        _btnAdd.Click += async (_, _) => await AddMenuAsync();

        _btnUpdate.Text = "Ubah";
        _btnUpdate.Dock = DockStyle.Fill;
        _btnUpdate.Margin = new Padding(6, 0, 0, 6);
        Theme.StylePrimaryButton(_btnUpdate, Theme.Accent);
        _btnUpdate.Click += async (_, _) => await UpdateMenuAsync();

        _btnDelete.Text = "Hapus";
        _btnDelete.Dock = DockStyle.Fill;
        _btnDelete.Margin = new Padding(0, 6, 6, 0);
        Theme.StylePrimaryButton(_btnDelete, Theme.AccentRed);
        _btnDelete.Click += async (_, _) => await DeleteMenuAsync();

        _btnReset.Text = "Reset Form";
        _btnReset.Dock = DockStyle.Fill;
        _btnReset.Margin = new Padding(6, 6, 0, 0);
        Theme.StyleSecondaryButton(_btnReset);
        _btnReset.Click += (_, _) => ResetForm();

        buttonGrid.Controls.Add(_btnAdd, 0, 0);
        buttonGrid.Controls.Add(_btnUpdate, 1, 0);
        buttonGrid.Controls.Add(_btnDelete, 0, 1);
        buttonGrid.Controls.Add(_btnReset, 1, 1);

        rightCard.Controls.Add(buttonGrid);
        rightCard.Controls.Add(formPanel);
        rightCard.Controls.Add(_lblMode);
        rightCard.Controls.Add(formTitle);

        root.Controls.Add(rightCard, 0, 0);
        root.Controls.Add(leftCard, 1, 0);
        Controls.Add(root);
    }

    private static void AddField(TableLayoutPanel panel, string labelText, Control input)
    {
        var lbl = new Label
        {
            Text = labelText,
            AutoSize = true,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = Theme.TextPrimary,
            Margin = new Padding(0, 6, 0, 2)
        };
        input.Dock = DockStyle.Top;
        input.Font = new Font("Segoe UI", 10f);
        input.Margin = new Padding(0, 0, 0, 6);
        panel.Controls.Add(lbl);
        panel.Controls.Add(input);
    }

    private async Task LoadCategoriesAsync()
    {
        _categories = await _menuService.GetCategoriesAsync();

        _cmbKategori.DataSource = null;
        _cmbKategori.DataSource = new List<KategoriMenu>(_categories);
        _cmbKategori.DisplayMember = nameof(KategoriMenu.NamaKategori);
        _cmbKategori.ValueMember = nameof(KategoriMenu.IdKategori);

        var filterItems = new List<KategoriMenu>
        {
            new() { IdKategori = string.Empty, NamaKategori = "Semua Kategori" }
        };
        filterItems.AddRange(_categories);

        _cmbFilterKategori.DataSource = null;
        _cmbFilterKategori.DataSource = filterItems;
        _cmbFilterKategori.DisplayMember = nameof(KategoriMenu.NamaKategori);
        _cmbFilterKategori.ValueMember = nameof(KategoriMenu.IdKategori);
    }

    public async Task LoadMenusAsync()
    {
        try
        {
            var keyword = _txtSearch.Text;
            var idKat = _cmbFilterKategori.SelectedValue?.ToString();
            _menus = await _menuService.GetMenusAsync(keyword, idKat);

            _isSuppressingSelection = true;
            _gridMenus.DataSource = null;
            _gridMenus.DataSource = _menus;
            _gridMenus.ClearSelection();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Gagal memuat daftar menu: {ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _isSuppressingSelection = false;
        }
    }

    private void GridMenus_SelectionChanged(object? sender, EventArgs e)
    {
        if (_isSuppressingSelection || _gridMenus.SelectedRows.Count == 0)
        {
            return;
        }

        if (_gridMenus.SelectedRows[0].DataBoundItem is not MenuItemModel item)
        {
            return;
        }

        _txtIdMenu.Text = item.IdMenu;
        _txtIdMenu.ReadOnly = true;
        _txtNamaMenu.Text = item.NamaMenu;
        _cmbKategori.SelectedValue = item.IdKategori;
        _txtHarga.Text = item.Harga.ToString("0");
        _cmbStok.SelectedItem = item.StatusStok;

        _lblMode.Text = $"Mode: Edit Menu ({item.IdMenu})";
        _btnAdd.Enabled = false;
        _btnUpdate.Enabled = true;
        _btnDelete.Enabled = true;
    }

    private void GridMenus_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (_gridMenus.Columns[e.ColumnIndex].Name == "StatusStok" && e.Value is string status)
        {
            e.CellStyle!.ForeColor = status == "Tersedia" ? Theme.AccentGreen : Theme.AccentRed;
            e.CellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        }
    }

    private MenuItemModel BuildModelFromForm()
    {
        if (!decimal.TryParse(_txtHarga.Text.Trim(), out var harga) || harga <= 0)
        {
            throw new ArgumentException("Harga wajib berupa angka positif (lebih dari 0).");
        }

        var idKategori = _cmbKategori.SelectedValue?.ToString() ?? string.Empty;
        var stok = _cmbStok.SelectedItem?.ToString() ?? "Tersedia";

        return new MenuItemModel
        {
            IdMenu = _txtIdMenu.Text.Trim(),
            NamaMenu = _txtNamaMenu.Text.Trim(),
            IdKategori = idKategori,
            Harga = harga,
            StatusStok = stok
        };
    }

    private async Task AddMenuAsync()
    {
        try
        {
            var model = BuildModelFromForm();
            await _menuService.AddMenuAsync(model);
            await LoadMenusAsync();
            ResetForm();
            MessageBox.Show($"Menu '{model.NamaMenu}' berhasil ditambahkan.", "Sukses",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Validasi / Error",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task UpdateMenuAsync()
    {
        try
        {
            var model = BuildModelFromForm();
            await _menuService.UpdateMenuAsync(model);
            await LoadMenusAsync();
            ResetForm();
            MessageBox.Show($"Menu '{model.NamaMenu}' berhasil diperbarui.", "Sukses",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Validasi / Error",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task DeleteMenuAsync()
    {
        var idMenu = _txtIdMenu.Text.Trim();
        if (string.IsNullOrWhiteSpace(idMenu))
        {
            MessageBox.Show("Pilih menu yang ingin dihapus.", "Info",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var confirm = MessageBox.Show(
            $"Yakin ingin menghapus menu '{idMenu} - {_txtNamaMenu.Text}'?",
            "Konfirmasi Hapus",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            await _menuService.DeleteMenuAsync(idMenu);
            await LoadMenusAsync();
            ResetForm();
            MessageBox.Show("Menu berhasil dihapus.", "Sukses",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Tidak Dapat Menghapus",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ResetForm()
    {
        _txtIdMenu.ReadOnly = false;
        _txtIdMenu.Clear();
        _txtNamaMenu.Clear();
        _txtHarga.Clear();
        if (_cmbKategori.Items.Count > 0)
        {
            _cmbKategori.SelectedIndex = 0;
        }
        _cmbStok.SelectedItem = "Tersedia";
        _lblMode.Text = "Mode: Tambah Menu Baru";
        _btnAdd.Enabled = true;
        _btnUpdate.Enabled = false;
        _btnDelete.Enabled = false;
        _gridMenus.ClearSelection();
        _txtIdMenu.Focus();
    }
}
