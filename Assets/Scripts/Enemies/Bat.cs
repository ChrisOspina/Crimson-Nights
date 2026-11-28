using UnityEngine;

// One bat of a BatSwarm: circles the player, and when the swarm picks it, screeches (a flash of red), dives at
// the player's head, bites, and pulls away. One hit kills it. Built in code (a diamond body and two flapping
// wings), so it needs no model. The swarm drives it through Tick.
public class Bat : MonoBehaviour
{
	private enum Mode { Circle, Tell, Dive, Retreat }

	private const int EnemyLayer = 9;
	private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
	private static readonly Color Body = new Color(0.12f, 0.08f, 0.08f);
	private static readonly Color TellColor = new Color(1f, 0.1f, 0.05f);
	private static Mesh _bodyMesh;
	private static Mesh _wingMesh;

	public bool IsCircling => _mode == Mode.Circle;

	private BatSwarm _swarm;
	private Health _health;
	private Transform _leftWing;
	private Transform _rightWing;
	private Renderer[] _renderers;
	private MaterialPropertyBlock _block;

	private Mode _mode = Mode.Circle;
	private float _timer;
	private Vector3 _velocity;
	private float _angle;
	private float _orbitSpeed;
	private float _height;
	private float _radius;
	private float _flap;
	private float _radiusCollider;

	internal static Bat Create(BatSwarm swarm, Vector3 position, Material material, float size, float maxHealth)
	{
		var go = new GameObject("Bat");
		go.layer = EnemyLayer;
		go.transform.SetParent(swarm.transform, true);
		go.transform.position = position;

		var collider = go.AddComponent<SphereCollider>();
		collider.radius = size * 0.45f;
		// a moving collider wants a kinematic body
		var body = go.AddComponent<Rigidbody>();
		body.isKinematic = true;
		body.useGravity = false;

		var health = go.AddComponent<Health>();
		health.ResetHealth(maxHealth);

		var bat = go.AddComponent<Bat>();
		bat._swarm = swarm;
		bat._health = health;
		bat._radiusCollider = collider.radius;
		bat.BuildVisual(material, size);
		health.Died += bat.OnDied;
		return bat;
	}

	private void BuildVisual(Material material, float size)
	{
		EnsureMeshes();
		_block = new MaterialPropertyBlock();

		Transform bodyPart = AddPart("Body", _bodyMesh, material, transform);
		bodyPart.localScale = Vector3.one * size;
		_leftWing = new GameObject("WingL").transform;
		_leftWing.SetParent(transform, false);
		AddPart("Wing", _wingMesh, material, _leftWing).localScale = new Vector3(-size, size, size);
		_rightWing = new GameObject("WingR").transform;
		_rightWing.SetParent(transform, false);
		AddPart("Wing", _wingMesh, material, _rightWing).localScale = Vector3.one * size;
		_renderers = GetComponentsInChildren<Renderer>();

		_angle = Random.Range(0f, Mathf.PI * 2f);
		_orbitSpeed = Random.Range(0.8f, 1.4f) * (Random.value < 0.5f ? -1f : 1f);
		_flap = Random.Range(0f, 10f);
		SetColor(Body);
	}

	private static Transform AddPart(string name, Mesh mesh, Material material, Transform parent)
	{
		var part = new GameObject(name);
		part.layer = EnemyLayer;
		part.transform.SetParent(parent, false);
		part.AddComponent<MeshFilter>().sharedMesh = mesh;
		var renderer = part.AddComponent<MeshRenderer>();
		renderer.sharedMaterial = material;
		renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		return part.transform;
	}

	internal void BeginDive()
	{
		_mode = Mode.Tell;
		_timer = _swarm.Data.Strike.WindUpTime;
		_swarm.Screech(transform.position, 0.5f);
	}

	internal void Tick(float deltaTime, bool playerAlive)
	{
		EnemyData data = _swarm.Data;
		Vector3 head = _swarm.PlayerHead;
		Vector3 feet = _swarm.Player.position;
		_timer -= deltaTime;
		float speed = data.MoveSpeed;
		Vector3 target;

		if (!playerAlive && _mode != Mode.Circle) _mode = Mode.Retreat;

		switch (_mode)
		{
			case Mode.Tell:
				// hangs in the air, shivering, then goes
				target = transform.position + Random.insideUnitSphere * 0.3f;
				speed = 2f;
				if (_timer <= 0f)
				{
					_mode = Mode.Dive;
					_timer = 1.5f;
				}
				break;

			case Mode.Dive:
				target = head;
				speed = _swarm.DiveSpeed;
				if (Vector3.Distance(transform.position, head) < 0.7f)
				{
					_swarm.Bite(transform.position);
					StartRetreat();
				}
				else if (_timer <= 0f) StartRetreat();
				break;

			case Mode.Retreat:
				target = transform.position + (transform.position - head).normalized * 3f + Vector3.up * 2f;
				if (_timer <= 0f) _mode = Mode.Circle;
				break;

			default:
				_angle += _orbitSpeed * deltaTime;
				if (_height <= 0f || Random.value < deltaTime * 0.3f)
				{
					_height = Random.Range(_swarm.OrbitHeight.x, _swarm.OrbitHeight.y);
					_radius = _swarm.OrbitRadius * Random.Range(0.7f, 1.2f);
				}
				target = feet + new Vector3(Mathf.Cos(_angle), 0f, Mathf.Sin(_angle)) * _radius + Vector3.up * _height;
				break;
		}

		Steer(target, speed, data.Acceleration, deltaTime);
		Animate(deltaTime, head);
	}

	private void StartRetreat()
	{
		_mode = Mode.Retreat;
		_timer = _swarm.Data.Strike.RecoverTime;
	}

	private void Steer(Vector3 target, float speed, float acceleration, float deltaTime)
	{
		Vector3 toTarget = target - transform.position;
		Vector3 desired = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized * speed : Vector3.zero;
		// a dive locks on hard; circling drifts
		float turn = _mode == Mode.Dive ? acceleration * 3f : acceleration;
		_velocity = Vector3.MoveTowards(_velocity, desired, turn * deltaTime);
		// wobble, so they don't fly on rails
		_velocity += Random.insideUnitSphere * (2f * deltaTime);

		Vector3 step = _velocity * deltaTime;
		float distance = step.magnitude;
		if (distance > 0.0001f && Physics.SphereCast(transform.position, _radiusCollider, step / distance, out RaycastHit hit,
			distance + 0.1f, _swarm.Obstacles, QueryTriggerInteraction.Ignore))
		{
			// bounce off walls and floors rather than flying through them
			_velocity = Vector3.Reflect(_velocity, hit.normal) * 0.5f;
			step = _velocity * deltaTime;
			if (_mode == Mode.Dive) StartRetreat();
		}
		transform.position += step;
	}

	private void Animate(float deltaTime, Vector3 head)
	{
		Vector3 facing = _mode == Mode.Tell ? head - transform.position : _velocity;
		if (facing.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(facing), deltaTime * 10f);

		_flap += deltaTime * (_mode == Mode.Dive ? 30f : 18f);
		float wing = Mathf.Sin(_flap) * 55f;
		_leftWing.localRotation = Quaternion.Euler(0f, 0f, -wing);
		_rightWing.localRotation = Quaternion.Euler(0f, 0f, wing);

		bool tell = _mode == Mode.Tell || _mode == Mode.Dive;
		SetColor(tell ? Color.Lerp(Body, TellColor, 0.5f + 0.5f * Mathf.Sin(Time.time * 40f)) : Body);
	}

	private void SetColor(Color color)
	{
		foreach (Renderer part in _renderers)
		{
			part.GetPropertyBlock(_block);
			_block.SetColor(BaseColorId, color);
			part.SetPropertyBlock(_block);
		}
	}

	private void OnDied()
	{
		_health.Died -= OnDied;
		_swarm.OnBatDied(this);
		Destroy(gameObject);
	}

	// ---------------------------------------------------------------- meshes, shared by every bat

	private static void EnsureMeshes()
	{
		if (_bodyMesh == null)
		{
			// a small diamond, nose along +Z
			_bodyMesh = new Mesh { name = "BatBody" };
			_bodyMesh.vertices = new[]
			{
				new Vector3(0f, 0f, 0.28f), new Vector3(0f, 0f, -0.22f),
				new Vector3(0.07f, 0f, 0f), new Vector3(-0.07f, 0f, 0f),
				new Vector3(0f, 0.08f, 0.02f), new Vector3(0f, -0.06f, 0.02f),
			};
			_bodyMesh.triangles = new[]
			{
				0, 2, 4, 0, 4, 3, 0, 3, 5, 0, 5, 2,
				1, 4, 2, 1, 3, 4, 1, 5, 3, 1, 2, 5,
			};
			_bodyMesh.RecalculateNormals();
			_bodyMesh.RecalculateBounds();
		}
		if (_wingMesh == null)
		{
			// a ragged wing out along +X from the shoulder; the left one is this mirrored
			_wingMesh = new Mesh { name = "BatWing" };
			_wingMesh.vertices = new[]
			{
				new Vector3(0.03f, 0f, 0.08f), new Vector3(0.5f, 0.04f, 0.06f), new Vector3(0.42f, 0f, -0.12f),
				new Vector3(0.26f, 0f, -0.06f), new Vector3(0.16f, 0f, -0.16f), new Vector3(0.03f, 0f, -0.08f),
			};
			_wingMesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5 };
			_wingMesh.RecalculateNormals();
			_wingMesh.RecalculateBounds();
		}
	}
}
