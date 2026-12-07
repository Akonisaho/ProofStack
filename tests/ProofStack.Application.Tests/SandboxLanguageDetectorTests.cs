using ProofStack.Application.Repositories;
using ProofStack.Application.Sandbox;
using Xunit;

namespace ProofStack.Application.Tests;

public class SandboxLanguageDetectorTests
{
    private static FetchedRepositoryContent Repo(params string[] paths) =>
        new("sha", paths.Select(p => new FetchedRepositoryFile(p, "")).ToList());

    [Fact]
    public void A_java_repository_is_built_in_the_java_sandbox() =>
        Assert.Equal(SandboxLanguage.Java, SandboxLanguageDetector.Detect(Repo("src/A.java", "src/B.java", "README.md")));

    [Fact]
    public void A_csharp_repository_is_built_in_the_dotnet_sandbox() =>
        Assert.Equal(SandboxLanguage.CSharp, SandboxLanguageDetector.Detect(Repo("src/A.cs", "src/B.cs", "src/C.java")));

    [Fact]
    public void An_empty_or_unrecognised_repository_defaults_to_dotnet() =>
        Assert.Equal(SandboxLanguage.CSharp, SandboxLanguageDetector.Detect(Repo("README.md")));
}
