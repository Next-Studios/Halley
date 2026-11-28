using System.Collections.Generic;
using UnityEngine;

/// <summary>Top scores from HalleyOnline.Service, with loading and empty states.</summary>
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
        LoadingState.SetActive(true);
        EmptyState.SetActive(false);

        int request = ++_request;
        HalleyOnline.Service.GetLeaderboard(50, (result, entries) =>
        {
            if (request != _request || this == null) return;
            LoadingState.SetActive(false);

            if (!result.Ok || entries == null || entries.Count == 0)
            {
                EmptyState.SetActive(true);
                bool offline = !HalleyOnline.Service.IsAvailable;
                EmptyTitle.text = offline ? "Leaderboards are coming soon" : "No scores yet";
                EmptyBody.text = offline
                    ? "Global rankings return with our new servers. Your best score is saved on this device."
                    : (string.IsNullOrEmpty(result.Message) ? "Play a run to put your name on the board." : result.Message);
                return;
            }
            Populate(entries);
        });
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
