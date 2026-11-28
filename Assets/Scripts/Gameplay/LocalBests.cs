using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Top runs per level, kept on the device (PlayerPrefs "halley.bests.N" = "12,9,7").</summary>
public static class LocalBests
{
    public const int Keep = 5;
    private const string Key = "halley.bests.";

    public static List<int> Get(int level)
    {
        var list = new List<int>();
        string raw = PlayerPrefs.GetString(Key + level, "");
        if (string.IsNullOrEmpty(raw)) return list;
        foreach (string part in raw.Split(','))
        {
            int value;
            if (int.TryParse(part, out value) && value > 0) list.Add(value);
        }
        list.Sort((a, b) => b.CompareTo(a));
        if (list.Count > Keep) list.RemoveRange(Keep, list.Count - Keep);
        return list;
    }

    /// <summary>Adds a run. Returns its place (1 = best) or 0 if it didn't make the list.</summary>
    public static int Record(int level, int score)
    {
        if (score <= 0) return 0;
        List<int> list = Get(level);
        list.Add(score);
        list.Sort((a, b) => b.CompareTo(a));
        if (list.Count > Keep) list.RemoveRange(Keep, list.Count - Keep);
        PlayerPrefs.SetString(Key + level, string.Join(",", list.ConvertAll(v => v.ToString()).ToArray()));
        int place = list.IndexOf(score);
        return place >= 0 ? place + 1 : 0;
    }
}
