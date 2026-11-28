using System.Text.Json;
using SmartCafe.Core.Data;
using SmartCafe.Core.Logic;
using SmartCafe.Desktop.UI;

namespace SmartCafe.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var connectionString = LoadConnectionString();
        var factory = new DbConnectionFactory(connectionString);

        var kategoriRepo = new KategoriRepository(factory);
        var menuRepo = new MenuRepository(factory);
        var pesananRepo = new PesananRepository(factory);
        var transaksiRepo = new TransaksiRepository(factory);

        var menuService = new MenuService(kategoriRepo, menuRepo);
        var orderService = new OrderService(pesananRepo);
        var posService = new PosService(transaksiRepo, pesananRepo);

        Application.Run(new MainForm(factory, menuService, orderService, posService));
    }

    private static string LoadConnectionString()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (!File.Exists(path))
            {
                return DbConnectionFactory.DefaultConnectionString;
            }

            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.TryGetProperty("ConnectionStrings", out var cs) &&
                cs.TryGetProperty("SmartCafeDb", out var db) &&
                !string.IsNullOrWhiteSpace(db.GetString()))
            {
                return db.GetString()!;
            }
        }
        catch
        {
            // Fallback to default local SQLEXPRESS connection string
        }

        return DbConnectionFactory.DefaultConnectionString;
    }
}
