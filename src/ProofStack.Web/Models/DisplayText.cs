using System.Text.RegularExpressions;

namespace ProofStack.Web.Models;

/// <summary>Turns an enum name such as EvidenceSubmitted into "Evidence submitted" for display.</summary>
public static partial class DisplayText
{
    public static string Spaced(object? value)
    {
        var text = value?.ToString();
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var spaced = WordBoundary().Replace(text, " ").ToLowerInvariant();
        return char.ToUpperInvariant(spaced[0]) + spaced[1..];
    }

    [GeneratedRegex("(?<=[a-z])(?=[A-Z])")]
    private static partial Regex WordBoundary();
}
