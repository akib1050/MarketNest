using System.Text;
using System.Text.RegularExpressions;

namespace MarketNest.Domain;

public abstract class Entity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>A business rule was violated. Surfaces to API clients as 400.</summary>
public class DomainException(string message) : Exception(message);

public static class Roles
{
    public const string Customer = "Customer";
    public const string Seller = "Seller";
    public const string Admin = "Admin";
}

public static partial class Slug
{
    public static string From(string text)
    {
        var lowered = text.Trim().ToLowerInvariant();
        var sb = new StringBuilder(lowered.Length);
        foreach (var c in lowered)
            sb.Append(char.IsAsciiLetterOrDigit(c) ? c : '-');
        var slug = Dashes().Replace(sb.ToString(), "-").Trim('-');
        return slug.Length == 0 ? "item" : slug;
    }

    [GeneratedRegex("-{2,}")]
    private static partial Regex Dashes();
}
