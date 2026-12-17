using System.Text;
using System.Text.RegularExpressions;

namespace MyConsoleApp.Tokenizer;

public sealed class SimpleBpeTokenizer
{
    // Step A: pre-tokenizer. Splits text into word-like chunks
    // (a leading space stays attached to the word, like GPT tokenizers do).
    private static readonly Regex PreTokenizer = new(
        @"'s|'t|'re|'ve|'m|'ll|'d| ?\p{L}+| ?\p{N}+| ?[^\s\p{L}\p{N}]+|\s+(?!\S)|\s+",
        RegexOptions.Compiled);

    // Each token is stored as a "byte string": one char per byte (0-255).
    // Latin1 maps bytes <-> chars 1:1, so any text (Hindi, Bengali, emoji) is supported.
    private static readonly Encoding Latin1 = Encoding.Latin1;

    private readonly Dictionary<string, int> _tokenToId = new();
    private readonly List<string> _idToToken = new();
    private readonly Dictionary<(string, string), int> _mergeRank = new();

    public List<(string Left, string Right)> Merges { get; } = new();
    public int VocabSize => _idToToken.Count;

    public SimpleBpeTokenizer()
    {
        // Base vocabulary: all 256 single bytes -> IDs 0..255
        for (int b = 0; b < 256; b++) AddToken(((char)b).ToString());
    }

    // ---------------- Training ----------------
    public void Train(string corpus, int vocabSize)
    {
        // Count how often each pre-token (word chunk) appears
        var wordFreq = new Dictionary<string, int>();
        foreach (Match m in PreTokenizer.Matches(corpus))
        {
            string key = ToByteString(m.Value);
            wordFreq[key] = wordFreq.GetValueOrDefault(key) + 1;
        }

        // Each word starts as a list of single-byte symbols
        var words = wordFreq.Select(kv => (Symbols: kv.Key.Select(c => c.ToString()).ToList(), Freq: kv.Value))
                            .ToList();

        while (VocabSize < vocabSize)
        {
            // Step B: count all adjacent pairs
            var pairCounts = new Dictionary<(string, string), int>();
            foreach (var (symbols, freq) in words)
                for (int i = 0; i < symbols.Count - 1; i++)
                {
                    var pair = (symbols[i], symbols[i + 1]);
                    pairCounts[pair] = pairCounts.GetValueOrDefault(pair) + freq;
                }

            if (pairCounts.Count == 0) break;

            // Step C: pick the most frequent pair (ties broken alphabetically, so results are repeatable)
            var best = pairCounts
                .OrderByDescending(p => p.Value)
                .ThenBy(p => p.Key.Item1, StringComparer.Ordinal)
                .ThenBy(p => p.Key.Item2, StringComparer.Ordinal)
                .First();

            if (best.Value < 2) break; // nothing worth merging anymore

            // Step D: create a new token from the pair and remember the merge rule
            var (left, right) = best.Key;
            _mergeRank[(left, right)] = Merges.Count;
            Merges.Add((left, right));
            AddToken(left + right);

            // Step E: apply that merge to every word
            foreach (var (symbols, _) in words) MergePair(symbols, left, right);
        }
    }

    // ---------------- Encoding (sentence -> tokens) ----------------
    public List<int> Encode(string text)
    {
        var ids = new List<int>();

        foreach (Match m in PreTokenizer.Matches(text))
        {
            var symbols = ToByteString(m.Value).Select(c => c.ToString()).ToList();

            // Apply learned merges, earliest-learned first, until none apply
            while (symbols.Count > 1)
            {
                (string, string)? bestPair = null;
                int bestRank = int.MaxValue;

                for (int i = 0; i < symbols.Count - 1; i++)
                    if (_mergeRank.TryGetValue((symbols[i], symbols[i + 1]), out int rank) && rank < bestRank)
                    {
                        bestRank = rank;
                        bestPair = (symbols[i], symbols[i + 1]);
                    }

                if (bestPair is null) break;
                MergePair(symbols, bestPair.Value.Item1, bestPair.Value.Item2);
            }

            ids.AddRange(symbols.Select(s => _tokenToId[s]));
        }

        return ids;
    }

    public int CountTokens(string text) => Encode(text).Count;

    // ---------------- Decoding (tokens -> sentence) ----------------
    public string Decode(IEnumerable<int> ids)
    {
        string byteString = string.Concat(ids.Select(id => _idToToken[id]));
        return Encoding.UTF8.GetString(Latin1.GetBytes(byteString));
    }

    public string TokenText(int id) => Show(_idToToken[id]);

    // ---------------- Helpers ----------------
    public static string Show(string byteToken) =>
        Encoding.UTF8.GetString(Latin1.GetBytes(byteToken)); // a partial emoji byte shows as '?'

    private static string ToByteString(string text) =>
        Latin1.GetString(Encoding.UTF8.GetBytes(text));

    private void AddToken(string token)
    {
        if (_tokenToId.ContainsKey(token)) return;
        _tokenToId[token] = _idToToken.Count;
        _idToToken.Add(token);
    }

    private static void MergePair(List<string> symbols, string left, string right)
    {
        for (int i = 0; i < symbols.Count - 1; i++)
            if (symbols[i] == left && symbols[i + 1] == right)
            {
                symbols[i] = left + right;
                symbols.RemoveAt(i + 1);
            }
    }
}