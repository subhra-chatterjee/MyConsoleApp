namespace MyConsoleApp.Tokenizer;

/// <summary>Built-in training text, used when no corpus.txt file is present.</summary>
public static class DefaultCorpus
{
    public const string Text = """
        Tokenization is the process of splitting text into tokens.
        A token can be a word, part of a word, or a single character.
        Large language models read tokens, not words. Tokens are counted
        to measure prompt size and cost. The tokenizer learns which pieces
        of text appear together most often and merges them into new tokens.
        Developers working in .NET can build a tokenizer in C# easily.
        Counting tokens helps developers keep prompts within the token limit.
        """;

    /// <summary>
    /// Returns corpus.txt if it exists next to the project (more training text =
    /// smarter, smaller token counts), otherwise the built-in text.
    /// </summary>
    public static string Load(string path = "corpus.txt")
    {
        if (!File.Exists(path)) return Text;

        Console.WriteLine($"Training on {path} ...");
        return File.ReadAllText(path);
    }
}
