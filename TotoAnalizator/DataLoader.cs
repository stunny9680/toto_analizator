using System.IO.Compression;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace TotoAnalizator;

public sealed class DataLoader
{
    private static readonly (int Year, string Url)[] FileIndex = BuildIndex();

    private static (int Year, string Url)[] BuildIndex()
    {
        var list = new List<(int, string)>();
        const string basePath = "https://info.toto.bg/content/files/stats-tiraji/";

        for (int y = 1958; y <= 1999; y++)
        {
            string suffix = (y % 100).ToString("D2");
            list.Add((y, $"{basePath}649_{suffix}.txt"));
        }
        for (int y = 2000; y <= 2004; y++)
        {
            string suffix = (y % 100).ToString("D2");
            list.Add((y, $"{basePath}649_{suffix}.txt"));
        }
        for (int y = 2005; y <= 2016; y++)
            list.Add((y, $"{basePath}649_{y}.txt"));

        list.Add((2017, "https://info.toto.bg/content/files/2018/01/26/2a0952991d371ca5575a4d79e5c5e5d5.txt"));
        list.Add((2018, "https://info.toto.bg/content/files/2019/02/16/be9d1b15257f53cd749db1e501b01180.txt"));
        list.Add((2019, "https://info.toto.bg/content/files/2020/01/04/149bdb98aa8426faf31b8b57fde4c5eb.txt"));
        list.Add((2020, "https://info.toto.bg/content/files/2021/01/09/8241c0de420163c1fcfd616689d1fa33.txt"));
        list.Add((2021, "https://info.toto.bg/content/files/2022/01/02/b72d0cbe449bcc17ec8ecb19ee82233a.docx"));
        list.Add((2022, "https://info.toto.bg/content/files/2023/01/11/5f8be78ee5e2ceb7839cefe22b7d2f1b.docx"));
        list.Add((2023, "https://info.toto.bg/content/files/2024/01/08/c6283cfbdeb917bb3ba894cc38b24728.docx"));

        return list.ToArray();
    }

    private readonly HttpClient _http;
    private readonly string _cacheDir;

    public DataLoader()
    {
        _http = new HttpClient();
        _http.Timeout = TimeSpan.FromSeconds(30);
        _http.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
            "(KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        _http.DefaultRequestHeaders.AcceptLanguage.ParseAdd("bg-BG,bg;q=0.9,en;q=0.8");

        _cacheDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TotoAnalizator", "cache");
        Directory.CreateDirectory(_cacheDir);
    }

    private byte[] FetchBytes(string url)
    {
        string name = string.Concat(url.Split(Path.GetInvalidFileNameChars()));
        string path = Path.Combine(_cacheDir, name);
        if (File.Exists(path) && new FileInfo(path).Length > 0)
            return File.ReadAllBytes(path);

        var data = _http.GetByteArrayAsync(url).GetAwaiter().GetResult();
        File.WriteAllBytes(path, data);
        return data;
    }

    public IEnumerable<Draw> LoadAll(Action<string>? progress = null)
    {
        var all = new List<Draw>();
        foreach (var (year, url) in FileIndex)
        {
            progress?.Invoke($"Изтегляне на {year}... ");
            try
            {
                byte[] data = FetchBytes(url);
                IEnumerable<Draw> draws = url.EndsWith(".docx", StringComparison.OrdinalIgnoreCase)
                    ? ParseDocx(data, year)
                    : ParseText(data, year);

                int cnt = 0;
                foreach (var d in draws) { all.Add(d); cnt++; }
                progress?.Invoke($"OK ({cnt} тиража)\n");
            }
            catch (Exception ex)
            {
                progress?.Invoke($"ГРЕШКА: {ex.Message}\n");
            }
        }
        return all;
    }

    internal static IEnumerable<Draw> ParseText(byte[] data, int year)
    {
        string content = Encoding.Latin1.GetString(data);
        return ParseContent(content, year);
    }

    internal static IEnumerable<Draw> ParseDocx(byte[] data, int year)
    {
        using var ms = new MemoryStream(data);
        using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
        var entry = zip.GetEntry("word/document.xml")
            ?? throw new InvalidDataException("Файлът не е валиден DOCX.");

        using var stream = entry.Open();
        var doc = XDocument.Load(stream);
        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

        var sb = new StringBuilder();
        foreach (var p in doc.Descendants(w + "p"))
        {
            foreach (var t in p.Descendants(w + "t"))
                sb.Append(t.Value);
            sb.Append('\n');
        }
        return ParseContent(sb.ToString(), year);
    }

    private static IEnumerable<Draw> ParseContent(string content, int year)
    {
        foreach (var raw in content.Split('\n'))
        {
            var line = raw.Replace('\r', ' ');
            if (string.IsNullOrWhiteSpace(line)) continue;

            int colonIdx = line.IndexOf(':');
            if (colonIdx >= 0 && colonIdx < line.Length - 1)
            {
                var afterColon = line.Substring(colonIdx + 1);
                var nums = ExtractNumbers(afterColon);
                if (nums.Count == 6 && IsValidDraw(nums))
                {
                    yield return new Draw(year, nums.ToArray());
                    continue;
                }
            }

            var segments = Regex.Split(line, @"\t+|\s{3,}");
            foreach (var seg in segments)
            {
                if (string.IsNullOrWhiteSpace(seg)) continue;
                var nums = ExtractNumbers(seg);
                List<int>? candidate = null;

                if (nums.Count == 6 && IsValidDraw(nums))
                    candidate = nums;
                else if (nums.Count == 7 && IsValidDraw(nums.GetRange(1, 6)))
                    candidate = nums.GetRange(1, 6);

                if (candidate != null)
                    yield return new Draw(year, candidate.ToArray());
            }
        }
    }

    private static List<int> ExtractNumbers(string s)
    {
        var result = new List<int>();
        foreach (Match m in Regex.Matches(s, @"\d+"))
        {
            if (int.TryParse(m.Value, out int n))
                result.Add(n);
        }
        return result;
    }

    private static bool IsValidDraw(List<int> nums)
    {
        if (nums.Count != 6) return false;
        var seen = new HashSet<int>();
        foreach (var n in nums)
        {
            if (n < 1 || n > 49) return false;
            if (!seen.Add(n)) return false;
        }
        return true;
    }

    public static (int MinYear, int MaxYear) YearRange() =>
        (FileIndex.Min(x => x.Year), FileIndex.Max(x => x.Year));
}
