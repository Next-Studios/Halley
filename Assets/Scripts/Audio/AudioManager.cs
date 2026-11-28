using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Music ("SFX" in the old naming) and sound-effect mute switches, saved as
/// PlayerPrefs "MuteSFX" / "MuteAudioEffects" = "Mute" | "UnMute". The mixer
/// snapshot only changes when a switch changes, not every frame.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public float Fading = 1f;
    public AudioMixerSnapshot UnMuteAll;
    public AudioMixerSnapshot MuteAll;
    public AudioMixerSnapshot MuteSFX;
    public AudioMixerSnapshot MuteAudioEffects;
    public GameObject MuteSFXbtn, MuteEffectbtn, UnMuteSFXbtn, UnMuteEffectbtn;

    public static bool MusicMuted { get { return PlayerPrefs.GetString("MuteSFX") == "Mute"; } }
    public static bool EffectsMuted { get { return PlayerPrefs.GetString("MuteAudioEffects") == "Mute"; } }

    private void Start()
    {
        RefreshButtons();
        Apply(0f);
    }

    public void MuteSFXAction() { Set("MuteSFX", true); }
    public void UnMuteSFXAction() { Set("MuteSFX", false); }
    public void MuteAudioEffectsAction() { Set("MuteAudioEffects", true); }
    public void UnMuteAudioEffectsAction() { Set("MuteAudioEffects", false); }

    private void Set(string key, bool mute)
    {
        PlayerPrefs.SetString(key, mute ? "Mute" : "UnMute");
        PlayerPrefs.Save();
        RefreshButtons();
        Apply(Fading);
    }

    private void Apply(float fade)
    {
        bool music = MusicMuted, effects = EffectsMuted;
        AudioMixerSnapshot target = music && effects ? MuteAll
                                  : music ? MuteSFX
                                  : effects ? MuteAudioEffects
                                  : UnMuteAll;
        if (target != null) target.TransitionTo(fade);
    }

    private void RefreshButtons()
    {
        bool music = MusicMuted, effects = EffectsMuted;
        if (MuteSFXbtn != null) MuteSFXbtn.SetActive(!music);
        if (UnMuteSFXbtn != null) UnMuteSFXbtn.SetActive(music);
        if (MuteEffectbtn != null) MuteEffectbtn.SetActive(!effects);
        if (UnMuteEffectbtn != null) UnMuteEffectbtn.SetActive(effects);
    }
}
