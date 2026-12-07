using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ProofStack.Application.AI;
using ProofStack.Application.Interviews;

namespace ProofStack.AI;

/// <summary>Used whenever no real provider key is configured (local dev, CI, demo without network).
/// NOT a placeholder pretending to be real analysis — it is the real, documented fallback path
/// (docs/01 section 15 / docs/06 section 10: cached/demo result when the provider is unavailable),
/// deterministic from the same untrusted content every real analyzer gets, so prompt-injection and
/// verification logic are exercised identically whether or not a real LLM key exists. Handles both
/// shapes this codebase asks an LLM for: repository analysis (P08) and Nolwazi interview turns (P10).</summary>
public partial class FakeAiService : IAIService
{
    public Task<AiCompletion> CompleteJsonAsync(string systemPrompt, string untrustedUserContent, string promptVersion, CancellationToken cancellationToken = default)
    {
        var json = systemPrompt.Contains("repository analysis agent", StringComparison.Ordinal)
            ? BuildRepositoryAnalysisResponse(untrustedUserContent)
            : untrustedUserContent.Contains("Generate exactly ", StringComparison.Ordinal)
                ? BuildQuestionGenerationResponse(untrustedUserContent)
                : BuildTurnEvaluationResponse();

        var inputHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(systemPrompt + untrustedUserContent)));
        return Task.FromResult(new AiCompletion(json, "fake-heuristic-v1", promptVersion, inputHash));
    }

    private static string BuildRepositoryAnalysisResponse(string untrustedUserContent)
    {
        var fileBlocks = ParseFileBlocks(untrustedUserContent);
        var findings = new List<object>();
        var technologies = new HashSet<string>();

        foreach (var (path, content) in fileBlocks)
        {
            if (path.EndsWith(".md", StringComparison.OrdinalIgnoreCase) && content.Length > 20)
            {
                findings.Add(new
                {
                    competencyName = "Problem-solving",
                    findingType = "readme-context",
                    filePath = path,
                    lineReference = (string?)null,
                    description = "README describes the problem the project solves.",
                    evidence = "Non-trivial README present.",
                    confidence = "Low",
                });
                technologies.Add("Documentation");
            }
        }

        var payload = new { summary = $"Fake/demo analysis of {fileBlocks.Count} file(s). No real LLM configured.", technologiesDetected = technologies.ToList(), findings };
        return JsonSerializer.Serialize(payload);
    }

    /// <summary>Builds real, verifiable questions by citing the same evidence lines
    /// InterviewPromptBuilder embedded in the prompt ("- [Competency] type at path:lines — desc"), so
    /// SnippetReferenceVerifier passes them exactly as a real model's well-formed answer would.</summary>
    private static string BuildQuestionGenerationResponse(string untrustedUserContent)
    {
        // Only the evidence list: the excerpts that follow it are repository text and must never be
        // parsed as if they were evidence lines.
        var excerptStart = untrustedUserContent.IndexOf("--- CODE EXCERPT:", StringComparison.Ordinal);
        var evidenceSection = excerptStart < 0 ? untrustedUserContent : untrustedUserContent[..excerptStart];

        // Most revealing evidence first (EvidencePriority), then spread across *different kinds* of
        // evidence and different places in the code, so three questions cover three different things
        // rather than three spots with the same shape. One finding per (file, line): a controller is
        // reported twice (API development + ASP.NET Core) at the same line and must only be asked once.
        var ranked = EvidenceLinePattern().Matches(evidenceSection)
            .Select((m, index) => (Match: m, Index: index, Rank: EvidencePriority.Rank(m.Groups["type"].Value)))
            .Where(x => x.Rank > 0)
            .OrderByDescending(x => x.Rank)
            .ThenBy(x => x.Index)
            .Select(x => x.Match)
            .DistinctBy(m => (m.Groups["path"].Value, m.Groups["lines"].Value))
            .ToList();

        // Uses the same count the real prompt asks for. A Generate-exactly line can't be trusted to
        // carry it (repository text is untrusted), so it is not parsed.
        var wanted = InterviewPromptBuilder.QuestionCount;
        var chosen = ranked.GroupBy(m => m.Groups["type"].Value).Select(g => g.First()).Take(wanted).ToList();
        chosen.AddRange(ranked.Except(chosen).Take(wanted - chosen.Count));

        var questions = chosen
            .OrderByDescending(m => EvidencePriority.Rank(m.Groups["type"].Value))
            .Select(m =>
            {
                var path = m.Groups["path"].Value;
                var lines = m.Groups["lines"].Value;
                var (text, expectedPoints) = QuestionFor(m.Groups["type"].Value, path, lines);
                return (object)new
                {
                    competencyName = m.Groups["competency"].Value,
                    text,
                    snippetFilePath = path,
                    snippetLines = lines,
                    expectedPoints,
                    difficulty = 2,
                };
            })
            .ToList();

        return JsonSerializer.Serialize(new { questions });
    }

    /// <summary>One short, specific question per kind of evidence (20 words or fewer: it is read aloud).
    /// Deterministic and rule-based by design: it asks about the decision the evidence implies, using
    /// the real file and line, and never anything about the person.</summary>
    private static (string Text, string[] ExpectedPoints) QuestionFor(string findingType, string path, string lines) => findingType switch
    {
        "raw-sql-call" => (
            $"In {path} at line {lines} you run raw SQL. How do you keep user input out of that query?",
            ["parameterised queries", "injection risk", "why not the ORM here"]),
        "controller" or "rest-controller" => (
            $"{path} at line {lines} defines an API endpoint. What happens there when a request is invalid?",
            ["input validation", "status codes", "error responses"]),
        "constructor-injection" or "di-annotation" => (
            $"In {path} at line {lines} dependencies are injected. Why inject them instead of creating them directly?",
            ["testability", "loose coupling", "lifetime or scope"]),
        "try-catch" => (
            $"In {path} at line {lines} you catch an exception. What should the caller experience when that fails?",
            ["what is caught and why", "recovery or rethrow", "logging"]),
        "test-method" => (
            $"What behaviour does the test in {path} at line {lines} protect, and what would break it?",
            ["intent of the test", "what is asserted", "edge cases not covered"]),
        "type-declarations" => (
            $"In {path} at line {lines} you declare these types. Why did you split the responsibilities that way?",
            ["single responsibility", "relationships between types", "what would change if requirements grew"]),
        _ => (
            $"In {path} around line {lines}, what is the code doing, and why did you write it that way?",
            ["explains intent", "explains mechanics"]),
    };

    private static string BuildTurnEvaluationResponse() => JsonSerializer.Serialize(new
    {
        verdictSoFar = "Partial",
        coveredPoints = Array.Empty<string>(),
        missingPoints = Array.Empty<string>(),
        contradictions = Array.Empty<object>(),
        nextAction = "move_on",
        probeKind = (string?)null,
        nextUtterance = "Thanks for walking me through that — let's move on to the next question.",
        snippetFilePath = (string?)null,
        snippetLines = (string?)null,
    });

    private static List<(string Path, string Content)> ParseFileBlocks(string untrustedUserContent) => untrustedUserContent
        .Split("--- FILE: ", StringSplitOptions.RemoveEmptyEntries)
        .Skip(1)
        .Select(block => block.Split(" ---", 2))
        .Where(parts => parts.Length == 2)
        .Select(parts => (Path: parts[0].Trim(), Content: parts[1]))
        .ToList();

    [GeneratedRegex(@"- \[(?<competency>[^\]]+)\] (?<type>\S+) at (?<path>\S+):(?<lines>\S+) —")]
    private static partial Regex EvidenceLinePattern();
}
