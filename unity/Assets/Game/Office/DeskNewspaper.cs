using System.Collections.Generic;
using UnityEngine;

namespace HollowLaws.Game.Office
{
    /// <summary>The evening paper on the desk: its headline (per outcome, from the case text) printed on the page.</summary>
    public sealed class DeskNewspaper : MonoBehaviour
    {
        public TextMesh headline;
        public TextMesh masthead;

        public string Shown => headline != null ? headline.text : "";

        public void Show(string text)
        {
            if (headline == null) return;
            headline.text = Wrap(text ?? "", 18);
        }

        /// <summary>Breaks a headline into lines of about <paramref name="width"/> letters (a TextMesh does not wrap).</summary>
        public static string Wrap(string s, int width)
        {
            var words = s.Split(' ');
            var sb = new System.Text.StringBuilder();
            int line = 0;
            foreach (var w in words)
            {
                if (line > 0 && line + 1 + w.Length > width) { sb.Append('\n'); line = 0; }
                else if (line > 0) { sb.Append(' '); line++; }
                sb.Append(w);
                line += w.Length;
            }
            return sb.ToString();
        }
    }
}
