# Dokumentasi Arsitektur & Panduan Teknis — Smart Café Ecosystem (MVP)

## 1. Gambaran Arsitektur

```mermaid
flowchart LR
    M["Flutter Mobile (Customer Self-Order)"] -->|HTTP REST JSON :5150| API["SmartCafe.Api (.NET 8 Local REST API)"]
    API -->|Microsoft.Data.SqlClient| DB[("SQL Server: SmartCafeDB")]
    D["SmartCafe.Desktop (WinForms .NET 8)"] -->|Microsoft.Data.SqlClient| DB
```

### Pemisahan Layer (UI – Logic – Data)
1. **Models (`SmartCafe.Core/Models`)**: Representasi entitas `KategoriMenu`, `MenuItemModel`, `Pesanan`, `DetailPesanan`, `TransaksiKasir`, serta DTO `CreateOrderRequest` dan `PaymentCalculation`.
2. **Data Layer (`SmartCafe.Core/Data`)**: Repository (`KategoriRepository`, `MenuRepository`, `PesananRepository`, `TransaksiRepository`) yang berkomunikasi langsung dengan SQL Server menggunakan **parameterized queries** dan **stored procedures** (`sp_UpdateStatusPesanan`, `sp_ProsesPembayaran`).
3. **Logic Layer (`SmartCafe.Core/Logic`)**: Service (`MenuService`, `OrderService`, `PosService`) yang menangani validasi bisnis (harga positif, kode menu unik, cek stok tersedia sebelum checkout, hitung diskon/pajak/kembalian).
4. **Presentation / UI Layer (`SmartCafe.Desktop/UI`)**:
   - `MainForm`: Navigasi utama dan indikator koneksi database.
   - `MenuManagementControl`: CRUD Master Menu & Kategori.
   - `OrderQueueControl`: Monitor Antrean Pesanan Masuk + Auto-refresh.
   - `PosPaymentControl`: Kasir & Pembayaran berdasarkan Nomor Meja.
   - `ReceiptPreviewForm`: Pratinjau & Cetak Struk Nota (`PrintPreviewDialog` / ekspor `.txt`).

## 2. Skema Database (3NF)

1. **`KategoriMenu`** (`IdKategori` PK, `NamaKategori` UNIQUE)
2. **`Menu`** (`IdMenu` PK, `IdKategori` FK -> `KategoriMenu`, `NamaMenu`, `Harga` > 0, `StatusStok` IN `('Tersedia', 'Habis')`)
3. **`Pesanan`** (`IdPesanan` PK, `NomorMeja`, `NamaPelanggan`, `WaktuPesan`, `TotalHarga`, `StatusPesanan`)
4. **`DetailPesanan`** (`IdDetail` PK, `IdPesanan` FK CASCADE -> `Pesanan`, `IdMenu` FK RESTRICT -> `Menu`, `Qty` > 0, `Subtotal`, `Catatan`)
5. **`TransaksiKasir`** (`IdTransaksi` PK, `IdPesanan` FK RESTRICT UNIQUE -> `Pesanan`, `TotalBayar`, `UangBayar >= TotalBayar`, `UangKembali`, `WaktuBayar`)

## 3. Alur Pengujian End-to-End (Live Demo)

1. Pastikan SQL Server berjalan dan skrip `smart_cafe.sql` sudah dijalankan.
2. Jalankan `SmartCafe.Api` (port `5150`) dan `SmartCafe.Desktop`.
3. Pada **Mobile Flutter**:
   - Isi nama pelanggan & pilih nomor meja (contoh: `Meja 05`).
   - Pilih menu berstatus `Tersedia` (menu berstatus `Habis` otomatis terkunci).
   - Buka keranjang, atur kuantitas (`+`/`-`), tambahkan catatan (misal: `Kurang manis`), lalu tekan **Kirim Pesanan**.
   - Aplikasi menampilkan notifikasi sukses beserta ID Pesanan.
4. Pada **Desktop WinForms**:
   - Buka tab **Antrean Pesanan** (klik **Refresh Antrean** atau tunggu auto-refresh 5 detik) -> pesanan dari Mobile langsung muncul dengan status `Menunggu`.
   - Ubah status ke `Diproses` / `Selesai`, lalu klik **Bayar di Kasir**.
   - Pada tab **Kasir & Pembayaran**, isi Diskon/Pajak (opsional) dan Uang Diterima -> kembalian terhitung otomatis.
   - Klik **Proses Pembayaran & Cetak Struk** -> data tersimpan ke `TransaksiKasir`, status pesanan menjadi `Selesai/Lunas`, dan jendela pratinjau struk muncul.
5. Pada tab **Master Menu (CRUD)**:
   - Tambah/ubah/hapus menu dan verifikasi validasi harga positif serta kode menu unik.
