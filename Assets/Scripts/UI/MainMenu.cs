using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
	public Button ContinueButton;

	void Start()
	{
		if (ContinueButton != null) ContinueButton.interactable = GameProgress.HasContinue;
	}

	void Update()
	{
		Keyboard keyboard = Keyboard.current;
		if (keyboard == null) return;

		// Space still starts the game, now through NewGame so the save and run stats reset properly
		if (keyboard.spaceKey.wasPressedThisFrame) NewGame();
	}

	public void NewGame()
	{
		GameProgress.NewGame();
	}

	public void Continue()
	{
		GameProgress.Continue();
	}
}
