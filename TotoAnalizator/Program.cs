using System.Text;
using TotoAnalizator;

Console.OutputEncoding = Encoding.UTF8;
try { Console.InputEncoding = Encoding.UTF8; } catch { }

Console.WriteLine("============================================");
Console.WriteLine("            ТОТО АНАЛИЗАТОР");
Console.WriteLine("============================================");
Console.WriteLine();
Console.WriteLine("Зареждане на всички тиражи от info.toto.bg ...");
Console.WriteLine("(това може да отнеме около 1-2 минути)");
Console.WriteLine();

var loader = new DataLoader();
IEnumerable<Draw> allDraws;
try
{
    allDraws = loader.LoadAll(msg => Console.Write(msg)).ToList();
}
catch (Exception ex)
{
    Console.WriteLine($"\nФатална грешка при зареждане: {ex.Message}");
    return 1;
}

Console.WriteLine();
Console.WriteLine($"Общо заредени тиражи: {allDraws.Count()}");
Console.WriteLine("Натиснете клавиш за да продължите...");
Console.ReadKey(true);

int? fromYear = null;
int? toYear = null;
IEnumerable<Draw>? filteredDraws = null;

while (true)
{
    Console.Clear();
    Console.WriteLine("============================================");
    Console.WriteLine("            ТОТО АНАЛИЗАТОР");
    Console.WriteLine("============================================");
    if (fromYear.HasValue && toYear.HasValue)
        Console.WriteLine($" Избран период: {fromYear} - {toYear} " +
                          $"({filteredDraws?.Count() ?? 0} тиража)");
    else
        Console.WriteLine(" Избран период: (няма)");
    Console.WriteLine("--------------------------------------------");
    Console.WriteLine(" [1]  Избери период (от година - до година)");
    Console.WriteLine(" [2]  Топ N най-чести числа  +  топлинна карта");
    Console.WriteLine(" [3]  Горещи двойки");
    Console.WriteLine(" [4]  Разпределение по десетици");
    Console.WriteLine();
    Console.WriteLine(" [0]  Изход");
    Console.WriteLine("============================================");
    Console.Write(" Избор: ");

    string? input = Console.ReadLine();
    switch (input?.Trim())
    {
        case "0":
            return 0;

        case "1":
            (fromYear, toYear) = AskPeriod(allDraws);
            if (fromYear.HasValue && toYear.HasValue)
            {
                filteredDraws = allDraws
                    .Where(d => d.Year >= fromYear.Value && d.Year <= toYear.Value)
                    .ToList();
            }
            PauseKey();
            break;

        case "2":
            if (!EnsurePeriod(filteredDraws)) { PauseKey(); break; }
            RunTopNumbers(filteredDraws!, fromYear!.Value, toYear!.Value);
            PauseKey();
            break;

        case "3":
            if (!EnsurePeriod(filteredDraws)) { PauseKey(); break; }
            RunHotPairs(filteredDraws!, fromYear!.Value, toYear!.Value);
            PauseKey();
            break;

        case "4":
            if (!EnsurePeriod(filteredDraws)) { PauseKey(); break; }
            RunDecades(filteredDraws!, fromYear!.Value, toYear!.Value);
            PauseKey();
            break;

        default:
            Console.WriteLine("Невалиден избор. Въведете число от менюто.");
            PauseKey();
            break;
    }
}


static (int?, int?) AskPeriod(IEnumerable<Draw> all)
{
    var (min, max) = DataLoader.YearRange();
    Console.WriteLine();
    Console.WriteLine($"Наличен период: {min} - {max}");
    Console.Write("Въведете начална година: ");
    if (!int.TryParse(Console.ReadLine(), out int from))
    {
        Console.WriteLine("Невалидна стойност!");
        return (null, null);
    }
    Console.Write("Въведете крайна година: ");
    if (!int.TryParse(Console.ReadLine(), out int to))
    {
        Console.WriteLine("Невалидна стойност!");
        return (null, null);
    }
    if (from > to) (from, to) = (to, from);
    if (from < min) from = min;
    if (to > max) to = max;

    int cnt = all.Count(d => d.Year >= from && d.Year <= to);
    Console.WriteLine($"OK. Избран период: {from} - {to} ({cnt} тиража).");
    return (from, to);
}

static bool EnsurePeriod(IEnumerable<Draw>? filtered)
{
    if (filtered == null)
    {
        Console.WriteLine();
        Console.WriteLine("Моля, първо изберете период от опция [1].");
        return false;
    }
    if (!filtered.Any())
    {
        Console.WriteLine();
        Console.WriteLine("Избраният период не съдържа тиражи.");
        return false;
    }
    return true;
}

static void PauseKey()
{
    Console.WriteLine();
    Console.WriteLine("Натиснете клавиш за да се върнете в менюто...");
    Console.ReadKey(true);
}

static int AskPositiveInt(string prompt, int defaultValue)
{
    Console.Write(prompt);
    string? s = Console.ReadLine();
    if (int.TryParse(s, out int v) && v > 0) return v;
    Console.WriteLine($"Използвам стойност по подразбиране: {defaultValue}");
    return defaultValue;
}

static void RunTopNumbers(IEnumerable<Draw> draws, int from, int to)
{
    Console.Clear();
    Console.WriteLine($">> Топ N най-чести числа за периода {from} - {to}.");
    Console.WriteLine("   Показва броя изтегляния за всяко число и");
    Console.WriteLine("   топлинна карта 7x7 на всички 49 числа.");
    Console.WriteLine();
    int n = AskPositiveInt("Въведете N (колко числа да покажа): ", 10);

    var stats = new Statistics(draws);
    var top = stats.TopNumbers(n);
    Visualizer.BarChart($"Топ {n} числа ({from}-{to}):", top);

    var allFreq = stats.AllNumbersFrequency();
    Visualizer.HeatMap(allFreq);
}

static void RunHotPairs(IEnumerable<Draw> draws, int from, int to)
{
    Console.Clear();
    Console.WriteLine($">> Горещи двойки за периода {from} - {to}.");
    Console.WriteLine("   Търсим двойки числа, които най-често се появяват");
    Console.WriteLine("   заедно в един тираж.");
    Console.WriteLine();
    int n = AskPositiveInt("Въведете N (колко двойки да покажа): ", 10);

    var stats = new Statistics(draws);
    var pairs = stats.HotPairs(n);
    Visualizer.BarChartPairs($"Топ {n} горещи двойки ({from}-{to}):", pairs);
}

static void RunDecades(IEnumerable<Draw> draws, int from, int to)
{
    Console.Clear();
    Console.WriteLine($">> Разпределение по десетици за периода {from} - {to}.");
    Console.WriteLine("   Групиране на всички изтеглени числа в 5 диапазона.");
    Console.WriteLine();

    var stats = new Statistics(draws);
    var dist = stats.DecadeDistribution();
    Visualizer.BarChartLabeled($"Разпределение по десетици ({from}-{to}):", dist);
}
