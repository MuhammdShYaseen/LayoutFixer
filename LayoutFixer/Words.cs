using System.Text;

namespace LayoutFixer;

/// <summary>Word-frequency lists for English and Arabic, and the "is this the wrong layout?" decision.</summary>
public static class Words
{
    const string BaseUrl = "https://raw.githubusercontent.com/hermitdave/FrequencyWords/master/content/2018/";

    // Arabic prefixes tried when the whole word isn't in the list (longest first).
    static readonly string[] ArabicPrefixes = ["", "وال", "بال", "فال", "كال", "لل", "ال", "و", "ف", "ب", "ل"];

    // Arabic suffixes, already normalized (ة → ه).
    static readonly string[] ArabicSuffixes = ["", "ها", "هم", "هن", "كم", "كن", "نا", "ني", "ه", "ك", "ي"];

    static readonly HashSet<string> Contractions = ["t", "s", "m", "d", "re", "ll", "ve"];

    static Dictionary<string, int> _en = new(), _ar = new();

    public static bool Ready { get; private set; }

    public static async Task LoadAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        _en = await LoadListAsync(Path.Combine(dir, "en.txt"), BaseUrl + "en/en_50k.txt", s => s.ToLowerInvariant());
        _ar = await LoadListAsync(Path.Combine(dir, "ar.txt"), BaseUrl + "ar/ar_50k.txt", NormalizeArabic);
        Ready = true;
    }

    static async Task<Dictionary<string, int>> LoadListAsync(string path, string url, Func<string, string> normalize)
    {
        if (!File.Exists(path))
        {
            using var http = new HttpClient();
            await File.WriteAllTextAsync(path, await http.GetStringAsync(url));
        }

        var rank = new Dictionary<string, int>();
        foreach (var line in await File.ReadAllLinesAsync(path))
        {
            var word = normalize(line.Split(' ')[0]);
            if (word.Length > 0) rank.TryAdd(word, rank.Count);   // file is sorted by frequency → index = rank
        }
        return rank;
    }

    /// <summary>
    /// True when <paramref name="typed"/> is not a real word in the current layout
    /// but <paramref name="other"/> (same keys, other layout) is.
    /// </summary>
    public static bool ShouldFlip(string typed, Lang typedLang, string other, Lang otherLang)
    {
        if (!Ready) return false;

        int o = Rank(otherLang, other);
        if (o < 0) return false;
        if (Core(other).Length <= 2 && o > 500) return false;           // short words must be very common

        int t = Rank(typedLang, typed);
        bool typedIsWord = t >= 0 && (Core(typed).Length > 2 || t < 3000); // rare 2-letter "words" are junk
        return !typedIsWord;
    }

    /// <summary>Frequency rank of the word (0 = most common), or -1 if unknown.</summary>
    public static int Rank(Lang lang, string text)
    {
        var core = Core(text);
        if (core.Length < 2) return -1;

        if (lang == Lang.English)
        {
            var w = core.ToLowerInvariant();
            int r = Find(_en, w);
            int apos = w.IndexOf('\'');
            if (r < 0 && apos >= 2 && Contractions.Contains(w[(apos + 1)..]))
                r = Find(_en, w[..apos]);                                // don't → don
            return r;
        }

        var a = NormalizeArabic(core);
        if (a.Length < 2) return -1;
        int rank = Find(_ar, a);
        if (rank >= 0) return rank;
        foreach (var p in ArabicPrefixes)
        {
            if (!a.StartsWith(p)) continue;
            var stem = a[p.Length..];
            foreach (var x in ArabicSuffixes)
                if (stem.EndsWith(x) && stem.Length - x.Length >= (x.Length == 0 ? 2 : 3) && Find(_ar, stem[..^x.Length]) is var r and >= 0)
                    return r;
        }
        return -1;
    }

    static int Find(Dictionary<string, int> list, string w) => list.TryGetValue(w, out var r) ? r : -1;

    /// <summary>The word without leading/trailing punctuation.</summary>
    public static string Core(string s)
    {
        int a = 0, b = s.Length;
        while (a < b && IsTrimmable(s[a])) a++;
        while (b > a && IsTrimmable(s[b - 1])) b--;
        return s[a..b];
    }

    // [ ] ` are Arabic letters (ج د ذ) typed on an English layout, so they are kept.
    static bool IsTrimmable(char c) => !char.IsLetter(c) && "[]`~{}<>/".IndexOf(c) < 0;

    public static string NormalizeArabic(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s)
        {
            switch (ch)
            {
                case >= '\u064B' and <= '\u0652':
                case '\u0670':
                case '\u0640':
                    continue;                                   // tashkeel and tatweel
                case 'أ' or 'إ' or 'آ':
                    sb.Append('ا'); break;
                case 'ى':
                    sb.Append('ي'); break;
                case 'ة':
                    sb.Append('ه'); break;
                default:
                    sb.Append(ch); break;
            }
        }
        return sb.ToString();
    }
}