using SmartCafe.Core.Data;
using SmartCafe.Core.Models;

namespace SmartCafe.Core.Logic;

public class PosService
{
    private readonly TransaksiRepository _transaksiRepo;
    private readonly PesananRepository _pesananRepo;

    public PosService(TransaksiRepository transaksiRepo, PesananRepository pesananRepo)
    {
        _transaksiRepo = transaksiRepo;
        _pesananRepo = pesananRepo;
    }

    public PaymentCalculation CalculatePayment(
        decimal subtotal,
        decimal diskonPersen,
        decimal pajakPersen,
        decimal uangBayar)
    {
        if (subtotal < 0)
        {
            throw new ArgumentException("Subtotal tidak boleh negatif.");
        }

        if (diskonPersen < 0 || diskonPersen > 100)
        {
            throw new ArgumentException("Diskon harus berada di antara 0% - 100%.");
        }

        if (pajakPersen < 0 || pajakPersen > 100)
        {
            throw new ArgumentException("Pajak harus berada di antara 0% - 100%.");
        }

        var diskonNominal = Math.Round(subtotal * (diskonPersen / 100m), 0, MidpointRounding.AwayFromZero);
        var afterDiscount = Math.Max(0m, subtotal - diskonNominal);
        var pajakNominal = Math.Round(afterDiscount * (pajakPersen / 100m), 0, MidpointRounding.AwayFromZero);
        var totalBayar = afterDiscount + pajakNominal;
        var uangKembali = uangBayar >= totalBayar ? uangBayar - totalBayar : 0m;

        return new PaymentCalculation
        {
            Subtotal = subtotal,
            DiskonPersen = diskonPersen,
            DiskonNominal = diskonNominal,
            PajakPersen = pajakPersen,
            PajakNominal = pajakNominal,
            TotalBayar = totalBayar,
            UangBayar = uangBayar,
            UangKembali = uangKembali
        };
    }

    public async Task<(TransaksiKasir Transaksi, Pesanan Order)> ProcessPaymentAsync(
        string idPesanan,
        decimal diskonPersen,
        decimal pajakPersen,
        decimal uangBayar)
    {
        if (string.IsNullOrWhiteSpace(idPesanan))
        {
            throw new ArgumentException("Pilih pesanan berdasarkan nomor meja terlebih dahulu.");
        }

        var order = await _pesananRepo.GetByIdWithDetailsAsync(idPesanan)
            ?? throw new InvalidOperationException($"Pesanan '{idPesanan}' tidak ditemukan.");

        if (string.Equals(order.StatusPesanan, "Selesai/Lunas", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Pesanan ini sudah lunas.");
        }

        var calc = CalculatePayment(order.TotalHarga, diskonPersen, pajakPersen, uangBayar);
        if (uangBayar < calc.TotalBayar)
        {
            throw new InvalidOperationException(
                $"Uang diterima (Rp {uangBayar:N0}) kurang dari total bayar (Rp {calc.TotalBayar:N0}).");
        }

        var transaksi = await _transaksiRepo.ProcessPaymentAsync(
            order.IdPesanan,
            calc.TotalBayar,
            uangBayar,
            calc.UangKembali);

        order.StatusPesanan = "Selesai/Lunas";
        return (transaksi, order);
    }

    public Task<List<TransaksiKasir>> GetRecentTransactionsAsync(int top = 50) =>
        _transaksiRepo.GetRecentAsync(top);
}
