using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

// The mixer's four volume controls (its exposed parameters volMaster, volSFX, volMusic and volAmbiance), saved
// between sessions in PlayerPrefs as 0..1. Put one in every scene with sound: it applies the saved volumes on
// start (the builders add one to the museum and the arena; the menu needs one by hand).
// For an options menu, assign the sliders below (range 0..1) and it fills them in and listens to them itself,
// or call SetMaster/SetSFX/SetMusic/SetAmbiance from a slider's On Value Changed (Dynamic float).
public class MixerVolumes : MonoBehaviour
{
	public const string MasterParam = "volMaster";
	public const string SFXParam = "volSFX";
	public const string MusicParam = "volMusic";
	public const string AmbianceParam = "volAmbiance";

	// the lowest the mixer goes, in dB (a slider at 0 is silent)
	private const float MinDecibels = -80f;

	public AudioMixer Mixer;

	[Header("Sliders (optional)")]
	public Slider MasterSlider;
	public Slider SFXSlider;
	public Slider MusicSlider;
	public Slider AmbianceSlider;

	// the mixer ignores SetFloat during Awake, so this waits for Start
	private void Start()
	{
		Apply(MasterParam);
		Apply(SFXParam);
		Apply(MusicParam);
		Apply(AmbianceParam);

		Bind(MasterSlider, MasterParam);
		Bind(SFXSlider, SFXParam);
		Bind(MusicSlider, MusicParam);
		Bind(AmbianceSlider, AmbianceParam);
	}

	public void SetMaster(float volume) => Set(MasterParam, volume);
	public void SetSFX(float volume) => Set(SFXParam, volume);
	public void SetMusic(float volume) => Set(MusicParam, volume);
	public void SetAmbiance(float volume) => Set(AmbianceParam, volume);

	// the saved volume for a parameter, 0..1 (1 if never set)
	public static float Get(string param)
	{
		return PlayerPrefs.GetFloat(param, 1f);
	}

	public void Set(string param, float volume)
	{
		volume = Mathf.Clamp01(volume);
		PlayerPrefs.SetFloat(param, volume);
		Apply(param);
	}

	private void Apply(string param)
	{
		if (Mixer == null) return;
		if (!Mixer.SetFloat(param, ToDecibels(Get(param))))
		{
			Debug.LogWarning($"[MixerVolumes] {Mixer.name} has no exposed parameter '{param}'.", this);
		}
	}

	private void Bind(Slider slider, string param)
	{
		if (slider == null) return;
		slider.minValue = 0f;
		slider.maxValue = 1f;
		slider.SetValueWithoutNotify(Get(param));
		slider.onValueChanged.AddListener(volume => Set(param, volume));
	}

	private void OnDisable()
	{
		PlayerPrefs.Save();
	}

	// sliders are linear, the mixer's volume is in dB
	private static float ToDecibels(float volume)
	{
		return volume <= 0.0001f ? MinDecibels : Mathf.Max(MinDecibels, Mathf.Log10(volume) * 20f);
	}
}
