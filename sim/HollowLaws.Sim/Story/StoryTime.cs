using System;
using System.Globalization;

namespace HollowLaws.Sim.Story
{
    /// <summary>Story time as whole minutes since midnight ("22:50" = 1370). Never a float, never the wall clock.</summary>
    public static class StoryTime
    {
        public static int Parse(string hhmm)
        {
            if (hhmm == null || hhmm.Length != 5 || hhmm[2] != ':')
                throw new FormatException($"story time '{hhmm}' is not HH:MM");
            int h = int.Parse(hhmm.Substring(0, 2), NumberStyles.None, CultureInfo.InvariantCulture);
            int m = int.Parse(hhmm.Substring(3, 2), NumberStyles.None, CultureInfo.InvariantCulture);
            if (h > 23 || m > 59) throw new FormatException($"story time '{hhmm}' is out of range");
            return h * 60 + m;
        }

        public static string Format(int minutes)
        {
            int h = minutes / 60 % 24, m = minutes % 60;
            return (h < 10 ? "0" : "") + h.ToString(CultureInfo.InvariantCulture) + ":" + (m < 10 ? "0" : "") + m.ToString(CultureInfo.InvariantCulture);
        }
    }
}
