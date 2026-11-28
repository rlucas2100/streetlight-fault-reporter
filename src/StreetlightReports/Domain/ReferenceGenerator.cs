using System.Security.Cryptography;

namespace StreetlightReports.Domain;

/// <summary>Creates the reference numbers residents are given, for example SL-7K4M2Q.</summary>
public static class ReferenceGenerator
{
    public const string Prefix = "SL-";
    public const int RandomLength = 6;

    /// <summary>
    /// Leaves out 0/O, 1/I/L and U, the same idea as Crockford's Base32. A reference is
    /// easy to read aloud over the phone, hard to mistype, and unlikely to spell a word.
    /// </summary>
    public const string Alphabet = "23456789ABCDEFGHJKMNPQRSTVWXYZ";

    /// <summary>
    /// Uses a cryptographic random number generator, so references cannot be guessed
    /// or worked through in order (unlike SL-000001, SL-000002, ...).
    /// </summary>
    public static string Create() => Prefix + RandomNumberGenerator.GetString(Alphabet, RandomLength);

    /// <summary>References are stored in capitals; this lets people type "sl-7k4m2q" too.</summary>
    public static string Normalise(string reference) => reference.Trim().ToUpperInvariant();
}
