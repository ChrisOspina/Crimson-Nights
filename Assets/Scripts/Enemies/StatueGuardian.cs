using UnityEngine;
using UnityEngine.Audio;

// An Animated Museum Guardian: a gargoyle statue that only moves while nobody is looking at it. While the
// player can see it (on screen, in range, not behind a wall) it holds its EnemyController still, mid-stride or
// mid-swing, and the moment they look away it carries on. Stone shrugs off ordinary bullets; silver, punches
// and everything else hurt it fully.
[RequireComponent(typeof(EnemyController))]
public class StatueGuardian : MonoBehaviour
{
	[Tooltip("Mixer group its sounds play through (filled in by Tools > Crimson Nights > Route Audio To Mixer)")]
	public AudioMixerGroup Output;

	[Tooltip("Frozen while the player can see it within this many metres")]
	public float SightRange = 35f;
	[Tooltip("What blocks the player's view of it (walls, pillars): Default")]
	public LayerMask SightBlockers = 1;
	[Tooltip("Share of damage taken from ordinary bullets")]
	[Range(0f, 1f)] public float BulletDamageScale = 0.3f;
	[Tooltip("Optional stone-grinding loop, heard while it moves")]
	public AudioClip MoveLoop;
	public float MoveLoopVolume = 0.6f;

	public bool IsSeen { get; private set; }

	private EnemyController _enemy;
	private Health _health;
	private Collider _collider;
	private Camera _camera;
	private AudioSource _grind;

	private void Awake()
	{
		_enemy = GetComponent<EnemyController>();
		_health = GetComponent<Health>();
		_collider = GetComponent<Collider>();
		_health.DamageScale = ScaleDamage;

		if (MoveLoop != null)
		{
			_grind = gameObject.AddComponent<AudioSource>();
			_grind.outputAudioMixerGroup = Output;
			_grind.clip = MoveLoop;
			_grind.loop = true;
			_grind.playOnAwake = false;
			_grind.spatialBlend = 1f;
			_grind.minDistance = 2f;
			_grind.maxDistance = 25f;
			_grind.rolloffMode = AudioRolloffMode.Linear;
			_grind.volume = 0f;
		}
	}

	private float ScaleDamage(DamageInfo info)
	{
		return info.Type == DamageType.Bullet ? BulletDamageScale : 1f;
	}

	private void Update()
	{
		EnemyController.State state = _enemy.CurrentState;
		if (state == EnemyController.State.Dead)
		{
			if (_grind != null) _grind.Stop();
			enabled = false;
			return;
		}

		IsSeen = CanBeSeen();
		// asleep (Idle) it doesn't move anyway; once awake, being watched holds it, looking away lets it go
		if (IsSeen && state != EnemyController.State.Idle && state != EnemyController.State.Scripted) _enemy.Hold();
		else if (!IsSeen && state == EnemyController.State.Scripted) _enemy.Release();

		UpdateGrind(_enemy.CurrentState == EnemyController.State.Chase || _enemy.CurrentState == EnemyController.State.Lunge);
	}

	// on screen, within range, and a clear line from the camera to its head, middle or feet
	private bool CanBeSeen()
	{
		if (_camera == null) _camera = Camera.main;
		if (_camera == null) return false;

		Bounds bounds = _collider != null ? _collider.bounds : new Bounds(transform.position + Vector3.up, Vector3.one * 2f);
		Vector3 eye = _camera.transform.position;
		foreach (Vector3 point in new[] { bounds.center, new Vector3(bounds.center.x, bounds.max.y - 0.1f, bounds.center.z), new Vector3(bounds.center.x, bounds.min.y + 0.2f, bounds.center.z) })
		{
			Vector3 view = _camera.WorldToViewportPoint(point);
			if (view.z <= 0f || view.z > SightRange) continue;
			if (view.x < 0f || view.x > 1f || view.y < 0f || view.y > 1f) continue;
			if (!Physics.Linecast(eye, point, SightBlockers, QueryTriggerInteraction.Ignore)) return true;
		}
		return false;
	}

	private void UpdateGrind(bool moving)
	{
		if (_grind == null) return;
		if (moving && !_grind.isPlaying) _grind.Play();
		_grind.volume = Mathf.MoveTowards(_grind.volume, moving ? MoveLoopVolume : 0f, Time.deltaTime * 6f);
		if (!moving && _grind.volume <= 0f && _grind.isPlaying) _grind.Pause();
	}
}
