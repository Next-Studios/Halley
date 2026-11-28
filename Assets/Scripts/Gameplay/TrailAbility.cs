/// <summary>
/// What a trail does besides looking good. Every value defaults to "no
/// effect"; a trail sets only the ones it changes. Read through Run.Ability.
/// </summary>
public class TrailAbility
{
    public string Title = "";
    public string Description = "";

    /// <summary>Lift-finger grace window x this.</summary>
    public float GraceScale = 1f;
    /// <summary>Coins earned x this (on top of the level's multiplier).</summary>
    public float CoinScale = 1f;
    /// <summary>Near-miss distance x this.</summary>
    public float NearMissScale = 1f;
    /// <summary>Extra points per near miss.</summary>
    public int NearMissBonus;
    /// <summary>Pickup spawn chance x this.</summary>
    public float PickupScale = 1f;
    /// <summary>Crashes survived per run (without a shield).</summary>
    public int Revives;
    /// <summary>Pickups within this many world units fly to the comet. 0 = off.</summary>
    public float MagnetRadius;
    /// <summary>Shield and double-coin durations x this.</summary>
    public float PowerUpScale = 1f;
    /// <summary>Gap width x this.</summary>
    public float GapScale = 1f;

    public static readonly TrailAbility None = new TrailAbility();
}
