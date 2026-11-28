using Microsoft.Data.SqlClient;

namespace SmartCafe.Core.Data;

public class DbConnectionFactory
{
    public const string DefaultConnectionString =
        @"Server=.\SQLEXPRESS;Database=SmartCafeDB;Trusted_Connection=True;TrustServerCertificate=True;";

    public string ConnectionString { get; }

    public DbConnectionFactory(string? connectionString = null)
    {
        ConnectionString = string.IsNullOrWhiteSpace(connectionString)
            ? DefaultConnectionString
            : connectionString;
    }

    public SqlConnection CreateConnection() => new(ConnectionString);
}
