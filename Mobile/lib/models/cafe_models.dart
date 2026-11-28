class KategoriMenu {
  final String idKategori;
  final String namaKategori;

  const KategoriMenu({
    required this.idKategori,
    required this.namaKategori,
  });

  factory KategoriMenu.fromJson(Map<String, dynamic> json) {
    return KategoriMenu(
      idKategori: (json['idKategori'] ?? '').toString(),
      namaKategori: (json['namaKategori'] ?? '').toString(),
    );
  }
}

class MenuItemModel {
  final String idMenu;
  final String idKategori;
  final String namaKategori;
  final String namaMenu;
  final double harga;
  final String statusStok;

  const MenuItemModel({
    required this.idMenu,
    required this.idKategori,
    required this.namaKategori,
    required this.namaMenu,
    required this.harga,
    required this.statusStok,
  });

  bool get isAvailable => statusStok.toLowerCase() == 'tersedia';

  factory MenuItemModel.fromJson(Map<String, dynamic> json) {
    return MenuItemModel(
      idMenu: (json['idMenu'] ?? '').toString(),
      idKategori: (json['idKategori'] ?? '').toString(),
      namaKategori: (json['namaKategori'] ?? '').toString(),
      namaMenu: (json['namaMenu'] ?? '').toString(),
      harga: (json['harga'] as num?)?.toDouble() ?? 0,
      statusStok: (json['statusStok'] ?? 'Habis').toString(),
    );
  }
}

class CartItem {
  final MenuItemModel menu;
  int qty;
  String catatan;

  CartItem({
    required this.menu,
    this.qty = 1,
    this.catatan = '',
  });

  double get subtotal => menu.harga * qty;

  Map<String, dynamic> toOrderItemJson() {
    return {
      'idMenu': menu.idMenu,
      'qty': qty,
      'catatan': catatan.trim().isEmpty ? null : catatan.trim(),
    };
  }
}

class OrderDetailResult {
  final String idDetail;
  final String idMenu;
  final String namaMenu;
  final int qty;
  final double subtotal;
  final String? catatan;

  const OrderDetailResult({
    required this.idDetail,
    required this.idMenu,
    required this.namaMenu,
    required this.qty,
    required this.subtotal,
    this.catatan,
  });

  factory OrderDetailResult.fromJson(Map<String, dynamic> json) {
    return OrderDetailResult(
      idDetail: (json['idDetail'] ?? '').toString(),
      idMenu: (json['idMenu'] ?? '').toString(),
      namaMenu: (json['namaMenu'] ?? '').toString(),
      qty: (json['qty'] as num?)?.toInt() ?? 0,
      subtotal: (json['subtotal'] as num?)?.toDouble() ?? 0,
      catatan: json['catatan']?.toString(),
    );
  }
}

class OrderResult {
  final String idPesanan;
  final String nomorMeja;
  final String namaPelanggan;
  final String waktuPesan;
  final double totalHarga;
  final String statusPesanan;
  final List<OrderDetailResult> details;

  const OrderResult({
    required this.idPesanan,
    required this.nomorMeja,
    required this.namaPelanggan,
    required this.waktuPesan,
    required this.totalHarga,
    required this.statusPesanan,
    required this.details,
  });

  factory OrderResult.fromJson(Map<String, dynamic> json) {
    final rawDetails = json['details'] as List<dynamic>? ?? const [];
    return OrderResult(
      idPesanan: (json['idPesanan'] ?? '').toString(),
      nomorMeja: (json['nomorMeja'] ?? '').toString(),
      namaPelanggan: (json['namaPelanggan'] ?? '').toString(),
      waktuPesan: (json['waktuPesan'] ?? '').toString(),
      totalHarga: (json['totalHarga'] as num?)?.toDouble() ?? 0,
      statusPesanan: (json['statusPesanan'] ?? '').toString(),
      details: rawDetails
          .map((e) => OrderDetailResult.fromJson(e as Map<String, dynamic>))
          .toList(),
    );
  }
}
