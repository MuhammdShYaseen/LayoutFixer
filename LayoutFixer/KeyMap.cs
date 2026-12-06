using System.Text;

namespace LayoutFixer;

public enum Lang { English, Arabic }

/// <summary>One physical key press: virtual-key code + Shift/CapsLock state at that moment.</summary>
public readonly record struct Key(int Vk, bool Shift, bool Caps);

/// <summary>What each key produces in US-English and in Arabic (101).</summary>
public static class KeyMap
{
    internal static readonly Dictionary<int, (string En, string EnShift, string Ar, string ArShift)> Map = new()
    {
        ['Q'] = ("q", "Q", "ض", "\u064E"),
        ['W'] = ("w", "W", "ص", "\u064B"),
        ['E'] = ("e", "E", "ث", "\u064F"),
        ['R'] = ("r", "R", "ق", "\u064C"),
        ['T'] = ("t", "T", "ف", "لإ"),
        ['Y'] = ("y", "Y", "غ", "إ"),
        ['U'] = ("u", "U", "ع", "\u2018"),
        ['I'] = ("i", "I", "ه", "÷"),
        ['O'] = ("o", "O", "خ", "×"),
        ['P'] = ("p", "P", "ح", "؛"),
        ['A'] = ("a", "A", "ش", "\u0650"),
        ['S'] = ("s", "S", "س", "\u064D"),
        ['D'] = ("d", "D", "ي", "]"),
        ['F'] = ("f", "F", "ب", "["),
        ['G'] = ("g", "G", "ل", "لأ"),
        ['H'] = ("h", "H", "ا", "أ"),
        ['J'] = ("j", "J", "ت", "\u0640"),
        ['K'] = ("k", "K", "ن", "،"),
        ['L'] = ("l", "L", "م", "/"),
        ['Z'] = ("z", "Z", "ئ", "~"),
        ['X'] = ("x", "X", "ء", "\u0652"),
        ['C'] = ("c", "C", "ؤ", "}"),
        ['V'] = ("v", "V", "ر", "{"),
        ['B'] = ("b", "B", "لا", "لآ"),
        ['N'] = ("n", "N", "ى", "آ"),
        ['M'] = ("m", "M", "ة", "\u2019"),
        [0xC0] = ("`", "~", "ذ", "\u0651"),   // VK_OEM_3
        [0xDB] = ("[", "{", "ج", "<"),        // VK_OEM_4
        [0xDD] = ("]", "}", "د", ">"),        // VK_OEM_6
        [0xBA] = (";", ":", "ك", ":"),        // VK_OEM_1
        [0xDE] = ("'", "\"", "ط", "\""),      // VK_OEM_7
        [0xBC] = (",", "<", "و", ","),        // VK_OEM_COMMA
        [0xBE] = (".", ">", "ز", "."),        // VK_OEM_PERIOD
        [0xBF] = ("/", "?", "ظ", "؟"),        // VK_OEM_2
    };

    public static bool IsMapped(int vk) => Map.ContainsKey(vk);

    public static string Render(IEnumerable<Key> keys, Lang lang)
    {
        var sb = new StringBuilder();
        foreach (var k in keys)
        {
            var m = Map[k.Vk];
            if (lang == Lang.English)
            {
                bool isLetter = k.Vk is >= 'A' and <= 'Z';
                sb.Append(k.Shift ^ (k.Caps && isLetter) ? m.EnShift : m.En);
            }
            else
            {
                sb.Append(k.Shift ? m.ArShift : m.Ar);
            }
        }
        return sb.ToString();
    }
}