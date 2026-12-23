using System.Collections.Concurrent;
using System.Globalization;
using System.Text;

namespace Racer.Core;

/// <summary>
/// International case/accent/width-folded car search adapted from storytold/craft-libs
/// (crates/i18n/src/fold.rs, MIT). Uses an explicit Latin folding table so diacritics
/// fold identically even when InvariantGlobalization=true (where string.Normalize is a no-op).
/// </summary>
public static class CraftSearch
{
    private static readonly ConcurrentDictionary<string, (string Full, string Compact)> Cache = new(StringComparer.Ordinal);

    /// <summary>Fold text to lowercase ASCII-friendly search form (handles full-width Latin/digits, accents, and punctuation).</summary>
    public static string Fold(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return "";
        var sb = new StringBuilder(input.Length);
        bool prevSpace = true;

        void EmitChar(char c)
        {
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(char.ToLowerInvariant(c));
                prevSpace = false;
            }
            else if (!prevSpace)
            {
                sb.Append(' ');
                prevSpace = true;
            }
        }

        foreach (char ch in input)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            char c = ch;
            // Full-width ASCII variants (！..～) -> standard ASCII
            if (c is >= '\uFF01' and <= '\uFF5E') c = (char)(c - 0xFEE0);
            else if (c is '\u3000' or '\u30FB' or '\uFF65' or '☆' or '★' or '·') c = ' ';

            // Explicit Latin-1 & Latin Extended-A ASCII fold (InvariantGlobalization-safe)
            string? multi = c switch
            {
                'ß' or 'ẞ' => "ss",
                'Æ' or 'æ' => "ae",
                'Œ' or 'œ' => "oe",
                _ => null,
            };
            if (multi != null)
            {
                foreach (char m in multi) EmitChar(m);
                continue;
            }

            EmitChar(FoldLatin(c));
        }
        return sb.ToString().TrimEnd();
    }

    private static char FoldLatin(char c) => c switch
    {
        'À' or 'Á' or 'Â' or 'Ã' or 'Ä' or 'Å' or 'à' or 'á' or 'â' or 'ã' or 'ä' or 'å' or 'Ā' or 'ā' or 'Ă' or 'ă' or 'Ą' or 'ą' => 'a',
        'Ç' or 'ç' or 'Ć' or 'ć' or 'Ĉ' or 'ĉ' or 'Ċ' or 'ċ' or 'Č' or 'č' => 'c',
        'Ď' or 'ď' or 'Đ' or 'đ' or 'Ð' or 'ð' => 'd',
        'È' or 'É' or 'Ê' or 'Ë' or 'è' or 'é' or 'ê' or 'ë' or 'Ē' or 'ē' or 'Ĕ' or 'ĕ' or 'Ė' or 'ė' or 'Ę' or 'ę' or 'Ě' or 'ě' => 'e',
        'Ĝ' or 'ĝ' or 'Ğ' or 'ğ' or 'Ġ' or 'ġ' or 'Ģ' or 'ģ' => 'g',
        'Ĥ' or 'ĥ' or 'Ħ' or 'ħ' => 'h',
        'Ì' or 'Í' or 'Î' or 'Ï' or 'ì' or 'í' or 'î' or 'ï' or 'Ĩ' or 'ĩ' or 'Ī' or 'ī' or 'Ĭ' or 'ĭ' or 'Į' or 'į' or 'İ' or 'ı' => 'i',
        'Ĵ' or 'ĵ' => 'j',
        'Ķ' or 'ķ' => 'k',
        'Ĺ' or 'ĺ' or 'Ļ' or 'ļ' or 'Ľ' or 'ľ' or 'Ŀ' or 'ŀ' or 'Ł' or 'ł' => 'l',
        'Ñ' or 'ñ' or 'Ń' or 'ń' or 'Ņ' or 'ņ' or 'Ň' or 'ň' => 'n',
        'Ò' or 'Ó' or 'Ô' or 'Õ' or 'Ö' or 'Ø' or 'ò' or 'ó' or 'ô' or 'õ' or 'ö' or 'ø' or 'Ō' or 'ō' or 'Ŏ' or 'ŏ' or 'Ő' or 'ő' => 'o',
        'Ŕ' or 'ŕ' or 'Ŗ' or 'ŗ' or 'Ř' or 'ř' => 'r',
        'Ś' or 'ś' or 'Ŝ' or 'ŝ' or 'Ş' or 'ş' or 'Š' or 'š' => 's',
        'Ţ' or 'ţ' or 'Ť' or 'ť' or 'Ŧ' or 'ŧ' => 't',
        'Ù' or 'Ú' or 'Û' or 'Ü' or 'ù' or 'ú' or 'û' or 'ü' or 'Ũ' or 'ũ' or 'Ū' or 'ū' or 'Ŭ' or 'ŭ' or 'Ů' or 'ů' or 'Ű' or 'ű' or 'Ų' or 'ų' => 'u',
        'Ŵ' or 'ŵ' => 'w',
        'Ý' or 'ý' or 'ÿ' or 'Ŷ' or 'ŷ' or 'Ÿ' => 'y',
        'Ź' or 'ź' or 'Ż' or 'ż' or 'Ž' or 'ž' => 'z',
        _ => c,
    };

    /// <summary>Compact separator-free key ("GT-R" -> "gtr") for forgiving model-badge lookup.</summary>
    public static string Compact(string folded)
    {
        if (folded.Length == 0) return "";
        var sb = new StringBuilder(folded.Length);
        foreach (char c in folded)
            if (c != ' ') sb.Append(c);
        return sb.ToString();
    }

    private static (string Full, string Compact) KeysFor(CarSpec car) =>
        Cache.GetOrAdd(car.Id, _ =>
        {
            string full = Fold(car.Name + " " + car.Category + " " + car.Drive);
            return (full, Compact(full));
        });

    /// <summary>True if every whitespace-separated folded token matches the car's full or separator-free key.</summary>
    public static bool Matches(CarSpec car, string query)
    {
        string foldedQ = Fold(query);
        if (foldedQ.Length == 0) return true;
        var (full, compact) = KeysFor(car);
        string compactQ = Compact(foldedQ);
        if (compact.Contains(compactQ, StringComparison.Ordinal)) return true;
        foreach (var tok in foldedQ.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            if (!full.Contains(tok, StringComparison.Ordinal) && !compact.Contains(tok, StringComparison.Ordinal))
                return false;
        return true;
    }
}
