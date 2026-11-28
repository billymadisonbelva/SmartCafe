import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'providers/cart_provider.dart';
import 'screens/welcome_screen.dart';
import 'services/api_service.dart';

void main() {
  const defaultUrl =
      kIsWeb ? 'http://localhost:5150' : 'http://10.0.2.2:5150';
  final apiService = ApiService(baseUrl: defaultUrl);
  final cartProvider = CartProvider(apiService: apiService);

  runApp(SmartCafeApp(cartProvider: cartProvider));
}

class SmartCafeApp extends StatelessWidget {
  final CartProvider cartProvider;

  const SmartCafeApp({super.key, required this.cartProvider});

  @override
  Widget build(BuildContext context) {
    const darkGreen = Color(0xFF143D2B);
    const forestGreen = Color(0xFF1E563B);
    const surface = Color(0xFFF5F8F6);

    return MaterialApp(
      title: 'Smart Café Self-Order',
      debugShowCheckedModeBanner: false,
      theme: ThemeData(
        useMaterial3: true,
        colorScheme: ColorScheme.fromSeed(
          seedColor: darkGreen,
          primary: forestGreen,
          secondary: darkGreen,
          surface: surface,
        ),
        scaffoldBackgroundColor: surface,
        appBarTheme: const AppBarTheme(
          backgroundColor: darkGreen,
          foregroundColor: Colors.white,
          elevation: 0,
        ),
        cardTheme: CardThemeData(
          color: Colors.white,
          elevation: 0,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(16),
            side: const BorderSide(color: Color(0xFFD8E2DC)),
          ),
        ),
      ),
      home: WelcomeScreen(cartProvider: cartProvider),
    );
  }
}
