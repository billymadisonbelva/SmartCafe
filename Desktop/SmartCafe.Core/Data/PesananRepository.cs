using System.Data;
using Microsoft.Data.SqlClient;
using SmartCafe.Core.Models;

namespace SmartCafe.Core.Data;

public class PesananRepository
{
    private readonly DbConnectionFactory _factory;

    public PesananRepository(DbConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<List<Pesanan>> GetQueueAsync(string? statusFilter = null)
    {
        var list = new List<Pesanan>();
        const string sql = @"
            SELECT IdPesanan, NomorMeja, NamaPelanggan, WaktuPesan, TotalHarga, StatusPesanan
            FROM dbo.Pesanan
            WHERE (@StatusFilter IS NULL OR StatusPesanan = @StatusFilter)
            ORDER BY
                CASE StatusPesanan
                    WHEN 'Menunggu' THEN 1
                    WHEN 'Diproses' THEN 2
                    WHEN 'Selesai' THEN 3
                    ELSE 4
                END,
                WaktuPesan DESC;";

        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);
        var filter = string.IsNullOrWhiteSpace(statusFilter) || statusFilter == "Semua"
            ? null
            : statusFilter.Trim();
        cmd.Parameters.AddWithValue("@StatusFilter", (object?)filter ?? DBNull.Value);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapPesanan(reader));
        }

        return list;
    }

    public async Task<List<Pesanan>> GetUnpaidOrdersAsync()
    {
        var list = new List<Pesanan>();
        const string sql = @"
            SELECT p.IdPesanan, p.NomorMeja, p.NamaPelanggan, p.WaktuPesan, p.TotalHarga, p.StatusPesanan
            FROM dbo.Pesanan p
            WHERE p.StatusPesanan <> 'Selesai/Lunas'
              AND NOT EXISTS (SELECT 1 FROM dbo.TransaksiKasir t WHERE t.IdPesanan = p.IdPesanan)
            ORDER BY p.WaktuPesan ASC;";

        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapPesanan(reader));
        }

        return list;
    }

    public async Task<Pesanan?> GetByIdWithDetailsAsync(string idPesanan)
    {
        const string sqlOrder = @"
            SELECT IdPesanan, NomorMeja, NamaPelanggan, WaktuPesan, TotalHarga, StatusPesanan
            FROM dbo.Pesanan
            WHERE IdPesanan = @IdPesanan;";

        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        Pesanan? order = null;
        await using (var cmd = new SqlCommand(sqlOrder, conn))
        {
            cmd.Parameters.AddWithValue("@IdPesanan", idPesanan.Trim());
            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                order = MapPesanan(reader);
            }
        }

        if (order is null)
        {
            return null;
        }

        order.Details = await GetDetailsInternalAsync(conn, order.IdPesanan);
        return order;
    }

    public async Task<List<DetailPesanan>> GetDetailsByOrderIdAsync(string idPesanan)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        return await GetDetailsInternalAsync(conn, idPesanan.Trim());
    }

    public async Task<Pesanan> CreateOrderAsync(
        string nomorMeja,
        string namaPelanggan,
        List<CreateOrderItemRequest> items)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

        try
        {
            var idPesanan = GenerateOrderId();
            var detailRows = new List<DetailPesanan>();
            decimal totalHarga = 0m;

            const string sqlGetMenu = @"
                SELECT IdMenu, NamaMenu, Harga, StatusStok
                FROM dbo.Menu
                WHERE IdMenu = @IdMenu;";

            int index = 1;
            foreach (var item in items)
            {
                string namaMenu;
                decimal harga;
                string statusStok;

                await using (var menuCmd = new SqlCommand(sqlGetMenu, conn, tx))
                {
                    menuCmd.Parameters.AddWithValue("@IdMenu", item.IdMenu.Trim());
                    await using var reader = await menuCmd.ExecuteReaderAsync();
                    if (!await reader.ReadAsync())
                    {
                        throw new InvalidOperationException($"Menu '{item.IdMenu}' tidak ditemukan.");
                    }

                    namaMenu = reader.GetString(1);
                    harga = reader.GetDecimal(2);
                    statusStok = reader.GetString(3);
                }

                if (!string.Equals(statusStok, "Tersedia", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"Menu '{namaMenu}' sedang habis dan tidak dapat dipesan.");
                }

                var subtotal = harga * item.Qty;
                totalHarga += subtotal;

                detailRows.Add(new DetailPesanan
                {
                    IdDetail = $"{idPesanan}-D{index:D2}",
                    IdPesanan = idPesanan,
                    IdMenu = item.IdMenu.Trim(),
                    NamaMenu = namaMenu,
                    HargaSatuan = harga,
                    Qty = item.Qty,
                    Subtotal = subtotal,
                    Catatan = string.IsNullOrWhiteSpace(item.Catatan) ? null : item.Catatan.Trim()
                });
                index++;
            }

            var waktuPesan = DateTime.Now;
            const string sqlInsertOrder = @"
                INSERT INTO dbo.Pesanan (IdPesanan, NomorMeja, NamaPelanggan, WaktuPesan, TotalHarga, StatusPesanan)
                VALUES (@IdPesanan, @NomorMeja, @NamaPelanggan, @WaktuPesan, @TotalHarga, @StatusPesanan);";

            await using (var orderCmd = new SqlCommand(sqlInsertOrder, conn, tx))
            {
                orderCmd.Parameters.AddWithValue("@IdPesanan", idPesanan);
                orderCmd.Parameters.AddWithValue("@NomorMeja", nomorMeja.Trim());
                orderCmd.Parameters.AddWithValue("@NamaPelanggan", namaPelanggan.Trim());
                orderCmd.Parameters.AddWithValue("@WaktuPesan", waktuPesan);
                orderCmd.Parameters.AddWithValue("@TotalHarga", totalHarga);
                orderCmd.Parameters.AddWithValue("@StatusPesanan", "Menunggu");
                await orderCmd.ExecuteNonQueryAsync();
            }

            const string sqlInsertDetail = @"
                INSERT INTO dbo.DetailPesanan (IdDetail, IdPesanan, IdMenu, Qty, Subtotal, Catatan)
                VALUES (@IdDetail, @IdPesanan, @IdMenu, @Qty, @Subtotal, @Catatan);";

            foreach (var d in detailRows)
            {
                await using var detailCmd = new SqlCommand(sqlInsertDetail, conn, tx);
                detailCmd.Parameters.AddWithValue("@IdDetail", d.IdDetail);
                detailCmd.Parameters.AddWithValue("@IdPesanan", d.IdPesanan);
                detailCmd.Parameters.AddWithValue("@IdMenu", d.IdMenu);
                detailCmd.Parameters.AddWithValue("@Qty", d.Qty);
                detailCmd.Parameters.AddWithValue("@Subtotal", d.Subtotal);
                detailCmd.Parameters.AddWithValue("@Catatan", (object?)d.Catatan ?? DBNull.Value);
                await detailCmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();

            return new Pesanan
            {
                IdPesanan = idPesanan,
                NomorMeja = nomorMeja.Trim(),
                NamaPelanggan = namaPelanggan.Trim(),
                WaktuPesan = waktuPesan,
                TotalHarga = totalHarga,
                StatusPesanan = "Menunggu",
                Details = detailRows
            };
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task UpdateStatusAsync(string idPesanan, string statusPesanan)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("dbo.sp_UpdateStatusPesanan", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@IdPesanan", idPesanan.Trim());
        cmd.Parameters.AddWithValue("@StatusPesanan", statusPesanan.Trim());
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<List<DetailPesanan>> GetDetailsInternalAsync(SqlConnection conn, string idPesanan)
    {
        var details = new List<DetailPesanan>();
        const string sql = @"
            SELECT d.IdDetail, d.IdPesanan, d.IdMenu, m.NamaMenu, m.Harga, d.Qty, d.Subtotal, d.Catatan
            FROM dbo.DetailPesanan d
            INNER JOIN dbo.Menu m ON d.IdMenu = m.IdMenu
            WHERE d.IdPesanan = @IdPesanan
            ORDER BY d.IdDetail;";

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@IdPesanan", idPesanan);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            details.Add(new DetailPesanan
            {
                IdDetail = reader.GetString(0),
                IdPesanan = reader.GetString(1),
                IdMenu = reader.GetString(2),
                NamaMenu = reader.GetString(3),
                HargaSatuan = reader.GetDecimal(4),
                Qty = reader.GetInt32(5),
                Subtotal = reader.GetDecimal(6),
                Catatan = reader.IsDBNull(7) ? null : reader.GetString(7)
            });
        }

        return details;
    }

    private static string GenerateOrderId()
    {
        var suffix = Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        return $"ORD-{DateTime.Now:yyyyMMdd-HHmmss}-{suffix}";
    }

    private static Pesanan MapPesanan(SqlDataReader reader) => new()
    {
        IdPesanan = reader.GetString(0),
        NomorMeja = reader.GetString(1),
        NamaPelanggan = reader.GetString(2),
        WaktuPesan = reader.GetDateTime(3),
        TotalHarga = reader.GetDecimal(4),
        StatusPesanan = reader.GetString(5)
    };
}
