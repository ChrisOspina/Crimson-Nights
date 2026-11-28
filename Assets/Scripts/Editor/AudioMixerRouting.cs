using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

// Routes the game's sounds into Assets/AudioMixer.mixer. Fills any empty `Output` field (a component's mixer
// group for the sources it makes at runtime) with SFX and any empty `MusicOutput` with Music, and gives every
// AudioSource with no group one: looping ones (room tone, wind, candles, the clock) Ambiance, the rest SFX.
// Only fills empty slots, so a group picked by hand in the Inspector sticks. Runs over the project's prefabs
// and the open scene, from the menu and at the end of both builders.
public static class AudioMixerRouting
{
	public const string MixerPath = "Assets/AudioMixer.mixer";
	public const string SFXGroup = "SFX";
	public const string MusicGroup = "Music";
	public const string AmbianceGroup = "Ambiance";

	private static readonly string[] PrefabFolders = { "Assets/Prefabs" };

	[MenuItem("Tools/Crimson Nights/Route Audio To Mixer")]
	public static void RouteAll()
	{
		if (!TryGetGroups(out AudioMixerGroup sfx, out AudioMixerGroup music, out AudioMixerGroup ambiance)) return;

		int prefabs = RoutePrefabs(sfx, music, ambiance);
		var scene = EditorSceneManager.GetActiveScene();
		int sceneObjects = 0;
		foreach (GameObject root in scene.GetRootGameObjects())
		{
			sceneObjects += Route(root, sfx, music, ambiance);
		}
		if (sceneObjects > 0) EditorSceneManager.MarkSceneDirty(scene);
		AssetDatabase.SaveAssets();
		Debug.Log($"[AudioMixerRouting] Routed {prefabs} prefab(s) and {sceneObjects} component(s) in {scene.name}. Save the scene to keep it.");
	}

	public static AudioMixer LoadMixer()
	{
		return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
	}

	public static AudioMixerGroup FindGroup(string name)
	{
		AudioMixer mixer = LoadMixer();
		return mixer == null ? null : mixer.FindMatchingGroups(string.Empty).FirstOrDefault(g => g.name == name);
	}

	private static bool TryGetGroups(out AudioMixerGroup sfx, out AudioMixerGroup music, out AudioMixerGroup ambiance)
	{
		sfx = FindGroup(SFXGroup);
		music = FindGroup(MusicGroup);
		ambiance = FindGroup(AmbianceGroup);
		if (sfx != null && music != null && ambiance != null) return true;

		Debug.LogWarning($"[AudioMixerRouting] Needs {MixerPath} with groups '{SFXGroup}', '{MusicGroup}' and '{AmbianceGroup}'; audio left unrouted.");
		return false;
	}

	// the player prefab lives with Starter Assets, outside Assets/Prefabs
	private static int RoutePrefabs(AudioMixerGroup sfx, AudioMixerGroup music, AudioMixerGroup ambiance)
	{
		var paths = AssetDatabase.FindAssets("t:Prefab", PrefabFolders).Select(AssetDatabase.GUIDToAssetPath).ToList();
		paths.Add(PrototypeArenaBuilder.PlayerPrefabPath);

		int changed = 0;
		foreach (string path in paths.Distinct())
		{
			if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
			GameObject root = PrefabUtility.LoadPrefabContents(path);
			try
			{
				if (Route(root, sfx, music, ambiance) > 0)
				{
					PrefabUtility.SaveAsPrefabAsset(root, path);
					changed++;
				}
			}
			finally
			{
				PrefabUtility.UnloadPrefabContents(root);
			}
		}
		return changed;
	}

	// returns how many slots it filled
	private static int Route(GameObject root, AudioMixerGroup sfx, AudioMixerGroup music, AudioMixerGroup ambiance)
	{
		int changed = 0;
		foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
		{
			if (behaviour == null) continue; // missing script
			var serialized = new SerializedObject(behaviour);
			changed += Fill(serialized, "Output", sfx);
			changed += Fill(serialized, "MusicOutput", music);
			serialized.ApplyModifiedPropertiesWithoutUndo();
		}
		foreach (AudioSource source in root.GetComponentsInChildren<AudioSource>(true))
		{
			if (source.outputAudioMixerGroup != null) continue;
			source.outputAudioMixerGroup = source.loop ? ambiance : sfx;
			EditorUtility.SetDirty(source);
			changed++;
		}
		return changed;
	}

	private static int Fill(SerializedObject serialized, string field, AudioMixerGroup group)
	{
		SerializedProperty property = serialized.FindProperty(field);
		if (property == null || property.propertyType != SerializedPropertyType.ObjectReference) return 0;
		// only mixer-group fields ("PPtr<$AudioMixerGroup>"), not some other component's Output
		if (!property.type.Contains(nameof(AudioMixerGroup))) return 0;
		if (property.objectReferenceValue != null) return 0;
		property.objectReferenceValue = group;
		return 1;
	}
}
