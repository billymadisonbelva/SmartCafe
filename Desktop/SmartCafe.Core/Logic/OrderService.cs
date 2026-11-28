using SmartCafe.Core.Data;
using SmartCafe.Core.Models;

namespace SmartCafe.Core.Logic;

public class OrderService
{
    private static readonly HashSet<string> AllowedStatuses = new(StringComparer.Ordinal)
    {
        "Menunggu",
        "Diproses",
        "Selesai",
        "Selesai/Lunas"
    };

    private readonly PesananRepository _pesananRepo;

    public OrderService(PesananRepository pesananRepo)
    {
        _pesananRepo = pesananRepo;
    }

    public Task<List<Pesanan>> GetOrderQueueAsync(string? statusFilter = null) =>
        _pesananRepo.GetQueueAsync(statusFilter);

    public Task<List<Pesanan>> GetUnpaidOrdersAsync() =>
        _pesananRepo.GetUnpaidOrdersAsync();

    public Task<Pesanan?> GetOrderWithDetailsAsync(string idPesanan) =>
        _pesananRepo.GetByIdWithDetailsAsync(idPesanan);

    public Task<List<DetailPesanan>> GetOrderDetailsAsync(string idPesanan) =>
        _pesananRepo.GetDetailsByOrderIdAsync(idPesanan);

    public async Task<Pesanan> PlaceOrderAsync(CreateOrderRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NomorMeja))
        {
            throw new ArgumentException("Nomor meja wajib dipilih.");
        }

        if (string.IsNullOrWhiteSpace(request.NamaPelanggan))
        {
            throw new ArgumentException("Nama pelanggan wajib diisi.");
        }

        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ArgumentException("Keranjang belanja masih kosong.");
        }

        foreach (var item in request.Items)
        {
            if (string.IsNullOrWhiteSpace(item.IdMenu))
            {
                throw new ArgumentException("Kode menu pada item pesanan tidak valid.");
            }

            if (item.Qty <= 0)
            {
                throw new ArgumentException("Kuantitas pesanan minimal 1.");
            }
        }

        return await _pesananRepo.CreateOrderAsync(
            request.NomorMeja,
            request.NamaPelanggan,
            request.Items);
    }

    public async Task UpdateStatusAsync(string idPesanan, string newStatus)
    {
        if (string.IsNullOrWhiteSpace(idPesanan))
        {
            throw new ArgumentException("ID Pesanan wajib dipilih.");
        }

        if (!AllowedStatuses.Contains(newStatus))
        {
            throw new ArgumentException($"Status pesanan '{newStatus}' tidak valid.");
        }

        await _pesananRepo.UpdateStatusAsync(idPesanan, newStatus);
    }
}
