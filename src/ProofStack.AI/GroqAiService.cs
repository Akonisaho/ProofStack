using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ProofStack.Application.AI;

namespace ProofStack.AI;

/// <summary>Real LLM path over Groq's free, OpenAI-compatible chat completions API (used only when
/// Groq:ApiKey is configured — see Program.cs for which implementation gets registered). Same
/// JSON-only contract as AnthropicAiService: this class returns text, nothing else — there is no
/// tool-use surface here to misuse (docs/03 section 6 rule 4).</summary>
public class GroqAiService(HttpClient httpClient, string model) : IAIService
{
    public async Task<AiCompletion> CompleteJsonAsync(string systemPrompt, string untrustedUserContent, string promptVersion, CancellationToken cancellationToken = default)
    {
        var request = new GroqRequest(
            model,
            [new GroqMessage("system", systemPrompt), new GroqMessage("user", untrustedUserContent)],
            new GroqResponseFormat("json_object"));

        // Groq's free tier limits tokens per minute, so a second call right after a large one is
        // answered 429 with a Retry-After. Waiting that out (briefly, bounded) is far better than
        // dropping the candidate's interview.
        HttpResponseMessage response;
        var attempt = 0;
        while (true)
        {
            response = await httpClient.PostAsJsonAsync("openai/v1/chat/completions", request, JsonOptions, cancellationToken);
            if (response.StatusCode != System.Net.HttpStatusCode.TooManyRequests || ++attempt > MaxRateLimitRetries)
            {
                break;
            }

            var wait = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(10 * attempt);
            response.Dispose();
            await Task.Delay(Clamp(wait), cancellationToken);
        }

        using var _ = response;
        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<GroqResponse>(JsonOptions, cancellationToken)
            ?? throw new InvalidOperationException("Groq API returned an empty response.");

        var text = payload.Choices.FirstOrDefault()?.Message.Content
            ?? throw new InvalidOperationException("Groq API response contained no message content.");

        var inputHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(systemPrompt + untrustedUserContent)));
        return new AiCompletion(text, payload.Model, promptVersion, inputHash);
    }

    private const int MaxRateLimitRetries = 3;

    private static TimeSpan Clamp(TimeSpan wait) =>
        wait < TimeSpan.FromSeconds(1) ? TimeSpan.FromSeconds(1)
        : wait > TimeSpan.FromSeconds(30) ? TimeSpan.FromSeconds(30)
        : wait;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private record GroqRequest(string Model, GroqMessage[] Messages, [property: JsonPropertyName("response_format")] GroqResponseFormat ResponseFormat);

    private record GroqMessage(string Role, string Content);

    private record GroqResponseFormat(string Type);

    private record GroqResponse(string Model, List<GroqChoice> Choices);

    private record GroqChoice(GroqMessage Message);
}
