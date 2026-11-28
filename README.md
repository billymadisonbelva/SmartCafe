# Smart Café Ecosystem: Back-Office POS & Customer Self-Order System

Proyek MVP terintegrasi untuk ekosistem kafe modern (**Desktop WinForms .NET 8 + Local REST API + Mobile Flutter + Microsoft SQL Server**).

## Struktur Repository

```text
SmartCafe/
├── Desktop/
│   ├── SmartCafe.sln            # Solution Visual Studio 2022 (.NET 8)
│   ├── SmartCafe.Core/          # Models, Data Layer (SqlClient), Logic Layer (Services)
│   ├── SmartCafe.Desktop/       # Aplikasi WinForms Back-Office & POS
│   └── SmartCafe.Api/           # Local REST API Service (untuk integrasi Mobile Flutter)
├── Mobile/                      # Aplikasi Flutter Customer Self-Order
├── Documentation/               # Dokumentasi Arsitektur, ERD, API & Panduan Demo
├── smart_cafe.sql               # Skrip DDL, Stored Procedures, & Seed Data SQL Server
└── README.md
```

## Cara Menjalankan (Quick Start)

### 1. Setup Database (SQL Server)
Jalankan skrip [smart_cafe.sql](smart_cafe.sql) di SQL Server Management Studio (SSMS) atau via terminal:
```powershell
sqlcmd -S .\SQLEXPRESS -E -C -i smart_cafe.sql
```
> Jika instance SQL Server Anda bukan `.\SQLEXPRESS` (misalnya `localhost` atau `.`), sesuaikan connection string di `Desktop/SmartCafe.Desktop/appsettings.json` dan `Desktop/SmartCafe.Api/appsettings.json`.

### 2. Jalankan Local REST API (untuk Mobile Flutter)
```powershell
cd Desktop
dotnet run --project SmartCafe.Api
```
API berjalan di `http://0.0.0.0:5150`:
- `GET /api/health`
- `GET /api/categories`
- `GET /api/menus`
- `POST /api/orders`
- `GET /api/orders/{idPesanan}`

### 3. Jalankan Aplikasi Desktop (Back-Office & POS)
Buka `Desktop/SmartCafe.sln` di **Visual Studio 2022** lalu jalankan `SmartCafe.Desktop`, atau via CLI:
```powershell
cd Desktop
dotnet run --project SmartCafe.Desktop
```

### 4. Jalankan Aplikasi Mobile (Flutter)
```powershell
cd Mobile
flutter pub get
flutter run
```
- Untuk **Android Emulator**, base URL default sudah mengarah ke `http://10.0.2.2:5150`.
- Untuk **HP Fisik** dalam satu jaringan Wi-Fi, tekan ikon ⚙️ pada halaman awal aplikasi Mobile lalu isi IP LAN PC Anda (misalnya `http://192.168.1.10:5150`).
