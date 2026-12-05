namespace ClearMeasure.Bootcamp.UnitTests.Fuzz;

/// <summary>
/// A tiny deterministic mutational fuzzer: given a seed corpus and a <see cref="Random"/>,
/// produces mutated strings by char flips, special-char inserts, deletes, chunk duplication,
/// truncation, and very-long repeats (up to <see cref="MaxInputLength"/> chars).
/// </summary>
public static class MutationFuzzer
{
    /// <summary>The maximum length (chars) of any mutated input this fuzzer produces.</summary>
    private const int MaxInputLength = 100_000;

    private static readonly char[] SpecialChars =
    [
        '"', ',', '\r', '\n', '\0', '\uFEFF', '\uD800', '\uD801', '/', '%', '.'
    ];

    /// <summary>
    /// Produces <paramref name="count"/> mutated strings by mutating random seeds from
    /// <paramref name="seeds"/> with <paramref name="rng"/>. Each output applies 1 to 3
    /// random mutations to a randomly chosen seed.
    /// </summary>
    public static IEnumerable<string> Mutate(string[] seeds, Random rng, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var result = seeds[rng.Next(seeds.Length)];
            for (var m = 0; m < 1 + rng.Next(3); m++)
            {
                result = ApplyMutation(result, rng);
            }

            yield return CapLength(result);
        }
    }

    /// <summary>Applies one random mutation operator to <paramref name="input"/> and returns the result.</summary>
    private static string ApplyMutation(string input, Random rng) =>
        string.IsNullOrEmpty(input) ? InsertSpecial(input, rng) : MutateNonEmpty(input, rng);

    /// <summary>Picks and applies one position-dependent mutation to a non-empty string.</summary>
    private static string MutateNonEmpty(string input, Random rng)
    {
        var op = rng.Next(5);
        return op switch
        {
            0 => FlipChar(input, rng),
            1 => InsertSpecial(input, rng),
            2 => DeleteChar(input, rng),
            3 => DuplicateChunk(input, rng),
            _ => rng.Next(2) == 0 ? Truncate(input, rng) : RepeatChunk(input, rng)
        };
    }

    /// <summary>Truncates <paramref name="input"/> to <see cref="MaxInputLength"/> chars.</summary>
    private static string CapLength(string input) =>
        input.Length <= MaxInputLength ? input : input[..MaxInputLength];

    /// <summary>Flips one random character by a small random delta.</summary>
    private static string FlipChar(string input, Random rng)
    {
        var pos = rng.Next(input.Length);
        var chars = input.ToCharArray();
        chars[pos] = (char)(chars[pos] + rng.Next(-32, 33));
        return new string(chars);
    }

    /// <summary>Inserts one random special character at a random position.</summary>
    private static string InsertSpecial(string input, Random rng)
    {
        var pos = rng.Next(input.Length + 1);
        return input.Insert(pos, SpecialChars[rng.Next(SpecialChars.Length)].ToString());
    }

    /// <summary>Deletes one random character.</summary>
    private static string DeleteChar(string input, Random rng)
    {
        var pos = rng.Next(input.Length);
        return input.Remove(pos, 1);
    }

    /// <summary>Duplicates a short random chunk at its own position (inserting it before itself).</summary>
    private static string DuplicateChunk(string input, Random rng)
    {
        var start = rng.Next(input.Length);
        var len = 1 + rng.Next(Math.Min(input.Length - start, 50));
        return input.Insert(start, input.Substring(start, len));
    }

    /// <summary>Truncates the input at a random position.</summary>
    private static string Truncate(string input, Random rng)
    {
        var pos = rng.Next(input.Length);
        return input[..pos];
    }

    /// <summary>Repeats a short chunk of the input many times to produce a very long string.</summary>
    private static string RepeatChunk(string input, Random rng)
    {
        var chunkLen = Math.Min(input.Length, 1 + rng.Next(20));
        var chunk = input[..chunkLen];
        var target = 10_000 + rng.Next(90_000);
        var repeated = string.Concat(Enumerable.Repeat(chunk, target / chunkLen + 1));
        return repeated[..Math.Min(target, MaxInputLength)];
    }
}
