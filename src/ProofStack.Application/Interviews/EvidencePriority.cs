namespace ProofStack.Application.Interviews;

/// <summary>Which kinds of evidence make the most revealing interview question. A data-access or API
/// boundary says more about engineering judgement than "this file declares a class", so questions are
/// built from the highest-ranked finding rather than whichever happens to come first. Shared by the
/// prompt builder (which excerpts the top findings) and the offline interviewer.</summary>
public static class EvidencePriority
{
    public static int Rank(string findingType) => findingType switch
    {
        "raw-sql-call" => 6,
        "controller" or "rest-controller" => 5,
        "constructor-injection" or "di-annotation" => 4,
        "try-catch" => 3,
        "test-method" => 2,
        "type-declarations" => 1,
        _ => 0,
    };
}
