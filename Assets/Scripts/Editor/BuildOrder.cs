using System.Collections.Generic;
using System.Linq;
using UnityEditor;

// The one place that decides the order of scenes in Build Settings: the title screen first (a build starts
// there), then the levels in play order (GameProgress.LevelScenes), then the combat test arena. Builders call
// Add for their scene, so rebuilding a level can never reorder the build. Scenes not in the list keep their
// place after these; entries whose files are gone are dropped.
public static class BuildOrder
{
	public const string MenuScene = "MainMenu";
	public const string TestArenaScene = "TestArena";

	public static string PathOf(string sceneName) => $"Assets/Scenes/{sceneName}.unity";

	private static List<string> OrderedPaths()
	{
		var names = new List<string> { MenuScene };
		names.AddRange(GameProgress.LevelScenes);
		names.Add(TestArenaScene);
		return names.Select(PathOf).ToList();
	}

	public static void Add(string scenePath)
	{
		var scenes = EditorBuildSettings.scenes.Where(s => System.IO.File.Exists(s.path) && s.path != scenePath).ToList();
		scenes.Add(new EditorBuildSettingsScene(scenePath, true));

		List<string> order = OrderedPaths();
		int Rank(EditorBuildSettingsScene s)
		{
			int index = order.IndexOf(s.path);
			return index >= 0 ? index : order.Count;
		}
		// a stable sort, so scenes outside the list stay in their current order
		EditorBuildSettings.scenes = scenes.Select((s, i) => (s, i)).OrderBy(p => Rank(p.s)).ThenBy(p => p.i).Select(p => p.s).ToArray();
	}
}
