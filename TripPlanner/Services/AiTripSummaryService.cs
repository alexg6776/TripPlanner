using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TripPlanner.Models;

namespace TripPlanner.Services
{
    public class AiTripSummaryService(
        HttpClient httpClient,
        ITripSummaryPromptBuilder promptBuilder,
        IOptions<AiSummaryOptions> optionsAccessor,
        ILogger<AiTripSummaryService> logger) : IAiTripSummaryService
    {
        private const string DefaultOpenAiEndpoint = "https://api.openai.com/v1/chat/completions";
        private const string PlaceholderApiKey = "REPLACE_WITH_YOUR_AI_API_KEY";
        private const string NoActivityMessage = "Nu există actualizări recente pentru această călătorie.";

        public async Task<AiSummaryResult> GenerateSummaryAsync(Trip trip, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(trip);

            var prompt = promptBuilder.BuildPrompt(trip);
            if (!prompt.HasActivities)
            {
                return AiSummaryResult.NoActivity(NoActivityMessage);
            }

            var options = optionsAccessor.Value;
            if (string.IsNullOrWhiteSpace(options.ApiKey)
                || string.Equals(options.ApiKey.Trim(), PlaceholderApiKey, StringComparison.Ordinal))
            {
                logger.LogWarning("AI summary requested for trip {TripId}, but AiSummary:ApiKey is not configured.", trip.Id);
                return AiSummaryResult.Failure("Cheia API pentru serviciul AI nu este configurată. Configurează AiSummary:ApiKey folosind user-secrets.");
            }

            var timeoutSeconds = Math.Clamp(options.TimeoutSeconds, 5, 120);
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

            try
            {
                using var request = CreateHttpRequest(options, prompt);
                using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token);
                var responseBody = await response.Content.ReadAsStringAsync(timeoutCts.Token);

                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning(
                        "AI provider '{Provider}' returned HTTP {StatusCode} for trip {TripId}: {ResponseSnippet}",
                        options.Provider,
                        (int)response.StatusCode,
                        trip.Id,
                        Truncate(responseBody, 300));

                    return AiSummaryResult.Failure(MapHttpErrorMessage(response.StatusCode));
                }

                var summaryText = ExtractContent(options.Provider, responseBody);
                if (string.IsNullOrWhiteSpace(summaryText))
                {
                    logger.LogWarning("AI provider '{Provider}' returned an empty summary for trip {TripId}.", options.Provider, trip.Id);
                    return AiSummaryResult.Failure("Serviciul AI a returnat un răspuns gol. Te rugăm să încerci din nou.");
                }

                return AiSummaryResult.Success(summaryText.Trim());
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning("AI summary request timed out after {TimeoutSeconds}s for trip {TripId}.", timeoutSeconds, trip.Id);
                return AiSummaryResult.Failure("Cererea către serviciul AI a expirat (timeout). Te rugăm să încerci din nou.");
            }
            catch (HttpRequestException ex)
            {
                logger.LogError(ex, "Network error while calling AI provider '{Provider}' for trip {TripId}.", options.Provider, trip.Id);
                return AiSummaryResult.Failure("Nu s-a putut contacta serviciul AI. Verifică conexiunea la internet și încearcă din nou.");
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Failed to parse JSON response from AI provider '{Provider}' for trip {TripId}.", options.Provider, trip.Id);
                return AiSummaryResult.Failure("Răspunsul primit de la serviciul AI nu a putut fi procesat.");
            }
        }

        private static HttpRequestMessage CreateHttpRequest(AiSummaryOptions options, TripSummaryPrompt prompt)
        {
            var isGemini = string.Equals(options.Provider, "Gemini", StringComparison.OrdinalIgnoreCase);

            if (isGemini)
            {
                var model = string.IsNullOrWhiteSpace(options.Model) ? "gemini-2.0-flash" : options.Model.Trim();
                var endpoint = string.IsNullOrWhiteSpace(options.Endpoint)
                    ? $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent"
                    : options.Endpoint.Trim();

                var geminiPayload = new
                {
                    systemInstruction = new
                    {
                        parts = new[] { new { text = prompt.SystemPrompt } }
                    },
                    contents = new[]
                    {
                        new
                        {
                            role = "user",
                            parts = new[] { new { text = prompt.UserPrompt } }
                        }
                    },
                    generationConfig = new
                    {
                        temperature = options.Temperature,
                        maxOutputTokens = options.MaxTokens
                    }
                };

                var geminiRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
                {
                    Content = new StringContent(JsonSerializer.Serialize(geminiPayload), Encoding.UTF8, "application/json")
                };
                geminiRequest.Headers.Add("x-goog-api-key", options.ApiKey.Trim());
                return geminiRequest;
            }

            var openAiModel = string.IsNullOrWhiteSpace(options.Model) ? "gpt-4o-mini" : options.Model.Trim();
            var openAiEndpoint = string.IsNullOrWhiteSpace(options.Endpoint)
                ? DefaultOpenAiEndpoint
                : options.Endpoint.Trim();

            var openAiPayload = new
            {
                model = openAiModel,
                temperature = options.Temperature,
                max_tokens = options.MaxTokens,
                messages = new object[]
                {
                    new { role = "system", content = prompt.SystemPrompt },
                    new { role = "user", content = prompt.UserPrompt }
                }
            };

            var openAiRequest = new HttpRequestMessage(HttpMethod.Post, openAiEndpoint)
            {
                Content = new StringContent(JsonSerializer.Serialize(openAiPayload), Encoding.UTF8, "application/json")
            };
            openAiRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey.Trim());
            return openAiRequest;
        }

        private static string? ExtractContent(string provider, string responseBody)
        {
            using var document = JsonDocument.Parse(responseBody);
            var root = document.RootElement;

            if (string.Equals(provider, "Gemini", StringComparison.OrdinalIgnoreCase))
            {
                if (root.TryGetProperty("candidates", out var candidates)
                    && candidates.ValueKind == JsonValueKind.Array
                    && candidates.GetArrayLength() > 0)
                {
                    var firstCandidate = candidates[0];
                    if (firstCandidate.TryGetProperty("content", out var content)
                        && content.TryGetProperty("parts", out var parts)
                        && parts.ValueKind == JsonValueKind.Array)
                    {
                        var sb = new StringBuilder();
                        foreach (var part in parts.EnumerateArray())
                        {
                            if (part.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
                            {
                                sb.Append(text.GetString());
                            }
                        }

                        return sb.ToString();
                    }
                }

                return null;
            }

            if (root.TryGetProperty("choices", out var choices)
                && choices.ValueKind == JsonValueKind.Array
                && choices.GetArrayLength() > 0)
            {
                var firstChoice = choices[0];
                if (firstChoice.TryGetProperty("message", out var message)
                    && message.TryGetProperty("content", out var content)
                    && content.ValueKind == JsonValueKind.String)
                {
                    return content.GetString();
                }
            }

            return null;
        }

        private static string MapHttpErrorMessage(HttpStatusCode statusCode)
        {
            return statusCode switch
            {
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                    "Autentificarea către serviciul AI a eșuat. Verifică cheia API configurată în user-secrets.",
                HttpStatusCode.TooManyRequests =>
                    "Limita de cereri pentru serviciul AI a fost depășită. Încearcă din nou peste câteva momente.",
                >= HttpStatusCode.InternalServerError =>
                    "Serviciul AI este temporar indisponibil. Te rugăm să încerci din nou mai târziu.",
                _ =>
                    $"Serviciul AI a returnat o eroare neașteptată ({(int)statusCode}). Te rugăm să încerci din nou."
            };
        }

        private static string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
            {
                return value;
            }

            return value[..maxLength] + "...";
        }
    }
}
