using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Spawns the equipped trail's comet and shows/hides it behind the menu.
/// Ownership and coins live in HalleyStore; the Buy methods remain for the
/// old (hidden) menu's buttons.
/// </summary>
public class ShopController : MonoBehaviour
{
    public Text cointext, Dialog;
    public ScreenAndCamera screenandcam;
    public GameObject BuyPanel;
    public GameObject[] BuyBtn, EnableDeActiver;

    public static int _prize, _item = 0, _coin, lastItem;

    private Transform _player;
    private TrailStyle _style;
    private bool _visible = true;
    private int _shownCoins = -1;
    private static readonly Vector3 ShownScale = new Vector3(0.5f, 0.5f, 0.5f);

    private void Awake()
    {
        int trail = HalleyStore.EquippedTrail;
        if (EnableDeActiver != null && trail < EnableDeActiver.Length && EnableDeActiver[trail] != null)
            EnableDeActiver[trail].SetActive(true);
    }

    private void Start()
    {
        lastItem = HalleyStore.EquippedTrail;
        SpawnPlayer(lastItem);
        RefreshOwned();
    }

    private void LateUpdate()
    {
        // The idle animation must not override the menu's show/hide, so apply it every frame.
        if (_player == null)
        {
            GameObject tagged = GameObject.FindGameObjectWithTag("Player");
            if (tagged == null) return;
            _player = tagged.transform;
        }
        _player.localScale = _visible ? ShownScale : Vector3.zero;
        if (_style == null || _style.transform != _player) _style = _player.GetComponent<TrailStyle>();
        if (_style != null) _style.SetVisible(_visible);

        int coins = HalleyStore.Coins;
        if (coins != _shownCoins && cointext != null)
        {
            _shownCoins = coins;
            cointext.text = coins.ToString();
        }
    }

    private void SpawnPlayer(int trail)
    {
        if (screenandcam == null) return;
        trail = Mathf.Clamp(trail, 0, HalleyStore.Trails.Length - 1);
        GameObject go = TrailCatalog.SpawnPlayer(trail, screenandcam.MainPlayer);
        if (go == null) return;
        _player = go.transform;
        _player.localScale = _visible ? ShownScale : Vector3.zero;
    }

    /// <summary>Equip a trail and swap the comet.</summary>
    public void enable(int item)
    {
        _item = item;
        PlayerPrefs.SetInt("Trail", item);
        PlayerPrefs.Save();
        if (_player != null) Destroy(_player.gameObject);
        else { GameObject old = GameObject.FindGameObjectWithTag("Player"); if (old != null) Destroy(old); }
        SpawnPlayer(item);
        ShowMessage("Trail equipped!");
    }

    public void HidePlayer() { _visible = false; }
    public void ShowPlayer() { _visible = true; }

    // ---- Old menu buttons -------------------------------------------------------

    public void SetPrize(int prize) { _prize = prize; }

    public void Buy(int item)
    {
        _item = item;
        if (HalleyStore.IsTrailOwned(item)) { enable(item); return; }
        if (item >= 0 && item < HalleyStore.Trails.Length && HalleyStore.Coins >= HalleyStore.Trails[item].Price)
        {
            if (BuyPanel != null) BuyPanel.SetActive(true);
        }
        else ShowMessage("Not enough coins");
    }

    public void YesToBuy()
    {
        if (BuyPanel != null) BuyPanel.SetActive(false);
        if (HalleyStore.TryBuyTrail(_item)) { ShowMessage("Purchased!"); RefreshOwned(); }
        else ShowMessage("Not enough coins");
    }

    private void RefreshOwned()
    {
        if (BuyBtn == null) return;
        for (int i = 0; i < BuyBtn.Length; i++)
            if (BuyBtn[i] != null && HalleyStore.IsTrailOwned(i)) BuyBtn[i].SetActive(false);
    }

    private void ShowMessage(string text)
    {
        if (Dialog == null) return;
        Dialog.text = text;
        StopAllCoroutines();
        StartCoroutine(ClearMessage());
    }

    private IEnumerator ClearMessage()
    {
        yield return new WaitForSeconds(1.8f);
        if (Dialog != null) Dialog.text = "";
    }
}
