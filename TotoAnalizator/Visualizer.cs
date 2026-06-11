namespace TotoAnalizator;

public static class Visualizer
{
    public static void BarChart(
        string title,
        IEnumerable<KeyValuePair<int, int>> data,
        int maxBarWidth = 40)
    {
        Console.WriteLine();
        Console.WriteLine(title);
        Console.WriteLine(new string('-', title.Length));

        var list = data.ToList();
        if (list.Count == 0)
        {
            Console.WriteLine("(няма данни)");
            return;
        }

        int maxValue = list.Max(x => x.Value);
        if (maxValue <= 0) maxValue = 1;

        foreach (var kv in list)
        {
            int barLen = (int)Math.Round(kv.Value * (double)maxBarWidth / maxValue);
            if (barLen < 1 && kv.Value > 0) barLen = 1;
            Console.WriteLine($"  {kv.Key,3} | {new string('#', barLen).PadRight(maxBarWidth)} {kv.Value}");
        }
    }

    public static void BarChartPairs(
        string title,
        IEnumerable<(int A, int B, int Count)> pairs,
        int maxBarWidth = 40)
    {
        Console.WriteLine();
        Console.WriteLine(title);
        Console.WriteLine(new string('-', title.Length));

        var list = pairs.ToList();
        if (list.Count == 0)
        {
            Console.WriteLine("(няма данни)");
            return;
        }

        int maxValue = list.Max(x => x.Count);
        if (maxValue <= 0) maxValue = 1;

        foreach (var p in list)
        {
            int barLen = (int)Math.Round(p.Count * (double)maxBarWidth / maxValue);
            if (barLen < 1 && p.Count > 0) barLen = 1;
            string label = $"{p.A,2}+{p.B,-2}";
            Console.WriteLine($"  {label} | {new string('#', barLen).PadRight(maxBarWidth)} {p.Count}");
        }
    }

    public static void BarChartLabeled(
        string title,
        IEnumerable<KeyValuePair<string, int>> data,
        int maxBarWidth = 40)
    {
        Console.WriteLine();
        Console.WriteLine(title);
        Console.WriteLine(new string('-', title.Length));

        var list = data.ToList();
        if (list.Count == 0)
        {
            Console.WriteLine("(няма данни)");
            return;
        }

        int maxValue = list.Max(x => x.Value);
        if (maxValue <= 0) maxValue = 1;
        int labelWidth = list.Max(x => x.Key.Length);

        foreach (var kv in list)
        {
            int barLen = (int)Math.Round(kv.Value * (double)maxBarWidth / maxValue);
            if (barLen < 1 && kv.Value > 0) barLen = 1;
            Console.WriteLine($"  {kv.Key.PadLeft(labelWidth)} | {new string('#', barLen).PadRight(maxBarWidth)} {kv.Value}");
        }
    }

    public static void HeatMap(Dictionary<int, int> frequency)
    {
        Console.WriteLine();
        Console.WriteLine("Топлинна карта 7x7 (числата 1-49 по честота)");
        Console.WriteLine("---------------------------------------------");
        Console.WriteLine("Легенда: ");
        var defaultColor = Console.ForegroundColor;
        Console.ForegroundColor = ConsoleColor.Red;
        Console.Write("  горещи (горни 30%)  ");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write("неутрални (средни 40%)  ");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.Write("студени (долни 30%)");
        Console.ForegroundColor = defaultColor;
        Console.WriteLine();
        Console.WriteLine();

        var sortedFreq = Enumerable.Range(1, 49)
            .Select(i => frequency.TryGetValue(i, out var c) ? c : 0)
            .OrderBy(v => v)
            .ToArray();

        int coldIdx = (int)Math.Floor(49 * 0.30);
        int hotIdx = (int)Math.Floor(49 * 0.70);
        int coldThreshold = sortedFreq[coldIdx];
        int hotThreshold = sortedFreq[hotIdx];

        for (int row = 0; row < 7; row++)
        {
            for (int col = 0; col < 7; col++)
            {
                int num = row * 7 + col + 1;
                int freq = frequency.TryGetValue(num, out var c) ? c : 0;

                ConsoleColor color;
                if (freq >= hotThreshold) color = ConsoleColor.Red;
                else if (freq <= coldThreshold) color = ConsoleColor.Cyan;
                else color = ConsoleColor.Yellow;

                Console.ForegroundColor = color;
                Console.Write($" {num,2}({freq,3}) ");
            }
            Console.ForegroundColor = defaultColor;
            Console.WriteLine();
        }
        Console.ForegroundColor = defaultColor;
    }
}
