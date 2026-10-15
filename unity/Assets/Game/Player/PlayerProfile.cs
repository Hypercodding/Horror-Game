using System;
using HollowLaws.Net;
using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// Who the player is to their crew: a display name, which Warden body they wear and a uniform tint. Saved on the
    /// device only (PlayerPrefs, JSON), next to the settings. Nothing personal beyond the name the player types.
    /// The install token (the reconnect credential) is kept here too, under its own key, as before.
    /// </summary>
    [Serializable]
    public sealed class PlayerProfile
    {
        public const string Key = "hl.profile.v1";
        private const string TokenKey = "hl.net.token";
        private const string OldNameKey = "hl.net.name";

        public string name = "";
        public int character;
        public int tint;

        /// <summary>Raised after <see cref="Save"/> (the network layer passes the change on to the lobby).</summary>
        public static event Action<PlayerProfile> Saved;

        public WardenLook Look => new WardenLook(WardenLooks.ClampCharacter(character), WardenLooks.ClampTint(tint));

        public static PlayerProfile Load()
        {
            var json = PlayerPrefs.GetString(Key, "");
            PlayerProfile p = null;
            if (!string.IsNullOrEmpty(json))
            {
                try { p = JsonUtility.FromJson<PlayerProfile>(json); }
                catch (ArgumentException) { p = null; }                  // a damaged save: start again, never crash the office
            }
            if (p == null)
            {
                p = new PlayerProfile { name = PlayerPrefs.GetString(OldNameKey, "") };   // the name the first online build kept
            }
            p.Clamp();
            return p;
        }

        public void Save()
        {
            Clamp();
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
            Saved?.Invoke(this);
        }

        /// <summary>A valid name (else the install's default), a known body and tint.</summary>
        public void Clamp()
        {
            name = PlayerNames.Check(name, out var clean) == NameProblem.None ? clean : PlayerNames.Default(InstallToken());
            character = WardenLooks.ClampCharacter(character);
            tint = WardenLooks.ClampTint(tint);
        }

        /// <summary>A stable id for this install (later: the UGS account id), so a dropped phone gets its seat back.</summary>
        public static string InstallToken()
        {
            var t = PlayerPrefs.GetString(TokenKey, "");
            if (string.IsNullOrEmpty(t))
            {
                t = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(TokenKey, t);
                PlayerPrefs.Save();
            }
            return t;
        }

        /// <summary>The uniform tint as a colour multiplier.</summary>
        public static Color TintColor(int tint)
        {
            var c = WardenLooks.TintRgb[WardenLooks.ClampTint(tint)];
            return new Color(c[0], c[1], c[2], 1f);
        }
    }
}
