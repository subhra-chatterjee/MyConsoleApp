using Microsoft.ML.Tokenizers;

namespace MyConsoleApp.Api;

public record TokenizeRequest(string? Text);
public record DecodeRequest(List<int>? Ids);

public record TokenizerInfo(string Encoding);
public record TokenizeResponse(List<string> Tokens, List<int> Ids, int Characters, int Words, int TokenCount);
public record DecodeResponse(string Text);

/// <summary>HTTP endpoints for the GPT tokenizer.</summary>
public static class TokenizerEndpoints
{
    /// <summary>The encoding used by GPT-4o.</summary>
    public const string EncodingName = "o200k_base";

    public static IEndpointRouteBuilder MapTokenizerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/tokenizer");

        // GET /api/tokenizer -> which encoding is used
        group.MapGet("/", () => new TokenizerInfo(EncodingName));

        // POST /api/tokenizer/tokenize { "text": "..." } -> tokens, ids and counts
        group.MapPost("/tokenize", (TokenizeRequest request, TiktokenTokenizer tokenizer) =>
        {
            if (string.IsNullOrWhiteSpace(request.Text))
                return Results.BadRequest(new { error = "Please provide some text." });

            string text = request.Text;
            IReadOnlyList<int> ids = tokenizer.EncodeToIds(text);

            return Results.Ok(new TokenizeResponse(
                Tokens: ids.Select(id => tokenizer.Decode([id]) ?? "").ToList(),
                Ids: ids.ToList(),
                Characters: text.Length,
                Words: text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length,
                TokenCount: ids.Count));
        });

        // POST /api/tokenizer/decode { "ids": [1, 2, 3] } -> original text
        group.MapPost("/decode", (DecodeRequest request, TiktokenTokenizer tokenizer) =>
        {
            if (request.Ids is null || request.Ids.Count == 0)
                return Results.BadRequest(new { error = "Please provide some token ids." });

            var invalid = request.Ids.Where(id => string.IsNullOrEmpty(tokenizer.Decode([id]))).ToList();
            if (invalid.Count > 0)
                return Results.BadRequest(new { error = $"Unknown token ids: {string.Join(", ", invalid)}" });

            return Results.Ok(new DecodeResponse(tokenizer.Decode(request.Ids) ?? ""));
        });

        return app;
    }
}
