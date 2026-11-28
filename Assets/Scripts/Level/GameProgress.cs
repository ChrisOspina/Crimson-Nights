using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// What a save remembers between sessions, in PlayerPrefs: the furthest level reached (for Continue) and the
// relics unlocked (bosses drop them, and they stay). Health, ammo and keys don't carry over; every level
// starts the player fresh. The levels, in order, are LevelScenes (the game has at most three).
// For the title screen: NewGame() and Continue() from buttons, HasContinue to show or grey out Continue.
public static class GameProgress
{
	public static readonly string[] LevelScenes = { "Museum", "RoyalWing", "BelowTheHouse" };

	// raised with the relic's id the moment it's unlocked, so its effect applies without a reload
	public static event System.Action<string> RelicUnlocked;

	private const string FurthestKey = "progress.furthestLevel";
	private const string RelicsKey = "progress.relics";

	// index into LevelScenes
	public static int FurthestLevel => Mathf.Clamp(PlayerPrefs.GetInt(FurthestKey, 0), 0, LevelScenes.Length - 1);

	// true once the player has got past level 1 (starting level 1 again is just New Game)
	public static bool HasContinue => FurthestLevel > 0 && Application.CanStreamedLevelBeLoaded(ContinueScene);

	public static string ContinueScene => LevelScenes[FurthestLevel];

	// forgets the save (relics too) and starts level 1
	public static void NewGame()
	{
		PlayerPrefs.DeleteKey(FurthestKey);
		PlayerPrefs.DeleteKey(RelicsKey);
		PlayerPrefs.Save();
		RunStats.Begin();
		Load(LevelScenes[0]);
	}

	public static void Continue()
	{
		RunStats.Begin();
		Load(HasContinue ? ContinueScene : LevelScenes[0]);
	}

	// -1 if the scene isn't a level (the menu, the test arena)
	public static int LevelIndexOf(string sceneName)
	{
		return System.Array.IndexOf(LevelScenes, sceneName);
	}

	// called by LevelExit as the player moves on, so Continue resumes there
	public static void ReachLevel(string sceneName)
	{
		int index = LevelIndexOf(sceneName);
		if (index <= FurthestLevel) return;
		PlayerPrefs.SetInt(FurthestKey, index);
		PlayerPrefs.Save();
	}

	// ---------------------------------------------------------------- relics

	public static bool Has(string relicId)
	{
		return !string.IsNullOrEmpty(relicId) && ReadRelics().Contains(relicId);
	}

	public static void Unlock(string relicId)
	{
		if (string.IsNullOrEmpty(relicId)) return;
		HashSet<string> relics = ReadRelics();
		if (!relics.Add(relicId)) return;
		PlayerPrefs.SetString(RelicsKey, string.Join(",", relics));
		PlayerPrefs.Save();
		RelicUnlocked?.Invoke(relicId);
	}

	private static HashSet<string> ReadRelics()
	{
		string saved = PlayerPrefs.GetString(RelicsKey, string.Empty);
		return new HashSet<string>(saved.Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries));
	}

	private static void Load(string sceneName)
	{
		// a scene load doesn't refocus the window, so Starter Assets won't lock the cursor again by itself
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
		SceneManager.LoadScene(sceneName);
	}
}
