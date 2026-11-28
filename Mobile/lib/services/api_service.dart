import 'dart:convert';
import 'package:http/http.dart' as http;
import '../models/cafe_models.dart';

class ApiService {
  String baseUrl;

  ApiService({this.baseUrl = 'http://10.0.2.2:5150'});

  String get _normalizedBase =>
      baseUrl.endsWith('/') ? baseUrl.substring(0, baseUrl.length - 1) : baseUrl;

  Future<List<KategoriMenu>> fetchCategories() async {
    final res = await http
        .get(Uri.parse('$_normalizedBase/api/categories'))
        .timeout(const Duration(seconds: 10));

    if (res.statusCode != 200) {
      throw Exception('Gagal memuat kategori (${res.statusCode})');
    }

    final data = jsonDecode(res.body) as List<dynamic>;
    return data
        .map((e) => KategoriMenu.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<List<MenuItemModel>> fetchMenus({
    String? keyword,
    String? idKategori,
  }) async {
    final query = <String, String>{};
    if (keyword != null && keyword.trim().isNotEmpty) {
      query['keyword'] = keyword.trim();
    }
    if (idKategori != null && idKategori.trim().isNotEmpty) {
      query['idKategori'] = idKategori.trim();
    }

    final uri = Uri.parse('$_normalizedBase/api/menus')
        .replace(queryParameters: query.isEmpty ? null : query);

    final res = await http.get(uri).timeout(const Duration(seconds: 10));
    if (res.statusCode != 200) {
      throw Exception('Gagal memuat daftar menu (${res.statusCode})');
    }

    final data = jsonDecode(res.body) as List<dynamic>;
    return data
        .map((e) => MenuItemModel.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<OrderResult> submitOrder({
    required String nomorMeja,
    required String namaPelanggan,
    required List<CartItem> items,
  }) async {
    final payload = {
      'nomorMeja': nomorMeja,
      'namaPelanggan': namaPelanggan,
      'items': items.map((e) => e.toOrderItemJson()).toList(),
    };

    final res = await http
        .post(
          Uri.parse('$_normalizedBase/api/orders'),
          headers: {'Content-Type': 'application/json'},
          body: jsonEncode(payload),
        )
        .timeout(const Duration(seconds: 12));

    final body = jsonDecode(res.body);
    if (res.statusCode == 201 || res.statusCode == 200) {
      return OrderResult.fromJson(body as Map<String, dynamic>);
    }

    final message = (body is Map<String, dynamic> && body['message'] != null)
        ? body['message'].toString()
        : 'Gagal mengirim pesanan (${res.statusCode})';
    throw Exception(message);
  }

  Future<OrderResult> fetchOrderStatus(String idPesanan) async {
    final res = await http
        .get(Uri.parse('$_normalizedBase/api/orders/$idPesanan'))
        .timeout(const Duration(seconds: 10));

    if (res.statusCode != 200) {
      throw Exception('Pesanan tidak ditemukan (${res.statusCode})');
    }

    return OrderResult.fromJson(jsonDecode(res.body) as Map<String, dynamic>);
  }
}
