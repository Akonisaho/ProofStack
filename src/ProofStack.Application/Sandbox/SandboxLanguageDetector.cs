using ProofStack.Application.Repositories;

namespace ProofStack.Application.Sandbox;

/// <summary>Picks which sandbox image a submitted repository is built in (HP-039). Before this, every
/// repository went through the dotnet image, so a Java project was reported as a failed C# restore -
/// the wrong toolchain, not a statement about the candidate's code.</summary>
public static class SandboxLanguageDetector
{
    public static SandboxLanguage Detect(FetchedRepositoryContent content)
    {
        var java = content.Files.Count(f => f.Path.EndsWith(".java", StringComparison.OrdinalIgnoreCase));
        var csharp = content.Files.Count(f => f.Path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase));
        return java > csharp ? SandboxLanguage.Java : SandboxLanguage.CSharp;
    }
}
