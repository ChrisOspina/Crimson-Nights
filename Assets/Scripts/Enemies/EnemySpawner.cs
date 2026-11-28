using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Spawns waves of enemies at the spawn points. The next wave starts a few seconds after the last one is cleared.
// (What a killed enemy drops comes from its EnemyData, through EnemyLoot.)
public class EnemySpawner : MonoBehaviour
{
	public GameObject EnemyPrefab;
	public Transform[] SpawnPoints;
	[Tooltip("Enemies per wave; the last entry repeats forever")]
	public int[] WaveSizes = { 3, 5, 7 };

	[System.Serializable]
	public class Wave
	{
		[Tooltip("One spawn per entry, in turn at each spawn point (a bat swarm counts as one)")]
		public GameObject[] Enemies;
	}

	[Tooltip("If set, replaces EnemyPrefab and WaveSizes with mixed waves; the last wave repeats forever")]
	public Wave[] Waves;
	public float FirstWaveDelay = 1.5f;
	public float TimeBetweenWaves = 3f;

	public int CurrentWave { get; private set; }

	private readonly List<Health> _alive = new List<Health>();

	private void Start()
	{
		StartCoroutine(RunWaves());
	}

	private IEnumerator RunWaves()
	{
		yield return new WaitForSeconds(FirstWaveDelay);

		while (true)
		{
			SpawnWave();
			yield return new WaitUntil(() => _alive.Count == 0);
			yield return new WaitForSeconds(TimeBetweenWaves);
		}
	}

	private void SpawnWave()
	{
		if (SpawnPoints == null || SpawnPoints.Length == 0) return;
		bool mixed = Waves != null && Waves.Length > 0;
		if (!mixed && EnemyPrefab == null) return;

		Wave wave = mixed ? Waves[Mathf.Min(CurrentWave, Waves.Length - 1)] : null;
		int size = mixed ? (wave.Enemies != null ? wave.Enemies.Length : 0) : WaveSizes[Mathf.Min(CurrentWave, WaveSizes.Length - 1)];
		CurrentWave++;

		for (int i = 0; i < size; i++)
		{
			GameObject prefab = mixed ? wave.Enemies[i] : EnemyPrefab;
			if (prefab == null) continue;
			Transform point = SpawnPoints[i % SpawnPoints.Length];
			// spread out enemies that share a spawn point
			Vector2 jitter = Random.insideUnitCircle * 1.5f;
			Vector3 position = point.position + new Vector3(jitter.x, 0f, jitter.y);

			GameObject enemy = Instantiate(prefab, position, point.rotation);
			Health health = enemy.GetComponent<Health>();
			if (health == null) continue;

			_alive.Add(health);
			health.Died += () => _alive.Remove(health);
		}

		Debug.Log($"[EnemySpawner] Wave {CurrentWave}: {size} enemies");
	}
}
