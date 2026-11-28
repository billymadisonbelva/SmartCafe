import 'package:flutter/material.dart';
import '../providers/cart_provider.dart';
import 'menu_catalog_screen.dart';

class WelcomeScreen extends StatefulWidget {
  final CartProvider cartProvider;

  const WelcomeScreen({super.key, required this.cartProvider});

  @override
  State<WelcomeScreen> createState() => _WelcomeScreenState();
}

class _WelcomeScreenState extends State<WelcomeScreen> {
  final _formKey = GlobalKey<FormState>();
  final _nameController = TextEditingController();
  late String _selectedTable;

  final List<String> _tables = List.generate(
    15,
    (index) => 'Meja ${(index + 1).toString().padLeft(2, '0')}',
  );

  @override
  void initState() {
    super.initState();
    _selectedTable = widget.cartProvider.nomorMeja;
    _nameController.text = widget.cartProvider.namaPelanggan;
  }

  @override
  void dispose() {
    _nameController.dispose();
    super.dispose();
  }

  void _startOrdering() {
    if (!_formKey.currentState!.validate()) {
      return;
    }

    widget.cartProvider.setCustomerSession(
      namaPelanggan: _nameController.text,
      nomorMeja: _selectedTable,
    );

    Navigator.of(context).push(
      MaterialPageRoute(
        builder: (_) => MenuCatalogScreen(cartProvider: widget.cartProvider),
      ),
    );
  }

  Future<void> _showServerConfigDialog() async {
    final controller =
        TextEditingController(text: widget.cartProvider.apiService.baseUrl);

    await showDialog<void>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Konfigurasi Server API'),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text(
              'Gunakan 10.0.2.2:5150 untuk Android Emulator, atau IP LAN PC untuk HP fisik.',
              style: TextStyle(fontSize: 12, color: Colors.black54),
            ),
            const SizedBox(height: 12),
            TextField(
              controller: controller,
              decoration: const InputDecoration(
                labelText: 'Base URL API',
                border: OutlineInputBorder(),
                hintText: 'http://10.0.2.2:5150',
              ),
            ),
            const SizedBox(height: 8),
            Wrap(
              spacing: 8,
              children: [
                ActionChip(
                  label: const Text('Emulator'),
                  onPressed: () => controller.text = 'http://10.0.2.2:5150',
                ),
                ActionChip(
                  label: const Text('Localhost'),
                  onPressed: () => controller.text = 'http://localhost:5150',
                ),
              ],
            ),
          ],
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(ctx),
            child: const Text('Batal'),
          ),
          FilledButton(
            onPressed: () {
              if (controller.text.trim().isNotEmpty) {
                widget.cartProvider.updateApiBaseUrl(controller.text);
              }
              Navigator.pop(ctx);
            },
            child: const Text('Simpan'),
          ),
        ],
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        backgroundColor: Colors.transparent,
        elevation: 0,
        actions: [
          IconButton(
            tooltip: 'Pengaturan Server API',
            icon: const Icon(Icons.settings_outlined),
            onPressed: _showServerConfigDialog,
          ),
        ],
      ),
      body: SafeArea(
        child: Center(
          child: SingleChildScrollView(
            padding: const EdgeInsets.all(24),
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 440),
              child: Card(
                clipBehavior: Clip.antiAlias,
                elevation: 1,
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(20),
                  side: const BorderSide(color: Color(0xFFD8E2DC)),
                ),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    Container(
                      padding: const EdgeInsets.symmetric(
                          horizontal: 24, vertical: 22),
                      color: const Color(0xFF143D2B),
                      child: const Column(
                        children: [
                          CircleAvatar(
                            radius: 30,
                            backgroundColor: Colors.white,
                            child: Icon(
                              Icons.local_cafe_rounded,
                              size: 32,
                              color: Color(0xFF143D2B),
                            ),
                          ),
                          SizedBox(height: 12),
                          Text(
                            'Smart Café Self-Order',
                            textAlign: TextAlign.center,
                            style: TextStyle(
                              fontSize: 22,
                              fontWeight: FontWeight.bold,
                              color: Colors.white,
                            ),
                          ),
                          SizedBox(height: 4),
                          Text(
                            'Pesan langsung dari meja Anda',
                            textAlign: TextAlign.center,
                            style: TextStyle(
                              fontSize: 13,
                              color: Color(0xFFCBE0D4),
                            ),
                          ),
                        ],
                      ),
                    ),
                    Padding(
                      padding: const EdgeInsets.all(24),
                      child: Form(
                        key: _formKey,
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.stretch,
                          children: [
                            TextFormField(
                              controller: _nameController,
                              textCapitalization: TextCapitalization.words,
                              decoration: const InputDecoration(
                                labelText: 'Nama Pelanggan',
                                hintText: 'Contoh: Budi Santoso',
                                prefixIcon: Icon(Icons.person_outline),
                                border: OutlineInputBorder(),
                              ),
                              validator: (value) {
                                if (value == null || value.trim().isEmpty) {
                                  return 'Nama pelanggan wajib diisi';
                                }
                                return null;
                              },
                            ),
                            const SizedBox(height: 16),
                            DropdownButtonFormField<String>(
                              initialValue: _selectedTable,
                              decoration: const InputDecoration(
                                labelText: 'Nomor Meja',
                                prefixIcon:
                                    Icon(Icons.table_restaurant_outlined),
                                border: OutlineInputBorder(),
                              ),
                              items: _tables
                                  .map(
                                    (table) => DropdownMenuItem(
                                      value: table,
                                      child: Text(table),
                                    ),
                                  )
                                  .toList(),
                              onChanged: (value) {
                                if (value != null) {
                                  setState(() => _selectedTable = value);
                                }
                              },
                            ),
                            const SizedBox(height: 22),
                            FilledButton.icon(
                              onPressed: _startOrdering,
                              icon: const Icon(Icons.restaurant_menu_rounded),
                              label: const Text(
                                'Lihat Menu & Pesan',
                                style: TextStyle(
                                  fontSize: 16,
                                  fontWeight: FontWeight.bold,
                                ),
                              ),
                              style: FilledButton.styleFrom(
                                backgroundColor: const Color(0xFF143D2B),
                                padding:
                                    const EdgeInsets.symmetric(vertical: 16),
                                shape: RoundedRectangleBorder(
                                  borderRadius: BorderRadius.circular(12),
                                ),
                              ),
                            ),
                          ],
                        ),
                      ),
                    ),
                  ],
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}
