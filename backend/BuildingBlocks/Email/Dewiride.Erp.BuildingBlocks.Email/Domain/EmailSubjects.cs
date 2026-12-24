using System.Text.RegularExpressions;

namespace Dewiride.Erp.BuildingBlocks.Email.Domain;

// A subject is one line: a name or a title put into it may hold line breaks, which would end the header it is written to.
internal static partial class EmailSubjects
{
    private const char Ellipsis = '\u2026';

    public static string Normalise(string subject)
    {
        ArgumentNullException.ThrowIfNull(subject);

        var line = Breaks().Replace(subject, " ").Trim();
        if (line.Length <= EmailMessage.SubjectMaxLength)
        {
            return line;
        }

        var kept = EmailMessage.SubjectMaxLength - 1;
        if (char.IsHighSurrogate(line[kept - 1]))
        {
            kept--;
        }

        return $"{line[..kept].TrimEnd()}{Ellipsis}";
    }

    [GeneratedRegex(@"[\s\p{Cc}]+")]
    private static partial Regex Breaks();
}
