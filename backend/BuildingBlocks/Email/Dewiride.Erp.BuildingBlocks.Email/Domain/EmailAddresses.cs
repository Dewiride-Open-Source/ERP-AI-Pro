using System.Diagnostics.CodeAnalysis;
using System.Net.Mail;

namespace Dewiride.Erp.BuildingBlocks.Email.Domain;

// One mailbox and its domain, as a person's sign-in name has them. MailAddress also reads a display name, a comment and quotes
// around an address, which a value meant as an address alone never holds.
internal static class EmailAddresses
{
    private const string Delimiters = "\"<>()[],;:\\";

    public static bool IsWellFormed([NotNullWhen(true)] string? address) =>
        address is { Length: > 0 and <= EmailRecipient.AddressMaxLength }
        && !address.Any(character => char.IsWhiteSpace(character) || char.IsControl(character) || Delimiters.Contains(character, StringComparison.Ordinal))
        && MailAddress.TryCreate(address, out var parsed)
        && string.Equals(parsed.Address, address, StringComparison.Ordinal);
}
