namespace Dewiride.Erp.Modules.Clients.Core.Shared.Domain;

internal static class EnteredText
{
    public static string? Trimmed(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    // Text pasted from a letterhead, a certificate or an email can hold line breaks, tabs and runs of spaces, which print as
    // one space.
    public static string? OneLine(string? text)
    {
        var words = new string([.. (text ?? string.Empty).Select(character => char.IsWhiteSpace(character) || char.IsControl(character) ? ' ' : character)])
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return words.Length == 0 ? null : string.Join(' ', words);
    }
}
