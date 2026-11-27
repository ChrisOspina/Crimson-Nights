using UnityEngine;

// One-shot effects: drops a copy of an effect prefab (a ParticleSystem with Stop Action Destroy, so it cleans
// itself up) at a point, its +Z turned along `direction`.
public static class FX
{
	public static void Spawn(GameObject prefab, Vector3 position, Vector3 direction)
	{
		if (prefab == null) return;
		Quaternion rotation = direction.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(direction) : Quaternion.identity;
		Object.Instantiate(prefab, position, rotation);
	}

	// attached to `parent` at its origin and facing, for effects that must follow something (a muzzle flash)
	public static void Spawn(GameObject prefab, Transform parent)
	{
		if (prefab == null || parent == null) return;
		Object.Instantiate(prefab, parent, false);
	}
}
