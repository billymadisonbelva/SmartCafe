using System.Data;
using Microsoft.Data.SqlClient;
using SmartCafe.Core.Models;

namespace SmartCafe.Core.Data;

public class TransaksiRepository
{
    private readonly DbConnectionFactory _factory;

    public TransaksiRepository(DbConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<TransaksiKasir> ProcessPaymentAsync(
        string idPesanan,
        decimal totalBayar,
        decimal uangBayar,
        decimal uangKembali)
    {
        var idTransaksi = $"TRX-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        await using (var cmd = new SqlCommand("dbo.sp_ProsesPembayaran", conn)
        {
            CommandType = CommandType.StoredProcedure
        })
        {
            cmd.Parameters.AddWithValue("@IdTransaksi", idTransaksi);
            cmd.Parameters.AddWithValue("@IdPesanan", idPesanan.Trim());
            cmd.Parameters.AddWithValue("@TotalBayar", totalBayar);
            cmd.Parameters.AddWithValue("@UangBayar", uangBayar);
            cmd.Parameters.AddWithValue("@UangKembali", uangKembali);
            await cmd.ExecuteNonQueryAsync();
        }

        return await GetByOrderIdAsync(idPesanan)
            ?? new TransaksiKasir
            {
                IdTransaksi = idTransaksi,
                IdPesanan = idPesanan,
                TotalBayar = totalBayar,
                UangBayar = uangBayar,
                UangKembali = uangKembali,
                WaktuBayar = DateTime.Now
            };
    }

    public async Task<TransaksiKasir?> GetByOrderIdAsync(string idPesanan)
    {
        const string sql = @"
            SELECT IdTransaksi, IdPesanan, TotalBayar, UangBayar, UangKembali, WaktuBayar
            FROM dbo.TransaksiKasir
            WHERE IdPesanan = @IdPesanan;";

        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@IdPesanan", idPesanan.Trim());

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapTransaksi(reader) : null;
    }

    public async Task<List<TransaksiKasir>> GetRecentAsync(int top = 50)
    {
        var list = new List<TransaksiKasir>();
        const string sql = @"
            SELECT TOP (@Top) IdTransaksi, IdPesanan, TotalBayar, UangBayar, UangKembali, WaktuBayar
            FROM dbo.TransaksiKasir
            ORDER BY WaktuBayar DESC;";

        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Top", top);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapTransaksi(reader));
        }

        return list;
    }

    private static TransaksiKasir MapTransaksi(SqlDataReader reader) => new()
    {
        IdTransaksi = reader.GetString(0),
        IdPesanan = reader.GetString(1),
        TotalBayar = reader.GetDecimal(2),
        UangBayar = reader.GetDecimal(3),
        UangKembali = reader.GetDecimal(4),
        WaktuBayar = reader.GetDateTime(5)
    };
}
