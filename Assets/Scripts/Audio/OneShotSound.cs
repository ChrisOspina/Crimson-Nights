using UnityEngine;
using UnityEngine.Audio;

// One-shot 3D sounds at a point, like AudioSource.PlayClipAtPoint but through a mixer group (PlayClipAtPoint
// can't route to one, so its sounds would skip the SFX volume).
public static class OneShotSound
{
	public static void PlayAt(AudioClip clip, Vector3 position, AudioMixerGroup group, float volume = 1f)
	{
		if (clip == null) return;

		var go = new GameObject("One shot audio");
		go.transform.position = position;
		var source = go.AddComponent<AudioSource>();
		source.clip = clip;
		source.outputAudioMixerGroup = group;
		source.spatialBlend = 1f;
		source.volume = volume;
		source.Play();
		// audio runs in real time, Destroy in scaled time (same sum PlayClipAtPoint uses, so slow motion can't cut it off)
		Object.Destroy(go, clip.length * Mathf.Max(Time.timeScale, 0.01f));
	}
}
