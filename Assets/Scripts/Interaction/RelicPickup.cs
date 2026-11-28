using UnityEngine;

// A relic lying where a boss fell. Bobs and turns like a key; taking it unlocks it for good (GameProgress),
// and the systems it changes pick that up straight away. Hides itself if the player already owns it.
public class RelicPickup : Interactable
{
	public RelicData Relic;
	public AudioClip PickupClip;
	[Tooltip("Moved by the bob and spin; the collider should stay on the root")]
	public Transform Visual;
	public float BobHeight = 0.08f;
	public float BobSpeed = 1.6f;
	public float SpinSpeed = 45f;

	public override string Prompt => "Take " + (Relic != null ? Relic.DisplayName : "relic");

	private Vector3 _visualRestPosition;

	private void Awake()
	{
		if (Visual != null) _visualRestPosition = Visual.localPosition;
	}

	private void OnEnable()
	{
		if (Relic != null && Relic.Owned) gameObject.SetActive(false);
	}

	private void Update()
	{
		if (Visual == null) return;
		Visual.localPosition = _visualRestPosition + Vector3.up * (Mathf.Sin(Time.time * BobSpeed) * BobHeight);
		Visual.Rotate(0f, SpinSpeed * Time.deltaTime, 0f, Space.World);
	}

	public override void Interact(PlayerInteractor player)
	{
		if (Relic != null) GameProgress.Unlock(Relic.Id);
		player.PlaySound(PickupClip);
		string name = Relic != null ? Relic.DisplayName : "relic";
		string description = Relic != null && !string.IsNullOrEmpty(Relic.Description) ? " " + Relic.Description : string.Empty;
		player.ShowMessage($"Relic: {name}.{description}");
		Destroy(gameObject);
	}
}
