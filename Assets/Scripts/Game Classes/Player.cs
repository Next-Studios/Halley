using System.Collections;
using Halley.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityStandardAssets.ImageEffects;

/// <summary>
/// The comet. Lives on each trail prefab (Assets/Prefabs/Models/Players/0-4),
/// which ShopController instantiates when the scene loads.
///
/// Flow: menu Play sets UIManager.isplay -> first touch starts flying (Go) ->
/// rows are spawned ahead by BlockSpawner -> passing a gap scores ->
/// hitting a bar (or lifting the finger past the grace window) ends the run:
/// either the rewarded-continue offer (once, hits only) or the results.
/// </summary>
public class Player : MonoBehaviour
{
    public enum GameStatus { Start, Go, Stop, Continue };

    #region Shared state (read by other scripts)
    public static GameStatus State;
    public static int Coin = 0, HighScore = 0, score = 0;
    /// <summary>The row the comet crashed into; removed if the player continues.</summary>
    public static GameObject TheCollisionedBlock = null;
    /// <summary>The comet in this scene (pickup magnets fly to it).</summary>
    public static Player Current;
    #endregion

    #region Inspector (values are serialized on the five trail prefabs)
    public Animator PlayerAnim;
    public ScreenAndCamera ScreenAndCam;
    public ParticleSystem Particle;
    public GameObject HoldPanel, Block, UIhandle;
    public Blur CameraBlur;
    [Tooltip("Unused: row spacing now comes from the level's rules.")]
    public float BlockDistance;
    public Text CoinText, ScoreText, _HighScore, LastScoreText;
    public AudioSource music;
    public UIManager UIManager;
    public GameController GameController;
    public Player PlayerCode;
    [Range(0, 0.5f)]
    [Tooltip("Unused: row spacing now comes from the level's rules.")]
    public float BlockDistancePlus;
    #endregion

    private const float LegacyGapRange = 1.55f;

    private BlockSpawner _spawner;
    private Camera _camera;
    private CircleCollider2D _collider;
    private ParticleSystem _ownParticles;
    private GameObject _survivePanel, _hold;
    private Renderer[] _renderers;
    private GameObject _shieldHalo;
    private ContactFilter2D _blockFilter;
    private readonly RaycastHit2D[] _hits = new RaycastHit2D[8];

    private bool _play, _started, _animStarted, _ending;
    private float _graceTimer = -1f;
    private float _minX = -LegacyGapRange, _maxX = LegacyGapRange;

    private void Awake()
    {
        int level = HalleyStore.CurrentLevel;
        LevelDefinition def = LevelCatalog.Get(level);
        if (def != null && def.BlockPrefab != null) Block = def.BlockPrefab;
        else if (GameController != null && GameController.Block != null && GameController.Block.Length > 0)
            Block = GameController.Block[Mathf.Clamp(level, 0, GameController.Block.Length - 1)];
    }

    private void Start()
    {
        Time.timeScale = 1;
        State = GameStatus.Start;
        TheCollisionedBlock = null;

        Current = this;
        _camera = Camera.main;
        _collider = GetComponent<CircleCollider2D>();
        _ownParticles = GetComponent<ParticleSystem>();
        _renderers = System.Array.FindAll(GetComponentsInChildren<Renderer>(), r => r.enabled);
        _hold = GameObject.Find("HoldPanel");
        _survivePanel = GameObject.Find("Survive Panel");
        if (_survivePanel != null)
        {
            ProgressOficial countdown = _survivePanel.GetComponentInChildren<ProgressOficial>();
            if (countdown != null) countdown.Speed = 0;
        }
        ScoreText = FindText("Score");
        LastScoreText = FindText("Last Score Text");
        CoinText = FindText("Coin Text");
        if (ScreenAndCam == null || !ScreenAndCam.gameObject.scene.IsValid())
            ScreenAndCam = _camera != null ? _camera.GetComponent<ScreenAndCamera>() : null;

        _blockFilter = ContactFilter2D.noFilter;
        _blockFilter.useTriggers = false;

        Run.Begin(HalleyStore.CurrentLevel);
        score = 0;
        HighScore = PlayerPrefs.GetInt("HighScore", 0);
        Coin = PlayerPrefs.GetInt("Coin", 0);
        if (ScoreText != null) ScoreText.text = "0";
        if (LastScoreText != null) LastScoreText.text = PlayerPrefs.GetInt("LastScore", 0).ToString();
        if (CoinText != null) CoinText.text = Coin.ToString();

        if (_camera != null)
        {
            float halfWidth = _camera.orthographicSize * _camera.aspect;
            float range = Mathf.Clamp(halfWidth - 1.4f, 0.6f, LegacyGapRange);
            _minX = -range;
            _maxX = range;
        }

        // GameController places the first row at the prefab's own position.
        Vector3 first = Block != null ? Block.transform.position : new Vector3(0f, 8f, 0f);
        _spawner = new BlockSpawner(Block, Run.Rules, first.y, first.x, _minX, _maxX, System.Environment.TickCount);

        PickupArt.Warm();
        _shieldHalo = PickupArt.CreateHalo(transform);
    }

    private void Update()
    {
        if (UIManager.isplay && !_play && State != GameStatus.Stop)
        {
            _play = true;
            if (!_animStarted && PlayerAnim != null) { PlayerAnim.SetTrigger("StartPlay"); _animStarted = true; }
        }
        if (!_play || _ending) return;

        bool touching = Input.touchCount == 1 || (Input.touchCount == 0 && Input.GetMouseButton(0));

        switch (State)
        {
            case GameStatus.Start:
            case GameStatus.Continue:
                if (touching) BeginFlying();
                break;

            case GameStatus.Go:
                if (touching)
                {
                    if (_graceTimer >= 0f) { _graceTimer = -1f; SetBlink(false); GameEvents.RaiseGraceChanged(false); }
                    Steer();
                }
                else
                {
                    if (_graceTimer < 0f) { _graceTimer = 0f; GameEvents.RaiseGraceChanged(true); }
                    _graceTimer += Time.deltaTime;
                    SetBlink(true);
                    if (_graceTimer >= LevelCatalog.Grace * Run.Ability.GraceScale) { SetBlink(false); EndRun(false); return; }
                }
                Run.FlightTime += Time.deltaTime;
                if (Run.ShieldTimeLeft > 0f) Run.ShieldTimeLeft = Mathf.Max(0f, Run.ShieldTimeLeft - Time.deltaTime);
                if (_camera != null) _spawner.FillAhead(_camera.transform.position.y, Run.Score);
                break;
        }

        if (_shieldHalo != null && _shieldHalo.activeSelf != Run.HasShield)
        {
            if (Run.HasShield) PickupArt.FitHalo(_shieldHalo, transform);
            _shieldHalo.SetActive(Run.HasShield);
        }
    }

    private void BeginFlying()
    {
        if (PlayerAnim != null) PlayerAnim.enabled = false;
        if (_ownParticles != null) _ownParticles.Play();
        if (_hold != null) _hold.transform.localScale = Vector3.zero;
        _graceTimer = -1f;
        State = GameStatus.Go;
        if (!_started) { _started = true; GameEvents.RaiseRunStarted(); }
        Steer();
    }

    /// <summary>Move to the finger. With swept collision, stop at the first bar in the way.</summary>
    private void Steer()
    {
        if (_camera == null) return;
        Vector3 pointer = Input.touchCount > 0 ? (Vector3)Input.GetTouch(0).position : Input.mousePosition;
        Plane plane = new Plane(-_camera.transform.forward, transform.position);
        Ray ray = _camera.ScreenPointToRay(pointer);
        float distance;
        if (!plane.Raycast(ray, out distance)) return;
        Vector3 target = ray.GetPoint(distance);

        if (LevelCatalog.Swept && _collider != null)
        {
            Vector2 from = transform.position;
            Vector2 delta = (Vector2)target - from;
            float length = delta.magnitude;
            if (length > 0.0001f)
            {
                float radius = _collider.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
                int count = Physics2D.CircleCast(from, radius, delta / length, _blockFilter, _hits, length);
                int best = -1;
                for (int i = 0; i < count; i++)
                {
                    Collider2D c = _hits[i].collider;
                    if (c == null || c == _collider || c.isTrigger || !c.enabled || !c.CompareTag("Block")) continue;
                    if (best < 0 || _hits[i].distance < _hits[best].distance) best = i;
                }
                if (best >= 0)
                {
                    Vector2 stop = _hits[best].centroid;
                    transform.position = new Vector3(stop.x, stop.y, target.z);
                    HitRow(_hits[best].collider.gameObject, _hits[best].point);
                    return;
                }
            }
        }
        transform.position = target;
    }

    #region Collisions
    private void OnCollisionEnter2D(Collision2D other)
    {
        if (State != GameStatus.Go || _ending) return;
        if (!other.gameObject.CompareTag("Block")) return;
        Vector2 at = other.contactCount > 0 ? other.GetContact(0).point : (Vector2)transform.position;
        HitRow(other.gameObject, at);
    }

    private void HitRow(GameObject row, Vector2 at)
    {
        if (_ending) return;
        // The shield goes first; a revive (Phoenix trail) only saves you when there's no shield.
        bool revive = !Run.HasShield && Run.RevivesLeft > 0;
        if (revive) Run.RevivesLeft--;
        if (Run.HasShield || revive)
        {
            Run.ShieldTimeLeft = 0f;
            foreach (Collider2D c in row.GetComponentsInChildren<Collider2D>()) c.enabled = false;
            Destroy(row);
            GameEvents.RaiseShieldBroken(at);
            return;
        }
        TheCollisionedBlock = row;
        GameEvents.RaiseHit(at);
        EndRun(true);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (State == GameStatus.Stop) return;

        Pickup pickup = other.GetComponent<Pickup>();
        if (pickup != null) { pickup.Collect(); return; }

        if (!other.CompareTag("Block")) return;
        other.enabled = false;

        // Near miss: how much room was left between the comet and the closer bar.
        bool nearMiss = false;
        Blocks row = other.GetComponent<Blocks>();
        int nearBonus = Run.Rules.NearMissBonus + Run.Ability.NearMissBonus;
        if (row != null && _collider != null && nearBonus > 0)
        {
            float radius = _collider.radius * Mathf.Abs(transform.lossyScale.x);
            float room = row.GapWidth * 0.5f - Mathf.Abs(transform.position.x - row.GapCenterX) - radius;
            nearMiss = room < LevelCatalog.NearMiss * Run.Ability.NearMissScale && room > -0.1f;
        }
        Run.NearMissCombo = nearMiss ? Run.NearMissCombo + 1 : 0;

        int before = Run.Score;
        Run.Score += 1 + (nearMiss ? nearBonus : 0);
        score = Run.Score;
        if (ScoreText != null) ScoreText.text = score.ToString();

        float boost = 1f;
        if (Run.DoubleCoinPassesLeft > 0) { boost = 2f; Run.DoubleCoinPassesLeft--; }
        Run.Economy.AddPass(boost);

        if (score > HighScore)
        {
            HighScore = score;
            PlayerPrefs.SetInt("HighScore", HighScore);
            SaveGuard.Seal();
        }

        GameEvents.RaiseScored(score, nearMiss, Run.NearMissCombo);
        int step = LevelCatalog.MilestoneStep;
        if (step > 0 && score / step > before / step) GameEvents.RaiseMilestone(score / step * step);
    }
    #endregion

    #region End of run
    private void EndRun(bool byHit)
    {
        if (_ending) return;
        _ending = true;
        State = GameStatus.Stop;
        _play = false;
        _graceTimer = -1f;
        StartCoroutine(EndRunRoutine(byHit));
    }

    private IEnumerator EndRunRoutine(bool byHit)
    {
        // Let the hit read: shake, burst and sound play before anything covers the screen.
        float pause = byHit && LevelCatalog.Instance != null ? LevelCatalog.Instance.HitPause : (byHit ? 0.4f : 0.15f);
        if (pause > 0f) yield return new WaitForSecondsRealtime(pause);

        PlayerPrefs.SetInt("LastScore", Run.Score);
        int due = Run.Economy.TakeUnpaid();
        if (due > 0) HalleyStore.Add(due);
        Coin = HalleyStore.Coins;
        if (CoinText != null) CoinText.text = Coin.ToString();
        PlayerPrefs.Save();

        _ending = false;
        if (byHit && !SurviveScript.IsWatched && _survivePanel != null)
            UIHandler.ShowSurvivePanel(_survivePanel);
        else
            UIHandler.ShowPauseMenu();

        enabled = false;   // CodeActiver turns us back on if the player continues
    }

    private void OnApplicationPause(bool paused)
    {
        // Leaving the app mid-run used to count as lifting the finger. Now the run waits.
        if (!paused || State != GameStatus.Go || _ending) return;
        State = GameStatus.Continue;
        _graceTimer = -1f;
        SetBlink(false);
        if (_hold != null) _hold.transform.localScale = Vector3.one;
    }
    #endregion

    private void SetBlink(bool on)
    {
        if (_renderers == null) return;
        bool visible = !on || Mathf.Repeat(Time.unscaledTime * 14f, 1f) < 0.5f;
        foreach (Renderer r in _renderers)
            if (r != null && (_shieldHalo == null || r.gameObject != _shieldHalo)) r.enabled = visible;
    }

    private static Text FindText(string name)
    {
        GameObject go = GameObject.Find(name);
        return go != null ? go.GetComponent<Text>() : null;
    }
}
