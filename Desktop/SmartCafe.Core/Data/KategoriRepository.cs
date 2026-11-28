using Microsoft.Data.SqlClient;
using SmartCafe.Core.Models;

namespace SmartCafe.Core.Data;

public class KategoriRepository
{
    private readonly DbConnectionFactory _factory;

    public KategoriRepository(DbConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<List<KategoriMenu>> GetAllAsync()
    {
        var list = new List<KategoriMenu>();
        const string sql = "SELECT IdKategori, NamaKategori FROM dbo.KategoriMenu ORDER BY IdKategori;";

        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            list.Add(new KategoriMenu
            {
                IdKategori = reader.GetString(0),
                NamaKategori = reader.GetString(1)
            });
        }

        return list;
    }
}
