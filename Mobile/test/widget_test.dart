import 'package:flutter_test/flutter_test.dart';
import 'package:smart_cafe_mobile/main.dart';
import 'package:smart_cafe_mobile/providers/cart_provider.dart';
import 'package:smart_cafe_mobile/services/api_service.dart';

void main() {
  testWidgets('WelcomeScreen displays customer identity form', (tester) async {
    final provider = CartProvider(
      apiService: ApiService(baseUrl: 'http://localhost:5150'),
    );

    await tester.pumpWidget(SmartCafeApp(cartProvider: provider));

    expect(find.text('Smart Café Self-Order'), findsOneWidget);
    expect(find.text('Nama Pelanggan'), findsOneWidget);
    expect(find.text('Nomor Meja'), findsOneWidget);
    expect(find.text('Lihat Menu & Pesan'), findsOneWidget);
  });
}
