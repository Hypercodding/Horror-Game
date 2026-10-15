#nullable enable
using System;

namespace HollowLaws.Net
{
    /// <summary>Why a typed room code could not be read.</summary>
    public enum RoomCodeError { None, Empty, MissingRegion, UnknownRegion, BadLength, BadCharacter, BadChecksum }

    /// <summary>
    /// A room code with its region, e.g. <c>EU-K7Q9F</c> (research/12 §4 rule 1: Photon room names are unique only within
    /// a region, so the code says which region to connect to). Four random symbols plus one check symbol from a 31-symbol
    /// alphabet without I, L, O, U, Z (no 1/I/L, 0/O, 2/Z or U/V mix-ups); the weighted mod-31 check catches every
    /// single wrong symbol and every swap of two neighbours. 31^4 = 923,521 codes per region.
    /// </summary>
    public readonly struct RoomCode : IEquatable<RoomCode>
    {
        public const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXY";
        public const int KeyLength = 5;
        public const string InviteHost = "https://hollowlaws.game/j/";
        private static readonly char[] Separators = { '-', ' ', '_', '.', '\u2013', '\u2014' };

        /// <summary>Display prefix, upper case (EU, US, USW, ASIA...).</summary>
        public string Region { get; }
        /// <summary>The five symbols after the dash.</summary>
        public string Key { get; }

        public RoomCode(string region, string key) { Region = region; Key = key; }

        public bool IsValid => !string.IsNullOrEmpty(Region) && Key != null && Key.Length == KeyLength;
        /// <summary>The Photon region token to connect to (FixedRegion), e.g. "eu".</summary>
        public string PhotonRegion => NetRegions.ToPhoton(Region);
        /// <summary>The Photon session name: unique within the region, so the key alone.</summary>
        public string SessionName => Key;
        public string InviteLink => InviteHost + ToString();
        public override string ToString() => IsValid ? Region + "-" + Key : "";

        public bool Equals(RoomCode o) => Region == o.Region && Key == o.Key;
        public override bool Equals(object? obj) => obj is RoomCode c && Equals(c);
        public override int GetHashCode() => (Region ?? "").GetHashCode() * 31 + (Key ?? "").GetHashCode();

        /// <summary>A new code in this region. <paramref name="next"/> is a random source (crypto in the app, seeded in tests).</summary>
        public static RoomCode Generate(string region, Func<uint> next)
        {
            var prefix = NetRegions.ToPrefix(region);
            if (prefix == null) throw new ArgumentException("unknown region " + region);
            var chars = new char[KeyLength];
            int sum = 0;
            for (int i = 0; i < KeyLength - 1; i++)
            {
                int v = (int)(next() % (uint)Alphabet.Length);
                chars[i] = Alphabet[v];
                sum += (i + 1) * v;
            }
            chars[KeyLength - 1] = Alphabet[CheckValue(sum)];
            return new RoomCode(prefix, new string(chars));
        }

        // sum + 5c == 0 (mod 31)  =>  c = -sum * 5^-1, and 5^-1 = 25 (mod 31)
        private static int CheckValue(int sum) => ((31 - sum % 31) % 31 * 25) % 31;

        /// <summary>
        /// Read what a player typed or pasted: any case, spaces, dashes, an invite link; O→0, I/L→1, Z→2, U→V in the key.
        /// </summary>
        public static RoomCodeError TryParse(string? input, out RoomCode code)
        {
            code = default;
            if (input == null) return RoomCodeError.Empty;
            var s = input.Trim();
            int slash = s.LastIndexOf('/');
            if (slash >= 0) s = s.Substring(slash + 1);
            var buf = new System.Text.StringBuilder(s.Length);
            foreach (char ch in s)
            {
                if (char.IsWhiteSpace(ch) || ch == '-' || ch == '_' || ch == '.' || ch == '–' || ch == '—') continue;
                buf.Append(char.ToUpperInvariant(ch));
            }
            var clean = buf.ToString();
            if (clean.Length == 0) return RoomCodeError.Empty;
            // a typed separator after a region decides where the region ends ("EU-K7Q" is a short key, not region EUK)
            int sep = s.IndexOfAny(Separators);
            if (sep > 0 && NetRegions.ToPhoton(s.Substring(0, sep).Trim()).Length > 0)
            {
                int regionLen = s.Substring(0, sep).Trim().Length;
                if (clean.Length - regionLen != KeyLength) return RoomCodeError.BadLength;
            }
            if (clean.Length < KeyLength) return RoomCodeError.BadLength;
            if (clean.Length == KeyLength) return RoomCodeError.MissingRegion;
            var region = clean.Substring(0, clean.Length - KeyLength);
            if (NetRegions.ToPhoton(region).Length == 0)
            {
                foreach (char ch in region) if (!char.IsLetter(ch)) return RoomCodeError.BadLength;
                return RoomCodeError.UnknownRegion;
            }
            var key = new char[KeyLength];
            int sum = 0;
            for (int i = 0; i < KeyLength; i++)
            {
                char ch = clean[clean.Length - KeyLength + i];
                switch (ch) { case 'O': ch = '0'; break; case 'I': case 'L': ch = '1'; break; case 'Z': ch = '2'; break; case 'U': ch = 'V'; break; }
                int v = Alphabet.IndexOf(ch);
                if (v < 0) return RoomCodeError.BadCharacter;
                key[i] = ch;
                sum += (i + 1) * v;
            }
            if (sum % 31 != 0) return RoomCodeError.BadChecksum;
            code = new RoomCode(region, new string(key));
            return RoomCodeError.None;
        }

        /// <summary>What to tell the player about a code they typed.</summary>
        public static string Explain(RoomCodeError e) => e switch
        {
            RoomCodeError.None => "",
            RoomCodeError.Empty => "Type the room code your friend sent you.",
            RoomCodeError.MissingRegion => "Add the letters before the dash too, e.g. EU-K7Q9F.",
            RoomCodeError.UnknownRegion => "The letters before the dash aren't a region we know (EU, US, ASIA...).",
            RoomCodeError.BadLength => "A room code looks like EU-K7Q9F: region, dash, five characters.",
            RoomCodeError.BadCharacter => "That code has a character room codes never use. Check it again.",
            RoomCodeError.BadChecksum => "That code doesn't add up: one character is probably wrong.",
            _ => "That isn't a room code.",
        };
    }

    /// <summary>Photon Cloud regions and their code prefixes (Fusion: PhotonAppSettings.FixedRegion).</summary>
    public static class NetRegions
    {
        public static readonly string[] Photon = { "eu", "us", "usw", "ussc", "cae", "sa", "asia", "jp", "kr", "in", "hk", "au", "za", "tr", "uae" };

        public static string ToPhoton(string? prefix)
        {
            if (string.IsNullOrEmpty(prefix)) return "";
            var lower = prefix!.ToLowerInvariant();
            foreach (var r in Photon) if (r == lower) return r;
            return "";
        }

        public static string? ToPrefix(string? photonRegion)
        {
            var r = ToPhoton(photonRegion);
            return r.Length == 0 ? null : r.ToUpperInvariant();
        }

        /// <summary>A name for messages ("Europe").</summary>
        public static string Name(string region) => ToPhoton(region) switch
        {
            "eu" => "Europe", "us" => "US East", "usw" => "US West", "ussc" => "US South Central", "cae" => "Canada East",
            "sa" => "South America", "asia" => "Asia", "jp" => "Japan", "kr" => "Korea", "in" => "India", "hk" => "Hong Kong",
            "au" => "Australia", "za" => "South Africa", "tr" => "Turkey", "uae" => "UAE", _ => region,
        };
    }
}
