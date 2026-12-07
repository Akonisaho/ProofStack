using System.Text;
using System.Text.RegularExpressions;
using ProofStack.Application.Repositories;

namespace ProofStack.AI;

/// <summary>Deterministic Java evidence, the counterpart to <see cref="RoslynStaticCodeAnalyzer"/>.
/// One finding per (competency, file), first match wins, same restraint as the C# analyzer.
///
/// HONEST TRADE-OFF: there is no readily available Java AST parser for .NET, so this is regex /
/// line-pattern matching, not a syntax tree. To keep it from being fooled by text that merely
/// *looks* like code, comments and string literals are blanked out (length and newlines preserved,
/// so line numbers stay exact) before the code patterns run; only the raw-SQL check looks inside
/// string literals, on purpose. It will still miss exotic formatting and can't resolve types. It is
/// entirely offline and non-LLM, so (like the C# analyzer) it carries no prompt-injection risk.
///
/// Repository content is untrusted, so every regex has a match timeout: a hostile file can't hang the
/// worker with catastrophic backtracking. A file that times out keeps its language finding only.</summary>
public class JavaStaticCodeAnalyzer : IStaticCodeAnalyzer
{
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(2);
    private const RegexOptions Options = RegexOptions.Compiled | RegexOptions.CultureInvariant;

    // Text blocks, string literals, char literals, block comments, line comments (in that order so
    // "//" inside a string such as a URL is consumed as part of the string, not as a comment).
    private static readonly Regex Tokens = new(
        "\"\"\"[\\s\\S]*?\"\"\"|\"(?:\\\\.|[^\"\\\\\\r\\n])*\"|'(?:\\\\.|[^'\\\\\\r\\n])*'|/\\*[\\s\\S]*?\\*/|//[^\\r\\n]*",
        Options, MatchTimeout);

    private static readonly Regex TypeDeclaration = new(
        @"(?m)^[ \t]*(?:(?:public|protected|private|abstract|static|final|sealed|non-sealed|strictfp)\s+)*(?<kind>class|interface|enum|record)\s+(?<name>[A-Za-z_]\w*)",
        Options, MatchTimeout);

    private static readonly Regex DiAnnotation = new(@"@(?:Autowired|Inject|Service|Component|Repository)\b", Options, MatchTimeout);

    private static readonly Regex ApiAnnotation = new(
        @"@(?:RestController|RequestMapping|GetMapping|PostMapping|PutMapping|DeleteMapping|PatchMapping)\b", Options, MatchTimeout);

    private static readonly Regex TryBlock = new(@"\btry\s*(?:\([^{}]*\))?\s*\{", Options, MatchTimeout);

    private static readonly Regex TestAnnotation = new(@"@(?:Test|ParameterizedTest)\b", Options, MatchTimeout);

    private static readonly Regex TestMethodName = new(@"\bvoid\s+(?<name>[A-Za-z_]\w*)\s*\(", Options, MatchTimeout);

    // Runs against the string-preserving view: annotation / API-call forms first, then a SQL statement
    // sitting in a string literal.
    private static readonly Regex SqlEvidence = new(
        @"@Query\b|\b(?:createQuery|createNativeQuery|executeQuery|executeUpdate)\s*\(|\bStatement\s*\.\s*execute\w*"
        + "|\"\\s*(?:SELECT\\s[^\"]*?\\sFROM\\s|INSERT\\s+INTO\\s|UPDATE\\s+\\w+\\s+SET\\s|DELETE\\s+FROM\\s)",
        Options | RegexOptions.IgnoreCase, MatchTimeout);

    public IReadOnlyList<StaticFinding> Analyze(IReadOnlyList<FetchedRepositoryFile> files)
    {
        var findings = new List<StaticFinding>();

        foreach (var file in files.Where(f => f.Path.EndsWith(".java", StringComparison.OrdinalIgnoreCase)))
        {
            findings.Add(new StaticFinding("Java", "language", file.Path, null, "Contains Java source.", "File extension .java"));

            try
            {
                var original = file.Content;
                var codeOnly = Blank(original, blankStrings: true);
                var withStrings = Blank(original, blankStrings: false);

                findings.AddRange(AnalyzeOopEvidence(original, codeOnly, file.Path));
                findings.AddRange(AnalyzeDependencyInjectionEvidence(original, codeOnly, file.Path));
                findings.AddRange(AnalyzeApiEvidence(original, codeOnly, file.Path));
                findings.AddRange(AnalyzeErrorHandlingEvidence(original, codeOnly, file.Path));
                findings.AddRange(AnalyzeTestingEvidence(original, codeOnly, file.Path));
                findings.AddRange(AnalyzeSqlEvidence(original, withStrings, file.Path));
            }
            catch (RegexMatchTimeoutException)
            {
                // Pathological input: keep the language finding above, skip the rest of this file.
            }
        }

        return findings;
    }

    private static IEnumerable<StaticFinding> AnalyzeOopEvidence(string original, string code, string path)
    {
        var matches = TypeDeclaration.Matches(code);
        if (matches.Count == 0)
        {
            yield break;
        }

        var interfaceCount = matches.Count(m => m.Groups["kind"].Value == "interface");
        var classCount = matches.Count - interfaceCount; // class, enum and record all declare a class-like type.
        var first = matches[0];
        yield return new StaticFinding(
            "OOP", "type-declarations", path, LineOf(code, first.Index),
            $"Declares {classCount} class(es) and {interfaceCount} interface(s).",
            first.Groups["name"].Value);
    }

    private static IEnumerable<StaticFinding> AnalyzeDependencyInjectionEvidence(string original, string code, string path)
    {
        var match = DiAnnotation.Match(code);
        if (match.Success)
        {
            yield return new StaticFinding(
                "Dependency injection", "di-annotation", path, LineOf(code, match.Index),
                $"Uses the dependency-injection annotation {match.Value}.", EvidenceLine(original, match.Index));
        }
    }

    private static IEnumerable<StaticFinding> AnalyzeApiEvidence(string original, string code, string path)
    {
        var match = ApiAnnotation.Match(code);
        if (match.Success)
        {
            var line = LineOf(code, match.Index);
            var description = $"Defines a REST endpoint or controller via {match.Value}.";
            var evidence = EvidenceLine(original, match.Index);
            yield return new StaticFinding("API development", "rest-controller", path, line, description, evidence);
            yield return new StaticFinding("Spring Boot", "rest-controller", path, line, description, evidence);
        }
    }

    private static IEnumerable<StaticFinding> AnalyzeErrorHandlingEvidence(string original, string code, string path)
    {
        var match = TryBlock.Match(code);
        if (match.Success)
        {
            yield return new StaticFinding(
                "Error handling", "try-catch", path, LineOf(code, match.Index),
                "Uses a try/catch block.", EvidenceLine(original, match.Index));
        }
    }

    private static IEnumerable<StaticFinding> AnalyzeTestingEvidence(string original, string code, string path)
    {
        var match = TestAnnotation.Match(code);
        if (match.Success)
        {
            // The method name is the next "void name(" after the annotation (other annotations may sit in between).
            var name = TestMethodName.Match(code, match.Index + match.Length);
            var description = name.Success
                ? $"Defines test method '{name.Groups["name"].Value}'."
                : "Defines a JUnit test method.";
            yield return new StaticFinding(
                "Testing", "test-method", path, LineOf(code, match.Index),
                description, name.Success ? name.Groups["name"].Value : match.Value);
        }
    }

    private static IEnumerable<StaticFinding> AnalyzeSqlEvidence(string original, string codeWithStrings, string path)
    {
        var match = SqlEvidence.Match(codeWithStrings);
        if (match.Success)
        {
            yield return new StaticFinding(
                "SQL", "raw-sql-call", path, LineOf(codeWithStrings, match.Index),
                "Executes a raw SQL statement.", EvidenceLine(original, match.Index));
        }
    }

    /// <summary>Returns the source with comments (and optionally string/char literals) replaced by
    /// spaces. Length and every line break are preserved, so indices and line numbers still line up
    /// with the original file.</summary>
    private static string Blank(string source, bool blankStrings) =>
        Tokens.Replace(source, m =>
        {
            var isComment = m.Value.StartsWith("//", StringComparison.Ordinal) || m.Value.StartsWith("/*", StringComparison.Ordinal);
            if (!isComment && !blankStrings)
            {
                return m.Value;
            }

            var builder = new StringBuilder(m.Length);
            foreach (var c in m.Value)
            {
                builder.Append(c is '\n' or '\r' ? c : ' ');
            }

            return builder.ToString();
        });

    /// <summary>1-based line of an index, the equivalent of the C# analyzer's LineOf().</summary>
    private static string LineOf(string text, int index)
    {
        var line = 1;
        for (var i = 0; i < index && i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                line++;
            }
        }

        return line.ToString();
    }

    private static string EvidenceLine(string original, int index)
    {
        var start = original.LastIndexOf('\n', Math.Max(0, Math.Min(index, original.Length - 1))) + 1;
        var end = original.IndexOf('\n', index);
        if (end < 0)
        {
            end = original.Length;
        }

        var line = original[start..end].Trim();
        return line.Length > 200 ? line[..200] : line;
    }
}
