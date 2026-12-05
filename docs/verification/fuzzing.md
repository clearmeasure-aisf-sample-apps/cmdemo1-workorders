# Parser fuzzing

Deterministic mutational fuzzing of the three user-facing parsers in this repo. The goal is to prove that for
**any** input each parser either returns normally (a result, a parse error inside the result, or `null`) or throws
only the documented exception type — never `IndexOutOfRangeException`, `NullReferenceException`,
`InvalidOperationException`, `OutOfMemoryException`, `StackOverflowException`, and never a hang (> 2 s per input).

## Targets

| Target | Entry point | Input type |
|---|---|---|
| Bulk-import CSV | `WorkOrderBulkImportCsvParser.Parse(Stream, …)` | user-uploaded CSV bytes (UTF-8) |
| API path | `ApiPath.Parse(string?)` | every HTTP request path value |
| Build facts | `BuildFactsDocument.Parse(string?)` | JSON from `build-facts.json` |

## Contract

For every input the parser must:

1. Return normally, or
2. Throw only the exception type it already documents for bad input (e.g. `FormatException`, `ArgumentException`).

`IndexOutOfRangeException`, `NullReferenceException`, `InvalidOperationException`, `OutOfMemoryException`,
`StackOverflowException`, and any input taking longer than 2 s are contract violations and are reported as failures.

## How to run

```bash
# Default: 5000 iterations per target, seed 42
cd src && dotnet test UnitTests -c Release --filter "FullyQualifiedName~Fuzz"

# Override iterations and seed
FUZZ_ITERATIONS=50000 FUZZ_SEED=99 dotnet test UnitTests -c Release --filter "FullyQualifiedName~Fuzz"
```

The seed is printed to the console by `FuzzRunner.Run` as `fuzz: seed=<seed> iterations=<count>`.
To reproduce a specific failure, run with the same `FUZZ_SEED` and `FUZZ_ITERATIONS` values.

## Fuzzer

`MutationFuzzer` (in `src/UnitTests/Fuzz/`) produces mutated inputs by:

- flipping one random character by a small delta
- inserting a random special character (quote, comma, CR, LF, NUL, BOM, lone surrogate, `/`, `%`, `.`)
- deleting one random character
- duplicating a short random chunk at its own position
- truncating at a random position
- repeating a short chunk many times (up to 100 KB)

Each mutated input applies 1–3 random mutation operators to a randomly chosen seed. All inputs are capped at
100 000 characters.

## Bugs found

### 1. `BuildFactsDocument.Parse` threw on a lone surrogate in the JSON text

**Exception:** `System.ArgumentException` ("Cannot transcode invalid UTF-16 string to UTF-8 JSON text.") and, on the
CESU-8 bytes that transcode produces, `System.Text.Json.JsonReaderException` ("'0xEF' is an invalid start of a value").

**Minimal input:** the single character `\ud800` (a lone high surrogate), e.g. the C# string literal `"\ud800"`.

**Root cause:** `JsonNode.Parse(string)` converts the UTF-16 text to UTF-8 before reading. A lone surrogate has no
valid UTF-8 encoding, so the conversion (or the subsequent read of the resulting `0xEF` lead byte) throws. The original
code caught only `JsonException`; in .NET 10 `JsonException` does not derive from `ArgumentException`, so neither
`ArgumentException` nor `JsonReaderException` was caught and both escaped.

**Fix:** `BuildFactsDocument.Parse` now catches `JsonException` *and* `ArgumentException` and returns `null` (the
documented "not usable JSON" outcome) instead of throwing.

**Regression test:** `ParserFuzzTests.ShouldReturnNull_WhenBuildFactsJsonContainsLoneSurrogate` (cases `"\ud800"`,
`"\ud801"`, `"{}\ud800"`).

## Results

| Target | Iterations | Seed | Crashes found | Crashes fixed |
|---|---|---|---|---|
| `WorkOrderBulkImportCsvParser.Parse` | 50 000 | 42 | 0 | 0 |
| `ApiPath.Parse` | 50 000 | 42 | 0 | 0 |
| `BuildFactsDocument.Parse` | 50 000 | 42 | 1 (lone-surrogate) | 1 |
