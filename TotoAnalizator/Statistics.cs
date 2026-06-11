namespace TotoAnalizator;

public sealed class Statistics
{
    private readonly IEnumerable<Draw> _draws;

    public Statistics(IEnumerable<Draw> draws)
    {
        _draws = draws ?? throw new ArgumentNullException(nameof(draws));
    }

    public Dictionary<int, int> TopNumbers(int n)
    {
        if (n <= 0) n = 10;
        return _draws
            .SelectMany(d => d.Numbers)
            .GroupBy(num => num)
            .Select(g => new { Number = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Number)
            .Take(n)
            .ToDictionary(x => x.Number, x => x.Count);
    }

    public Dictionary<int, int> AllNumbersFrequency()
    {
        var freq = Enumerable.Range(1, 49).ToDictionary(i => i, _ => 0);
        var counted = _draws
            .SelectMany(d => d.Numbers)
            .GroupBy(x => x)
            .ToDictionary(g => g.Key, g => g.Count());
        foreach (var kv in counted)
            if (freq.ContainsKey(kv.Key)) freq[kv.Key] = kv.Value;
        return freq;
    }

    public IEnumerable<(int First, int Second, int Count)> HotPairs(int n)
    {
        if (n <= 0) n = 10;
        return _draws
            .SelectMany(d => GeneratePairs(d.Numbers))
            .GroupBy(p => p)
            .Select(g => new { Pair = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Pair.First)
            .ThenBy(x => x.Pair.Second)
            .Take(n)
            .Select(x => (x.Pair.First, x.Pair.Second, x.Count))
            .ToList();
    }

    private static IEnumerable<(int First, int Second)> GeneratePairs(int[] numbers)
    {
        var sorted = numbers.OrderBy(x => x).ToArray();
        for (int i = 0; i < sorted.Length; i++)
            for (int j = i + 1; j < sorted.Length; j++)
                yield return (sorted[i], sorted[j]);
    }

    public Dictionary<string, int> DecadeDistribution()
    {
        var ranges = new (string Label, int Lo, int Hi)[]
        {
            ("1-10", 1, 10),
            ("11-20", 11, 20),
            ("21-30", 21, 30),
            ("31-40", 31, 40),
            ("41-49", 41, 49),
        };

        var allNums = _draws.SelectMany(d => d.Numbers).ToList();
        return ranges.ToDictionary(
            r => r.Label,
            r => allNums.Count(n => n >= r.Lo && n <= r.Hi)
        );
    }

    public int TotalDraws() => _draws.Count();
}
