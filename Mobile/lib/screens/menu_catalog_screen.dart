import 'package:flutter/material.dart';
import '../models/cafe_models.dart';
import '../providers/cart_provider.dart';
import '../utils/currency_formatter.dart';
import 'cart_screen.dart';

class MenuCatalogScreen extends StatefulWidget {
  final CartProvider cartProvider;

  const MenuCatalogScreen({super.key, required this.cartProvider});

  @override
  State<MenuCatalogScreen> createState() => _MenuCatalogScreenState();
}

class _MenuCatalogScreenState extends State<MenuCatalogScreen> {
  final _searchController = TextEditingController();

  List<KategoriMenu> _categories = [];
  List<MenuItemModel> _menus = [];
  String? _selectedKategoriId;
  bool _isLoading = true;
  String? _errorMessage;

  @override
  void initState() {
    super.initState();
    _loadData();
  }

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  Future<void> _loadData() async {
    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });

    try {
      final api = widget.cartProvider.apiService;
      final results = await Future.wait([
        api.fetchCategories(),
        api.fetchMenus(
          keyword: _searchController.text,
          idKategori: _selectedKategoriId,
        ),
      ]);

      if (!mounted) return;
      setState(() {
        _categories = results[0] as List<KategoriMenu>;
        _menus = results[1] as List<MenuItemModel>;
        _isLoading = false;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _errorMessage = e.toString().replaceFirst('Exception: ', '');
        _isLoading = false;
      });
    }
  }

  Future<void> _refreshMenusOnly() async {
    try {
      final list = await widget.cartProvider.apiService.fetchMenus(
        keyword: _searchController.text,
        idKategori: _selectedKategoriId,
      );
      if (!mounted) return;
      setState(() {
        _menus = list;
        _errorMessage = null;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _errorMessage = e.toString().replaceFirst('Exception: ', '');
      });
    }
  }

  void _openCart() {
    Navigator.of(context).push(
      MaterialPageRoute(
        builder: (_) => CartScreen(cartProvider: widget.cartProvider),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final cart = widget.cartProvider;

    return ListenableBuilder(
      listenable: cart,
      builder: (context, _) {
        return Scaffold(
          appBar: AppBar(
            title: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Text('Katalog Menu', style: TextStyle(fontSize: 18)),
                Text(
                  '${cart.nomorMeja} • ${cart.namaPelanggan}',
                  style: const TextStyle(fontSize: 12, color: Colors.white70),
                ),
              ],
            ),
            actions: [
              IconButton(
                tooltip: 'Muat Ulang Menu',
                icon: const Icon(Icons.refresh),
                onPressed: _loadData,
              ),
              Stack(
                alignment: Alignment.center,
                children: [
                  IconButton(
                    tooltip: 'Keranjang',
                    icon: const Icon(Icons.shopping_cart_outlined),
                    onPressed: _openCart,
                  ),
                  if (cart.totalItems > 0)
                    Positioned(
                      right: 6,
                      top: 6,
                      child: Container(
                        padding: const EdgeInsets.symmetric(
                            horizontal: 6, vertical: 2),
                        decoration: BoxDecoration(
                          color: Colors.white,
                          borderRadius: BorderRadius.circular(10),
                        ),
                        child: Text(
                          '${cart.totalItems}',
                          style: const TextStyle(
                            color: Color(0xFF143D2B),
                            fontSize: 11,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                      ),
                    ),
                ],
              ),
            ],
          ),
          body: Column(
            children: [
              Padding(
                padding: const EdgeInsets.fromLTRB(16, 12, 16, 8),
                child: TextField(
                  controller: _searchController,
                  decoration: InputDecoration(
                    hintText: 'Cari makanan atau minuman...',
                    prefixIcon: const Icon(Icons.search),
                    suffixIcon: _searchController.text.isNotEmpty
                        ? IconButton(
                            icon: const Icon(Icons.clear),
                            onPressed: () {
                              _searchController.clear();
                              _refreshMenusOnly();
                            },
                          )
                        : null,
                    border: OutlineInputBorder(
                      borderRadius: BorderRadius.circular(12),
                    ),
                    filled: true,
                    fillColor: Colors.white,
                    contentPadding: const EdgeInsets.symmetric(vertical: 0),
                  ),
                  onChanged: (_) => _refreshMenusOnly(),
                ),
              ),
              SizedBox(
                height: 46,
                child: ListView(
                  scrollDirection: Axis.horizontal,
                  padding: const EdgeInsets.symmetric(horizontal: 16),
                  children: [
                    Padding(
                      padding: const EdgeInsets.only(right: 8),
                      child: ChoiceChip(
                        label: const Text('Semua'),
                        selected: _selectedKategoriId == null,
                        onSelected: (_) {
                          setState(() => _selectedKategoriId = null);
                          _refreshMenusOnly();
                        },
                      ),
                    ),
                    ..._categories.map(
                      (cat) => Padding(
                        padding: const EdgeInsets.only(right: 8),
                        child: ChoiceChip(
                          label: Text(cat.namaKategori),
                          selected: _selectedKategoriId == cat.idKategori,
                          onSelected: (_) {
                            setState(
                                () => _selectedKategoriId = cat.idKategori);
                            _refreshMenusOnly();
                          },
                        ),
                      ),
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 6),
              Expanded(child: _buildBody(cart)),
            ],
          ),
          bottomNavigationBar: cart.isEmpty
              ? null
              : SafeArea(
                  child: Container(
                    padding: const EdgeInsets.all(14),
                    decoration: BoxDecoration(
                      color: Colors.white,
                      boxShadow: [
                        BoxShadow(
                          color: Colors.black.withAlpha(20),
                          blurRadius: 10,
                          offset: const Offset(0, -3),
                        ),
                      ],
                    ),
                    child: FilledButton(
                      onPressed: _openCart,
                      style: FilledButton.styleFrom(
                        padding: const EdgeInsets.symmetric(
                            horizontal: 18, vertical: 14),
                        shape: RoundedRectangleBorder(
                          borderRadius: BorderRadius.circular(12),
                        ),
                      ),
                      child: Row(
                        mainAxisAlignment: MainAxisAlignment.spaceBetween,
                        children: [
                          Text(
                            '${cart.totalItems} Item di Keranjang',
                            style: const TextStyle(fontWeight: FontWeight.bold),
                          ),
                          Text(
                            '${formatRupiah(cart.totalHarga)}  •  Lihat',
                            style: const TextStyle(fontWeight: FontWeight.bold),
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
        );
      },
    );
  }

  Widget _buildBody(CartProvider cart) {
    if (_isLoading) {
      return const Center(child: CircularProgressIndicator());
    }

    if (_errorMessage != null) {
      return Center(
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              const Icon(Icons.cloud_off, size: 48, color: Colors.redAccent),
              const SizedBox(height: 12),
              Text(
                'Tidak dapat terhubung ke server:\n$_errorMessage',
                textAlign: TextAlign.center,
              ),
              const SizedBox(height: 14),
              FilledButton.icon(
                onPressed: _loadData,
                icon: const Icon(Icons.refresh),
                label: const Text('Coba Lagi'),
              ),
            ],
          ),
        ),
      );
    }

    if (_menus.isEmpty) {
      return const Center(
        child: Text('Menu tidak ditemukan.'),
      );
    }

    return RefreshIndicator(
      onRefresh: _loadData,
      child: LayoutBuilder(
        builder: (context, constraints) {
          final isWide = constraints.maxWidth >= 680;
          if (isWide) {
            return GridView.builder(
              padding: const EdgeInsets.fromLTRB(16, 8, 16, 20),
              gridDelegate: SliverGridDelegateWithFixedCrossAxisCount(
                crossAxisCount: constraints.maxWidth >= 1040 ? 3 : 2,
                crossAxisSpacing: 12,
                mainAxisSpacing: 12,
                mainAxisExtent: 136,
              ),
              itemCount: _menus.length,
              itemBuilder: (context, index) =>
                  _buildMenuCard(cart, _menus[index]),
            );
          }

          return ListView.separated(
            padding: const EdgeInsets.fromLTRB(16, 8, 16, 20),
            itemCount: _menus.length,
            separatorBuilder: (_, __) => const SizedBox(height: 10),
            itemBuilder: (context, index) =>
                _buildMenuCard(cart, _menus[index]),
          );
        },
      ),
    );
  }

  IconData _categoryIcon(String category) {
    switch (category.toLowerCase()) {
      case 'minuman':
        return Icons.local_cafe_rounded;
      case 'snack':
        return Icons.bakery_dining_rounded;
      default:
        return Icons.lunch_dining_rounded;
    }
  }

  Widget _buildMenuCard(CartProvider cart, MenuItemModel menu) {
    final qtyInCart = cart.quantityOf(menu.idMenu);
    final available = menu.isAvailable;

    return Card(
      elevation: 0,
      color: available ? Colors.white : const Color(0xFFEDF1EE),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(14),
        side: BorderSide(
          color: qtyInCart > 0
              ? const Color(0xFF143D2B)
              : const Color(0xFFD8E2DC),
          width: qtyInCart > 0 ? 1.5 : 1,
        ),
      ),
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Row(
          children: [
            Container(
              width: 46,
              height: 46,
              decoration: BoxDecoration(
                color: available
                    ? const Color(0xFF143D2B).withAlpha(20)
                    : Colors.black12,
                borderRadius: BorderRadius.circular(12),
              ),
              child: Icon(
                _categoryIcon(menu.namaKategori),
                color: available ? const Color(0xFF143D2B) : Colors.black38,
              ),
            ),
            const SizedBox(width: 12),
            Expanded(
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    children: [
                      Container(
                        padding: const EdgeInsets.symmetric(
                            horizontal: 8, vertical: 2),
                        decoration: BoxDecoration(
                          color: const Color(0xFF143D2B).withAlpha(18),
                          borderRadius: BorderRadius.circular(6),
                        ),
                        child: Text(
                          menu.namaKategori,
                          style: const TextStyle(
                            fontSize: 11,
                            fontWeight: FontWeight.w600,
                            color: Color(0xFF143D2B),
                          ),
                        ),
                      ),
                      const SizedBox(width: 6),
                      Container(
                        padding: const EdgeInsets.symmetric(
                            horizontal: 8, vertical: 2),
                        decoration: BoxDecoration(
                          color: available
                              ? Colors.green.withAlpha(24)
                              : Colors.red.withAlpha(24),
                          borderRadius: BorderRadius.circular(6),
                        ),
                        child: Text(
                          menu.statusStok,
                          style: TextStyle(
                            fontSize: 11,
                            fontWeight: FontWeight.bold,
                            color: available
                                ? Colors.green.shade800
                                : Colors.red.shade800,
                          ),
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 6),
                  Text(
                    menu.namaMenu,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: TextStyle(
                      fontSize: 15.5,
                      fontWeight: FontWeight.bold,
                      color: available
                          ? const Color(0xFF16241D)
                          : Colors.black45,
                    ),
                  ),
                  const SizedBox(height: 3),
                  Text(
                    formatRupiah(menu.harga),
                    style: TextStyle(
                      fontSize: 14.5,
                      fontWeight: FontWeight.bold,
                      color: available
                          ? const Color(0xFF1E563B)
                          : Colors.black38,
                    ),
                  ),
                ],
              ),
            ),
            const SizedBox(width: 10),
            if (!available)
              const Chip(
                label: Text('Habis'),
                backgroundColor: Colors.black12,
              )
            else if (qtyInCart == 0)
              FilledButton.icon(
                onPressed: () {
                  cart.addMenu(menu);
                },
                style: FilledButton.styleFrom(
                  backgroundColor: const Color(0xFF143D2B),
                ),
                icon: const Icon(Icons.add, size: 18),
                label: const Text('Tambah'),
              )
            else
              Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  IconButton.filledTonal(
                    onPressed: () => cart.decrement(menu.idMenu),
                    icon: const Icon(Icons.remove, size: 18),
                  ),
                  Padding(
                    padding: const EdgeInsets.symmetric(horizontal: 8),
                    child: Text(
                      '$qtyInCart',
                      style: const TextStyle(
                        fontSize: 16,
                        fontWeight: FontWeight.bold,
                      ),
                    ),
                  ),
                  IconButton.filled(
                    onPressed: () => cart.increment(menu.idMenu),
                    style: IconButton.styleFrom(
                      backgroundColor: const Color(0xFF143D2B),
                    ),
                    icon: const Icon(Icons.add, size: 18),
                  ),
                ],
              ),
          ],
        ),
      ),
    );
  }
}
