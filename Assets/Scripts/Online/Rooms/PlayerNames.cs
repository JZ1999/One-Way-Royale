using System.Globalization;
using System.Text;

/// <summary>
/// Cleans player names. Strangers see them in the public room list and in the match, and a modified
/// client can send anything, so names are cleaned when sent AND when shown.
/// </summary>
public static class PlayerNames
{
    public const int MaxLength = 14;

    /// <summary>
    /// Keeps letters (any language), digits, spaces, '_' and '-'. Drops rich-text tags' brackets, control and
    /// direction-override characters, emoji (missing in the fonts) and '.', '/', ':' '@' (no links or e-mails).
    /// Returns "" when nothing usable is left or the name has a blocked word: the caller then uses the default name.
    /// </summary>
    public static string Clean(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        string clean = KeepAllowed(raw);
        // Both forms: cleaning can join a word ("f.u.c.k") or glue two ("el.culo").
        return BlockedNames.IsBlocked(raw) || BlockedNames.IsBlocked(clean) ? "" : clean;
    }

    static string KeepAllowed(string raw)
    {

        var clean = new StringBuilder(MaxLength);
        bool lastWasMark = false;
        foreach (char c in raw)
        {
            if (clean.Length >= MaxLength) break;

            UnicodeCategory category = char.GetUnicodeCategory(c);
            bool isMark = category == UnicodeCategory.NonSpacingMark || category == UnicodeCategory.SpacingCombiningMark;
            if (isMark)
            {
                // One mark per letter: enough for real languages, stops "zalgo" text spilling over other rows.
                if (clean.Length > 0 && !lastWasMark && clean[clean.Length - 1] != ' ') { clean.Append(c); lastWasMark = true; }
                continue;
            }

            if (char.IsWhiteSpace(c))
            {
                if (clean.Length > 0 && clean[clean.Length - 1] != ' ') clean.Append(' ');
            }
            else if (char.IsLetter(c) || category == UnicodeCategory.DecimalDigitNumber || c == '_' || c == '-')
            {
                clean.Append(c);
            }
            else continue;
            lastWasMark = false;
        }
        return clean.ToString().Trim();
    }

    /// <summary>Cleaned name, or a neutral one when the sender's name has nothing usable.</summary>
    public static string ForDisplay(string raw)
    {
        string clean = Clean(raw);
        return clean.Length > 0 ? clean : "Player";
    }
}
