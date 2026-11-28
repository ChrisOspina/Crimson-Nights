using System;
using System.Collections;
using System.Collections.Generic;
using StarterAssets;
using UnityEngine;
using UnityEngine.Audio;

// Hitscan firearm (revolver, relic shotgun). Fires from the centre of the screen, reloads with R or
// automatically when empty. Reloads draw from a limited reserve, which ammo pickups refill.
// The player carries several; WeaponSwitcher keeps only the equipped one enabled.
[RequireComponent(typeof(StarterAssetsInputs))]
public class Firearm : MonoBehaviour
{
	[Tooltip("Mixer group its sounds play through (filled in by Tools > Crimson Nights > Route Audio To Mixer)")]
	public AudioMixerGroup Output;

	public FirearmData Data;
	[Tooltip("Viewmodel that kicks back when firing")]
	public Transform Viewmodel;
	[Tooltip("Where tracers and the muzzle flash start")]
	public Transform Muzzle;
	[Tooltip("Where spent casings are thrown from, to its right (optional)")]
	public Transform EjectPort;

	public int Ammo { get; private set; }
	public int MagazineSize => Data.MagazineSize;
	public int ReserveAmmo { get; private set; }
	public int MaxReserveAmmo => Data.MaxReserveAmmo;
	public bool IsReloading { get; private set; }

	// raised whenever Ammo, ReserveAmmo or IsReloading changes (for the HUD)
	public event Action Changed;
	// raised once per target damaged by a shot (for the style meter)
	public event Action<AttackHit> Hit;

	private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

	private StarterAssetsInputs _input;
	private PlayerDodge _dodge;
	private CharacterController _controller;
	private Transform _camera;
	private AudioSource _audioSource;
	private float _nextFireTime;
	private float _reloadEndTime;

	private Vector3 _viewmodelRestPos;
	private Quaternion _viewmodelRestRot;
	private float _kick; // 0..1, decays back to rest

	private GameObject _muzzleFlash;

	// pellet hits grouped per target, so one shotgun blast is one damage event
	private struct PelletHits
	{
		public int Count;
		public Vector3 Point;
	}
	private readonly Dictionary<Health, PelletHits> _pelletHits = new Dictionary<Health, PelletHits>();

	// every collider along one pellet, nearest first (a piercing shot keeps going through enemies)
	private readonly RaycastHit[] _rayHits = new RaycastHit[16];
	private readonly HashSet<Health> _pelletTargets = new HashSet<Health>();
	private static readonly IComparer<RaycastHit> NearestFirst = Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));

	private bool _silver; // the Silver Rounds relic is owned and this weapon uses it

	private void Awake()
	{
		_input = GetComponent<StarterAssetsInputs>();
		_dodge = GetComponent<PlayerDodge>();
		_controller = GetComponent<CharacterController>();
		_audioSource = gameObject.AddComponent<AudioSource>();
		_audioSource.outputAudioMixerGroup = Output;
		_audioSource.playOnAwake = false;
		_audioSource.spatialBlend = 0f;

		Ammo = Data.MagazineSize;
		ReserveAmmo = Mathf.Min(Data.StartingReserveAmmo, Data.MaxReserveAmmo);

		if (Viewmodel != null)
		{
			_viewmodelRestPos = Viewmodel.localPosition;
			_viewmodelRestRot = Viewmodel.localRotation;
		}

		CreateMuzzleFlash();
	}

	private void Start()
	{
		_camera = Camera.main != null ? Camera.main.transform : transform;
		Changed?.Invoke();
	}

	private void OnEnable()
	{
		RefreshRelics();
		GameProgress.RelicUnlocked += OnRelicUnlocked;
		// drawn with an empty magazine: start loading straight away
		if (_camera != null && Ammo <= 0) StartReload();
	}

	private void OnRelicUnlocked(string relicId) => RefreshRelics();

	private void RefreshRelics()
	{
		_silver = Data != null && Data.SilverRelic != null && Data.SilverRelic.Owned;
	}

	private void OnDisable()
	{
		GameProgress.RelicUnlocked -= OnRelicUnlocked;
		StopAllCoroutines();
		if (_muzzleFlash != null) _muzzleFlash.SetActive(false);

		// holstering cancels a reload in progress
		if (IsReloading)
		{
			IsReloading = false;
			Changed?.Invoke();
		}
	}

	private void Update()
	{
		if (IsReloading && Time.time >= _reloadEndTime)
		{
			IsReloading = false;
			int loaded = Mathf.Min(Data.MagazineSize - Ammo, ReserveAmmo);
			Ammo += loaded;
			ReserveAmmo -= loaded;
			Changed?.Invoke();
		}

		if (_input.reload)
		{
			_input.reload = false;
			StartReload();
		}

		if (_input.fire)
		{
			_input.fire = false;
			TryFire();
		}

		UpdateViewmodel();
	}

	private void TryFire()
	{
		if (IsReloading || Time.time < _nextFireTime) return;

		if (Ammo <= 0)
		{
			PlayClip(Data.EmptyClip);
			StartReload();
			return;
		}

		_nextFireTime = Time.time + Data.FireInterval;
		Ammo--;
		Changed?.Invoke();

		Vector3 origin = _camera.position;
		Vector3 tracerStart = Muzzle != null ? Muzzle.position : origin;
		bool anyHit = false;
		Vector3 firstHitPoint = Vector3.zero;
		_pelletHits.Clear();

		// silver goes through enemies (not walls); everything else stops at the first thing it hits
		int pierce = _silver ? Mathf.Max(0, Data.SilverPierce) : 0;

		for (int i = 0; i < Data.PelletCount; i++)
		{
			Vector3 direction = PelletDirection();
			Vector3 end = origin + direction * Data.Range;

			int count = Physics.RaycastNonAlloc(origin, direction, _rayHits, Data.Range, Data.HitMask, QueryTriggerInteraction.Ignore);
			Array.Sort(_rayHits, 0, count, NearestFirst);
			_pelletTargets.Clear();
			int passedThrough = 0;
			for (int h = 0; h < count; h++)
			{
				RaycastHit hit = _rayHits[h];
				Health health = hit.collider.GetComponentInParent<Health>();
				// another collider of an enemy this pellet already hit
				if (health != null && !_pelletTargets.Add(health)) continue;

				end = hit.point;
				if (!anyHit)
				{
					anyHit = true;
					firstHitPoint = hit.point;
				}

				if (health != null)
				{
					_pelletHits.TryGetValue(health, out PelletHits hits);
					if (hits.Count == 0) hits.Point = hit.point;
					hits.Count++;
					_pelletHits[health] = hits;
				}

				SpawnImpact(hit, health != null);
				if (health == null || passedThrough >= pierce) break;
				passedThrough++;
			}

			SpawnTracer(tracerStart, end);
		}

		// one damage event per target, with every pellet that hit it added up (so close shotgun blasts stagger)
		float multiplier = _dodge != null ? _dodge.DamageMultiplier : 1f;
		float stagger = _silver ? Data.SilverStagger : Data.Stagger;
		foreach (KeyValuePair<Health, PelletHits> pair in _pelletHits)
		{
			if (pair.Key.IsDead) continue;
			int count = pair.Value.Count;
			Vector3 point = pair.Value.Point;
			Vector3 direction = (point - origin).normalized;
			pair.Key.TakeDamage(new DamageInfo(Data.Damage * count * multiplier, point, direction,
				Data.Knockback * count, gameObject, stagger * count, _silver ? DamageType.Silver : DamageType.Bullet));
			Hit?.Invoke(new AttackHit(pair.Key, Data.DisplayName, Data.DisplayName, false, false));
		}
		_pelletHits.Clear();

		if (anyHit && Data.ImpactClip != null) OneShotSound.PlayAt(Data.ImpactClip, firstHitPoint, Output);

		StartCoroutine(FlashMuzzle());
		FX.Spawn(Data.MuzzleFX, Muzzle);
		EjectCasing();
		PlayClip(Data.FireClip);
		_kick = 1f;

		if (Ammo <= 0) StartReload();
	}

	// camera forward, tilted by a random amount inside the spread cone
	private Vector3 PelletDirection()
	{
		if (Data.SpreadAngle <= 0f) return _camera.forward;

		Vector2 offset = UnityEngine.Random.insideUnitCircle * Mathf.Tan(Data.SpreadAngle * Mathf.Deg2Rad);
		return (_camera.forward + _camera.right * offset.x + _camera.up * offset.y).normalized;
	}

	private void StartReload()
	{
		if (IsReloading || Ammo >= Data.MagazineSize || ReserveAmmo <= 0) return;

		IsReloading = true;
		_reloadEndTime = Time.time + Data.ReloadTime;
		PlayClip(Data.ReloadClip);
		Changed?.Invoke();
	}

	// Adds spare rounds up to the reserve limit and returns how many were taken
	public int AddReserveAmmo(int amount)
	{
		int added = Mathf.Clamp(Data.MaxReserveAmmo - ReserveAmmo, 0, Mathf.Max(0, amount));
		if (added == 0) return 0;

		ReserveAmmo += added;
		Changed?.Invoke();

		// picked up ammo with an empty gun in hand: load it straight away (holstered ones load when drawn)
		if (Ammo <= 0 && isActiveAndEnabled) StartReload();
		return added;
	}

	private void UpdateViewmodel()
	{
		if (Viewmodel == null) return;

		_kick = Mathf.MoveTowards(_kick, 0f, Time.deltaTime * 8f);

		// tilt the gun down while reloading
		float reloadTilt = IsReloading ? 35f : 0f;

		Vector3 targetPos = _viewmodelRestPos + Vector3.back * (Data.KickDistance * _kick);
		Quaternion targetRot = _viewmodelRestRot * Quaternion.Euler(-Data.KickAngle * _kick + reloadTilt, 0f, 0f);

		Viewmodel.localPosition = targetPos;
		Viewmodel.localRotation = Quaternion.Slerp(Viewmodel.localRotation, targetRot, Time.deltaTime * 20f);
	}

	private void CreateMuzzleFlash()
	{
		if (Muzzle == null) return;

		_muzzleFlash = new GameObject("MuzzleFlash");
		_muzzleFlash.transform.SetParent(Muzzle, false);

		// the particle MuzzleFX replaces the placeholder cube; the light stays either way
		if (Data.MuzzleFX == null)
		{
			GameObject quad = CreateFxCube("Flash", new Color(1f, 0.8f, 0.4f), 0.12f);
			quad.transform.SetParent(_muzzleFlash.transform, false);
		}

		Light flashLight = _muzzleFlash.AddComponent<Light>();
		flashLight.type = LightType.Point;
		flashLight.color = new Color(1f, 0.75f, 0.4f);
		flashLight.range = 6f;
		flashLight.intensity = 3f;

		_muzzleFlash.SetActive(false);
	}

	private IEnumerator FlashMuzzle()
	{
		if (_muzzleFlash == null) yield break;
		_muzzleFlash.SetActive(true);
		yield return new WaitForSeconds(0.04f);
		_muzzleFlash.SetActive(false);
	}

	// throws a spent round out to the right, carried along with the player so it doesn't fall behind a strafe
	private void EjectCasing()
	{
		if (Data.CasingPrefab == null || EjectPort == null) return;

		GameObject casing = Instantiate(Data.CasingPrefab, EjectPort.position, EjectPort.rotation);
		Collider casingCollider = casing.GetComponentInChildren<Collider>();
		if (casingCollider != null && _controller != null) Physics.IgnoreCollision(casingCollider, _controller);

		Rigidbody body = casing.GetComponent<Rigidbody>();
		if (body == null) return;
		Vector3 velocity = EjectPort.right * (Data.EjectSpeed.x * UnityEngine.Random.Range(0.8f, 1.2f))
			+ EjectPort.up * (Data.EjectSpeed.y * UnityEngine.Random.Range(0.8f, 1.2f))
			- EjectPort.forward * 0.3f;
		if (_controller != null) velocity += _controller.velocity;
		body.linearVelocity = velocity;
		body.angularVelocity = UnityEngine.Random.insideUnitSphere * 25f;
	}

	private void SpawnTracer(Vector3 from, Vector3 to)
	{
		GameObject tracer = new GameObject("Tracer");
		LineRenderer line = tracer.AddComponent<LineRenderer>();
		line.positionCount = 2;
		line.SetPosition(0, from);
		line.SetPosition(1, to);
		line.startWidth = 0.02f;
		line.endWidth = 0.01f;
		line.sharedMaterial = Data.FxMaterial;
		line.startColor = new Color(1f, 0.9f, 0.6f, 1f);
		line.endColor = new Color(1f, 0.9f, 0.6f, 0.2f);
		line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		Destroy(tracer, Data.TracerDuration);
	}

	private void SpawnImpact(RaycastHit hit, bool hitHealth)
	{
		if (Data.ImpactFX != null)
		{
			// anything with Health (enemies) shows its own blood, so sparks are for walls, floors and props
			if (!hitHealth) FX.Spawn(Data.ImpactFX, hit.point + hit.normal * 0.02f, hit.normal);
			return;
		}

		GameObject impact = CreateFxCube("Impact", hitHealth ? new Color(1f, 0.2f, 0.2f) : new Color(1f, 0.85f, 0.5f), 0.08f);
		impact.transform.position = hit.point;
		impact.transform.rotation = UnityEngine.Random.rotation;
		Destroy(impact, 0.4f);
	}

	private GameObject CreateFxCube(string name, Color color, float size)
	{
		GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
		cube.name = name;
		Destroy(cube.GetComponent<Collider>());
		cube.transform.localScale = Vector3.one * size;

		MeshRenderer meshRenderer = cube.GetComponent<MeshRenderer>();
		meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		if (Data.FxMaterial != null) meshRenderer.sharedMaterial = Data.FxMaterial;

		var block = new MaterialPropertyBlock();
		block.SetColor(BaseColorId, color);
		meshRenderer.SetPropertyBlock(block);
		return cube;
	}

	private void PlayClip(AudioClip clip)
	{
		if (clip != null) _audioSource.PlayOneShot(clip);
	}
}
