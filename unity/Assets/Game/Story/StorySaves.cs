using System;
using HollowLaws.Sim.State;
using HollowLaws.Sim.Story;
using UnityEngine;

namespace HollowLaws.Game.Story
{
    /// <summary>
    /// Tomorrow's Files saves on this device (research/31 §4.5): one CaseProgress per case (the sim's "HLC" bytes, base64
    /// in PlayerPrefs) and the desk log (calls and voicemails heard). Online, a guest keeps a copy of the host's save for
    /// its own office. Cloud saves come later (UGS). Adapter only: the formats live in HollowLaws.Sim.Story.
    /// </summary>
    public static class StorySaves
    {
        private const string CasePrefix = "hl.story.case.";
        private const string DeskKey = "hl.story.desk";

        /// <summary>Raised after a case save changes (the office refreshes its drawer, phone and paper).</summary>
        public static event Action<CaseProgress> Saved;

        public static CaseProgress Load(string caseId)
        {
            var s = PlayerPrefs.GetString(CasePrefix + caseId, "");
            if (string.IsNullOrEmpty(s)) return null;
            try
            {
                var p = CaseProgress.Load(Convert.FromBase64String(s));
                return p.CaseId == caseId ? p : null;
            }
            catch (Exception e) when (e is FormatException || e is StateException)
            {
                Debug.LogWarning($"[Story] case save {caseId} unreadable ({e.Message}); starting the case again");
                return null;
            }
        }

        public static void Save(CaseProgress p)
        {
            if (p == null || string.IsNullOrEmpty(p.CaseId)) return;
            PlayerPrefs.SetString(CasePrefix + p.CaseId, Convert.ToBase64String(p.Save()));
            PlayerPrefs.Save();
            Debug.Log($"[Story] saved {p.CaseId}: {p.Stage}, {p.Clues.Count} clues, outcome {p.OutcomeId ?? "-"}, resume {(p.Resume != null ? p.Resume.Length + " B" : "none")}");
            Saved?.Invoke(p);
        }

        public static void Erase(string caseId)
        {
            PlayerPrefs.DeleteKey(CasePrefix + caseId);
            PlayerPrefs.Save();
        }

        public static DeskLog LoadDesk()
        {
            var s = PlayerPrefs.GetString(DeskKey, "");
            if (string.IsNullOrEmpty(s)) return new DeskLog();
            try { return DeskLog.Load(Convert.FromBase64String(s)); }
            catch (Exception e) when (e is FormatException || e is StateException) { return new DeskLog(); }
        }

        public static void SaveDesk(DeskLog log)
        {
            PlayerPrefs.SetString(DeskKey, Convert.ToBase64String(log.Save()));
            PlayerPrefs.Save();
        }

        /// <summary>Tests and the -tomorrowtest run start from a clean desk.</summary>
        public static void EraseAll(string caseId)
        {
            Erase(caseId);
            PlayerPrefs.DeleteKey(DeskKey);
            PlayerPrefs.Save();
        }
    }
}
