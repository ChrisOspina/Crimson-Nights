using UnityEngine;

// A relic a boss leaves behind (the Countess's Blood Step, the Huntsman's Silver Rounds). Owning one is saved
// in GameProgress and kept from level to level. The relic itself holds no tuning: each system it changes
// references the asset and keeps its own numbers (DodgeData for Blood Step, the revolver's FirearmData for
// Silver Rounds), and checks Owned.
[CreateAssetMenu(menuName = "Crimson Nights/Player/Relic", fileName = "Relic")]
public class RelicData : ScriptableObject
{
	[Tooltip("The id saves remember it by. Don't change it once there are saves")]
	public string Id;
	public string DisplayName;
	[Tooltip("Shown when it's picked up: what it does, in a sentence")]
	[TextArea(2, 4)] public string Description;

	public bool Owned => GameProgress.Has(Id);
}
