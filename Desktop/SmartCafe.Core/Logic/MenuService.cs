using SmartCafe.Core.Data;
using SmartCafe.Core.Models;

namespace SmartCafe.Core.Logic;

public class MenuService
{
    private readonly KategoriRepository _kategoriRepo;
    private readonly MenuRepository _menuRepo;

    public MenuService(KategoriRepository kategoriRepo, MenuRepository menuRepo)
    {
        _kategoriRepo = kategoriRepo;
        _menuRepo = menuRepo;
    }

    public Task<List<KategoriMenu>> GetCategoriesAsync() => _kategoriRepo.GetAllAsync();

    public Task<List<MenuItemModel>> GetMenusAsync(
        string? keyword = null,
        string? idKategori = null,
        bool onlyAvailable = false) =>
        _menuRepo.GetAllAsync(keyword, idKategori, onlyAvailable);

    public async Task AddMenuAsync(MenuItemModel menu)
    {
        ValidateMenu(menu);

        var normalizedCode = menu.IdMenu.Trim().ToUpperInvariant();
        if (await _menuRepo.ExistsAsync(normalizedCode))
        {
            throw new InvalidOperationException(
                $"Kode Menu '{normalizedCode}' sudah terdaftar. Gunakan kode menu yang unik.");
        }

        menu.IdMenu = normalizedCode;
        await _menuRepo.InsertAsync(menu);
    }

    public async Task UpdateMenuAsync(MenuItemModel menu)
    {
        ValidateMenu(menu);
        menu.IdMenu = menu.IdMenu.Trim().ToUpperInvariant();
        await _menuRepo.UpdateAsync(menu);
    }

    public async Task DeleteMenuAsync(string idMenu)
    {
        if (string.IsNullOrWhiteSpace(idMenu))
        {
            throw new ArgumentException("Pilih menu yang ingin dihapus terlebih dahulu.");
        }

        var normalizedCode = idMenu.Trim().ToUpperInvariant();
        if (await _menuRepo.IsUsedInOrdersAsync(normalizedCode))
        {
            throw new InvalidOperationException(
                $"Menu '{normalizedCode}' sudah tercatat pada riwayat pesanan dan tidak dapat dihapus. Ubah status stok menjadi 'Habis' saja.");
        }

        await _menuRepo.DeleteAsync(normalizedCode);
    }

    private static void ValidateMenu(MenuItemModel menu)
    {
        if (string.IsNullOrWhiteSpace(menu.IdMenu))
        {
            throw new ArgumentException("Kode Menu wajib diisi.");
        }

        if (menu.IdMenu.Trim().Length > 20)
        {
            throw new ArgumentException("Kode Menu maksimal 20 karakter.");
        }

        if (string.IsNullOrWhiteSpace(menu.NamaMenu))
        {
            throw new ArgumentException("Nama Menu wajib diisi.");
        }

        if (string.IsNullOrWhiteSpace(menu.IdKategori))
        {
            throw new ArgumentException("Kategori Menu wajib dipilih.");
        }

        if (menu.Harga <= 0)
        {
            throw new ArgumentException("Harga menu wajib bernilai positif (lebih dari 0).");
        }

        if (menu.StatusStok is not ("Tersedia" or "Habis"))
        {
            throw new ArgumentException("Status stok harus 'Tersedia' atau 'Habis'.");
        }
    }
}
