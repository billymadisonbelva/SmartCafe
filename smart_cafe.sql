-- ============================================================================
-- Smart Café Ecosystem: Back-Office POS & Customer Self-Order System
-- Database Schema, Constraints, Stored Procedures & Seed Data (SQL Server)
-- ============================================================================

IF DB_ID(N'SmartCafeDB') IS NULL
BEGIN
    CREATE DATABASE SmartCafeDB;
END
GO

USE SmartCafeDB;
GO

-- Drop existing objects in reverse dependency order for clean re-run
IF OBJECT_ID(N'dbo.sp_ProsesPembayaran', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_ProsesPembayaran;
IF OBJECT_ID(N'dbo.sp_UpdateStatusPesanan', N'P') IS NOT NULL DROP PROCEDURE dbo.sp_UpdateStatusPesanan;
IF OBJECT_ID(N'dbo.TransaksiKasir', N'U') IS NOT NULL DROP TABLE dbo.TransaksiKasir;
IF OBJECT_ID(N'dbo.DetailPesanan', N'U') IS NOT NULL DROP TABLE dbo.DetailPesanan;
IF OBJECT_ID(N'dbo.Pesanan', N'U') IS NOT NULL DROP TABLE dbo.Pesanan;
IF OBJECT_ID(N'dbo.Menu', N'U') IS NOT NULL DROP TABLE dbo.Menu;
IF OBJECT_ID(N'dbo.KategoriMenu', N'U') IS NOT NULL DROP TABLE dbo.KategoriMenu;
GO

-- 1. Tabel KategoriMenu (3NF)
CREATE TABLE dbo.KategoriMenu (
    IdKategori   VARCHAR(20)   NOT NULL,
    NamaKategori NVARCHAR(100) NOT NULL,
    CONSTRAINT PK_KategoriMenu PRIMARY KEY (IdKategori),
    CONSTRAINT UQ_KategoriMenu_Nama UNIQUE (NamaKategori)
);
GO

-- 2. Tabel Menu (3NF)
CREATE TABLE dbo.Menu (
    IdMenu     VARCHAR(20)    NOT NULL,
    IdKategori VARCHAR(20)    NOT NULL,
    NamaMenu   NVARCHAR(150)  NOT NULL,
    Harga      DECIMAL(18, 2) NOT NULL,
    StatusStok VARCHAR(20)    NOT NULL,
    CONSTRAINT PK_Menu PRIMARY KEY (IdMenu),
    CONSTRAINT FK_Menu_Kategori FOREIGN KEY (IdKategori)
        REFERENCES dbo.KategoriMenu (IdKategori)
        ON UPDATE CASCADE
        ON DELETE NO ACTION,
    CONSTRAINT CK_Menu_Harga CHECK (Harga > 0),
    CONSTRAINT CK_Menu_StatusStok CHECK (StatusStok IN ('Tersedia', 'Habis'))
);
GO

-- 3. Tabel Pesanan (3NF)
CREATE TABLE dbo.Pesanan (
    IdPesanan     VARCHAR(30)    NOT NULL,
    NomorMeja     VARCHAR(20)    NOT NULL,
    NamaPelanggan NVARCHAR(100)  NOT NULL,
    WaktuPesan    DATETIME       NOT NULL CONSTRAINT DF_Pesanan_WaktuPesan DEFAULT (GETDATE()),
    TotalHarga    DECIMAL(18, 2) NOT NULL CONSTRAINT DF_Pesanan_TotalHarga DEFAULT (0),
    StatusPesanan VARCHAR(30)    NOT NULL CONSTRAINT DF_Pesanan_Status DEFAULT ('Menunggu'),
    CONSTRAINT PK_Pesanan PRIMARY KEY (IdPesanan),
    CONSTRAINT CK_Pesanan_TotalHarga CHECK (TotalHarga >= 0),
    CONSTRAINT CK_Pesanan_Status CHECK (StatusPesanan IN ('Menunggu', 'Diproses', 'Selesai', 'Selesai/Lunas'))
);
GO

-- 4. Tabel DetailPesanan (3NF)
CREATE TABLE dbo.DetailPesanan (
    IdDetail  VARCHAR(40)    NOT NULL,
    IdPesanan VARCHAR(30)    NOT NULL,
    IdMenu    VARCHAR(20)    NOT NULL,
    Qty       INT            NOT NULL,
    Subtotal  DECIMAL(18, 2) NOT NULL,
    Catatan   NVARCHAR(255)  NULL,
    CONSTRAINT PK_DetailPesanan PRIMARY KEY (IdDetail),
    CONSTRAINT FK_DetailPesanan_Pesanan FOREIGN KEY (IdPesanan)
        REFERENCES dbo.Pesanan (IdPesanan)
        ON DELETE CASCADE,
    CONSTRAINT FK_DetailPesanan_Menu FOREIGN KEY (IdMenu)
        REFERENCES dbo.Menu (IdMenu)
        ON DELETE NO ACTION,
    CONSTRAINT CK_DetailPesanan_Qty CHECK (Qty > 0),
    CONSTRAINT CK_DetailPesanan_Subtotal CHECK (Subtotal >= 0)
);
GO

-- 5. Tabel TransaksiKasir (3NF)
CREATE TABLE dbo.TransaksiKasir (
    IdTransaksi VARCHAR(30)    NOT NULL,
    IdPesanan   VARCHAR(30)    NOT NULL,
    TotalBayar  DECIMAL(18, 2) NOT NULL,
    UangBayar   DECIMAL(18, 2) NOT NULL,
    UangKembali DECIMAL(18, 2) NOT NULL,
    WaktuBayar  DATETIME       NOT NULL CONSTRAINT DF_TransaksiKasir_WaktuBayar DEFAULT (GETDATE()),
    CONSTRAINT PK_TransaksiKasir PRIMARY KEY (IdTransaksi),
    CONSTRAINT FK_TransaksiKasir_Pesanan FOREIGN KEY (IdPesanan)
        REFERENCES dbo.Pesanan (IdPesanan)
        ON DELETE NO ACTION,
    CONSTRAINT UQ_TransaksiKasir_Pesanan UNIQUE (IdPesanan),
    CONSTRAINT CK_TransaksiKasir_TotalBayar CHECK (TotalBayar >= 0),
    CONSTRAINT CK_TransaksiKasir_UangBayar CHECK (UangBayar >= TotalBayar),
    CONSTRAINT CK_TransaksiKasir_UangKembali CHECK (UangKembali >= 0)
);
GO

-- Indexes for common POS & Mobile queries
CREATE INDEX IX_Menu_IdKategori ON dbo.Menu (IdKategori);
CREATE INDEX IX_Pesanan_Status_Waktu ON dbo.Pesanan (StatusPesanan, WaktuPesan DESC);
CREATE INDEX IX_DetailPesanan_IdPesanan ON dbo.DetailPesanan (IdPesanan);
GO

-- Stored Procedure: Update Status Pesanan
CREATE PROCEDURE dbo.sp_UpdateStatusPesanan
    @IdPesanan     VARCHAR(30),
    @StatusPesanan VARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Pesanan
    SET StatusPesanan = @StatusPesanan
    WHERE IdPesanan = @IdPesanan;

    IF @@ROWCOUNT = 0
        THROW 50001, 'Pesanan tidak ditemukan.', 1;
END
GO

-- Stored Procedure: Proses Pembayaran Transaksi Kasir (Atomic)
CREATE PROCEDURE dbo.sp_ProsesPembayaran
    @IdTransaksi VARCHAR(30),
    @IdPesanan   VARCHAR(30),
    @TotalBayar  DECIMAL(18, 2),
    @UangBayar   DECIMAL(18, 2),
    @UangKembali DECIMAL(18, 2)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    IF NOT EXISTS (SELECT 1 FROM dbo.Pesanan WHERE IdPesanan = @IdPesanan)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50001, 'Pesanan tidak ditemukan.', 1;
    END

    IF EXISTS (SELECT 1 FROM dbo.TransaksiKasir WHERE IdPesanan = @IdPesanan)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50002, 'Pesanan ini sudah dibayar sebelumnya.', 1;
    END

    IF @UangBayar < @TotalBayar
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50003, 'Uang bayar kurang dari total bayar.', 1;
    END

    INSERT INTO dbo.TransaksiKasir (IdTransaksi, IdPesanan, TotalBayar, UangBayar, UangKembali, WaktuBayar)
    VALUES (@IdTransaksi, @IdPesanan, @TotalBayar, @UangBayar, @UangKembali, GETDATE());

    UPDATE dbo.Pesanan
    SET StatusPesanan = 'Selesai/Lunas'
    WHERE IdPesanan = @IdPesanan;

    COMMIT TRANSACTION;
END
GO

-- ============================================================================
-- Seed Data Awal (Kategori & Menu Kafe + Contoh Pesanan)
-- ============================================================================

INSERT INTO dbo.KategoriMenu (IdKategori, NamaKategori) VALUES
('KAT01', N'Makanan'),
('KAT02', N'Minuman'),
('KAT03', N'Snack');
GO

INSERT INTO dbo.Menu (IdMenu, IdKategori, NamaMenu, Harga, StatusStok) VALUES
('MN001', 'KAT01', N'Nasi Goreng Smart Cafe', 28000, 'Tersedia'),
('MN002', 'KAT01', N'Chicken Katsu Rice Bowl', 32000, 'Tersedia'),
('MN003', 'KAT01', N'Spaghetti Aglio Olio', 30000, 'Tersedia'),
('MN004', 'KAT01', N'Mie Goreng Spesial', 25000, 'Habis'),
('MN005', 'KAT02', N'Es Kopi Susu Gula Aren', 22000, 'Tersedia'),
('MN006', 'KAT02', N'Americano Iced', 18000, 'Tersedia'),
('MN007', 'KAT02', N'Matcha Latte', 24000, 'Tersedia'),
('MN008', 'KAT02', N'Lychee Tea', 19000, 'Tersedia'),
('MN009', 'KAT03', N'French Fries', 16000, 'Tersedia'),
('MN010', 'KAT03', N'Croissant Butter', 20000, 'Tersedia'),
('MN011', 'KAT03', N'Mix Platter', 29000, 'Habis');
GO

-- Sample Pending Order for Immediate Demo
INSERT INTO dbo.Pesanan (IdPesanan, NomorMeja, NamaPelanggan, WaktuPesan, TotalHarga, StatusPesanan) VALUES
('ORD-DEMO-001', 'Meja 03', N'Andi Pratama', DATEADD(MINUTE, -8, GETDATE()), 72000, 'Menunggu'),
('ORD-DEMO-002', 'Meja 07', N'Siti Rahma', DATEADD(MINUTE, -4, GETDATE()), 42000, 'Diproses');
GO

INSERT INTO dbo.DetailPesanan (IdDetail, IdPesanan, IdMenu, Qty, Subtotal, Catatan) VALUES
('DTL-DEMO-001', 'ORD-DEMO-001', 'MN001', 1, 28000, N'Pedas sedang'),
('DTL-DEMO-002', 'ORD-DEMO-001', 'MN005', 2, 44000, N'Kurang manis, es normal'),
('DTL-DEMO-003', 'ORD-DEMO-002', 'MN007', 1, 24000, N'Es dipisah'),
('DTL-DEMO-004', 'ORD-DEMO-002', 'MN006', 1, 18000, N'Tanpa gula');
GO
