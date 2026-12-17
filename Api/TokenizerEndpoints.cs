using MyConsoleApp.Tokenizer;

namespace MyConsoleApp.Api;

public record TokenizeRequest(string? Text);
public record DecodeRequest(List<int>? Ids);

public record TokenizerInfo(int VocabSize, int MergesLearned, List<string> FirstMerges);
public record TokenizeResponse(List<string> Tokens, List<int> Ids, int Characters, int Words, int TokenCount);
public record DecodeResponse(string Text);

/// <summary>HTTP endpoints for the BPE tokenizer.</summary>
public static class TokenizerEndpoints
{
    public static IEndpointRouteBuilder MapTokenizerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/tokenizer");

        // GET /api/tokenizer -> vocabulary size and the first merges learned
        group.MapGet("/", (SimpleBpeTokenizer tokenizer) =>
            new TokenizerInfo(
                tokenizer.VocabSize,
                tokenizer.Merges.Count,
                tokenizer.Merges.Take(10)
                    .Select(m => $"{SimpleBpeTokenizer.Show(m.Left)}+{SimpleBpeTokenizer.Show(m.Right)}")
                    .ToList()));

        // POST /api/tokenizer/tokenize { "text": "..." } -> tokens, ids and counts
        group.MapPost("/tokenize", (TokenizeRequest request, SimpleBpeTokenizer tokenizer) =>
        {
            if (string.IsNullOrWhiteSpace(request.Text))
                return Results.BadRequest(new { error = "Please provide some text." });

            string text = request.Text;
            List<int> ids = tokenizer.Encode(text);

            return Results.Ok(new TokenizeResponse(
                Tokens: ids.Select(tokenizer.TokenText).ToList(),
                Ids: ids,
                Characters: text.Length,
                Words: text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length,
                TokenCount: ids.Count));
        });

        // POST /api/tokenizer/decode { "ids": [1, 2, 3] } -> original text
        group.MapPost("/decode", (DecodeRequest request, SimpleBpeTokenizer tokenizer) =>
        {
            if (request.Ids is null || request.Ids.Count == 0)
                return Results.BadRequest(new { error = "Please provide some token ids." });

            var invalid = request.Ids.Where(id => id < 0 || id >= tokenizer.VocabSize).ToList();
            if (invalid.Count > 0)
                return Results.BadRequest(new { error = $"Unknown token ids: {string.Join(", ", invalid)}" });

            return Results.Ok(new DecodeResponse(tokenizer.Decode(request.Ids)));
        });

        return app;
    }
}
