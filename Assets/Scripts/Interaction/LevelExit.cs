using UnityEngine;

// The way out of a level (the Countess's empty portrait). Using it shows a last line and takes the controls
// away. With a NextScene it records the progress (GameProgress, for Continue) and fades into that level;
// without one, or if that scene isn't in the build, it fades to EndScreen's card with the run's stats.
public class LevelExit : Interactable
{
	[Tooltip("Prompt verb, e.g. \"Climb through the frame\"")]
	public string Verb = "Go on";
	[TextArea(2, 4)] public string ExitMessage;
	public AudioClip ExitClip;

	[Tooltip("The level this exit leads to (a scene name in Build Settings). Empty: this is the end, show the card")]
	public string NextScene;

	[Header("End card (when there's no next level)")]
	public string Title = "THE CRIMSON MUSEUM";
	public string Subtitle;
	public string Footer = "End of the demo";

	private bool _used;

	public override string Prompt => Verb;

	public override bool CanInteract => base.CanInteract && !_used;

	public override void Interact(PlayerInteractor player)
	{
		_used = true;
		player.PlaySound(ExitClip);
		player.ShowMessage(ExitMessage);
		PlayerControl.Freeze(player.gameObject);

		if (!string.IsNullOrEmpty(NextScene) && Application.CanStreamedLevelBeLoaded(NextScene))
		{
			GameProgress.ReachLevel(NextScene);
			SceneFade.FadeOutAndLoad(NextScene);
			return;
		}
		EndScreen.Show(Title, Subtitle, Footer);
	}
}
