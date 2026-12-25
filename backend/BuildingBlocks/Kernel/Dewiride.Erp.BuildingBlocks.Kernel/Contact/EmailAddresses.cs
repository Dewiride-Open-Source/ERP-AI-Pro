using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Net.Mail;

namespace Dewiride.Erp.BuildingBlocks.Kernel.Contact;

// One mailbox and its domain, as a person's sign-in name has them. MailAddress also reads a display name, a comment and quotes
// around an address, which a value meant as an address alone never holds.
public static class EmailAddresses
{
    // RFC 5321 section 4.5.3.1.3 allows a path 256 characters, the two angle brackets around the address included.
    public const int MaxLength = 254;

    private const string Delimiters = "\"<>()[],;:\\";

    public static bool IsWellFormed([NotNullWhen(true)] string? address) =>
        address is { Length: > 0 and <= MaxLength }
        && !address.Any(character => char.IsWhiteSpace(character) || char.IsControl(character) || Delimiters.Contains(character, StringComparison.Ordinal))
        && MailAddress.TryCreate(address, out var parsed)
        && string.Equals(parsed.Address, address, StringComparison.Ordinal);
}
