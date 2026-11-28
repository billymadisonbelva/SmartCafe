import 'package:flutter/foundation.dart';
import '../models/cafe_models.dart';
import '../services/api_service.dart';

class CartProvider extends ChangeNotifier {
  final ApiService apiService;

  String _namaPelanggan = '';
  String _nomorMeja = 'Meja 01';
  final Map<String, CartItem> _items = {};

  CartProvider({required this.apiService});

  String get namaPelanggan => _namaPelanggan;
  String get nomorMeja => _nomorMeja;
  List<CartItem> get items => _items.values.toList(growable: false);
  bool get isEmpty => _items.isEmpty;

  int get totalItems =>
      _items.values.fold(0, (sum, item) => sum + item.qty);

  double get totalHarga =>
      _items.values.fold(0, (sum, item) => sum + item.subtotal);

  int quantityOf(String idMenu) => _items[idMenu]?.qty ?? 0;

  void setCustomerSession({
    required String namaPelanggan,
    required String nomorMeja,
  }) {
    _namaPelanggan = namaPelanggan.trim();
    _nomorMeja = nomorMeja;
    notifyListeners();
  }

  void updateApiBaseUrl(String newUrl) {
    apiService.baseUrl = newUrl.trim();
    notifyListeners();
  }

  bool addMenu(MenuItemModel menu) {
    if (!menu.isAvailable) {
      return false;
    }

    if (_items.containsKey(menu.idMenu)) {
      _items[menu.idMenu]!.qty += 1;
    } else {
      _items[menu.idMenu] = CartItem(menu: menu, qty: 1);
    }
    notifyListeners();
    return true;
  }

  void increment(String idMenu) {
    final item = _items[idMenu];
    if (item == null) return;
    item.qty += 1;
    notifyListeners();
  }

  void decrement(String idMenu) {
    final item = _items[idMenu];
    if (item == null) return;
    if (item.qty <= 1) {
      _items.remove(idMenu);
    } else {
      item.qty -= 1;
    }
    notifyListeners();
  }

  void updateNote(String idMenu, String note) {
    final item = _items[idMenu];
    if (item == null) return;
    item.catatan = note;
  }

  void removeItem(String idMenu) {
    _items.remove(idMenu);
    notifyListeners();
  }

  void clearCart() {
    _items.clear();
    notifyListeners();
  }

  Future<OrderResult> checkout() async {
    if (_namaPelanggan.isEmpty) {
      throw Exception('Nama pelanggan belum diisi.');
    }
    if (_items.isEmpty) {
      throw Exception('Keranjang belanja masih kosong.');
    }

    final result = await apiService.submitOrder(
      nomorMeja: _nomorMeja,
      namaPelanggan: _namaPelanggan,
      items: items,
    );
    clearCart();
    return result;
  }
}
