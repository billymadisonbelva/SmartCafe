namespace SmartCafe.Core.Models;

public class KategoriMenu
{
    public string IdKategori { get; set; } = string.Empty;
    public string NamaKategori { get; set; } = string.Empty;

    public override string ToString() => NamaKategori;
}

public class MenuItemModel
{
    public string IdMenu { get; set; } = string.Empty;
    public string IdKategori { get; set; } = string.Empty;
    public string NamaKategori { get; set; } = string.Empty;
    public string NamaMenu { get; set; } = string.Empty;
    public decimal Harga { get; set; }
    public string StatusStok { get; set; } = "Tersedia";
}

public class Pesanan
{
    public string IdPesanan { get; set; } = string.Empty;
    public string NomorMeja { get; set; } = string.Empty;
    public string NamaPelanggan { get; set; } = string.Empty;
    public DateTime WaktuPesan { get; set; }
    public decimal TotalHarga { get; set; }
    public string StatusPesanan { get; set; } = "Menunggu";
    public List<DetailPesanan> Details { get; set; } = new();

    public string DisplayLabel => $"{NomorMeja} - {NamaPelanggan} ({IdPesanan})";
}

public class DetailPesanan
{
    public string IdDetail { get; set; } = string.Empty;
    public string IdPesanan { get; set; } = string.Empty;
    public string IdMenu { get; set; } = string.Empty;
    public string NamaMenu { get; set; } = string.Empty;
    public decimal HargaSatuan { get; set; }
    public int Qty { get; set; }
    public decimal Subtotal { get; set; }
    public string? Catatan { get; set; }
}

public class TransaksiKasir
{
    public string IdTransaksi { get; set; } = string.Empty;
    public string IdPesanan { get; set; } = string.Empty;
    public decimal TotalBayar { get; set; }
    public decimal UangBayar { get; set; }
    public decimal UangKembali { get; set; }
    public DateTime WaktuBayar { get; set; }
}

public class CreateOrderItemRequest
{
    public string IdMenu { get; set; } = string.Empty;
    public int Qty { get; set; }
    public string? Catatan { get; set; }
}

public class CreateOrderRequest
{
    public string NomorMeja { get; set; } = string.Empty;
    public string NamaPelanggan { get; set; } = string.Empty;
    public List<CreateOrderItemRequest> Items { get; set; } = new();
}

public class PaymentCalculation
{
    public decimal Subtotal { get; set; }
    public decimal DiskonPersen { get; set; }
    public decimal DiskonNominal { get; set; }
    public decimal PajakPersen { get; set; }
    public decimal PajakNominal { get; set; }
    public decimal TotalBayar { get; set; }
    public decimal UangBayar { get; set; }
    public decimal UangKembali { get; set; }
}
