#nullable enable
using System;
using System.Text;

namespace HollowLaws.Net
{
    /// <summary>Why a display name was refused (the Warden Room explains each one).</summary>
    public enum NameProblem { None, Blank, TooShort, TooLong, BadCharacters, NotAllowed }

    /// <summary>
    /// Display names: 2-16 characters of letters (Latin, with accents: what the HUD font can draw), digits, spaces and
    /// - ' _; trimmed, single-spaced, at least one letter or digit, and a small word guard. The only personal thing the
    /// game keeps is this name (CLAUDE.md: never anything else). Every received name goes through <see cref="Sanitize"/>,
    /// because a modified client (or master) can put anything on the wire.
    /// </summary>
    public static class PlayerNames
    {
        public const int MinLength = 2;
        public const int MaxLength = 16;

        /// <summary>Letters the UI font (Barlow) draws: ASCII and Latin-1 / Latin Extended-A letters.</summary>
        public static bool IsLetter(char c) =>
            (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= 'À' && c <= 'ſ' && c != '×' && c != '÷');

        /// <summary>A character a name may contain.</summary>
        public static bool Allowed(char c) => IsLetter(c) || (c >= '0' && c <= '9') || c == ' ' || c == '-' || c == '\'' || c == '_';

        /// <summary>The default for a new install: "Warden " and four characters of the install token.</summary>
        public static string Default(string token)
        {
            var sb = new StringBuilder("Warden ");
            foreach (char c in token ?? "")
            {
                if (sb.Length >= 11) break;
                if ((c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')) sb.Append(char.ToUpperInvariant(c));
            }
            while (sb.Length < 11) sb.Append('0');
            return sb.ToString();
        }

        /// <summary>Validate what the player typed; <paramref name="clean"/> is the trimmed, single-spaced form to save.</summary>
        public static NameProblem Check(string? raw, out string clean)
        {
            clean = Collapse(raw ?? "");
            if (clean.Length == 0) return NameProblem.Blank;
            foreach (char c in clean) if (!Allowed(c)) return NameProblem.BadCharacters;
            bool any = false;
            foreach (char c in clean) if (IsLetter(c) || (c >= '0' && c <= '9')) { any = true; break; }
            if (!any) return NameProblem.Blank;
            if (clean.Length < MinLength) return NameProblem.TooShort;
            if (clean.Length > MaxLength) return NameProblem.TooLong;
            if (Offensive(clean)) return NameProblem.NotAllowed;
            return NameProblem.None;
        }

        /// <summary>The player-facing reason (empty when fine).</summary>
        public static string Explain(NameProblem p) => p switch
        {
            NameProblem.Blank => "Write a name the crew can call you by.",
            NameProblem.TooShort => $"At least {MinLength} characters.",
            NameProblem.TooLong => $"At most {MaxLength} characters.",
            NameProblem.BadCharacters => "Letters, numbers, spaces and - ' _ only.",
            NameProblem.NotAllowed => "Not that one. Pick another name.",
            _ => "",
        };

        /// <summary>A name from the wire, or null when nothing valid is left (the caller picks the fallback lazily).</summary>
        public static string? SanitizeOrNull(string? raw)
        {
            var s = Sanitize(raw, "");
            return s.Length == 0 ? null : s;
        }

        /// <summary>
        /// A name from the wire: disallowed characters dropped, spaces collapsed, cut to the maximum; anything still not
        /// valid becomes <paramref name="fallback"/>. A name that is already clean is returned as the same instance
        /// (no allocation: keyframes carry every name once a second).
        /// </summary>
        public static string Sanitize(string? raw, string fallback)
        {
            if (raw == null) return fallback;
            if (IsClean(raw)) return raw;
            var sb = new StringBuilder(Math.Min(raw.Length, 64));
            foreach (char c in raw)
            {
                if (sb.Length >= 64) break;
                if (Allowed(c)) sb.Append(c);
                else if (char.IsWhiteSpace(c)) sb.Append(' ');
            }
            var s = Collapse(sb.ToString());
            if (s.Length > MaxLength) s = s.Substring(0, MaxLength).TrimEnd();
            return Check(s, out var clean) == NameProblem.None ? clean : fallback;
        }

        private static bool IsClean(string s)
        {
            if (s.Length < MinLength || s.Length > MaxLength || s[0] == ' ' || s[s.Length - 1] == ' ') return false;
            bool any = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!Allowed(c)) return false;
                if (c == ' ' && s[i - 1] == ' ') return false;
                if (c != ' ' && c != '-' && c != '\'' && c != '_') any = true;
            }
            return any && !Offensive(s);
        }

        private static string Collapse(string s)
        {
            var sb = new StringBuilder(s.Length);
            bool space = false;
            foreach (char ch in s)
            {
                char c = char.IsWhiteSpace(ch) ? ' ' : ch;
                if (c == ' ') { if (sb.Length > 0) space = true; continue; }
                if (space) { sb.Append(' '); space = false; }
                sb.Append(c);
            }
            return sb.ToString();
        }

        // ---------------------------------------------------------------- the word guard

        // A deliberately small list: slurs and the worst obscenities, found inside words (with common digit swaps and
        // separators removed), plus a few short words matched only as whole words so names like Dickens, Hancock or
        // Cassidy are not refused. Server-side moderation comes with accounts (UGS); this keeps the lobby civil until then.
        private static readonly string[] Inside =
        {
            "fuck", "cunt", "nigg", "fagg", "whore", "slut", "bitch", "retard", "nazi", "hitler", "wank", "twat", "shit",
            "rapist", "pedo", "paedo", "kike", "spic", "chink", "tranny", "dyke",
        };
        private static readonly string[] Whole = { "fag", "rape", "cock", "dick", "ass", "arse", "piss", "tits", "cum", "porn", "sex", "kkk" };

        /// <summary>True when the name contains a blocked word. Allocation-free (received names are checked every keyframe).</summary>
        public static bool Offensive(string name)
        {
            int n = Math.Min(name.Length, 64);
            Span<char> squashed = stackalloc char[n];
            Span<char> words = stackalloc char[n + 2];
            int sl = 0, wl = 0;
            words[wl++] = ' ';
            for (int i = 0; i < n; i++)
            {
                char c = Fold(name[i]);
                if (c >= 'a' && c <= 'z') { squashed[sl++] = c; words[wl++] = c; }
                else if (words[wl - 1] != ' ') words[wl++] = ' ';
            }
            if (words[wl - 1] != ' ') words[wl++] = ' ';
            ReadOnlySpan<char> s = squashed.Slice(0, sl), w = words.Slice(0, wl);
            foreach (var bad in Inside) if (s.IndexOf(bad.AsSpan()) >= 0) return true;
            foreach (var bad in Whole)
                for (int at = 0; at + bad.Length + 2 <= w.Length; at++)
                    if (w[at] == ' ' && w[at + bad.Length + 1] == ' ' && w.Slice(at + 1, bad.Length).SequenceEqual(bad.AsSpan())) return true;
            return false;
        }

        /// <summary>Lower case, accents dropped, digit look-alikes read as letters.</summary>
        private static char Fold(char c)
        {
            switch (c)
            {
                case '0': return 'o';
                case '1': return 'i';
                case '3': return 'e';
                case '4': return 'a';
                case '5': return 's';
                case '7': return 't';
                case '8': return 'b';
            }
            c = char.ToLowerInvariant(c);
            if (c >= 'a' && c <= 'z') return c;
            if (c >= 'à' && c <= 'å') return 'a';
            if (c >= 'è' && c <= 'ë') return 'e';
            if (c >= 'ì' && c <= 'ï') return 'i';
            if ((c >= 'ò' && c <= 'ö') || c == 'ø') return 'o';
            if (c >= 'ù' && c <= 'ü') return 'u';
            if (c == 'ç') return 'c';
            if (c == 'ñ') return 'n';
            return c;
        }
    }
}
