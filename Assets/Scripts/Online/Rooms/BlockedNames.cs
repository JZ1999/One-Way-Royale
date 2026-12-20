using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

/// <summary>
/// Offensive-name filter. Rule and lists are shared by all the Opal games: the source is
/// _salas_publicas/nombres_bloqueados.json (with its test cases). Change it there first, then copy the lists here.
/// </summary>
public static class BlockedNames
{
    const int MaxChecked = 200;   // names arrive from other devices: do not spend time on huge ones

    /// <summary>Short words that live inside normal names (ano in Mariano, cock in Peacock): only blocked as a whole word.</summary>
    static readonly HashSet<string> Words = new HashSet<string>(new[]
    {
        "ano", "culo", "puta", "puto", "pija", "pito", "polla", "verga", "coño", "teta", "pene", "rape", "cock", "dick",
        "cunt", "ass", "cum", "fag", "nazi", "hitler", "porn", "porno", "sex", "sexo", "marica", "zorra", "perra",
        "negrata", "spic", "kike", "coon", "tit", "penis", "vagina", "anal", "cp",
    }.Select(Normalize));

    /// <summary>Blocked anywhere in the name, ignoring separators and repeated letters.</summary>
    static readonly string[] Fragments = new[]
    {
        "mierda", "pendejo", "cabron", "maricon", "hijueputa", "hijoputa", "hijodeputa", "gonorrea", "malparid",
        "carepicha", "chupala", "violador", "pedofil", "fuck", "shit", "bitch", "nigger", "nigga", "faggot", "whore",
        "asshole", "pussy", "rapist", "pedophil", "motherf", "siegheil", "heilhitler", "killyourself",
    }.Select(Normalize).ToArray();

    static readonly string[] SqueezedFragments = Fragments.Select(Squeeze).ToArray();

    public static bool IsBlocked(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        if (name.Length > MaxChecked) name = name.Substring(0, MaxChecked);

        string[] words = SplitWords(Normalize(name));
        if (words.Any(IsBlockedWord)) return true;

        string letters = string.Concat(words);
        string squeezed = Squeeze(letters);
        return Fragments.Any(letters.Contains) || SqueezedFragments.Any(squeezed.Contains);
    }

    /// <summary>The word itself or its plural (Spanish/English: -s, -es).</summary>
    static bool IsBlockedWord(string word) =>
        Words.Contains(word)
        || (word.EndsWith("s", System.StringComparison.Ordinal) && Words.Contains(word.Substring(0, word.Length - 1)))
        || (word.EndsWith("es", System.StringComparison.Ordinal) && Words.Contains(word.Substring(0, word.Length - 2)));

    /// <summary>Lower case, no accents, and digits/symbols used as letters turned back into letters.</summary>
    static string Normalize(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (char c in Decompose(text.ToLowerInvariant()))
        {
            if (char.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            switch (c)
            {
                case '0': result.Append('o'); break;
                case '1': result.Append('i'); break;
                case '3': result.Append('e'); break;
                case '4': case '@': result.Append('a'); break;
                case '5': case '$': result.Append('s'); break;
                case '7': result.Append('t'); break;
                default: result.Append(c); break;
            }
        }
        return result.ToString();
    }

    /// <summary>Splits accents from letters. Broken surrogates from a modified client make Normalize throw: use the text as is.</summary>
    static string Decompose(string text)
    {
        try { return text.Normalize(NormalizationForm.FormD); }
        catch (System.ArgumentException) { return text; }
    }

    static string[] SplitWords(string text) =>
        new string(text.Select(c => c >= 'a' && c <= 'z' ? c : ' ').ToArray())
            .Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);

    static string Squeeze(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (char c in text)
            if (result.Length == 0 || result[result.Length - 1] != c) result.Append(c);
        return result.ToString();
    }
}
