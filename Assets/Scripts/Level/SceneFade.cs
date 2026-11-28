using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Fades the screen to black, loads a scene, then fades back in on the other side. Builds its own overlay and
// survives the load, so it needs no scene wiring. Runs on unscaled time, so slow motion can't stretch it.
public class SceneFade : MonoBehaviour
{
	private const float DefaultHold = 2f;
	private const float FadeTime = 1.2f;

	private Image _black;
	private string _scene;
	private float _hold;

	// `hold` is how long to wait before fading out (time to read the exit's last line)
	public static void FadeOutAndLoad(string sceneName, float hold = DefaultHold)
	{
		if (FindAnyObjectByType<SceneFade>() != null) return;
		var fade = new GameObject("SceneFade").AddComponent<SceneFade>();
		fade._scene = sceneName;
		fade._hold = hold;
		DontDestroyOnLoad(fade.gameObject);
	}

	private void Start()
	{
		Build();
		StartCoroutine(Run());
	}

	private IEnumerator Run()
	{
		yield return new WaitForSecondsRealtime(_hold);
		yield return Fade(0f, 1f);

		// a scene load doesn't refocus the window, so Starter Assets won't lock the cursor again by itself
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
		AsyncOperation load = SceneManager.LoadSceneAsync(_scene);
		while (load != null && !load.isDone) yield return null;

		// a beat in the dark while the new level settles (its NavMesh bakes in Awake)
		yield return new WaitForSecondsRealtime(0.3f);
		yield return Fade(1f, 0f);
		Destroy(gameObject);
	}

	private IEnumerator Fade(float from, float to)
	{
		for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
		{
			_black.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / FadeTime));
			yield return null;
		}
		_black.color = new Color(0f, 0f, 0f, to);
	}

	private void Build()
	{
		var canvasGO = new GameObject("SceneFadeCanvas", typeof(Canvas));
		canvasGO.transform.SetParent(transform, false);
		var canvas = canvasGO.GetComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 200; // over everything, the end screen and pause menu included

		_black = new GameObject("Black", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
		_black.transform.SetParent(canvasGO.transform, false);
		_black.color = Color.clear;
		_black.raycastTarget = false;
		RectTransform rect = _black.rectTransform;
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
	}
}
