using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

// A Vampire Bat Swarm: weak bats circling the player, diving in one at a time to bite. Each bat is its own
// one-hit target (Bat, with its own Health on the Enemy layer), so guns, punches and the style meter's
// multi-kills work on them as on any enemy. The swarm's own Health is what encounters and spawners count: it
// dies when the last bat does, and only then drops the swarm's loot. Flies freely (no NavMesh).
// Tuning comes from an EnemyData: MaxHealth per bat, MoveSpeed, Acceleration, DetectionRange, Strike.Damage
// (a bite), Strike.WindUpTime (the screech before a dive), Strike.RecoverTime (pulling away after), ShriekClips
// (pitched up into screeches), HitFX (a bat bursting), BiteFX, AttackHitClip and the drop table.
[RequireComponent(typeof(Health))]
public class BatSwarm : MonoBehaviour
{
	[Tooltip("Mixer group its sounds play through (filled in by Tools > Crimson Nights > Route Audio To Mixer)")]
	public AudioMixerGroup Output;

	public EnemyData Data;
	[Tooltip("Bat body and wings (double-sided); tinted through _BaseColor")]
	public Material BatMaterial;
	public int Count = 10;
	[Tooltip("Wingspan in metres")]
	public float BatSize = 0.5f;
	public float SpawnRadius = 1.2f;

	[Header("Flight")]
	public float OrbitRadius = 4f;
	[Tooltip("Height above the player's feet the bats circle at")]
	public Vector2 OrbitHeight = new Vector2(1.6f, 3.2f);
	public float DiveSpeed = 11f;
	[Tooltip("Seconds between one bat diving and the next (random in this range)")]
	public Vector2 DiveInterval = new Vector2(0.7f, 1.6f);
	[Tooltip("Bats bounce off what's on these layers instead of flying through it")]
	public LayerMask Obstacles = 1;

	public int Alive => _bats.Count;
	public Transform Player { get; private set; }
	// where the bats aim their bites
	public Vector3 PlayerHead => _camera != null ? _camera.transform.position : Player.position + Vector3.up * 1.5f;

	private readonly List<Bat> _bats = new List<Bat>();
	private Health _health;
	private Health _playerHealth;
	private Camera _camera;
	private AudioSource _voice;
	private bool _awake;
	private float _nextDiveTime;

	private void Awake()
	{
		_health = GetComponent<Health>();
		// nothing hits the swarm itself (it has no collider); it dies with its last bat
		_health.ResetHealth(1f);
		_health.Invulnerable = true;

		_voice = gameObject.AddComponent<AudioSource>();
		_voice.outputAudioMixerGroup = Output;
		_voice.playOnAwake = false;
		_voice.spatialBlend = 1f;
		_voice.minDistance = 3f;
		_voice.maxDistance = 30f;
		_voice.rolloffMode = AudioRolloffMode.Linear;
	}

	private void Start()
	{
		GameObject player = GameObject.FindGameObjectWithTag("Player");
		if (player != null)
		{
			Player = player.transform;
			_playerHealth = player.GetComponent<Health>();
		}
		_camera = Camera.main;

		for (int i = 0; i < Count; i++)
		{
			Vector3 position = transform.position + Vector3.up + Random.insideUnitSphere * SpawnRadius;
			_bats.Add(Bat.Create(this, position, BatMaterial, BatSize, Data != null ? Data.MaxHealth : 1f));
		}
		_nextDiveTime = Time.time + Random.Range(DiveInterval.x, DiveInterval.y) + 1f;
	}

	private void Update()
	{
		if (_bats.Count == 0 || Player == null || Data == null) return;

		bool playerAlive = _playerHealth == null || !_playerHealth.IsDead;
		if (!_awake)
		{
			if (!playerAlive || Vector3.Distance(Player.position, transform.position) > Data.DetectionRange) return;
			_awake = true;
			Screech(transform.position, 1f);
		}

		// one at a time, a circling bat peels off and dives
		if (playerAlive && Time.time >= _nextDiveTime)
		{
			_nextDiveTime = Time.time + Random.Range(DiveInterval.x, DiveInterval.y);
			Bat diver = PickDiver();
			if (diver != null) diver.BeginDive();
		}

		Vector3 centre = Vector3.zero;
		foreach (Bat bat in _bats)
		{
			bat.Tick(Time.deltaTime, playerAlive);
			centre += bat.transform.position;
		}
		// the swarm's position follows its bats (the voice, and where an encounter's reward lands), without
		// dragging them along: bats keep their own world positions
		centre /= _bats.Count;
		Vector3 shift = centre - transform.position;
		transform.position = centre;
		foreach (Bat bat in _bats) bat.transform.position -= shift;
	}

	private Bat PickDiver()
	{
		int start = Random.Range(0, _bats.Count);
		for (int i = 0; i < _bats.Count; i++)
		{
			Bat bat = _bats[(start + i) % _bats.Count];
			if (bat.IsCircling) return bat;
		}
		return null;
	}

	// ---------------------------------------------------------------- called by bats

	public bool IsAwake => _awake;

	internal void Screech(Vector3 at, float volume)
	{
		if (Data == null || Data.ShriekClips == null || Data.ShriekClips.Length == 0) return;
		AudioClip clip = Data.ShriekClips[Random.Range(0, Data.ShriekClips.Length)];
		if (clip == null) return;
		_voice.pitch = Random.Range(1.8f, 2.4f);
		_voice.PlayOneShot(clip, Data.ShriekVolume * volume);
	}

	// returns true if the bite did damage (false while the player's dodge i-frames are up)
	internal bool Bite(Vector3 from)
	{
		if (_playerHealth == null || _playerHealth.IsDead) return false;

		Vector3 direction = (PlayerHead - from).normalized;
		float before = _playerHealth.Current;
		_playerHealth.TakeDamage(new DamageInfo(Data.Strike.Damage, PlayerHead, direction, 0f, gameObject));
		if (_playerHealth.Current >= before) return false;

		if (Data.AttackHitClip != null) OneShotSound.PlayAt(Data.AttackHitClip, from, Output, 0.6f);
		FX.Spawn(Data.BiteFX, PlayerHead - direction * 0.6f + Vector3.down * 0.15f, direction);
		return true;
	}

	internal void OnBatDied(Bat bat)
	{
		_bats.Remove(bat);
		if (Data != null) FX.Spawn(Data.HitFX, bat.transform.position, Vector3.down);
		if (_bats.Count > 0) return;

		// the last one: the swarm dies where it fell, and drops its loot there
		transform.position = bat.transform.position;
		if (Data != null) EnemyLoot.Drop(Data, FloorBelow(bat.transform.position), Player != null ? Player.gameObject : null);
		_health.Invulnerable = false;
		_health.TakeDamage(new DamageInfo(_health.Current + 1f, transform.position, Vector3.down, 0f, gameObject));
		Destroy(gameObject, 2f);
	}

	private static Vector3 FloorBelow(Vector3 point)
	{
		return Physics.Raycast(point, Vector3.down, out RaycastHit hit, 10f, 1, QueryTriggerInteraction.Ignore) ? hit.point : point;
	}
}
