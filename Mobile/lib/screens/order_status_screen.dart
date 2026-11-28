import 'package:flutter/material.dart';
import '../models/cafe_models.dart';
import '../services/api_service.dart';
import '../utils/currency_formatter.dart';

class OrderStatusScreen extends StatefulWidget {
  final ApiService apiService;
  final OrderResult initialOrder;

  const OrderStatusScreen({
    super.key,
    required this.apiService,
    required this.initialOrder,
  });

  @override
  State<OrderStatusScreen> createState() => _OrderStatusScreenState();
}

class _OrderStatusScreenState extends State<OrderStatusScreen> {
  late OrderResult _order;
  bool _refreshing = false;

  @override
  void initState() {
    super.initState();
    _order = widget.initialOrder;
  }

  Future<void> _refresh() async {
    setState(() => _refreshing = true);
    try {
      final latest = await widget.apiService.fetchOrderStatus(_order.idPesanan);
      if (!mounted) return;
      setState(() => _order = latest);
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(e.toString().replaceFirst('Exception: ', ''))),
      );
    } finally {
      if (mounted) {
        setState(() => _refreshing = false);
      }
    }
  }

  Color _statusColor(String status) {
    switch (status) {
      case 'Menunggu':
        return Colors.orange.shade800;
      case 'Diproses':
        return Colors.blue.shade700;
      case 'Selesai':
      case 'Selesai/Lunas':
        return Colors.green.shade700;
      default:
        return Colors.brown;
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Status Pesanan'),
        actions: [
          IconButton(
            onPressed: _refreshing ? null : _refresh,
            icon: const Icon(Icons.refresh),
          ),
        ],
      ),
      body: RefreshIndicator(
        onRefresh: _refresh,
        child: ListView(
          padding: const EdgeInsets.all(16),
          children: [
            Card(
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
              ),
              child: Padding(
                padding: const EdgeInsets.all(18),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      _order.idPesanan,
                      style: const TextStyle(
                        fontSize: 17,
                        fontWeight: FontWeight.bold,
                      ),
                    ),
                    const SizedBox(height: 6),
                    Text('${_order.nomorMeja} • ${_order.namaPelanggan}'),
                    const SizedBox(height: 12),
                    Chip(
                      label: Text(
                        'Status: ${_order.statusPesanan}',
                        style: const TextStyle(
                          color: Colors.white,
                          fontWeight: FontWeight.bold,
                        ),
                      ),
                      backgroundColor: _statusColor(_order.statusPesanan),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 12),
            Card(
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
              ),
              child: Padding(
                padding: const EdgeInsets.all(18),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Text(
                      'Rincian Pesanan',
                      style:
                          TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
                    ),
                    const Divider(height: 20),
                    ..._order.details.map(
                      (d) => Padding(
                        padding: const EdgeInsets.only(bottom: 10),
                        child: Row(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Expanded(
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Text('${d.qty}x ${d.namaMenu}',
                                      style: const TextStyle(
                                          fontWeight: FontWeight.w600)),
                                  if (d.catatan != null &&
                                      d.catatan!.isNotEmpty)
                                    Text(
                                      'Catatan: ${d.catatan}',
                                      style: const TextStyle(
                                        fontSize: 12,
                                        color: Colors.black54,
                                      ),
                                    ),
                                ],
                              ),
                            ),
                            Text(
                              formatRupiah(d.subtotal),
                              style:
                                  const TextStyle(fontWeight: FontWeight.w600),
                            ),
                          ],
                        ),
                      ),
                    ),
                    const Divider(height: 20),
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        const Text(
                          'Total Bayar',
                          style: TextStyle(
                            fontSize: 16,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                        Text(
                          formatRupiah(_order.totalHarga),
                          style: const TextStyle(
                            fontSize: 18,
                            fontWeight: FontWeight.bold,
                            color: Color(0xFF143D2B),
                          ),
                        ),
                      ],
                    ),
                  ],
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
