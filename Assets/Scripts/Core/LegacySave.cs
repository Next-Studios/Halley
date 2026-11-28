using System;
using System.Collections.Generic;

namespace Halley.Core
{
    /// <summary>
    /// Reading the save format of Halley 2.1.0 and earlier, which stored level
    /// ownership as PlayerPrefs strings "0".."2" = "LevelBuaght" (index 0 =
    /// level 1, Hell). Only the three original levels ever used those keys, so
    /// levels added later must never be unlocked by them: the same keys also
    /// held trail ownership ("TrailBuaght"), and old installs can have "2"/"3" set.
    /// </summary>
    public static class LegacySave
    {
        public const int OriginalLevelCount = 3;
        public const string LevelBought = "LevelBuaght";
        public const string TrailBought = "TrailBuaght";

        /// <summary>Level indices (1-based levels, as used by the game) the old save marks as bought.</summary>
        public static List<int> OwnedLevels(Func<string, string> getString, int levelCount)
        {
            var owned = new List<int>();
            int last = Math.Min(levelCount, OriginalLevelCount);
            for (int level = 1; level < last; level++)
                if (getString((level - 1).ToString()) == LevelBought) owned.Add(level);
            return owned;
        }

        /// <summary>Trail indices the old save marks as bought.</summary>
        public static List<int> OwnedTrails(Func<string, string> getString, int trailCount)
        {
            var owned = new List<int>();
            for (int trail = 1; trail < trailCount; trail++)
                if (getString(trail.ToString()) == TrailBought) owned.Add(trail);
            return owned;
        }
    }
}
