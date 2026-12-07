using ProofStack.Application.Repositories;

namespace ProofStack.AI;

/// <summary>Runs every registered language analyzer over the full file list. Each analyzer filters by
/// its own file extension, so a C# analyzer run against a Java repo (or vice versa) just returns
/// nothing. Lets <see cref="RepositoryAnalysisOrchestrator"/> keep taking a single analyzer.</summary>
public class CompositeStaticCodeAnalyzer(IEnumerable<IStaticCodeAnalyzer> analyzers) : IStaticCodeAnalyzer
{
    public IReadOnlyList<StaticFinding> Analyze(IReadOnlyList<FetchedRepositoryFile> files) =>
        analyzers.SelectMany(a => a.Analyze(files)).ToList();
}
