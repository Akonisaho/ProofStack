using ProofStack.AI;
using ProofStack.Application.Repositories;
using Xunit;

namespace ProofStack.AI.Tests;

public class JavaStaticCodeAnalyzerTests
{
    private readonly JavaStaticCodeAnalyzer _analyzer = new();

    private IReadOnlyList<StaticFinding> Run(string content, string path = "src/Sample.java") =>
        _analyzer.Analyze([new FetchedRepositoryFile(path, content)]);

    [Fact]
    public void Any_java_file_produces_a_java_language_finding()
    {
        var findings = Run("class A { }");

        Assert.Contains(findings, f => f.CompetencyName == "Java" && f.FindingType == "language");
    }

    [Fact]
    public void Non_java_files_are_not_analyzed()
    {
        Assert.Empty(_analyzer.Analyze([new FetchedRepositoryFile("Program.cs", "class Program { }")]));
        Assert.Empty(_analyzer.Analyze([new FetchedRepositoryFile("README.md", "# Hello")]));
    }

    [Fact]
    public void Detects_oop_evidence_with_counts_and_a_one_based_line()
    {
        var content = "package demo;\n\npublic interface Shape { }\n\npublic class Circle implements Shape { }\n";

        var oop = Assert.Single(Run(content), f => f.CompetencyName == "OOP");

        Assert.Equal("type-declarations", oop.FindingType);
        Assert.Equal("3", oop.LineReference);
        Assert.Equal("Shape", oop.Evidence);
        Assert.Contains("1 class(es) and 1 interface(s)", oop.Description);
    }

    [Fact]
    public void Detects_dependency_injection_annotations()
    {
        var content = "@Service\npublic class OrderService {\n    @Autowired\n    private OrderRepo repo;\n}\n";

        var di = Assert.Single(Run(content), f => f.CompetencyName == "Dependency injection");

        Assert.Equal("di-annotation", di.FindingType);
        Assert.Equal("1", di.LineReference);
    }

    [Fact]
    public void A_rest_controller_yields_both_api_development_and_spring_boot()
    {
        var content = "@RestController\n@RequestMapping(\"/orders\")\npublic class OrderController {\n}\n";

        var findings = Run(content);

        Assert.Single(findings, f => f.CompetencyName == "API development");
        Assert.Single(findings, f => f.CompetencyName == "Spring Boot");
    }

    [Fact]
    public void Detects_try_catch()
    {
        var content = "class A {\n  void f() {\n    try {\n      g();\n    } catch (Exception e) { }\n  }\n}\n";

        var eh = Assert.Single(Run(content), f => f.CompetencyName == "Error handling");

        Assert.Equal("3", eh.LineReference);
    }

    [Fact]
    public void Detects_try_with_resources()
    {
        var content = "class A {\n  void f() {\n    try (var in = open()) {\n    }\n  }\n}\n";

        Assert.Contains(Run(content), f => f.CompetencyName == "Error handling");
    }

    [Fact]
    public void Detects_junit_test_methods_and_names_the_method()
    {
        var content = "class OrderTest {\n  @Test\n  @DisplayName(\"adds\")\n  void addsItems() { }\n}\n";

        var testing = Assert.Single(Run(content), f => f.CompetencyName == "Testing");

        Assert.Equal("test-method", testing.FindingType);
        Assert.Equal("2", testing.LineReference);
        Assert.Equal("addsItems", testing.Evidence);
    }

    [Theory]
    [InlineData("@Query(\"select o from Order o\")\nList<Order> find();")]
    [InlineData("var rs = stmt.executeQuery(sql);")]
    [InlineData("em.createQuery(jpql);")]
    [InlineData("String q = \"SELECT id, name FROM users WHERE id = ?\";")]
    [InlineData("String q = \"DELETE FROM users WHERE id = ?\";")]
    public void Detects_raw_sql(string content)
    {
        var sql = Assert.Single(Run("class A {\n" + content + "\n}\n"), f => f.CompetencyName == "SQL");

        Assert.Equal("raw-sql-call", sql.FindingType);
        Assert.Equal("2", sql.LineReference);
    }

    [Fact]
    public void Emits_one_finding_per_competency_per_file_not_one_per_occurrence()
    {
        var content = "class A {\n @Test void a() {}\n @Test void b() {}\n @Test void c() {}\n}\n";

        Assert.Single(Run(content), f => f.CompetencyName == "Testing");
    }

    [Fact]
    public void Code_that_only_appears_in_comments_or_strings_is_not_evidence()
    {
        var content =
            "class A {\n" +
            "  // @Test void fake() {}\n" +
            "  /* try { } catch (Exception e) { } */\n" +
            "  String s = \"@RestController try { } @Autowired\";\n" +
            "}\n";

        var findings = Run(content);

        Assert.DoesNotContain(findings, f => f.CompetencyName is "Testing" or "Error handling" or "API development" or "Dependency injection");
    }

    [Fact]
    public void A_url_in_a_string_does_not_swallow_following_code_as_a_comment()
    {
        var content = "class A {\n  String u = \"http://example.com\"; @Test void realTest() { }\n}\n";

        Assert.Contains(Run(content), f => f.CompetencyName == "Testing");
    }

    [Fact]
    public void Line_numbers_survive_multiline_block_comments()
    {
        var content = "/* line1\n line2\n line3 */\nclass A {\n  @Test void t() {}\n}\n";

        Assert.Equal("5", Run(content).Single(f => f.CompetencyName == "Testing").LineReference);
    }

    [Fact]
    public void Composite_runs_every_analyzer_and_keeps_both_languages_findings()
    {
        var composite = new CompositeStaticCodeAnalyzer([new RoslynStaticCodeAnalyzer(), new JavaStaticCodeAnalyzer()]);
        var files = new[]
        {
            new FetchedRepositoryFile("a/Program.cs", "class Program { }"),
            new FetchedRepositoryFile("b/Main.java", "class Main { }"),
        };

        var findings = composite.Analyze(files);

        Assert.Contains(findings, f => f.CompetencyName == "C#" && f.FilePath == "a/Program.cs");
        Assert.Contains(findings, f => f.CompetencyName == "Java" && f.FilePath == "b/Main.java");
        Assert.DoesNotContain(findings, f => f.CompetencyName == "Java" && f.FilePath == "a/Program.cs");
    }

    [Fact]
    public void Java_files_are_selected_for_fetching()
    {
        var selected = RepositoryContentSelector.Select([new GitHubTreeEntry("src/main/java/App.java", "blob", 100)]);

        Assert.Single(selected);
    }
}
