using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Builds the Phase 1 combat prototype into TestArena (renamed from Level1, and before that SampleScene): layers, data assets, the cube enemy prefab,
// health/ammo pickup prefabs, player combat components, the arena geometry, NavMesh, enemy spawner,
// placed pickups and a Cinemachine 3 camera rig.
// Safe to re-run: the arena root is rebuilt, existing assets are reused rather than overwritten.
public static class PrototypeArenaBuilder
{
	private const string ScenePath = "Assets/Scenes/TestArena.unity";
	// the arena's old name: renamed in place (same GUID) the first time the builder runs
	private const string OldScenePath = "Assets/Scenes/Level1.unity";
	internal const string PlayerPrefabPath = "Assets/ThirdParty/Player/StarterAssets/FirstPersonController/Prefabs/PlayerCapsule.prefab";
	internal const string EnemyPrefabPath = "Assets/Prefabs/Enemies/VampireThrall_Proto.prefab";
	// small common heal (the jar) and big rare heal (the kit)
	internal const string HealthPickupPrefabPath = "Assets/Prefabs/Pickups/HealthPickup_Proto.prefab";
	internal const string HealthKitPickupPrefabPath = "Assets/Prefabs/Pickups/HealthKitPickup_Proto.prefab";
	internal const string AmmoPickupPrefabPath = "Assets/Prefabs/Pickups/AmmoPickup_Proto.prefab";
	private const string RevolverDataPath = "Assets/Data/Weapons/Revolver.asset";
	private const string ShotgunDataPath = "Assets/Data/Weapons/RelicShotgun.asset";
	private const string MeleeDataPath = "Assets/Data/Weapons/Fists.asset";
	private const string EnemyDataPath = "Assets/Data/Enemies/VampireThrall_Proto.asset";
	private const string DodgeDataPath = "Assets/Data/Player/Dodge.asset";
	private const string StyleDataPath = "Assets/Data/Player/Style.asset";
	internal const string BloodStepRelicPath = "Assets/Data/Relics/BloodStep.asset";
	internal const string SilverRoundsRelicPath = "Assets/Data/Relics/SilverRounds.asset";
	// gun models from Low Poly Weapons VOL.1; the cube viewmodels are used if these are missing
	private const string RevolverModelPath = "Assets/ThirdParty/Weapons/Low Poly Weapons VOL.1/Prefabs/M1911.prefab";
	private const string ShotgunModelPath = "Assets/ThirdParty/Weapons/Low Poly Weapons VOL.1/Prefabs/Bennelli_M4.prefab";
	// the pack's guns point down -Z, so they're turned to face the camera's +Z
	private const float GunModelYaw = 180f;
	// round models from the DuNguyn Bullets Pack: a short blunt pistol round and a wide shotgun shell.
	// They make the ejected casings, the HUD magazine icons and the ammo pickup; all optional
	private const string RevolverRoundModelPath = "Assets/ThirdParty/Weapons/DuNguyn/Bullets Pack/Prefabs/SM_Bullet_06.prefab";
	private const string ShotgunShellModelPath = "Assets/ThirdParty/Weapons/DuNguyn/Bullets Pack/Prefabs/SM_Bullet_09.prefab";
	private const string RevolverCasingPrefabPath = "Assets/Prefabs/Weapons/Casing_Revolver.prefab";
	private const string ShotgunCasingPrefabPath = "Assets/Prefabs/Weapons/Casing_Shotgun.prefab";
	private const string RevolverRoundIconPath = "Assets/Textures/UI/RoundIcon_Revolver.png";
	private const string ShotgunRoundIconPath = "Assets/Textures/UI/RoundIcon_Shotgun.png";
	private const string EjectPortName = "EjectPort";
	// health pickup models (Built-in RP packs whose materials were converted to URP/Lit by hand); the red
	// variants, to match the health bar. Without them the pickups stay glowing spheres
	private const string HealthJarModelPath = "Assets/ThirdParty/Pickups/First aid jar/Prefabs/Firstaid_2.prefab";
	private const string HealthKitModelPath = "Assets/ThirdParty/Pickups/GeeKay3D/First-Aid-Set/Assets/Prefabs/FirstAidKit_Red.prefab";
	// the thrall model and its clips (Lil Pupinduy vampire pack, URP shader graphs, Generic rig). Without it
	// the thrall stays a cube
	private const string VampireFolder = "Assets/ThirdParty/Character/Lil Pupinduy/Character/Vampire Character/";
	private const string ThrallModelPath = VampireFolder + "Prefabs/Vampire.prefab";
	private const string VampireClipPath = VampireFolder + "Animations/Anim_Vampire_";
	internal const string VampireControllerPath = "Assets/Animations/Enemies/Vampire.controller";
	private const float ThrallHeight = 1.85f;
	// the base Vampire materials are blue-skinned; thralls get their own copies of the red-eyed "2" set (tweak
	// the hue on the copies, not the pack)
	private const string ThrallSkinSourcePath = VampireFolder + "Materials/M_Vampire Material 2.mat";
	private const string ThrallClothSourcePath = VampireFolder + "Materials/M_Cloth Material 2.mat";
	private const string ThrallSkinPath = "Assets/Materials/Enemies/Thrall_Skin.mat";
	private const string ThrallClothPath = "Assets/Materials/Enemies/Thrall_Cloth.mat";

	// the Countess (Phase 4 mini-boss): the same model, taller, in the pack's pale blue-skinned set. Built by
	// BuildCountessPrefab, which the museum builder calls
	internal const string CountessPrefabPath = "Assets/Prefabs/Enemies/Countess.prefab";

	// Phase 5 enemies
	internal const string GuardianPrefabPath = "Assets/Prefabs/Enemies/Guardian.prefab";
	internal const string BatSwarmPrefabPath = "Assets/Prefabs/Enemies/BatSwarm.prefab";
	internal const string BloodKnightPrefabPath = "Assets/Prefabs/Enemies/BloodKnight.prefab";
	private const string GuardianDataPath = "Assets/Data/Enemies/Guardian.asset";
	private const string BatSwarmDataPath = "Assets/Data/Enemies/BatSwarm.asset";
	private const string BloodKnightDataPath = "Assets/Data/Enemies/BloodKnight.asset";
	private const string GargoylePrefabPath = "Assets/ThirdParty/Props/FelineGargoyle/Prefabs/FelineGargoyle.prefab";
	private const string GargoyleMaterialPath = "Assets/ThirdParty/Props/FelineGargoyle/Materials/PBS_FGARGOYLE.mat";
	private const string EnemyMaterialFolder = "Assets/Materials/Enemies";
	private const string GuardianMaterialPath = EnemyMaterialFolder + "/Guardian_Stone.mat";
	private const string BatMaterialPath = EnemyMaterialFolder + "/Bat.mat";
	private const string BloodKnightSkinPath = EnemyMaterialFolder + "/BloodKnight_Skin.mat";
	private const string BloodKnightClothPath = EnemyMaterialFolder + "/BloodKnight_Cloth.mat";
	private const string StoneCrumblePath = "Assets/Prefabs/FX/Stone_Crumble.prefab";
	private const float GuardianHeight = 1.7f;
	// turns the gargoyle to face +Z (the way EnemyController faces); check it visually
	private const float GuardianModelYaw = 0f;
	private const float BloodKnightHeight = 2.4f;
	private const float BloodKnightHue = 330f;
	private const string CountessDataPath = "Assets/Data/Enemies/Countess.asset";
	private const float CountessHeight = 2.15f;
	private const string CountessSkinSourcePath = VampireFolder + "Materials/M_Vampire Material.mat";
	private const string CountessClothSourcePath = VampireFolder + "Materials/M_Cloth Material.mat";
	private const string CountessSkinPath = "Assets/Materials/Enemies/Countess_Skin.mat";
	private const string CountessClothPath = "Assets/Materials/Enemies/Countess_Cloth.mat";
	private const string CountessMusicPath = "Assets/Audio/Music/WM Eternal Thirst A.wav";
	private const string CountessShriekClipName = "alesiadavina-female-vampire-attack-shriek-dark-supernatural-sfx-552130.mp3";
	private const string CountessBlinkClipName = "dragon-studio-whoosh-cinematic-376875.mp3";
	private static readonly string[] ThrallShriekClipNames =
	{
		"freesound_community-monster-shriek-100292.mp3",
		"freesound_community-gibbering-mouther-shriek-98620.mp3",
	};
	// blood particle effects, made once and reused so Inspector tweaks stick
	private const string BloodHitPath = "Assets/Prefabs/FX/Blood_Hit.prefab";
	private const string BloodDeathPath = "Assets/Prefabs/FX/Blood_Death.prefab";
	private const string BloodBitePath = "Assets/Prefabs/FX/Blood_Bite.prefab";
	private const string RevolverMuzzlePath = "Assets/Prefabs/FX/Muzzle_Revolver.prefab";
	private const string ShotgunMuzzlePath = "Assets/Prefabs/FX/Muzzle_Shotgun.prefab";
	private const string ImpactSparksPath = "Assets/Prefabs/FX/Impact_Sparks.prefab";
	// turn the model if it ends up facing away from where it walks
	private const float VampireModelYaw = 0f;
	private const string MaterialFolder = "Assets/Materials/Proto";
	internal const string AudioFolder = "Assets/Audio";
	// health is drunk (blood, presumably); the scream plays as the player dies
	private const string PickupClipName = "freesound_community-drinking-coffe-107121.mp3";
	private const string PlayerDeathClipName = "tithuh-blood-the-screaming-545569.mp3";
	private const string AmmoPickupClipName = "freesound_community-revolver-cocking-104722.mp3";

	private const string ArenaRootName = "PrototypeArena";
	private const string FollowCameraName = "PlayerFollowCamera";
	private const int PlayerLayer = 8;
	private const int EnemyLayer = 9;
	// built-in; keeps pickups out of the NavMesh bake and the revolver's raycasts
	internal const int IgnoreRaycastLayer = 2;

	internal const string LitShader = "Universal Render Pipeline/Lit";
	private const string FxShader = "Universal Render Pipeline/Particles/Unlit";

	[MenuItem("Tools/Crimson Nights/Build Prototype Arena")]
	public static void Build()
	{
		if (EditorApplication.isPlayingOrWillChangePlaymode)
		{
			Debug.LogError("[PrototypeArenaBuilder] Exit Play Mode first.");
			return;
		}

		if (!MigrateArenaScene()) return;
		BuildOrder.Add(ScenePath);

		var scene = EditorSceneManager.GetActiveScene();
		if (scene.path != ScenePath)
		{
			if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
			scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
		}

		SetupLayers();

		Material fxMat = GetOrCreateMaterial("FX_Unlit", FxShader, Color.white);
		Material enemyMat = GetOrCreateMaterial("Enemy_Thrall", LitShader, Color.white);
		Material floorMat = GetOrCreateMaterial("Arena_Floor", LitShader, new Color(0.32f, 0.3f, 0.3f));
		Material wallMat = GetOrCreateMaterial("Arena_Wall", LitShader, new Color(0.2f, 0.18f, 0.2f));
		Material coverMat = GetOrCreateMaterial("Arena_Cover", LitShader, new Color(0.45f, 0.4f, 0.36f));
		Material revolverMat = GetOrCreateMaterial("Viewmodel_Revolver", LitShader, new Color(0.15f, 0.15f, 0.17f));
		Material fistMat = GetOrCreateMaterial("Viewmodel_Fist", LitShader, new Color(0.62f, 0.45f, 0.36f));
		Material woodMat = GetOrCreateMaterial("Viewmodel_Wood", LitShader, new Color(0.3f, 0.16f, 0.08f));

		FirearmData revolverData = GetOrCreateAsset<FirearmData>(RevolverDataPath, out bool revolverCreated);
		if (revolverCreated) revolverData.HitMask = ~(1 << PlayerLayer);
		if (string.IsNullOrEmpty(revolverData.DisplayName)) revolverData.DisplayName = "Revolver";
		if (revolverData.FxMaterial == null) revolverData.FxMaterial = fxMat;
		if (revolverData.ImpactClip == null) revolverData.ImpactClip = LoadClip("ribhavagrawal-bulletshot-impact-sound-effect-230462.mp3");
		if (revolverData.FireClip == null) revolverData.FireClip = LoadClip("freesound_community-single-pistol-gunshot-33-37187.mp3");
		if (revolverData.ReloadClip == null) revolverData.ReloadClip = LoadClip("freesound_community-revolver-cocking-104722.mp3");
		EditorUtility.SetDirty(revolverData);

		FirearmData shotgunData = GetOrCreateAsset<FirearmData>(ShotgunDataPath, out bool shotgunCreated);
		if (shotgunCreated) ApplyShotgunDefaults(shotgunData);
		if (shotgunData.FxMaterial == null) shotgunData.FxMaterial = fxMat;
		if (shotgunData.ImpactClip == null) shotgunData.ImpactClip = LoadClip("finntastico-impact-152508.mp3");
		if (shotgunData.FireClip == null) shotgunData.FireClip = LoadClip("shotgun.mp3");
		if (shotgunData.ReloadClip == null) shotgunData.ReloadClip = LoadClip("freesound_community-realistic-shotgun-cocking-sound-38640.mp3");
		EditorUtility.SetDirty(shotgunData);

		// particle muzzle flashes and surface impacts, made once (delete a prefab to remake it)
		if (revolverData.MuzzleFX == null) revolverData.MuzzleFX = GetOrCreateMuzzlePrefab(RevolverMuzzlePath, 0.16f, 7);
		if (shotgunData.MuzzleFX == null) shotgunData.MuzzleFX = GetOrCreateMuzzlePrefab(ShotgunMuzzlePath, 0.28f, 16);
		GameObject impactSparks = GetOrCreateImpactPrefab(ImpactSparksPath);
		if (revolverData.ImpactFX == null) revolverData.ImpactFX = impactSparks;
		if (shotgunData.ImpactFX == null) shotgunData.ImpactFX = impactSparks;
		EditorUtility.SetDirty(revolverData);
		EditorUtility.SetDirty(shotgunData);

		MeleeData meleeData = GetOrCreateAsset<MeleeData>(MeleeDataPath, out bool meleeCreated);
		if (meleeCreated) meleeData.HitMask = 1 << EnemyLayer;
		if (meleeData.HitClip == null) meleeData.HitClip = LoadClip("Indiana Jones Punch.wav");
		if (meleeData.HeavyHitClip == null) meleeData.HeavyHitClip = LoadClip("dragon-studio-hard-punch-sfx-515251.mp3");
		EditorUtility.SetDirty(meleeData);

		EnemyData enemyData = GetOrCreateAsset<EnemyData>(EnemyDataPath, out _);
		if (enemyData.AttackHitClip == null) enemyData.AttackHitClip = LoadClip("Monster Bite.wav");
		if (enemyData.ShriekClips == null || enemyData.ShriekClips.Length == 0) enemyData.ShriekClips = LoadClips(ThrallShriekClipNames);
		Material bloodMat = GetOrCreateBloodMaterial();
		if (enemyData.HitFX == null)
		{
			enemyData.HitFX = GetOrCreateBloodPrefab(BloodHitPath, bloodMat, 24, 20f, new Vector2(2f, 5f), new Vector2(0.03f, 0.08f), new Vector2(0.5f, 1f), true);
		}
		if (enemyData.DeathFX == null)
		{
			enemyData.DeathFX = GetOrCreateBloodPrefab(BloodDeathPath, bloodMat, 70, 55f, new Vector2(2f, 6f), new Vector2(0.04f, 0.11f), new Vector2(1f, 1.8f), true);
		}
		if (enemyData.BiteFX == null)
		{
			enemyData.BiteFX = GetOrCreateBloodPrefab(BloodBitePath, bloodMat, 45, 50f, new Vector2(1.5f, 4f), new Vector2(0.05f, 0.14f), new Vector2(0.35f, 0.7f), false);
		}
		EditorUtility.SetDirty(enemyData);

		RoundModel revolverRound = LoadRoundModel(RevolverRoundModelPath);
		RoundModel shotgunShell = LoadRoundModel(ShotgunShellModelPath);
		SetupRounds(revolverData, revolverRound, RevolverCasingPrefabPath, RevolverRoundIconPath, 0.04f);
		SetupRounds(shotgunData, shotgunShell, ShotgunCasingPrefabPath, ShotgunRoundIconPath, 0.075f);

		GameObject enemyPrefab = GetOrCreateEnemyPrefab(EnemyPrefabPath, enemyData, enemyMat);
		SetupEnemyModel(EnemyPrefabPath, enemyData, ThrallHeight,
			GetOrCreateMaterialCopy(ThrallSkinSourcePath, ThrallSkinPath), GetOrCreateMaterialCopy(ThrallClothSourcePath, ThrallClothPath));
		Color healthColor = new Color(0.9f, 0.1f, 0.15f);
		Pickup healthPickup = GetOrCreatePickupPrefab(HealthPickupPrefabPath, Pickup.Kind.Health, 25, 20f, healthColor, fxMat, PickupClipName);
		Pickup healthKitPickup = GetOrCreatePickupPrefab(HealthKitPickupPrefabPath, Pickup.Kind.Health, 60, 45f, healthColor, fxMat, PickupClipName);
		Pickup ammoPickup = GetOrCreatePickupPrefab(AmmoPickupPrefabPath, Pickup.Kind.Ammo, 12, 20f, new Color(1f, 0.75f, 0.25f), fxMat, AmmoPickupClipName);
		SetupPickupModel(HealthPickupPrefabPath, HealthJarModelPath, 0.28f, new Color(1f, 0.3f, 0.3f), 0.8f);
		SetupPickupModel(HealthKitPickupPrefabPath, HealthKitModelPath, 0.45f, new Color(1f, 0.3f, 0.3f), 1.6f);
		SetupAmmoPickupModel(shotgunShell, revolverRound);
		// every thrall kill pays out (EnemyLoot); empty slots only, so Inspector changes stick
		if (enemyData.AmmoDrop == null) enemyData.AmmoDrop = ammoPickup;
		if (enemyData.HealthDrop == null) enemyData.HealthDrop = healthPickup;
		if (enemyData.MajorHealthDrop == null) enemyData.MajorHealthDrop = healthKitPickup;
		EditorUtility.SetDirty(enemyData);
		// the Phase 5 enemies (test waves below)
		GameObject guardianPrefab = BuildGuardianPrefab(impactSparks);
		GameObject batSwarmPrefab = BuildBatSwarmPrefab();
		GameObject bloodKnightPrefab = BuildBloodKnightPrefab();

		DodgeData dodgeData = GetOrCreateAsset<DodgeData>(DodgeDataPath, out _);

		// relics (made once, so their text can be edited): the systems they change hold the tuning
		RelicData bloodStep = GetOrCreateRelic(BloodStepRelicPath, "blood-step", "Blood Step",
			"The Countess's heart, still beating. Your dodges carry further, and a perfect dodge bursts in blood around you.");
		RelicData silverRounds = GetOrCreateRelic(SilverRoundsRelicPath, "silver-rounds", "Silver Rounds",
			"The Huntsman's own ammunition. Revolver shots stagger harder and pass through the first enemy they hit.");
		if (dodgeData.BloodStep == null) dodgeData.BloodStep = bloodStep;
		if (dodgeData.BloodStepFX == null) dodgeData.BloodStepFX = enemyData.DeathFX;
		EditorUtility.SetDirty(dodgeData);
		if (revolverData.SilverRelic == null) revolverData.SilverRelic = silverRounds;
		EditorUtility.SetDirty(revolverData);
		StyleData styleData = GetOrCreateAsset<StyleData>(StyleDataPath, out _);

		SetupPlayerPrefab(revolverData, shotgunData, meleeData, dodgeData, styleData, revolverMat, woodMat, fistMat);
		AssetDatabase.SaveAssets();

		Transform cameraRoot = BuildScene(enemyPrefab, healthPickup, healthKitPickup, ammoPickup, floorMat, wallMat, coverMat);
		SetupCameras(cameraRoot);

		// test waves: thralls, then each new enemy alone, then all of them together (which repeats)
		var spawner = Object.FindAnyObjectByType<EnemySpawner>();
		if (spawner != null)
		{
			spawner.Waves = new[]
			{
				Wave(enemyPrefab, enemyPrefab, enemyPrefab),
				Wave(guardianPrefab, guardianPrefab),
				Wave(batSwarmPrefab),
				Wave(bloodKnightPrefab),
				Wave(bloodKnightPrefab, guardianPrefab, batSwarmPrefab, enemyPrefab, enemyPrefab),
			};
		}

		// saved volumes, and every sound into the mixer (prefabs and this scene)
		GameObject arena = GameObject.Find(ArenaRootName);
		if (arena != null) GetOrAdd<MixerVolumes>(arena).Mixer = AudioMixerRouting.LoadMixer();
		AudioMixerRouting.RouteAll();

		EditorSceneManager.MarkSceneDirty(scene);
		EditorSceneManager.SaveScene(scene);
		Debug.Log("[PrototypeArenaBuilder] Prototype arena built into " + ScenePath);
	}

	// ---------------------------------------------------------------- project setup

	private static void SetupLayers()
	{
		var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
		SerializedProperty layers = tagManager.FindProperty("layers");
		SetLayerName(layers, PlayerLayer, "Player");
		SetLayerName(layers, EnemyLayer, "Enemy");
		tagManager.ApplyModifiedProperties();
	}

	private static void SetLayerName(SerializedProperty layers, int index, string name)
	{
		SerializedProperty layer = layers.GetArrayElementAtIndex(index);
		if (string.IsNullOrEmpty(layer.stringValue))
		{
			layer.stringValue = name;
		}
		else if (layer.stringValue != name)
		{
			Debug.LogWarning($"[PrototypeArenaBuilder] Layer {index} is already named '{layer.stringValue}', expected '{name}'.");
		}
	}

	private static Material GetOrCreateMaterial(string name, string shaderName, Color color)
	{
		string path = $"{MaterialFolder}/{name}.mat";
		Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
		if (material != null) return material;

		EnsureFolder(MaterialFolder);
		material = new Material(Shader.Find(shaderName));
		material.SetColor("_BaseColor", color);
		AssetDatabase.CreateAsset(material, path);
		return material;
	}

	private static RelicData GetOrCreateRelic(string path, string id, string displayName, string description)
	{
		RelicData relic = GetOrCreateAsset<RelicData>(path, out bool created);
		if (created)
		{
			relic.Id = id;
			relic.DisplayName = displayName;
			relic.Description = description;
			EditorUtility.SetDirty(relic);
		}
		return relic;
	}

	// a URP/Lit material for relic models (their packs' own materials are Built-in): dark metal glowing in
	// `glow`. Made once
	internal static Material GetOrCreateRelicMaterial(string name, Color baseColor, Color glow)
	{
		Material material = GetOrCreateMaterial(name, LitShader, baseColor);
		if (!material.IsKeywordEnabled("_EMISSION"))
		{
			material.SetFloat("_Metallic", 0.8f);
			material.SetFloat("_Smoothness", 0.7f);
			material.EnableKeyword("_EMISSION");
			material.SetColor("_EmissionColor", glow);
			material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
			EditorUtility.SetDirty(material);
		}
		return material;
	}

	internal static T GetOrCreateAsset<T>(string path, out bool created) where T : ScriptableObject
	{
		T asset = AssetDatabase.LoadAssetAtPath<T>(path);
		created = asset == null;
		if (!created) return asset;

		EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
		asset = ScriptableObject.CreateInstance<T>();
		AssetDatabase.CreateAsset(asset, path);
		return asset;
	}

	// optional: missing clips just leave the slot empty
	internal static AudioClip LoadClip(string fileName)
	{
		string path = FindAudioPath(fileName);
		var clip = path != null ? AssetDatabase.LoadAssetAtPath<AudioClip>(path) : null;
		if (clip == null) Debug.LogWarning($"[PrototypeArenaBuilder] Audio clip not found under {AudioFolder}: {fileName}");
		return clip;
	}

	// clips are sorted into subfolders (SFX/Weapons, Ambience, ...) for the mixer, so they're found by file name
	internal static string FindAudioPath(string fileName)
	{
		foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder }))
		{
			string path = AssetDatabase.GUIDToAssetPath(guid);
			if (System.IO.Path.GetFileName(path) == fileName) return path;
		}
		return null;
	}

	// the clips that exist, in order; missing ones are skipped (and warned about by LoadClip)
	private static AudioClip[] LoadClips(string[] fileNames)
	{
		var clips = new System.Collections.Generic.List<AudioClip>();
		foreach (string name in fileNames)
		{
			AudioClip clip = LoadClip(name);
			if (clip != null) clips.Add(clip);
		}
		return clips.ToArray();
	}

	internal static void EnsureFolder(string folder)
	{
		if (AssetDatabase.IsValidFolder(folder)) return;
		string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
		EnsureFolder(parent);
		AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
	}

	// ---------------------------------------------------------------- prefabs

	private static GameObject GetOrCreateEnemyPrefab(string path, EnemyData data, Material material)
	{
		GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
		if (existing != null) return existing;

		EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));

		var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
		root.layer = EnemyLayer;

		GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
		body.name = "Body";
		body.layer = EnemyLayer;
		body.transform.SetParent(root.transform, false);
		body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
		body.transform.localScale = new Vector3(1f, 1.8f, 1f);
		body.GetComponent<MeshRenderer>().sharedMaterial = material;

		// EnemyController's RequireComponent adds the NavMeshAgent and Health
		var controller = root.AddComponent<EnemyController>();
		controller.Data = data;
		controller.Body = body.GetComponent<MeshRenderer>();

		var agent = root.GetComponent<NavMeshAgent>();
		agent.radius = 0.5f;
		agent.height = 1.8f;
		agent.baseOffset = 0f;
		agent.angularSpeed = 720f;
		agent.speed = data.MoveSpeed;

		GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
		Object.DestroyImmediate(root);
		return prefab;
	}

	// Swaps an enemy prefab's cube (or an earlier model) for the vampire model at `height`, driven by
	// EnemyAnimator. The telegraph and hit flash move to the model's rim glow, since its shaders have no _BaseColor
	private static void SetupEnemyModel(string prefabPath, EnemyData data, float height, Material skin, Material cloth)
	{
		var source = AssetDatabase.LoadAssetAtPath<GameObject>(ThrallModelPath);
		AnimatorController controller = GetOrCreateVampireController();
		if (source == null || controller == null)
		{
			Debug.LogWarning("[PrototypeArenaBuilder] Vampire model or clips not found under " + VampireFolder + ", the thrall stays a cube.");
			return;
		}

		GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
		try
		{
			foreach (string oldName in new[] { "Body", "Model" })
			{
				Transform old = root.transform.Find(oldName);
				if (old != null) Object.DestroyImmediate(old.gameObject);
			}

			// a plain copy rather than a prefab instance, so the builder owns it
			GameObject model = Object.Instantiate(source, root.transform);
			model.name = "Model";
			model.transform.localPosition = Vector3.zero;
			model.transform.localRotation = Quaternion.Euler(0f, VampireModelYaw, 0f) * source.transform.localRotation;
			model.transform.localScale = source.transform.localScale;
			foreach (Collider collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
			foreach (Rigidbody body in model.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
			foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = EnemyLayer;
			SetModelMaterials(model, skin, cloth);

			// scaled to `height`, standing on the root and centred over it
			Bounds bounds = ModelBounds(model, root.transform);
			float scale = bounds.size.y > 0f ? height / bounds.size.y : 1f;
			model.transform.localScale *= scale;
			model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z) * scale;

			Animator animator = model.GetComponentInChildren<Animator>();
			if (animator == null) animator = model.AddComponent<Animator>();
			animator.runtimeAnimatorController = controller;
			animator.applyRootMotion = false;

			// the cube's box collider went with it; weapons need something to hit
			var capsule = root.GetComponent<CapsuleCollider>();
			if (capsule == null) capsule = root.AddComponent<CapsuleCollider>();
			capsule.center = new Vector3(0f, height * 0.5f, 0f);
			capsule.height = height;
			capsule.radius = 0.4f * height / ThrallHeight;

			var enemy = root.GetComponent<EnemyController>();
			enemy.Body = null;
			enemy.Visual = model.transform;
			var enemyAnimator = root.GetComponent<EnemyAnimator>();
			if (enemyAnimator == null) enemyAnimator = root.AddComponent<EnemyAnimator>();
			enemyAnimator.Animator = animator;
			root.GetComponent<NavMeshAgent>().height = height;

			PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
		}
		finally
		{
			PrefabUtility.UnloadPrefabContents(root);
		}

		// first switch from the cube: tint the rim, keep the body a while for the death animation. Later
		// runs leave the asset alone so Inspector tweaks stick
		if (data.TintProperty != "_FresnelColor")
		{
			data.TintProperty = "_FresnelColor";
			data.BodyColor = new Color(0.35f, 0.02f, 0.03f);
			data.CorpseTime = 2.5f;
			EditorUtility.SetDirty(data);
		}
	}

	// The Countess: her own EnemyData (made once from the defaults below, so Inspector tuning sticks), the
	// vampire model at CountessHeight in her own materials, and CountessBoss (her thralls, shriek, blink sound
	// and music; empty clip slots are filled, the thrall prefab is set every run). The model is rebuilt on every
	// run, like the thrall's. Needs the thrall prefab and data, so Build Prototype Arena must have run once.
	// Returns null if they're missing
	internal static GameObject BuildCountessPrefab()
	{
		var thrallData = AssetDatabase.LoadAssetAtPath<EnemyData>(EnemyDataPath);
		var thrallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
		if (thrallData == null || thrallPrefab == null)
		{
			Debug.LogError("[PrototypeArenaBuilder] Thrall prefab or data missing, so no Countess. Run Tools > Crimson Nights > Build Prototype Arena first.");
			return null;
		}

		EnemyData data = GetOrCreateAsset<EnemyData>(CountessDataPath, out bool created);
		if (created) ApplyCountessDefaults(data, thrallData);
		// her Lunge tell is her own shriek, not the thralls'
		if (data.ShriekClips == null || data.ShriekClips.Length == 0) data.ShriekClips = LoadClips(new[] { CountessShriekClipName });
		EditorUtility.SetDirty(data);

		GetOrCreateEnemyPrefab(CountessPrefabPath, data, GetOrCreateMaterial("Enemy_Thrall", LitShader, Color.white));
		SetupEnemyModel(CountessPrefabPath, data, CountessHeight,
			GetOrCreateMaterialCopy(CountessSkinSourcePath, CountessSkinPath), GetOrCreateMaterialCopy(CountessClothSourcePath, CountessClothPath));

		AudioClip music = AssetDatabase.LoadAssetAtPath<AudioClip>(CountessMusicPath);
		if (music == null) Debug.LogWarning("[PrototypeArenaBuilder] Boss music not found: " + CountessMusicPath);
		else StreamClip(CountessMusicPath);

		GameObject root = PrefabUtility.LoadPrefabContents(CountessPrefabPath);
		try
		{
			var boss = GetOrAdd<CountessBoss>(root);
			boss.ThrallPrefab = thrallPrefab;
			if (boss.ShriekClip == null) boss.ShriekClip = LoadClip(CountessShriekClipName);
			if (boss.BlinkClip == null) boss.BlinkClip = LoadClip(CountessBlinkClipName);
			if (boss.Music == null) boss.Music = music;
			root.GetComponent<NavMeshAgent>().radius = 0.55f;
			PrefabUtility.SaveAsPrefabAsset(root, CountessPrefabPath);
		}
		finally
		{
			PrefabUtility.UnloadPrefabContents(root);
		}
		AssetDatabase.SaveAssets();
		return AssetDatabase.LoadAssetAtPath<GameObject>(CountessPrefabPath);
	}

	// A stronger thrall: ten times the health, and armoured. Revolver shots and jabs flinch her between attacks,
	// but once she winds up a Strike only a hook, a haymaker or a close shotgun blast interrupts it, and a
	// perfect dodge always opens her up. Her Lunge reaches further, and only a haymaker or a near point-blank
	// blast stops it
	private static void ApplyCountessDefaults(EnemyData data, EnemyData thrall)
	{
		data.MaxHealth = 600f;
		data.MoveSpeed = 5f;
		data.Acceleration = 30f;
		data.DetectionRange = 40f;
		data.Strike = new EnemyData.Attack
		{
			MaxRange = 2.2f,
			ReachGrace = 0.7f,
			Angle = 80f,
			WindUpTime = 0.7f,
			Damage = 15f,
			RecoverTime = 0.7f,
			StaggerThreshold = 30f,
			TelegraphColor = new Color(1f, 0.85f, 0.1f),
		};
		data.Lunge = new EnemyData.Attack
		{
			MinRange = 4f,
			MaxRange = 9f,
			ReachGrace = 0.6f,
			Angle = 60f,
			WindUpTime = 0.8f,
			Damage = 28f,
			RecoverTime = 1.1f,
			Cooldown = 3.5f,
			StaggerThreshold = 45f,
			TelegraphColor = new Color(1f, 0.3f, 0.05f),
		};
		data.LungeOvershoot = 1.5f;
		data.LungeMaxDistance = 11f;
		data.LungeSpeed = 20f;
		data.LungeHitRadius = 1.3f;
		data.StaggerTime = 0.4f;
		data.BaseStaggerThreshold = 15f;
		data.KnockbackScale = 0.3f;

		data.AttackHitClip = thrall.AttackHitClip;
		data.HitFX = thrall.HitFX;
		data.DeathFX = thrall.DeathFX;
		data.BiteFX = thrall.BiteFX;
		data.TintProperty = "_FresnelColor";
		data.BodyColor = new Color(0.45f, 0.03f, 0.2f);
		data.HitFlashColor = Color.white;
		data.CorpseTime = 4f;
	}

	// long music streams instead of sitting decoded in memory
	internal static void StreamClip(string path)
	{
		if (!(AssetImporter.GetAtPath(path) is AudioImporter importer)) return;
		AudioImporterSampleSettings settings = importer.defaultSampleSettings;
		if (settings.loadType == AudioClipLoadType.Streaming && settings.compressionFormat == AudioCompressionFormat.Vorbis) return;
		settings.loadType = AudioClipLoadType.Streaming;
		settings.compressionFormat = AudioCompressionFormat.Vorbis;
		importer.defaultSampleSettings = settings;
		importer.SaveAndReimport();
	}

	// gives a vampire model its own skin and cloth materials (the pack's cloth materials have "Cloth" in their
	// names); a null material leaves those slots alone
	private static void SetModelMaterials(GameObject model, Material skin, Material cloth)
	{
		foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
		{
			Material[] materials = renderer.sharedMaterials;
			for (int i = 0; i < materials.Length; i++)
			{
				if (materials[i] == null) continue;
				Material replacement = materials[i].name.Contains("Cloth") ? cloth : skin;
				if (replacement != null) materials[i] = replacement;
			}
			renderer.sharedMaterials = materials;
		}
	}

	// a project-owned copy of a pack material, made once so its Inspector tweaks stick
	private static Material GetOrCreateMaterialCopy(string sourcePath, string path)
	{
		var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
		if (existing != null) return existing;
		if (AssetDatabase.LoadAssetAtPath<Material>(sourcePath) == null) return null;

		EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
		AssetDatabase.CopyAsset(sourcePath, path);
		return AssetDatabase.LoadAssetAtPath<Material>(path);
	}

	// round droplets cut out of the default particle texture: opaque, so they sort simply, and unlit, so they
	// read as blood even in the dark rooms. Colour comes from each particle
	private static Material GetOrCreateBloodMaterial()
	{
		string path = $"{MaterialFolder}/FX_Blood.mat";
		var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
		if (existing != null) return existing;

		EnsureFolder(MaterialFolder);
		var material = new Material(Shader.Find(FxShader));
		var dot = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
		if (dot != null) material.SetTexture("_BaseMap", dot);
		material.SetColor("_BaseColor", Color.white);
		material.SetFloat("_AlphaClip", 1f);
		material.SetFloat("_Cutoff", 0.4f);
		material.EnableKeyword("_ALPHATEST_ON");
		material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
		AssetDatabase.CreateAsset(material, path);
		return material;
	}

	// A one-shot burst of dark red droplets thrown along +Z in a cone, falling under gravity. With `collide`
	// they land on the floor and stay there until they fade. Destroys itself when done
	private static GameObject GetOrCreateBloodPrefab(string path, Material material, int count, float coneAngle,
		Vector2 speed, Vector2 size, Vector2 lifetime, bool collide)
	{
		var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
		if (existing != null) return existing;

		EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
		var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
		var particles = root.AddComponent<ParticleSystem>();
		particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

		ParticleSystem.MainModule main = particles.main;
		main.duration = 1f;
		main.loop = false;
		main.playOnAwake = true;
		main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
		main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
		main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
		main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.3f, 0f, 0.01f), new Color(0.65f, 0.02f, 0.03f));
		main.gravityModifier = 1.6f;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.stopAction = ParticleSystemStopAction.Destroy;
		main.maxParticles = count * 2;

		ParticleSystem.EmissionModule emission = particles.emission;
		emission.rateOverTime = 0f;
		emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

		ParticleSystem.ShapeModule shape = particles.shape;
		shape.shapeType = ParticleSystemShapeType.Cone;
		shape.angle = coneAngle;
		shape.radius = 0.05f;

		ParticleSystem.SizeOverLifetimeModule shrink = particles.sizeOverLifetime;
		shrink.enabled = true;
		shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.4f));

		if (collide)
		{
			ParticleSystem.CollisionModule collision = particles.collision;
			collision.enabled = true;
			collision.type = ParticleSystemCollisionType.World;
			collision.mode = ParticleSystemCollisionMode.Collision3D;
			collision.collidesWith = 1 << 0;
			collision.dampen = 1f;
			collision.bounce = 0f;
			collision.lifetimeLoss = 0f;
			collision.radiusScale = 0.5f;
			collision.quality = ParticleSystemCollisionQuality.Medium;
		}

		var renderer = root.GetComponent<ParticleSystemRenderer>();
		renderer.sharedMaterial = material;
		renderer.renderMode = ParticleSystemRenderMode.Billboard;
		renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		renderer.receiveShadows = false;

		GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
		Object.DestroyImmediate(root);
		return prefab;
	}

	// ---------------------------------------------------------------- Phase 5 enemies (Guardian, bat swarm, Blood Knight)

	// The Guardian: a gargoyle statue that moves only while unseen (StatueGuardian). Its data is made once (so
	// Inspector tuning sticks); the prefab is made if missing and its statue model rebuilt on every run
	internal static GameObject BuildGuardianPrefab(GameObject hitFX)
	{
		var thrallData = AssetDatabase.LoadAssetAtPath<EnemyData>(EnemyDataPath);
		var source = AssetDatabase.LoadAssetAtPath<GameObject>(GargoylePrefabPath);
		if (thrallData == null || source == null)
		{
			Debug.LogWarning("[PrototypeArenaBuilder] Thrall data or the gargoyle model (" + GargoylePrefabPath + ") missing, so no Guardian.");
			return null;
		}

		EnemyData data = GetOrCreateAsset<EnemyData>(GuardianDataPath, out bool created);
		if (created) ApplyGuardianDefaults(data, thrallData, hitFX, GetOrCreateStoneCrumblePrefab(StoneCrumblePath));
		EditorUtility.SetDirty(data);

		bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(GuardianPrefabPath) != null;
		EnsureFolder(System.IO.Path.GetDirectoryName(GuardianPrefabPath).Replace('\\', '/'));
		GameObject root = exists ? PrefabUtility.LoadPrefabContents(GuardianPrefabPath) : new GameObject("Guardian");
		try
		{
			root.layer = EnemyLayer;
			var controller = GetOrAdd<EnemyController>(root);
			controller.Data = data;
			controller.Body = null;
			GetOrAdd<StatueGuardian>(root);

			Transform old = root.transform.Find("Visual");
			if (old != null) Object.DestroyImmediate(old.gameObject);
			var visual = new GameObject("Visual").transform;
			visual.SetParent(root.transform, false);
			GameObject model = Object.Instantiate(source, visual);
			model.name = "Model";
			model.transform.localRotation = Quaternion.Euler(0f, GuardianModelYaw, 0f) * source.transform.localRotation;
			foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
			foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
			{
				t.gameObject.layer = EnemyLayer;
				t.gameObject.isStatic = false;
			}
			Material stone = GetOrCreateGuardianMaterial();
			foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
			{
				var materials = new Material[r.sharedMaterials.Length];
				for (int i = 0; i < materials.Length; i++) materials[i] = stone;
				r.sharedMaterials = materials;
			}

			// scaled to GuardianHeight, standing on the root and centred over it
			Bounds bounds = ModelBounds(model, root.transform);
			float scale = bounds.size.y > 0f ? GuardianHeight / bounds.size.y : 1f;
			model.transform.localScale *= scale;
			model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z) * scale;
			float radius = Mathf.Clamp(Mathf.Max(bounds.size.x, bounds.size.z) * scale * 0.4f, 0.35f, 0.8f);

			controller.Visual = visual;
			var capsule = GetOrAdd<CapsuleCollider>(root);
			capsule.center = new Vector3(0f, GuardianHeight * 0.5f, 0f);
			capsule.height = GuardianHeight;
			capsule.radius = radius;

			var agent = root.GetComponent<NavMeshAgent>();
			agent.radius = radius;
			agent.height = GuardianHeight;
			agent.baseOffset = 0f;
			agent.angularSpeed = 900f;
			agent.speed = data.MoveSpeed;

			PrefabUtility.SaveAsPrefabAsset(root, GuardianPrefabPath);
		}
		finally
		{
			if (exists) PrefabUtility.UnloadPrefabContents(root);
			else Object.DestroyImmediate(root);
		}
		return AssetDatabase.LoadAssetAtPath<GameObject>(GuardianPrefabPath);
	}

	private static void ApplyGuardianDefaults(EnemyData data, EnemyData thrall, GameObject hitFX, GameObject deathFX)
	{
		data.MaxHealth = 150f;
		data.MoveSpeed = 7.5f;
		data.Acceleration = 40f;
		data.DetectionRange = 30f;
		// quick, because it only ever swings while the player isn't looking
		data.Strike = new EnemyData.Attack
		{
			MaxRange = 1.9f,
			ReachGrace = 0.5f,
			Angle = 70f,
			WindUpTime = 0.3f,
			Damage = 22f,
			RecoverTime = 0.7f,
			StaggerThreshold = 40f,
			TelegraphColor = new Color(1f, 0.6f, 0.2f),
		};
		// no lunge: it never gets a clear run while watched
		data.Lunge = new EnemyData.Attack { MinRange = 0f, MaxRange = 0f, Cooldown = 999f };
		data.StaggerTime = 0.5f;
		data.BaseStaggerThreshold = 40f;
		data.KnockbackScale = 0.1f;
		data.AttackHitClip = LoadClip("dragon-studio-hard-punch-sfx-515251.mp3");
		data.ShriekClips = new AudioClip[0];
		data.HitFX = hitFX;
		data.DeathFX = deathFX;
		data.BiteFX = null;
		data.TintProperty = "_BaseColor";
		data.BodyColor = Color.white;
		data.HitFlashColor = new Color(1f, 0.8f, 0.6f);
		data.CorpseTime = 0f;
		CopyDrops(data, thrall);
	}

	// The bat swarm: BatSwarm with its own data (made once). The prefab is made if missing; its references are
	// set on every run, the rest (count, flight) stays as tuned
	internal static GameObject BuildBatSwarmPrefab()
	{
		var thrallData = AssetDatabase.LoadAssetAtPath<EnemyData>(EnemyDataPath);
		if (thrallData == null) return null;

		EnemyData data = GetOrCreateAsset<EnemyData>(BatSwarmDataPath, out bool created);
		if (created) ApplyBatDefaults(data, thrallData);
		EditorUtility.SetDirty(data);

		bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(BatSwarmPrefabPath) != null;
		EnsureFolder(System.IO.Path.GetDirectoryName(BatSwarmPrefabPath).Replace('\\', '/'));
		GameObject root = exists ? PrefabUtility.LoadPrefabContents(BatSwarmPrefabPath) : new GameObject("BatSwarm");
		try
		{
			var swarm = GetOrAdd<BatSwarm>(root);
			swarm.Data = data;
			swarm.BatMaterial = GetOrCreateBatMaterial();
			PrefabUtility.SaveAsPrefabAsset(root, BatSwarmPrefabPath);
		}
		finally
		{
			if (exists) PrefabUtility.UnloadPrefabContents(root);
			else Object.DestroyImmediate(root);
		}
		return AssetDatabase.LoadAssetAtPath<GameObject>(BatSwarmPrefabPath);
	}

	private static void ApplyBatDefaults(EnemyData data, EnemyData thrall)
	{
		data.MaxHealth = 1f;
		data.MoveSpeed = 6f;
		data.Acceleration = 14f;
		data.DetectionRange = 25f;
		data.Strike = new EnemyData.Attack { MaxRange = 0.7f, WindUpTime = 0.45f, Damage = 6f, RecoverTime = 1f };
		data.Lunge = new EnemyData.Attack { MinRange = 0f, MaxRange = 0f, Cooldown = 999f };
		data.AttackHitClip = thrall.AttackHitClip;
		// the thralls' shrieks, pitched up into screeches by the swarm
		data.ShriekClips = thrall.ShriekClips;
		data.ShriekVolume = 0.5f;
		data.HitFX = thrall.HitFX;
		data.DeathFX = null;
		data.BiteFX = thrall.BiteFX;
		CopyDrops(data, thrall);
		data.DropChance = 0.8f;
	}

	// The Blood Knight: the vampire model, big, in dark-red copies of the thrall materials, slow and heavy. Data
	// made once; model rebuilt on every run, like the thrall's
	internal static GameObject BuildBloodKnightPrefab()
	{
		var thrallData = AssetDatabase.LoadAssetAtPath<EnemyData>(EnemyDataPath);
		if (thrallData == null) return null;

		EnemyData data = GetOrCreateAsset<EnemyData>(BloodKnightDataPath, out bool created);
		if (created) ApplyBloodKnightDefaults(data, thrallData);
		EditorUtility.SetDirty(data);

		GetOrCreateEnemyPrefab(BloodKnightPrefabPath, data, GetOrCreateMaterial("Enemy_Thrall", LitShader, Color.white));
		SetupEnemyModel(BloodKnightPrefabPath, data, BloodKnightHeight,
			GetOrCreateKnightMaterial(ThrallSkinSourcePath, BloodKnightSkinPath), GetOrCreateKnightMaterial(ThrallClothSourcePath, BloodKnightClothPath));

		GameObject root = PrefabUtility.LoadPrefabContents(BloodKnightPrefabPath);
		try
		{
			root.GetComponent<NavMeshAgent>().radius = 0.65f;
			PrefabUtility.SaveAsPrefabAsset(root, BloodKnightPrefabPath);
		}
		finally
		{
			PrefabUtility.UnloadPrefabContents(root);
		}
		return AssetDatabase.LoadAssetAtPath<GameObject>(BloodKnightPrefabPath);
	}

	private static void ApplyBloodKnightDefaults(EnemyData data, EnemyData thrall)
	{
		data.MaxHealth = 220f;
		data.MoveSpeed = 2.6f;
		data.Acceleration = 12f;
		data.DetectionRange = 25f;
		// a long, heavy swing: only a hook, haymaker or close shotgun blast breaks it
		data.Strike = new EnemyData.Attack
		{
			MaxRange = 2.4f,
			ReachGrace = 0.7f,
			Angle = 75f,
			WindUpTime = 0.9f,
			Damage = 30f,
			RecoverTime = 1f,
			StaggerThreshold = 45f,
			TelegraphColor = new Color(1f, 0.85f, 0.1f),
		};
		// the shoulder charge
		data.Lunge = new EnemyData.Attack
		{
			MinRange = 6f,
			MaxRange = 9f,
			ReachGrace = 0.6f,
			Angle = 45f,
			WindUpTime = 1f,
			Damage = 35f,
			RecoverTime = 1.4f,
			Cooldown = 5f,
			StaggerThreshold = 60f,
			TelegraphColor = new Color(1f, 0.3f, 0.05f),
		};
		data.LungeOvershoot = 2f;
		data.LungeMaxDistance = 11f;
		data.LungeSpeed = 14f;
		data.LungeHitRadius = 1.4f;
		data.StaggerTime = 0.5f;
		data.BaseStaggerThreshold = 20f;
		data.KnockbackScale = 0.2f;
		data.AttackHitClip = thrall.AttackHitClip;
		data.ShriekClips = thrall.ShriekClips;
		data.HitFX = thrall.HitFX;
		data.DeathFX = thrall.DeathFX;
		data.BiteFX = thrall.BiteFX;
		data.TintProperty = "_FresnelColor";
		data.BodyColor = new Color(0.3f, 0f, 0.02f);
		data.HitFlashColor = Color.white;
		data.CorpseTime = 3f;
		CopyDrops(data, thrall);
		data.DropChance = 1f;
		data.MajorHealthChance = 0.15f;
	}

	private static void CopyDrops(EnemyData data, EnemyData thrall)
	{
		data.AmmoDrop = thrall.AmmoDrop;
		data.HealthDrop = thrall.HealthDrop;
		data.MajorHealthDrop = thrall.MajorHealthDrop;
		data.DropChance = thrall.DropChance;
		data.BothChance = thrall.BothChance;
		data.MajorHealthChance = thrall.MajorHealthChance;
		data.DropLifetime = thrall.DropLifetime;
	}

	// URP/Lit from the gargoyle's own textures (its material is Built-in Standard, which renders pink)
	private static Material GetOrCreateGuardianMaterial()
	{
		var existing = AssetDatabase.LoadAssetAtPath<Material>(GuardianMaterialPath);
		if (existing != null) return existing;

		EnsureFolder(EnemyMaterialFolder);
		var material = new Material(Shader.Find(LitShader));
		var source = AssetDatabase.LoadAssetAtPath<Material>(GargoyleMaterialPath);
		if (source != null)
		{
			if (source.HasProperty("_MainTex") && source.GetTexture("_MainTex") != null) material.SetTexture("_BaseMap", source.GetTexture("_MainTex"));
			if (source.HasProperty("_BumpMap") && source.GetTexture("_BumpMap") != null)
			{
				material.SetTexture("_BumpMap", source.GetTexture("_BumpMap"));
				material.EnableKeyword("_NORMALMAP");
			}
			if (source.HasProperty("_OcclusionMap") && source.GetTexture("_OcclusionMap") != null)
			{
				material.SetTexture("_OcclusionMap", source.GetTexture("_OcclusionMap"));
				material.EnableKeyword("_OCCLUSIONMAP");
			}
		}
		material.SetColor("_BaseColor", Color.white);
		material.SetFloat("_Smoothness", 0.2f);
		AssetDatabase.CreateAsset(material, GuardianMaterialPath);
		return material;
	}

	// dark, matte and double-sided (a bat's wings are single triangles)
	private static Material GetOrCreateBatMaterial()
	{
		var existing = AssetDatabase.LoadAssetAtPath<Material>(BatMaterialPath);
		if (existing != null) return existing;

		EnsureFolder(EnemyMaterialFolder);
		var material = new Material(Shader.Find(LitShader));
		material.SetColor("_BaseColor", new Color(0.12f, 0.08f, 0.08f));
		material.SetFloat("_Smoothness", 0.15f);
		material.SetFloat("_Cull", 0f);
		material.doubleSidedGI = true;
		AssetDatabase.CreateAsset(material, BatMaterialPath);
		return material;
	}

	// a copy of a thrall material, re-hued to the Knights' darker red the first time (tweak _Body_HUE there)
	private static Material GetOrCreateKnightMaterial(string sourcePath, string path)
	{
		bool existed = AssetDatabase.LoadAssetAtPath<Material>(path) != null;
		Material material = GetOrCreateMaterialCopy(sourcePath, path);
		if (!existed && material != null)
		{
			if (material.HasProperty("_Body_HUE")) material.SetFloat("_Body_HUE", BloodKnightHue);
			EditorUtility.SetDirty(material);
		}
		return material;
	}

	// a statue breaking up: stone chunks that bounce and settle, in a cloud of dust. The chunks are the root,
	// being the longest-lived
	private static GameObject GetOrCreateStoneCrumblePrefab(string path)
	{
		var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
		if (existing != null) return existing;

		EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
		var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
		Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
		AddBurst(root, GetOrCreateParticleMaterial("FX_Glass", false, false), 28, 70f, new Vector2(2f, 5f),
			new Vector2(0.06f, 0.16f), new Vector2(1.8f, 2.6f), new Color(0.45f, 0.43f, 0.4f), new Color(0.3f, 0.29f, 0.27f),
			1.6f, endSize: 0.9f, collide: true, bounce: 0.2f, mesh: cube);

		var dust = new GameObject("Dust");
		dust.transform.SetParent(root.transform, false);
		AddBurst(dust, GetOrCreateParticleMaterial("FX_Dust", false, true), 10, 80f, new Vector2(0.4f, 1.2f),
			new Vector2(0.3f, 0.6f), new Vector2(1f, 1.6f), new Color(0.4f, 0.38f, 0.35f, 0.5f),
			new Color(0.55f, 0.52f, 0.48f, 0.35f), -0.05f, endSize: 3f);

		GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
		Object.DestroyImmediate(root);
		return prefab;
	}

	private static EnemySpawner.Wave Wave(params GameObject[] enemies)
	{
		return new EnemySpawner.Wave { Enemies = System.Array.FindAll(enemies, e => e != null) };
	}

	// AddBurst / GetOrCreateParticleMaterial are below

	// A transparent URP particle material lit by nothing, coloured by each particle. `additive` glows (sparks,
	// flashes), otherwise it alpha-blends (dust, glass). `textured` uses the soft default particle dot; without
	// it particles are flat shapes (glass shards). Made once
	public static Material GetOrCreateParticleMaterial(string name, bool additive, bool textured)
	{
		string path = $"{MaterialFolder}/{name}.mat";
		var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
		if (existing != null) return existing;

		EnsureFolder(MaterialFolder);
		var material = new Material(Shader.Find(FxShader));
		if (textured)
		{
			var dot = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
			if (dot != null) material.SetTexture("_BaseMap", dot);
		}
		var one = (float)UnityEngine.Rendering.BlendMode.One;
		var oneMinusSrcAlpha = (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha;
		material.SetColor("_BaseColor", Color.white);
		material.SetFloat("_Surface", 1f);
		material.SetFloat("_Blend", additive ? 2f : 0f);
		material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
		material.SetFloat("_DstBlend", additive ? one : oneMinusSrcAlpha);
		material.SetFloat("_SrcBlendAlpha", one);
		material.SetFloat("_DstBlendAlpha", additive ? one : oneMinusSrcAlpha);
		material.SetFloat("_ZWrite", 0f);
		material.SetFloat("_Cull", 0f); // both sides, for spinning shards
		material.SetOverrideTag("RenderType", "Transparent");
		material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
		material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
		AssetDatabase.CreateAsset(material, path);
		return material;
	}

	// Adds a one-shot burst to `go`: `count` particles thrown along +Z in a cone, shrinking (or growing) to
	// `endSize` and fading out at the end of their lives. `stretch` draws them as streaks along their motion,
	// `mesh` as spinning 3D shapes. With `collide` they bounce off Default-layer geometry. Destroys its object
	// when done (callers that keep the object set stopAction back)
	public static ParticleSystem AddBurst(GameObject go, Material material, int count, float coneAngle, Vector2 speed,
		Vector2 size, Vector2 lifetime, Color colorA, Color colorB, float gravity = 0f, bool stretch = false,
		bool localSpace = false, float endSize = 0.4f, bool collide = false, float bounce = 0f, Mesh mesh = null)
	{
		var particles = go.AddComponent<ParticleSystem>();
		particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

		ParticleSystem.MainModule main = particles.main;
		main.duration = Mathf.Max(0.05f, lifetime.y);
		main.loop = false;
		main.playOnAwake = true;
		main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
		main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
		main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
		main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
		main.gravityModifier = gravity;
		main.simulationSpace = localSpace ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
		main.stopAction = ParticleSystemStopAction.Destroy;
		main.maxParticles = count * 2;
		if (mesh != null)
		{
			main.startRotation3D = true;
			main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
			main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
			main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
		}
		else if (!stretch)
		{
			main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
		}

		ParticleSystem.EmissionModule emission = particles.emission;
		emission.rateOverTime = 0f;
		emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

		ParticleSystem.ShapeModule shape = particles.shape;
		shape.shapeType = ParticleSystemShapeType.Cone;
		shape.angle = coneAngle;
		shape.radius = 0.02f;

		ParticleSystem.SizeOverLifetimeModule sizeOverLife = particles.sizeOverLifetime;
		sizeOverLife.enabled = true;
		sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, endSize));

		ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
		fade.enabled = true;
		var gradient = new Gradient();
		gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
			new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
		fade.color = gradient;

		if (mesh != null)
		{
			ParticleSystem.RotationOverLifetimeModule spin = particles.rotationOverLifetime;
			spin.enabled = true;
			spin.separateAxes = true;
			spin.x = new ParticleSystem.MinMaxCurve(-8f, 8f);
			spin.y = new ParticleSystem.MinMaxCurve(-8f, 8f);
			spin.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
		}

		if (collide)
		{
			ParticleSystem.CollisionModule collision = particles.collision;
			collision.enabled = true;
			collision.type = ParticleSystemCollisionType.World;
			collision.mode = ParticleSystemCollisionMode.Collision3D;
			collision.collidesWith = 1 << 0;
			collision.dampen = bounce > 0f ? 0.4f : 1f;
			collision.bounce = bounce;
			collision.lifetimeLoss = 0f;
			collision.radiusScale = 0.5f;
			collision.quality = ParticleSystemCollisionQuality.Medium;
		}

		var renderer = go.GetComponent<ParticleSystemRenderer>();
		renderer.sharedMaterial = material;
		if (mesh != null)
		{
			renderer.renderMode = ParticleSystemRenderMode.Mesh;
			renderer.mesh = mesh;
		}
		else if (stretch)
		{
			renderer.renderMode = ParticleSystemRenderMode.Stretch;
			renderer.velocityScale = 0.03f;
			renderer.lengthScale = 1f;
		}
		else
		{
			renderer.renderMode = ParticleSystemRenderMode.Billboard;
		}
		renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		renderer.receiveShadows = false;
		return particles;
	}

	// a quick flare that rides with the gun, plus sparks thrown out of the barrel. The sparks are the root, as
	// they outlive the flare and the root's Destroy takes the whole effect
	private static GameObject GetOrCreateMuzzlePrefab(string path, float flareSize, int sparkCount)
	{
		var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
		if (existing != null) return existing;

		EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
		Material glow = GetOrCreateParticleMaterial("FX_Spark", true, true);
		var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
		AddBurst(root, glow, sparkCount, 14f, new Vector2(3f, 8f), new Vector2(0.012f, 0.025f), new Vector2(0.06f, 0.14f),
			new Color(1f, 0.85f, 0.45f), new Color(1f, 0.55f, 0.15f), 0.3f, stretch: true);

		var flare = new GameObject("Flare");
		flare.transform.SetParent(root.transform, false);
		AddBurst(flare, glow, 2, 0f, Vector2.zero, new Vector2(flareSize * 0.7f, flareSize), new Vector2(0.04f, 0.06f),
			new Color(1f, 0.9f, 0.6f), new Color(1f, 0.6f, 0.25f), localSpace: true, endSize: 1.4f);

		GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
		Object.DestroyImmediate(root);
		return prefab;
	}

	// a puff of grey dust off the surface with a spray of sparks that bounce. Dust is the root, being the
	// longest-lived
	private static GameObject GetOrCreateImpactPrefab(string path)
	{
		var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
		if (existing != null) return existing;

		EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
		var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
		AddBurst(root, GetOrCreateParticleMaterial("FX_Dust", false, true), 4, 30f, new Vector2(0.3f, 0.9f),
			new Vector2(0.08f, 0.16f), new Vector2(0.5f, 0.9f), new Color(0.35f, 0.32f, 0.3f, 0.5f),
			new Color(0.5f, 0.47f, 0.44f, 0.35f), -0.05f, endSize: 2.5f);

		var sparks = new GameObject("Sparks");
		sparks.transform.SetParent(root.transform, false);
		AddBurst(sparks, GetOrCreateParticleMaterial("FX_Spark", true, true), 10, 40f, new Vector2(2f, 5f),
			new Vector2(0.01f, 0.02f), new Vector2(0.1f, 0.3f), new Color(1f, 0.8f, 0.4f), new Color(1f, 0.55f, 0.2f),
			1.2f, stretch: true, collide: true, bounce: 0.3f);

		GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
		Object.DestroyImmediate(root);
		return prefab;
	}

	// Glass shards burst along `go`'s +Z, spinning, then falling and skittering on the floor. Waits to be
	// played (Encounter plays it with its start sound) and stays in the scene afterwards
	public static void AddGlassBurst(GameObject go, int count)
	{
		Mesh quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
		ParticleSystem glass = AddBurst(go, GetOrCreateParticleMaterial("FX_Glass", false, false), count, 50f,
			new Vector2(1.5f, 4f), new Vector2(0.03f, 0.09f), new Vector2(1.5f, 2.5f), new Color(0.8f, 0.9f, 1f, 0.75f),
			new Color(0.6f, 0.7f, 0.8f, 0.5f), 1.5f, endSize: 0.8f, collide: true, bounce: 0.25f, mesh: quad);
		ParticleSystem.MainModule main = glass.main;
		main.playOnAwake = false;
		main.stopAction = ParticleSystemStopAction.None;
	}

	// Level1 became TestArena, so the level names can follow play order (Museum is level 1). Renamed through the
	// AssetDatabase, which keeps the GUID and so every reference to the scene
	private static bool MigrateArenaScene()
	{
		if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null) return true;
		if (AssetDatabase.LoadAssetAtPath<SceneAsset>(OldScenePath) == null)
		{
			Debug.LogError($"[PrototypeArenaBuilder] Neither {ScenePath} nor {OldScenePath} exists.");
			return false;
		}
		string error = AssetDatabase.MoveAsset(OldScenePath, ScenePath);
		if (!string.IsNullOrEmpty(error))
		{
			Debug.LogError($"[PrototypeArenaBuilder] Couldn't rename {OldScenePath} to {ScenePath}: {error}");
			return false;
		}
		Debug.Log($"[PrototypeArenaBuilder] Renamed {OldScenePath} to {ScenePath}.");
		return true;
	}

	// the mesh bounds of a model's active renderers (skinned ones in their bind pose), in `space`
	private static Bounds ModelBounds(GameObject model, Transform space)
	{
		Bounds bounds = new Bounds();
		bool first = true;
		foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
		{
			Mesh mesh = renderer is SkinnedMeshRenderer skinned ? skinned.sharedMesh
				: renderer.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
			if (mesh == null) continue;
			Bounds meshBounds = mesh.bounds;
			for (int i = 0; i < 8; i++)
			{
				Vector3 corner = meshBounds.center + Vector3.Scale(meshBounds.extents,
					new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
				Vector3 point = space.InverseTransformPoint(renderer.transform.TransformPoint(corner));
				if (first) bounds = new Bounds(point, Vector3.zero);
				else bounds.Encapsulate(point);
				first = false;
			}
		}
		return bounds;
	}

	// The states EnemyAnimator plays: Locomotion (idle/walk/run on Speed), the attacks (speed from
	// AttackSpeed), Hit and Death, plus Agr (a roar) and WakeUp for the Countess. Made once and reused, so
	// Animator window tweaks stick; delete it to remake it
	private static AnimatorController GetOrCreateVampireController()
	{
		var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(VampireControllerPath);
		if (existing != null) return existing;

		foreach (string loop in new[] { "Idle", "Walk", "Run" }) SetClipLooping(VampireClipPath + loop + ".fbx");
		AnimationClip idle = LoadVampireClip("Idle"), walk = LoadVampireClip("Walk"), run = LoadVampireClip("Run");
		AnimationClip attackL = LoadVampireClip("Attack_L"), attackR = LoadVampireClip("Attack_R"), attackLR = LoadVampireClip("Attack_LR");
		AnimationClip hit = LoadVampireClip("Hit"), death = LoadVampireClip("Death");
		AnimationClip roar = LoadVampireClip("Agr"), wake = LoadVampireClip("Waking up");
		if (idle == null || run == null || attackL == null || hit == null || death == null) return null;

		EnsureFolder(System.IO.Path.GetDirectoryName(VampireControllerPath).Replace('\\', '/'));
		AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(VampireControllerPath);
		controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
		controller.AddParameter(new AnimatorControllerParameter { name = "AttackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });

		AnimatorStateMachine machine = controller.layers[0].stateMachine;
		AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
		tree.blendType = BlendTreeType.Simple1D;
		tree.blendParameter = "Speed";
		tree.useAutomaticThresholds = false;
		tree.AddChild(idle, 0f);
		if (walk != null) tree.AddChild(walk, 1.5f);
		tree.AddChild(run, 4.5f);
		machine.defaultState = locomotion;

		AddOneShotState(machine, locomotion, "Attack_L", attackL, true, true);
		AddOneShotState(machine, locomotion, "Attack_R", attackR != null ? attackR : attackL, true, true);
		AddOneShotState(machine, locomotion, "Attack_LR", attackLR != null ? attackLR : attackL, true, true);
		AddOneShotState(machine, locomotion, "Hit", hit, false, true);
		AddOneShotState(machine, locomotion, "Death", death, false, false);
		if (roar != null) AddOneShotState(machine, locomotion, "Agr", roar, false, true);
		if (wake != null) AddOneShotState(machine, locomotion, "WakeUp", wake, false, true);

		AssetDatabase.SaveAssets();
		return controller;
	}

	// a state that plays its clip once and, if `returns`, blends back to locomotion as it ends
	private static void AddOneShotState(AnimatorStateMachine machine, AnimatorState locomotion, string name, AnimationClip clip, bool attackSpeed, bool returns)
	{
		AnimatorState state = machine.AddState(name);
		state.motion = clip;
		if (attackSpeed)
		{
			state.speedParameterActive = true;
			state.speedParameter = "AttackSpeed";
		}
		if (!returns) return;
		AnimatorStateTransition back = state.AddTransition(locomotion);
		back.hasExitTime = true;
		back.exitTime = 0.92f;
		back.duration = 0.15f;
	}

	private static AnimationClip LoadVampireClip(string name)
	{
		foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(VampireClipPath + name + ".fbx"))
		{
			if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__")) return clip;
		}
		Debug.LogWarning("[PrototypeArenaBuilder] Vampire clip not found: " + VampireClipPath + name + ".fbx");
		return null;
	}

	// the pack's Walk clip is imported without looping
	private static void SetClipLooping(string path)
	{
		if (!(AssetImporter.GetAtPath(path) is ModelImporter importer)) return;
		ModelImporterClipAnimation[] clips = importer.clipAnimations;
		if (clips.Length == 0) clips = importer.defaultClipAnimations;
		bool changed = false;
		foreach (ModelImporterClipAnimation clip in clips)
		{
			if (clip.loopTime) continue;
			clip.loopTime = true;
			changed = true;
		}
		if (!changed) return;
		importer.clipAnimations = clips;
		importer.SaveAndReimport();
	}

	private static Pickup GetOrCreatePickupPrefab(string path, Pickup.Kind kind, int amount, float respawnTime, Color color, Material material, string clipName)
	{
		GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
		if (existing != null)
		{
			// the builder owns pickup sounds: an existing prefab is switched to clipName. Saved straight away,
			// since the model setup reloads the prefab from disk and would otherwise drop the change
			Pickup existingPickup = existing.GetComponent<Pickup>();
			bool changed = false;
			AudioClip clip = LoadClip(clipName);
			if (clip != null && existingPickup.PickupClip != clip)
			{
				existingPickup.PickupClip = clip;
				changed = true;
			}
			// Visual used to be a Renderer field, which a Transform field can't read back
			if (existingPickup.Visual == null && existing.transform.Find("Visual") != null)
			{
				existingPickup.Visual = existing.transform.Find("Visual");
				changed = true;
			}
			if (changed) PrefabUtility.SavePrefabAsset(existing);
			return existingPickup;
		}

		EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));

		// root sits on the floor with a generous trigger; the glowing sphere floats above it
		var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
		root.layer = IgnoreRaycastLayer;

		GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		visual.name = "Visual";
		visual.layer = IgnoreRaycastLayer;
		Object.DestroyImmediate(visual.GetComponent<Collider>());
		visual.transform.SetParent(root.transform, false);
		visual.transform.localPosition = new Vector3(0f, 0.6f, 0f);
		visual.transform.localScale = Vector3.one * 0.35f;
		var meshRenderer = visual.GetComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = material;
		meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

		var trigger = root.AddComponent<SphereCollider>();
		trigger.isTrigger = true;
		trigger.center = new Vector3(0f, 0.6f, 0f);
		trigger.radius = 0.8f;

		// kinematic body so the trigger reliably fires against the CharacterController
		var body = root.AddComponent<Rigidbody>();
		body.isKinematic = true;
		body.useGravity = false;

		var pickup = root.AddComponent<Pickup>();
		pickup.Type = kind;
		pickup.Amount = amount;
		pickup.RespawnTime = respawnTime;
		pickup.Color = color;
		pickup.Visual = visual.transform;
		pickup.PickupClip = LoadClip(clipName);

		GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
		Object.DestroyImmediate(root);
		return prefab.GetComponent<Pickup>();
	}

	// Close-range spread weapon: 8 pellets, and a lunge (stagger threshold 40) is only interrupted when 7+ land
	private static void ApplyShotgunDefaults(FirearmData data)
	{
		data.DisplayName = "Relic Shotgun";
		data.HitMask = ~(1 << PlayerLayer);
		data.Damage = 7f;
		data.Knockback = 0.15f;
		data.Stagger = 6f;
		data.Range = 25f;
		data.PelletCount = 8;
		data.SpreadAngle = 6f;
		data.FireInterval = 0.9f;
		data.MagazineSize = 2;
		data.ReloadTime = 1.8f;
		data.StartingReserveAmmo = 8;
		data.MaxReserveAmmo = 16;
		data.AmmoPerPickup = 4;
		data.KickDistance = 0.14f;
		data.KickAngle = 18f;
	}

	private static void SetupPlayerPrefab(FirearmData revolverData, FirearmData shotgunData, MeleeData meleeData, DodgeData dodgeData, StyleData styleData,
		Material metalMat, Material woodMat, Material fistMat)
	{
		GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
		try
		{
			GetOrAdd<Health>(root).MaxHealth = 100f;
			var death = GetOrAdd<PlayerDeath>(root);
			if (death.DeathClip == null) death.DeathClip = LoadClip(PlayerDeathClipName);

			Transform cameraRoot = root.transform.Find("PlayerCameraRoot");

			// revolver viewmodel: pivot -> M1911 model (or placeholder cubes) + muzzle point
			Transform revolverPivot = GetOrCreateChild(cameraRoot, "RevolverViewmodel", new Vector3(0.25f, -0.22f, 0.45f));
			Transform muzzle = GetOrCreateChild(revolverPivot, "Muzzle", new Vector3(0f, 0.02f, 0.17f));
			Transform ejectPort = GetOrCreateChild(revolverPivot, EjectPortName, new Vector3(0.03f, 0.04f, 0.02f));
			if (!SetupGunModel(revolverPivot, muzzle, RevolverModelPath, 0.26f) && revolverPivot.Find("Body") == null)
			{
				CreateViewmodelCube(revolverPivot, "Body", Vector3.zero, new Vector3(0.07f, 0.12f, 0.3f), metalMat);
				CreateViewmodelCube(revolverPivot, "Grip", new Vector3(0f, -0.1f, -0.1f), new Vector3(0.06f, 0.14f, 0.07f), metalMat);
			}

			// shotgun viewmodel: Benelli M4 model (or placeholder cubes), hidden until switched to
			Transform shotgunPivot = GetOrCreateChild(cameraRoot, "ShotgunViewmodel", new Vector3(0.25f, -0.24f, 0.45f));
			Transform shotgunMuzzle = GetOrCreateChild(shotgunPivot, "Muzzle", new Vector3(0f, 0.02f, 0.36f));
			Transform shotgunEjectPort = GetOrCreateChild(shotgunPivot, EjectPortName, new Vector3(0.035f, 0.03f, -0.04f));
			if (!SetupGunModel(shotgunPivot, shotgunMuzzle, ShotgunModelPath, 0.62f) && shotgunPivot.Find("BarrelL") == null)
			{
				CreateViewmodelCube(shotgunPivot, "BarrelL", new Vector3(-0.025f, 0.02f, 0.1f), new Vector3(0.045f, 0.045f, 0.5f), metalMat);
				CreateViewmodelCube(shotgunPivot, "BarrelR", new Vector3(0.025f, 0.02f, 0.1f), new Vector3(0.045f, 0.045f, 0.5f), metalMat);
				CreateViewmodelCube(shotgunPivot, "Stock", new Vector3(0f, -0.04f, -0.15f), new Vector3(0.08f, 0.1f, 0.3f), woodMat);
			}
			shotgunPivot.gameObject.SetActive(false);

			// the old relic blade viewmodel, replaced by the fist
			Transform oldBlade = cameraRoot.Find("BladeViewmodel");
			if (oldBlade != null) Object.DestroyImmediate(oldBlade.gameObject);

			// off-hand fist viewmodel: knuckles forward, forearm trailing back out of view
			Transform fistPivot = GetOrCreateChild(cameraRoot, "FistViewmodel", new Vector3(-0.28f, -0.3f, 0.4f));
			if (fistPivot.Find("Fist") == null)
			{
				CreateViewmodelCube(fistPivot, "Fist", Vector3.zero, new Vector3(0.1f, 0.1f, 0.12f), fistMat);
				CreateViewmodelCube(fistPivot, "Forearm", new Vector3(-0.01f, -0.02f, -0.2f), new Vector3(0.08f, 0.08f, 0.3f), fistMat);
			}

			Firearm revolver = GetOrAddFirearm(root, revolverData);
			revolver.Viewmodel = revolverPivot;
			revolver.Muzzle = muzzle;
			revolver.EjectPort = ejectPort;

			Firearm shotgun = GetOrAddFirearm(root, shotgunData);
			shotgun.Viewmodel = shotgunPivot;
			shotgun.Muzzle = shotgunMuzzle;
			shotgun.EjectPort = shotgunEjectPort;

			GetOrAdd<WeaponSwitcher>(root).Firearms = new[] { revolver, shotgun };

			MeleeWeapon melee = GetOrAdd<MeleeWeapon>(root);
			melee.Data = meleeData;
			melee.Fist = fistPivot;

			GetOrAdd<PlayerDodge>(root).Data = dodgeData;
			GetOrAdd<StyleMeter>(root).Data = styleData;

			GetOrAdd<PlayerHUD>(root);
			AddInteraction(root);
			AddPlayerLight(root);

			LowHealthBreathing breathing = GetOrAdd<LowHealthBreathing>(root);
			if (breathing.BreathingClip == null) breathing.BreathingClip = LoadClip("breathing-6091.mp3");

			PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
		}
		finally
		{
			PrefabUtility.UnloadPrefabContents(root);
		}
	}

	// Replaces everything under a gun pivot (except its muzzle and eject port) with a copy of the model, turned to face +Z,
	// scaled so it's `length` metres long and centred on the pivot. The muzzle goes on the model's front face.
	// Returns false if the model asset is missing.
	private static bool SetupGunModel(Transform pivot, Transform muzzle, string modelPath, float length)
	{
		GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
		if (source == null)
		{
			Debug.LogWarning("[PrototypeArenaBuilder] Gun model not found at " + modelPath + ", using placeholder cubes.");
			return false;
		}

		for (int i = pivot.childCount - 1; i >= 0; i--)
		{
			Transform child = pivot.GetChild(i);
			if (child != muzzle && child.name != EjectPortName) Object.DestroyImmediate(child.gameObject);
		}

		// a plain copy rather than a prefab instance, so the builder owns it
		GameObject model = Object.Instantiate(source, pivot);
		model.name = "Model";
		model.transform.localPosition = Vector3.zero;
		model.transform.localRotation = Quaternion.Euler(0f, GunModelYaw, 0f);
		model.transform.localScale = Vector3.one;

		foreach (Collider collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
		foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = PlayerLayer;
		foreach (MeshRenderer meshRenderer in model.GetComponentsInChildren<MeshRenderer>(true))
		{
			meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		}

		// every vertex in the pivot's space, at the model's native size
		var points = new System.Collections.Generic.List<Vector3>();
		foreach (MeshFilter meshFilter in model.GetComponentsInChildren<MeshFilter>(true))
		{
			if (meshFilter.sharedMesh == null) continue;
			foreach (Vector3 vertex in meshFilter.sharedMesh.vertices)
			{
				points.Add(pivot.InverseTransformPoint(meshFilter.transform.TransformPoint(vertex)));
			}
		}
		if (points.Count == 0) return true;

		Bounds bounds = new Bounds(points[0], Vector3.zero);
		foreach (Vector3 point in points) bounds.Encapsulate(point);

		float scale = bounds.size.z > 0f ? length / bounds.size.z : 1f;
		Vector3 offset = -bounds.center * scale;
		model.transform.localScale = Vector3.one * scale;
		model.transform.localPosition = offset;

		// muzzle: the average of the frontmost few percent of the vertices (the barrel's end face)
		float frontLimit = bounds.max.z - bounds.size.z * 0.03f;
		Vector3 front = Vector3.zero;
		int frontCount = 0;
		foreach (Vector3 point in points)
		{
			if (point.z < frontLimit) continue;
			front += point;
			frontCount++;
		}
		front /= Mathf.Max(frontCount, 1);
		muzzle.localPosition = front * scale + offset + Vector3.forward * 0.01f;
		return true;
	}

	// looking at and using doors, keys and readables (the museum needs these; harmless in the arena)
	internal static void AddInteraction(GameObject playerRoot)
	{
		GetOrAdd<KeyRing>(playerRoot);
		GetOrAdd<PlayerInteractor>(playerRoot);
	}

	// A soft warm fill light carried at the camera, so the player's surroundings and viewmodels never go
	// fully black in dark rooms. No shadows (it moves every frame). Created once: Inspector tweaks are kept
	internal static void AddPlayerLight(GameObject playerRoot)
	{
		Transform cameraRoot = playerRoot.transform.Find("PlayerCameraRoot");
		if (cameraRoot == null || cameraRoot.Find("PlayerLight") != null) return;

		Transform lightTransform = GetOrCreateChild(cameraRoot, "PlayerLight", new Vector3(0f, 0.1f, 0.1f));
		Light light = lightTransform.gameObject.AddComponent<Light>();
		light.type = LightType.Point;
		light.color = new Color(1f, 0.85f, 0.7f);
		light.intensity = 1.2f;
		light.range = 7f;
		light.shadows = LightShadows.None;
	}

	private static void CreateViewmodelCube(Transform parent, string name, Vector3 localPosition, Vector3 scale, Material material)
	{
		GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
		cube.name = name;
		Object.DestroyImmediate(cube.GetComponent<Collider>());
		cube.layer = PlayerLayer;
		cube.transform.SetParent(parent, false);
		cube.transform.localPosition = localPosition;
		cube.transform.localScale = scale;
		var meshRenderer = cube.GetComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = material;
		meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
	}

	// ---------------------------------------------------------------- rounds

	// A round's mesh, measured. Rounds are lathed shapes, so an axis and a radius describe them
	private class RoundModel
	{
		public Mesh Mesh;
		public Material Material;
		// mesh space: unit vector from the base towards the tip, and the centre of the base
		public Vector3 TipDirection;
		public Vector3 BaseCenter;
		public float Length;
		public float Radius;

		public Quaternion Upright => Quaternion.FromToRotation(TipDirection, Vector3.up);

		public float Along(Vector3 vertex) => Vector3.Dot(vertex - BaseCenter, TipDirection);

		public float RadiusAt(Vector3 vertex)
		{
			Vector3 offset = vertex - BaseCenter;
			return (offset - TipDirection * Vector3.Dot(offset, TipDirection)).magnitude;
		}
	}

	private static RoundModel LoadRoundModel(string path)
	{
		GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
		MeshFilter meshFilter = source != null ? source.GetComponentInChildren<MeshFilter>() : null;
		MeshRenderer meshRenderer = source != null ? source.GetComponentInChildren<MeshRenderer>() : null;
		if (meshFilter == null || meshFilter.sharedMesh == null || meshRenderer == null)
		{
			Debug.LogWarning("[PrototypeArenaBuilder] Round model not found at " + path + ", skipping its casings, HUD icons and pickup model.");
			return null;
		}

		Mesh mesh = meshFilter.sharedMesh;
		Bounds bounds = mesh.bounds;
		int axis = bounds.size.x >= bounds.size.y && bounds.size.x >= bounds.size.z ? 0 : bounds.size.y >= bounds.size.z ? 1 : 2;
		Vector3 axisDirection = Vector3.zero;
		axisDirection[axis] = 1f;
		float length = bounds.size[axis];

		var model = new RoundModel
		{
			Mesh = mesh,
			Material = meshRenderer.sharedMaterial,
			TipDirection = axisDirection,
			BaseCenter = bounds.center - axisDirection * (length * 0.5f),
			Length = length,
		};

		// the tip is whichever end is narrower (a shell's rim and a bullet's base are the widest parts)
		float lowEndRadius = 0f, highEndRadius = 0f;
		foreach (Vector3 vertex in mesh.vertices)
		{
			float along = model.Along(vertex);
			float radius = model.RadiusAt(vertex);
			model.Radius = Mathf.Max(model.Radius, radius);
			if (along < length * 0.1f) lowEndRadius = Mathf.Max(lowEndRadius, radius);
			if (along > length * 0.9f) highEndRadius = Mathf.Max(highEndRadius, radius);
		}
		if (highEndRadius > lowEndRadius)
		{
			model.TipDirection = -axisDirection;
			model.BaseCenter = bounds.center + axisDirection * (length * 0.5f);
		}
		return model;
	}

	private static void SetupRounds(FirearmData data, RoundModel model, string casingPath, string iconPath, float casingLength)
	{
		if (model == null) return;
		if (data.CasingPrefab == null) data.CasingPrefab = GetOrCreateCasingPrefab(casingPath, model, casingLength);
		if (data.RoundIcon == null) data.RoundIcon = GetOrBakeRoundIcon(iconPath, model);
		EditorUtility.SetDirty(data);
	}

	// A copy of the round's mesh, `length` metres long, standing with its base on basePosition (tilted by `tilt`)
	private static GameObject CreateRoundObject(string name, Transform parent, RoundModel model, float length, Vector3 basePosition, Quaternion tilt)
	{
		var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
		go.layer = parent.gameObject.layer;
		go.transform.SetParent(parent, false);

		float scale = length / model.Length;
		Quaternion rotation = tilt * model.Upright;
		go.transform.localRotation = rotation;
		go.transform.localScale = Vector3.one * scale;
		go.transform.localPosition = basePosition - rotation * (model.BaseCenter * scale);

		go.GetComponent<MeshFilter>().sharedMesh = model.Mesh;
		go.GetComponent<MeshRenderer>().sharedMaterial = model.Material;
		return go;
	}

	// Spent round for Firearm to throw: lies along Z, centred on its root so it tumbles about its middle
	private static GameObject GetOrCreateCasingPrefab(string path, RoundModel model, float length)
	{
		GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
		if (existing != null) return existing;

		EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));

		// Player layer: firearms and melee ignore it, and Firearm turns off its collision with the player
		var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
		root.layer = PlayerLayer;
		CreateRoundObject("Mesh", root.transform, model, length, new Vector3(0f, 0f, -length * 0.5f), Quaternion.Euler(90f, 0f, 0f));

		var capsule = root.AddComponent<CapsuleCollider>();
		capsule.direction = 2;
		capsule.height = length;
		capsule.radius = model.Radius * length / model.Length;

		var body = root.AddComponent<Rigidbody>();
		body.mass = 0.02f;
		body.interpolation = RigidbodyInterpolation.Interpolate;
		body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

		root.AddComponent<Casing>();

		GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
		Object.DestroyImmediate(root);
		return prefab;
	}

	private static Sprite GetOrBakeRoundIcon(string path, RoundModel model)
	{
		Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
		if (existing != null) return existing;

		EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
		Texture2D texture = BakeRoundSilhouette(model, 128);
		System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
		Object.DestroyImmediate(texture);

		AssetDatabase.ImportAsset(path);
		var importer = (TextureImporter)AssetImporter.GetAtPath(path);
		importer.textureType = TextureImporterType.Sprite;
		importer.spriteImportMode = SpriteImportMode.Single;
		importer.alphaIsTransparency = true;
		importer.mipmapEnabled = false;
		importer.SaveAndReimport();
		return AssetDatabase.LoadAssetAtPath<Sprite>(path);
	}

	// The round seen side-on, tip up: a white outline with soft round shading, for the HUD to tint.
	// Each pixel row's half-width is the widest point any mesh edge reaches at that height, so inner
	// details (primer, case mouth) don't dent the outline.
	private static Texture2D BakeRoundSilhouette(RoundModel model, int height)
	{
		const int padding = 2;
		int rows = height - padding * 2;
		float pixelsPerUnit = rows / model.Length;
		int width = Mathf.CeilToInt(model.Radius * 2f * pixelsPerUnit) + padding * 2;

		Vector3[] vertices = model.Mesh.vertices;
		int[] triangles = model.Mesh.triangles;
		var rowRadius = new float[rows];
		for (int i = 0; i < triangles.Length; i += 3)
		{
			for (int edge = 0; edge < 3; edge++)
			{
				Vector3 a = vertices[triangles[i + edge]];
				Vector3 b = vertices[triangles[i + (edge + 1) % 3]];
				float alongA = model.Along(a) * pixelsPerUnit;
				float alongB = model.Along(b) * pixelsPerUnit;
				if (Mathf.Approximately(alongA, alongB)) continue;

				int first = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(alongA, alongB)));
				int last = Mathf.Min(rows - 1, Mathf.CeilToInt(Mathf.Max(alongA, alongB)));
				for (int row = first; row <= last; row++)
				{
					float t = (row + 0.5f - alongA) / (alongB - alongA);
					if (t < 0f || t > 1f) continue;
					rowRadius[row] = Mathf.Max(rowRadius[row], model.RadiusAt(Vector3.Lerp(a, b, t)) * pixelsPerUnit);
				}
			}
		}

		var pixels = new Color32[width * height];
		float centre = width * 0.5f;
		for (int row = 0; row < rows; row++)
		{
			float radius = rowRadius[row];
			if (radius <= 0f) continue;
			for (int x = 0; x < width; x++)
			{
				float offset = x + 0.5f - centre;
				float coverage = Mathf.Clamp01(radius - Mathf.Abs(offset) + 0.5f);
				if (coverage <= 0f) continue;

				// a cylinder lit slightly from the left
				float across = Mathf.Clamp(offset / radius, -1f, 1f);
				float light = Mathf.Clamp01(0.62f + 0.38f * Mathf.Sqrt(1f - across * across) - 0.15f * across);
				byte value = (byte)(light * 255f);
				pixels[(row + padding) * width + x] = new Color32(value, value, value, (byte)(coverage * 255f));
			}
		}

		var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
		texture.SetPixels32(pixels);
		texture.Apply();
		return texture;
	}

	// Swaps the ammo pickup's glowing sphere for a shotgun shell flanked by two pistol rounds, with a faint gold light
	private static void SetupAmmoPickupModel(RoundModel shell, RoundModel round)
	{
		if (shell == null || round == null) return;

		GameObject root = PrefabUtility.LoadPrefabContents(AmmoPickupPrefabPath);
		try
		{
			Transform visual = ReplacePickupVisual(root, new Color(1f, 0.75f, 0.25f), 1.2f);

			// bases a little below the visual's centre, so the cluster's middle is where the sphere was
			const float baseHeight = -0.18f;
			CreateRoundObject("Shell", visual, shell, 0.24f, new Vector3(0f, baseHeight, 0f), Quaternion.identity);
			CreateRoundObject("RoundL", visual, round, 0.15f, new Vector3(-0.085f, baseHeight, 0f), Quaternion.Euler(0f, 0f, 12f));
			CreateRoundObject("RoundR", visual, round, 0.15f, new Vector3(0.085f, baseHeight, 0f), Quaternion.Euler(0f, 0f, -12f));

			PrefabUtility.SaveAsPrefabAsset(root, AmmoPickupPrefabPath);
		}
		finally
		{
			PrefabUtility.UnloadPrefabContents(root);
		}
	}

	// Swaps a pickup's visual for a copy of a model prefab, scaled so its longest side is `size` metres and
	// centred on the visual so it spins in place, plus a faint light
	private static void SetupPickupModel(string pickupPath, string modelPath, float size, Color glowColor, float glowIntensity)
	{
		GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
		if (source == null)
		{
			Debug.LogWarning("[PrototypeArenaBuilder] Pickup model not found at " + modelPath + ", keeping the current visual.");
			return;
		}

		GameObject root = PrefabUtility.LoadPrefabContents(pickupPath);
		try
		{
			Transform visual = ReplacePickupVisual(root, glowColor, glowIntensity);

			// a plain copy rather than a prefab instance, so the builder owns it; keeps the model's own rotation
			GameObject model = Object.Instantiate(source, visual);
			model.name = "Model";
			model.transform.localPosition = Vector3.zero;
			model.transform.localRotation = source.transform.localRotation;
			model.transform.localScale = source.transform.localScale;

			// no colliders or physics: the pickup's own trigger does the collecting
			foreach (Collider collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
			foreach (Rigidbody body in model.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
			foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = IgnoreRaycastLayer;

			// the model's mesh bounds in the visual's space, at its native size
			Bounds bounds = new Bounds();
			bool first = true;
			foreach (MeshFilter meshFilter in model.GetComponentsInChildren<MeshFilter>(true))
			{
				if (meshFilter.sharedMesh == null) continue;
				Bounds meshBounds = meshFilter.sharedMesh.bounds;
				for (int i = 0; i < 8; i++)
				{
					Vector3 corner = meshBounds.center + Vector3.Scale(meshBounds.extents,
						new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
					Vector3 point = visual.InverseTransformPoint(meshFilter.transform.TransformPoint(corner));
					if (first) bounds = new Bounds(point, Vector3.zero);
					else bounds.Encapsulate(point);
					first = false;
				}
			}

			float longest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
			float scale = longest > 0f ? size / longest : 1f;
			model.transform.localScale = source.transform.localScale * scale;
			model.transform.localPosition = -bounds.center * scale;

			PrefabUtility.SaveAsPrefabAsset(root, pickupPath);
		}
		finally
		{
			PrefabUtility.UnloadPrefabContents(root);
		}
	}

	// Replaces a pickup's Visual with an empty one floating where the sphere was, holding a small point light.
	// Models go under it; the pickup bobs, spins and hides it as a whole, and no longer tints it
	private static Transform ReplacePickupVisual(GameObject root, Color glowColor, float glowIntensity)
	{
		Transform oldVisual = root.transform.Find("Visual");
		if (oldVisual != null) Object.DestroyImmediate(oldVisual.gameObject);

		var visual = new GameObject("Visual").transform;
		visual.gameObject.layer = IgnoreRaycastLayer;
		visual.SetParent(root.transform, false);
		visual.localPosition = new Vector3(0f, 0.6f, 0f);

		var glow = new GameObject("Glow");
		glow.layer = IgnoreRaycastLayer;
		glow.transform.SetParent(visual, false);
		Light light = glow.AddComponent<Light>();
		light.type = LightType.Point;
		light.color = glowColor;
		light.range = 1.5f;
		light.intensity = glowIntensity;
		light.shadows = LightShadows.None;

		Pickup pickup = root.GetComponent<Pickup>();
		pickup.Visual = visual;
		pickup.TintVisual = false;
		return visual;
	}

	// ---------------------------------------------------------------- scene

	private static Transform BuildScene(GameObject enemyPrefab, Pickup healthPickup, Pickup healthKitPickup, Pickup ammoPickup, Material floorMat, Material wallMat, Material coverMat)
	{
		// clear anything a previous run created
		GameObject oldArena = GameObject.Find(ArenaRootName);
		if (oldArena != null) Object.DestroyImmediate(oldArena);
		foreach (var fpc in Object.FindObjectsByType<StarterAssets.FirstPersonController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
		{
			Object.DestroyImmediate(fpc.gameObject);
		}

		// the sample Plane would z-fight with the arena floor; disable rather than delete it
		GameObject samplePlane = GameObject.Find("Plane");
		if (samplePlane != null && samplePlane.transform.parent == null)
		{
			samplePlane.SetActive(false);
			Debug.Log("[PrototypeArenaBuilder] Disabled the sample 'Plane' (replaced by the arena floor).");
		}

		var arena = new GameObject(ArenaRootName);
		Transform geometry = new GameObject("Geometry").transform;
		geometry.SetParent(arena.transform, false);

		// floor and perimeter walls (40 x 40, 4 m high)
		CreateBlock(geometry, "Floor", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), floorMat);
		CreateBlock(geometry, "Wall_North", new Vector3(0f, 2f, 20.5f), new Vector3(42f, 4f, 1f), wallMat);
		CreateBlock(geometry, "Wall_South", new Vector3(0f, 2f, -20.5f), new Vector3(42f, 4f, 1f), wallMat);
		CreateBlock(geometry, "Wall_East", new Vector3(20.5f, 2f, 0f), new Vector3(1f, 4f, 40f), wallMat);
		CreateBlock(geometry, "Wall_West", new Vector3(-20.5f, 2f, 0f), new Vector3(1f, 4f, 40f), wallMat);

		// pillars
		CreateBlock(geometry, "Pillar_NE", new Vector3(6f, 2f, 6f), new Vector3(1.5f, 4f, 1.5f), coverMat);
		CreateBlock(geometry, "Pillar_NW", new Vector3(-6f, 2f, 6f), new Vector3(1.5f, 4f, 1.5f), coverMat);
		CreateBlock(geometry, "Pillar_SE", new Vector3(6f, 2f, -6f), new Vector3(1.5f, 4f, 1.5f), coverMat);
		CreateBlock(geometry, "Pillar_SW", new Vector3(-6f, 2f, -6f), new Vector3(1.5f, 4f, 1.5f), coverMat);

		// low cover
		CreateBlock(geometry, "Cover_N", new Vector3(0f, 0.6f, 10f), new Vector3(4f, 1.2f, 1f), coverMat);
		CreateBlock(geometry, "Cover_S", new Vector3(0f, 0.6f, -9f), new Vector3(4f, 1.2f, 1f), coverMat);
		CreateBlock(geometry, "Cover_E", new Vector3(12f, 0.6f, 0f), new Vector3(1f, 1.2f, 4f), coverMat);
		CreateBlock(geometry, "Cover_NE", new Vector3(13f, 0.6f, 13f), new Vector3(3f, 1.2f, 1f), coverMat, 45f);

		// raised platform with a ramp (top at 1.5 m)
		CreateBlock(geometry, "Platform", new Vector3(-12f, 0.75f, -12f), new Vector3(8f, 1.5f, 6f), coverMat);
		GameObject ramp = CreateBlock(geometry, "Ramp", new Vector3(-12f, 0.62f, -6.95f), new Vector3(3f, 0.3f, 4.6f), coverMat);
		ramp.transform.rotation = Quaternion.Euler(20f, 0f, 0f);

		// navmesh, baked at runtime from the arena's colliders
		var surface = arena.AddComponent<NavMeshSurface>();
		surface.collectObjects = CollectObjects.Children;
		surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
		surface.layerMask = 1 << 0; // Default only
		arena.AddComponent<RuntimeNavMeshBaker>();

		// enemy spawn points and spawner
		Transform spawnRoot = new GameObject("SpawnPoints").transform;
		spawnRoot.SetParent(arena.transform, false);
		Vector3[] spawnPositions =
		{
			new Vector3(-15f, 0f, 15f),
			new Vector3(0f, 0f, 16f),
			new Vector3(15f, 0f, 15f),
			new Vector3(16f, 0f, 0f),
			new Vector3(-16f, 0f, 2f),
		};
		var spawnPoints = new Transform[spawnPositions.Length];
		for (int i = 0; i < spawnPositions.Length; i++)
		{
			spawnPoints[i] = new GameObject($"Spawn_{i}").transform;
			spawnPoints[i].SetParent(spawnRoot, false);
			spawnPoints[i].position = spawnPositions[i];
			spawnPoints[i].rotation = Quaternion.LookRotation(-spawnPositions[i].normalized);
		}

		var spawner = new GameObject("EnemySpawner").AddComponent<EnemySpawner>();
		spawner.transform.SetParent(arena.transform, false);
		spawner.EnemyPrefab = enemyPrefab;
		spawner.SpawnPoints = spawnPoints;

		// placed pickups (respawning): the health kit up on the platform, jars behind cover and by a pillar,
		// ammo by the other pillars
		Transform pickupRoot = new GameObject("Pickups").transform;
		pickupRoot.SetParent(arena.transform, false);
		PlacePickup(pickupRoot, healthKitPickup, new Vector3(-13f, 1.5f, -13f));
		PlacePickup(pickupRoot, healthPickup, new Vector3(0f, 0f, 11.5f));
		PlacePickup(pickupRoot, healthPickup, new Vector3(-6f, 0f, -7.5f));
		PlacePickup(pickupRoot, ammoPickup, new Vector3(6f, 0f, -7.5f));
		PlacePickup(pickupRoot, ammoPickup, new Vector3(-6f, 0f, 7.5f));
		PlacePickup(pickupRoot, ammoPickup, new Vector3(13.5f, 0f, 0f));

		// player
		var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
		var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
		player.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -16f), Quaternion.identity);

		return player.transform.Find("PlayerCameraRoot");
	}

	private static void PlacePickup(Transform parent, Pickup prefab, Vector3 position)
	{
		var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, parent);
		instance.transform.position = position;
	}

	private static GameObject CreateBlock(Transform parent, string name, Vector3 position, Vector3 scale, Material material, float yaw = 0f)
	{
		GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
		block.name = name;
		block.isStatic = true;
		block.transform.SetParent(parent, false);
		block.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
		block.transform.localScale = scale;
		block.GetComponent<MeshRenderer>().sharedMaterial = material;
		return block;
	}

	internal static void SetupCameras(Transform cameraRoot)
	{
		Camera mainCamera = Camera.main;
		if (mainCamera == null)
		{
			var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
			go.tag = "MainCamera";
			mainCamera = go.GetComponent<Camera>();
		}
		GetOrAdd<CinemachineBrain>(mainCamera.gameObject);

		GameObject oldFollow = GameObject.Find(FollowCameraName);
		if (oldFollow != null) Object.DestroyImmediate(oldFollow);

		var followGO = new GameObject(FollowCameraName);
		var cmCamera = followGO.AddComponent<CinemachineCamera>();
		cmCamera.Follow = cameraRoot;
		LensSettings lens = cmCamera.Lens;
		lens.FieldOfView = 70f;
		lens.NearClipPlane = 0.05f;
		lens.FarClipPlane = 500f;
		cmCamera.Lens = lens;
		followGO.AddComponent<CinemachineHardLockToTarget>();
		followGO.AddComponent<CinemachineRotateWithFollowTarget>();
		followGO.transform.SetPositionAndRotation(cameraRoot.position, cameraRoot.rotation);
	}

	// ---------------------------------------------------------------- helpers

	internal static T GetOrAdd<T>(GameObject go) where T : Component
	{
		T component = go.GetComponent<T>();
		return component != null ? component : go.AddComponent<T>();
	}

	// the player has one Firearm component per weapon, told apart by their data asset
	private static Firearm GetOrAddFirearm(GameObject root, FirearmData data)
	{
		foreach (Firearm existing in root.GetComponents<Firearm>())
		{
			if (existing.Data == data) return existing;
		}
		Firearm firearm = root.AddComponent<Firearm>();
		firearm.Data = data;
		return firearm;
	}

	private static Transform GetOrCreateChild(Transform parent, string name, Vector3 localPosition)
	{
		Transform child = parent.Find(name);
		if (child != null) return child;

		child = new GameObject(name).transform;
		child.gameObject.layer = PlayerLayer;
		child.SetParent(parent, false);
		child.localPosition = localPosition;
		return child;
	}
}
