using UnityEngine;

/// <summary>
/// Sign in / profile. Works against HalleyOnline.Service, so it lights up as
/// soon as a real backend is plugged in. With the offline placeholder it shows
/// a "coming soon" notice and still lets players see their local best.
/// </summary>
public class HalleyAccountScreen : HalleyScreen
{
    public GameObject OfflineNotice;
    public GameObject SignedOutGroup;
    public GameObject SignedInGroup;

    public TMPro.TMP_InputField UsernameField;
    public TMPro.TMP_InputField PasswordField;
    public TMPro.TextMeshProUGUI ErrorLabel;
    public UnityEngine.UI.Button SignInButton;
    public UnityEngine.UI.Button SignUpButton;
    public UnityEngine.UI.Button GuestButton;

    public TMPro.TextMeshProUGUI AvatarInitial;
    public TMPro.TextMeshProUGUI ProfileName;
    public TMPro.TextMeshProUGUI ProfileRank;
    public TMPro.TextMeshProUGUI ProfileBest;
    public UnityEngine.UI.Button SignOutButton;

    private bool _busy;

    private void Awake()
    {
        SignInButton.onClick.AddListener(() => Submit(false));
        SignUpButton.onClick.AddListener(() => Submit(true));
        GuestButton.onClick.AddListener(() =>
        {
            if (!Ready()) return;
            _busy = true;
            HalleyOnline.Service.ContinueAsGuest(OnResult);
        });
        SignOutButton.onClick.AddListener(() =>
        {
            HalleyOnline.Service.SignOut();
            OnShow();
        });
        UsernameField.onValueChanged.AddListener(_ => SetError(""));
        PasswordField.onValueChanged.AddListener(_ => SetError(""));
    }

    protected override void OnShow()
    {
        IHalleyOnlineService service = HalleyOnline.Service;
        HalleyProfile user = service.CurrentUser;

        OfflineNotice.SetActive(!service.IsAvailable);
        SignedInGroup.SetActive(user != null);
        SignedOutGroup.SetActive(user == null);
        SetError("");

        int localBest = PlayerPrefs.GetInt("HighScore", 0);
        if (user != null)
        {
            string name = string.IsNullOrEmpty(user.Username) ? "Player" : user.Username;
            AvatarInitial.text = name.Substring(0, 1).ToUpperInvariant();
            ProfileName.text = name;
            ProfileRank.text = user.Rank > 0 ? "#" + user.Rank : "Unranked";
            ProfileBest.text = Mathf.Max(user.BestScore, localBest).ToString();
        }
    }

    private void Submit(bool create)
    {
        if (!Ready()) return;
        string user = UsernameField.text.Trim();
        string pass = PasswordField.text;
        if (user.Length < 3) { SetError("Enter a username of at least 3 characters."); return; }
        if (pass.Length < 6) { SetError("Enter a password of at least 6 characters."); return; }

        _busy = true;
        if (create) HalleyOnline.Service.SignUp(user, pass, OnResult);
        else HalleyOnline.Service.SignIn(user, pass, OnResult);
    }

    private bool Ready()
    {
        if (_busy) return false;
        if (!HalleyOnline.Service.IsAvailable)
        {
            Router.Toast("Online features aren't available yet");
            return false;
        }
        return true;
    }

    private void OnResult(HalleyOnlineResult result)
    {
        _busy = false;
        if (!result.Ok) { SetError(result.Message); return; }
        PasswordField.text = "";
        Router.Toast("Signed in", true);
        OnShow();
    }

    private void SetError(string message)
    {
        ErrorLabel.text = message;
        ErrorLabel.gameObject.SetActive(!string.IsNullOrEmpty(message));
    }
}
