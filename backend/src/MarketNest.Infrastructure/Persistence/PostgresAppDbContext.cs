using MarketNest.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Npgsql;

namespace MarketNest.Infrastructure.Persistence;

/// <summary>
/// The same model on PostgreSQL, used by the hosted deployment. Its migrations live in Migrations/Postgres.
/// </summary>
public class PostgresAppDbContext(DbContextOptions<PostgresAppDbContext> options) : AppDbContext(options)
{
    protected override string StockCheckSql => "\"Stock\" >= 0";

    // PostgreSQL has no rowversion type; its xmin system column changes on every update and serves the same purpose.
    protected override void ConfigureVariantConcurrency(EntityTypeBuilder<ProductVariant> variant)
    {
        variant.Ignore(x => x.RowVersion);
        variant.Property<uint>("xmin").IsRowVersion();
    }

    /// <summary>
    /// Accepts either an Npgsql connection string or a postgres:// URL, the form hosts such as Render hand out.
    /// </summary>
    public static string NormalizeConnectionString(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException("ConnectionStrings:Default is not set.");
        if (!value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            && !value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            return value;

        var uri = new Uri(value);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort || uri.Port <= 0 ? 5432 : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : null,
        };
        foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = pair.Split('=', 2);
            if (kv[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase) && kv.Length == 2
                && Enum.TryParse<SslMode>(kv[1], ignoreCase: true, out var sslMode))
                builder.SslMode = sslMode;
        }
        return builder.ConnectionString;
    }
}
