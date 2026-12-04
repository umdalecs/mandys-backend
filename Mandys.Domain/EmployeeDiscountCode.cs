using System.Security.Cryptography;

namespace Mandys.Domain;

public class EmployeeDiscountCode
{
    public const int ValidityDays = 7;

    private static readonly string[] Words =
    [
        "MANGO", "LUNA", "SOL", "TACO", "FUEGO", "TIGRE", "SALSA", "PAPAS",
        "VERDE", "ROJO", "AZUL", "PLAZA", "NORTE", "COSTA", "BRISA", "FLAMA",
        "PERLA", "CORAL", "PIZZA", "QUESO", "CHILE", "LIMON", "FRESA", "MELON",
        "CEDRO", "ROBLE", "NUBE", "RAYO", "ASTRO", "VELA", "PUMA", "LOBO",
        "GALLO", "BANDA", "RITMO", "PULSO", "TORRE", "MONTE", "VALLE", "SELVA",
        "ARENA", "MARTE", "VENUS", "ORION", "DELTA", "SIGMA", "OMEGA", "RUBI"
    ];

    public int Id { get; private set; }
    public string Code { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public EmployeeDiscountCode(
        int id,
        string code,
        DateTime expiresAt,
        DateTime? createdAt = null,
        DateTime? updatedAt = null)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Code is required.", nameof(code));
        }

        var normalizedCode = code.Trim().ToUpperInvariant();
        if (normalizedCode.Length > 32)
        {
            throw new ArgumentException("Code cannot exceed 32 characters.", nameof(code));
        }

        Id = id;
        Code = normalizedCode;
        ExpiresAt = expiresAt;
        CreatedAt = createdAt ?? DateTime.UtcNow;
        UpdatedAt = updatedAt ?? DateTime.UtcNow;
    }

    public bool IsExpired(DateTime? now = null) => ExpiresAt <= (now ?? DateTime.UtcNow);

    public bool Matches(string? candidate) =>
        !string.IsNullOrWhiteSpace(candidate) &&
        string.Equals(Code, candidate.Trim(), StringComparison.OrdinalIgnoreCase);

    public static string GenerateCode(string? excludeCode = null)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var word = Words[RandomNumberGenerator.GetInt32(Words.Length)];
            var number = RandomNumberGenerator.GetInt32(100, 1000);
            var candidate = $"{word}-{number}";
            if (!string.Equals(candidate, excludeCode, StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        return $"{Words[RandomNumberGenerator.GetInt32(Words.Length)]}-{RandomNumberGenerator.GetInt32(100, 1000)}";
    }
}
