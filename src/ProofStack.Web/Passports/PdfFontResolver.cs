using PdfSharp.Fonts;

namespace ProofStack.Web.Controllers;

/// <summary>PDFsharp's core build has no built-in font lookup outside Windows, so on Linux (the Docker image
/// and CI) asking for "Arial" crashed. This resolver maps the one family the exporters use onto a real font
/// file found on the host: Arial on Windows and macOS, Liberation Sans (metric-compatible with Arial) or
/// DejaVu Sans on Linux. If none is installed it fails with a message that says what to install.</summary>
internal sealed class PdfFontResolver : IFontResolver
{
    private static readonly object Gate = new();
    private static bool registered;

    private static readonly string[] Regular =
    [
        @"C:\Windows\Fonts\arial.ttf",
        "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
        "/usr/share/fonts/liberation-sans/LiberationSans-Regular.ttf",
        "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
        "/Library/Fonts/Arial.ttf",
        "/System/Library/Fonts/Supplemental/Arial.ttf",
    ];

    private static readonly string[] Bold =
    [
        @"C:\Windows\Fonts\arialbd.ttf",
        "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
        "/usr/share/fonts/liberation-sans/LiberationSans-Bold.ttf",
        "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
        "/Library/Fonts/Arial Bold.ttf",
        "/System/Library/Fonts/Supplemental/Arial Bold.ttf",
    ];

    private const string RegularFace = "ProofStack-Regular";
    private const string BoldFace = "ProofStack-Bold";

    /// <summary>Registers the resolver once for the process. Safe to call before every export.</summary>
    public static void EnsureRegistered()
    {
        if (registered)
        {
            return;
        }

        lock (Gate)
        {
            if (registered)
            {
                return;
            }

            GlobalFontSettings.FontResolver = new PdfFontResolver();
            registered = true;
        }
    }

    public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
        new(isBold ? BoldFace : RegularFace);

    public byte[]? GetFont(string faceName)
    {
        var candidates = faceName == BoldFace ? Bold : Regular;
        foreach (var path in candidates)
        {
            if (File.Exists(path))
            {
                return File.ReadAllBytes(path);
            }
        }

        throw new InvalidOperationException(
            "No usable font was found to render the PDF. Install Liberation Sans (Debian/Ubuntu: apt-get install fonts-liberation) or DejaVu Sans.");
    }
}
