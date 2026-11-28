using Microsoft.Data.SqlClient;
using SmartCafe.Core.Models;

namespace SmartCafe.Core.Data;

public class MenuRepository
{
    private readonly DbConnectionFactory _factory;

    public MenuRepository(DbConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<List<MenuItemModel>> GetAllAsync(
        string? keyword = null,
        string? idKategori = null,
        bool onlyAvailable = false)
    {
        var list = new List<MenuItemModel>();
        const string sql = @"
            SELECT m.IdMenu, m.IdKategori, k.NamaKategori, m.NamaMenu, m.Harga, m.StatusStok
            FROM dbo.Menu m
            INNER JOIN dbo.KategoriMenu k ON m.IdKategori = k.IdKategori
            WHERE (@Keyword IS NULL OR m.IdMenu LIKE @KeywordLike OR m.NamaMenu LIKE @KeywordLike)
              AND (@IdKategori IS NULL OR m.IdKategori = @IdKategori)
              AND (@OnlyAvailable = 0 OR m.StatusStok = 'Tersedia')
            ORDER BY k.IdKategori, m.IdMenu;";

        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);

        var trimmedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        var trimmedCat = string.IsNullOrWhiteSpace(idKategori) ? null : idKategori.Trim();

        cmd.Parameters.AddWithValue("@Keyword", (object?)trimmedKeyword ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@KeywordLike", trimmedKeyword is null ? DBNull.Value : $"%{trimmedKeyword}%");
        cmd.Parameters.AddWithValue("@IdKategori", (object?)trimmedCat ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@OnlyAvailable", onlyAvailable ? 1 : 0);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapMenu(reader));
        }

        return list;
    }

    public async Task<MenuItemModel?> GetByIdAsync(string idMenu)
    {
        const string sql = @"
            SELECT m.IdMenu, m.IdKategori, k.NamaKategori, m.NamaMenu, m.Harga, m.StatusStok
            FROM dbo.Menu m
            INNER JOIN dbo.KategoriMenu k ON m.IdKategori = k.IdKategori
            WHERE m.IdMenu = @IdMenu;";

        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@IdMenu", idMenu.Trim());

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapMenu(reader) : null;
    }

    public async Task<bool> ExistsAsync(string idMenu)
    {
        const string sql = "SELECT COUNT(1) FROM dbo.Menu WHERE IdMenu = @IdMenu;";
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@IdMenu", idMenu.Trim());
        var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        return count > 0;
    }

    public async Task<bool> IsUsedInOrdersAsync(string idMenu)
    {
        const string sql = "SELECT COUNT(1) FROM dbo.DetailPesanan WHERE IdMenu = @IdMenu;";
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@IdMenu", idMenu.Trim());
        var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        return count > 0;
    }

    public async Task InsertAsync(MenuItemModel menu)
    {
        const string sql = @"
            INSERT INTO dbo.Menu (IdMenu, IdKategori, NamaMenu, Harga, StatusStok)
            VALUES (@IdMenu, @IdKategori, @NamaMenu, @Harga, @StatusStok);";

        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);
        BindMenuParameters(cmd, menu);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdateAsync(MenuItemModel menu)
    {
        const string sql = @"
            UPDATE dbo.Menu
            SET IdKategori = @IdKategori,
                NamaMenu   = @NamaMenu,
                Harga      = @Harga,
                StatusStok = @StatusStok
            WHERE IdMenu = @IdMenu;";

        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);
        BindMenuParameters(cmd, menu);
        var affected = await cmd.ExecuteNonQueryAsync();
        if (affected == 0)
        {
            throw new InvalidOperationException($"Menu dengan kode '{menu.IdMenu}' tidak ditemukan.");
        }
    }

    public async Task DeleteAsync(string idMenu)
    {
        const string sql = "DELETE FROM dbo.Menu WHERE IdMenu = @IdMenu;";
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@IdMenu", idMenu.Trim());
        var affected = await cmd.ExecuteNonQueryAsync();
        if (affected == 0)
        {
            throw new InvalidOperationException($"Menu dengan kode '{idMenu}' tidak ditemukan.");
        }
    }

    private static void BindMenuParameters(SqlCommand cmd, MenuItemModel menu)
    {
        cmd.Parameters.AddWithValue("@IdMenu", menu.IdMenu.Trim().ToUpperInvariant());
        cmd.Parameters.AddWithValue("@IdKategori", menu.IdKategori.Trim());
        cmd.Parameters.AddWithValue("@NamaMenu", menu.NamaMenu.Trim());
        cmd.Parameters.AddWithValue("@Harga", menu.Harga);
        cmd.Parameters.AddWithValue("@StatusStok", menu.StatusStok.Trim());
    }

    private static MenuItemModel MapMenu(SqlDataReader reader) => new()
    {
        IdMenu = reader.GetString(0),
        IdKategori = reader.GetString(1),
        NamaKategori = reader.GetString(2),
        NamaMenu = reader.GetString(3),
        Harga = reader.GetDecimal(4),
        StatusStok = reader.GetString(5)
    };
}
