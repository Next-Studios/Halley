using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Top scores from HalleyOnline.Service. While there's no online service,
/// shows your best runs on the current level, kept on this device.
/// </summary>
public class HalleyLeaderboardScreen : HalleyScreen
{
    public RectTransform Content;
    public UnityEngine.UI.ScrollRect Scroll;
    public GameObject LoadingState;
    public GameObject EmptyState;
    public TMPro.TextMeshProUGUI EmptyTitle;
    public TMPro.TextMeshProUGUI EmptyBody;
    public TMPro.TextMeshProUGUI LocalBestLabel;

    private int _request;

    protected override void OnShow()
    {
        if (LocalBestLabel != null) LocalBestLabel.text = "Your best  " + PlayerPrefs.GetInt("HighScore", 0);
        Clear();
        EmptyState.SetActive(false);

        if (!HalleyOnline.Service.IsAvailable)
        {
            LoadingState.SetActive(false);
            ShowLocal();
            return;
        }

        LoadingState.SetActive(true);
        int request = ++_request;
        HalleyOnline.Service.GetLeaderboard(50, (result, entries) =>
        {
            if (request != _request || this == null) return;
            LoadingState.SetActive(false);

            if (!result.Ok || entries == null || entries.Count == 0)
            {
                EmptyState.SetActive(true);
                EmptyTitle.text = "No scores yet";
                EmptyBody.text = string.IsNullOrEmpty(result.Message) ? "Play a run to put your name on the board." : result.Message;
                return;
            }
            Populate(entries);
        });
    }

    private void ShowLocal()
    {
        int level = HalleyStore.CurrentLevel;
        string levelName = HalleyStore.Levels[level].Name;
        if (LocalBestLabel != null) LocalBestLabel.text = "Your best runs  ·  " + levelName;

        List<int> bests = LocalBests.Get(level);
        if (bests.Count == 0)
        {
            EmptyState.SetActive(true);
            EmptyTitle.text = "No runs on " + levelName + " yet";
            EmptyBody.text = "Your top " + LocalBests.Keep + " runs on each level show up here. Global rankings return with our new servers.";
            return;
        }

        var entries = new List<HalleyLeaderboardEntry>();
        for (int i = 0; i < bests.Count; i++)
            entries.Add(new HalleyLeaderboardEntry { Rank = i + 1, Username = i == 0 ? "Best run" : "Run", Score = bests[i] });
        Populate(entries);
    }

    private void Populate(List<HalleyLeaderboardEntry> entries)
    {
        HalleyProfile me = HalleyOnline.Service.CurrentUser;
        foreach (HalleyLeaderboardEntry entry in entries)
        {
            bool isMe = me != null && me.Username == entry.Username;
            HalleyUIFactory.LeaderboardRow(Content, Router.Kit, entry, isMe);
        }
        if (Scroll != null) Scroll.verticalNormalizedPosition = 1f;
    }

    private void Clear()
    {
        for (int i = Content.childCount - 1; i >= 0; i--) Destroy(Content.GetChild(i).gameObject);
    }
}
