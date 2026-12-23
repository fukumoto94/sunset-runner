using System.IO;
using Runner.Core;
using Runner.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Runner.EditorTools
{
    /// <summary>
    /// Builds the scene, prefabs and settings from scratch, so the whole setup can be read and reviewed as code.
    /// An existing GameConfig is kept, because it holds the tuning made by hand.
    /// </summary>
    public static class ProjectSetup
    {
        private const string Root = "Assets/Runner";
        private const string ArtPath = Root + "/Art/";
        private const string ScenePath = Root + "/Scenes/Game.unity";
        private const string ConfigPath = Root + "/Data/GameConfig.asset";

        [MenuItem("Runner/Rebuild scene and prefabs")]
        public static void Run()
        {
            foreach (string folder in new[] { "Data", "Prefabs", "Scenes", "Materials" })
                Directory.CreateDirectory($"{Root}/{folder}");
            AssetDatabase.Refresh();

            ImportArt();
            GameConfig config = CreateConfig();
            Material sprites = CreateMaterial("Sprites", null);
            Material particles = CreateMaterial("Particles", ArtPath + "dot.png");
            CreateScene(config, sprites, particles, CreatePanelSettings());
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
            Debug.Log("Runner: setup finished.");
        }

        private static void ImportArt()
        {
            ImportSprite("ground", new Vector4(8, 8, 12, 28));
            ImportSprite("block", new Vector4(12, 12, 16, 28));
            foreach (string name in new[] { "spike", "crystal", "dot", "sun", "player_body", "player_leg" }) ImportSprite(name);
            ImportSprite("player_cape", pivot: new Vector2(1f, 0.6f));
            foreach (string name in new[] { "hills_far", "hills_mid", "hills_near" }) ImportSprite(name, wrap: TextureWrapMode.Repeat);
            ImportSprite("sky");
        }

        private static void ImportSprite(string name, Vector4 border = default, Vector2? pivot = null, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(ArtPath + name + ".png");
            var settings = new TextureImporterSettings();
            importer.textureType = TextureImporterType.Sprite;
            importer.ReadTextureSettings(settings);
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spritePixelsPerUnit = 100f;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteBorder = border;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot ?? new Vector2(0.5f, 0.5f);
            settings.wrapMode = wrap;
            settings.mipmapEnabled = false;
            importer.SetTextureSettings(settings);
            importer.maxTextureSize = 2048;
            // These flat gradients band badly when compressed, and the texture is only 8x256.
            if (name == "sky") importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static GameConfig CreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (config != null) return config;

            config = ScriptableObject.CreateInstance<GameConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            var data = new SerializedObject(config);
            data.FindProperty("intro").boxedValue = DefaultChunks.Intro();
            SerializedProperty list = data.FindProperty("chunks");
            foreach (ChunkLayout chunk in DefaultChunks.All())
            {
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).boxedValue = chunk;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            return config;
        }

        /// <summary>Unlit, because nothing in the game uses 2D lights and lighting would cost fill rate on phones.</summary>
        private static Material CreateMaterial(string name, string texture)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
                AssetDatabase.CreateAsset(material, path);
            }
            if (texture != null) material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texture);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static PanelSettings CreatePanelSettings()
        {
            const string path = Root + "/UI/PanelSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(settings, path);
            }
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Root + "/UI/RuntimeTheme.tss");
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1280, 720);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 1f;
            EditorUtility.SetDirty(settings);
            return settings;
        }

        private static void CreateScene(GameConfig config, Material sprites, Material particles, PanelSettings panel)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Track
            var track = new GameObject("Track").AddComponent<TrackView>();
            Wire(track,
                ("groundPrefab", PiecePrefab("Ground", "ground", SpriteDrawMode.Sliced, 0, sprites)),
                ("blockPrefab", PiecePrefab("Block", "block", SpriteDrawMode.Sliced, 1, sprites)),
                ("spikePrefab", PiecePrefab("Spike", "spike", SpriteDrawMode.Tiled, -1, sprites)),
                ("crystalPrefab", PiecePrefab("Crystal", "crystal", SpriteDrawMode.Simple, 5, sprites)));

            // Player
            var player = new GameObject("Player").AddComponent<PlayerView>();
            var rig = new GameObject("Rig").transform;
            rig.SetParent(player.transform, false);
            Transform left = Piece("Left leg", "player_leg", rig, new Vector3(-0.17f, 0.16f), 10, sprites).transform;
            Transform right = Piece("Right leg", "player_leg", rig, new Vector3(0.15f, 0.16f), 10, sprites).transform;
            Transform cape = Piece("Cape", "player_cape", rig, new Vector3(-0.2f, 0.78f), 9, sprites).transform;
            Piece("Body", "player_body", rig, new Vector3(0f, 0.72f), 11, sprites);
            ParticleSystem dust = Particles("Dust", player.transform, new Color32(255, 198, 163, 255), 0.16f, 2.2f, particles);
            Wire(player, ("rig", rig), ("leftLeg", left), ("rightLeg", right), ("cape", cape), ("dust", dust));

            // Camera and background
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(255, 198, 163, 255);
            cameraObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.transform.position = new Vector3(0f, 2.3f, -10f);
            SpriteRenderer sky = Piece("Sky", "sky", cameraObject.transform, new Vector3(0f, 0f, 20f), -100, sprites);
            Piece("Sun", "sun", cameraObject.transform, new Vector3(1.6f, 0.7f, 19f), -90, sprites).transform.localScale = Vector3.one * 0.55f;
            var background = new GameObject("Background").transform;
            var layers = new Object[]
            {
                Hills("Hills far", "hills_far", background, 1.1f, 0.1f, -80, sprites),
                Hills("Hills mid", "hills_mid", background, 0.1f, 0.22f, -70, sprites),
                Hills("Hills near", "hills_near", background, -0.8f, 0.4f, -60, sprites),
            };
            var rigCamera = cameraObject.AddComponent<CameraRig>();
            Wire(rigCamera, ("sky", sky));
            WireArray(rigCamera, "layers", layers);

            // Interface
            var hudObject = new GameObject("HUD");
            var document = hudObject.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Root + "/UI/Game.uxml");
            var hud = hudObject.AddComponent<HudView>();
            var events = new GameObject("Event System");
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            // Sound
            var sfx = new GameObject("Sound").AddComponent<SfxPlayer>();
            sfx.GetComponent<AudioSource>().playOnAwake = false;
            Wire(sfx, ("jump", Clip("jump")), ("land", Clip("land")), ("crystal", Clip("crystal")), ("crash", Clip("crash")));

            // Game
            var game = new GameObject("Game");
            var input = game.AddComponent<JumpInput>();
            ParticleSystem burst = Particles("Crystal burst", game.transform, new Color32(75, 227, 224, 255), 0.13f, 3.4f, particles);
            Wire(game.AddComponent<GameController>(), ("config", config), ("input", input), ("track", track), ("player", player),
                ("cameraRig", rigCamera), ("hud", hud), ("sfx", sfx), ("crystalBurst", burst));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static SpriteRenderer PiecePrefab(string name, string sprite, SpriteDrawMode mode, int order, Material material)
        {
            SpriteRenderer piece = Piece(name, sprite, null, Vector3.zero, order, material);
            piece.drawMode = mode;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(piece.gameObject, $"{Root}/Prefabs/{name}.prefab");
            Object.DestroyImmediate(piece.gameObject);
            return prefab.GetComponent<SpriteRenderer>();
        }

        private static SpriteRenderer Piece(string name, string sprite, Transform parent, Vector3 position, int order, Material material)
        {
            var piece = new GameObject(name).AddComponent<SpriteRenderer>();
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = position;
            piece.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + sprite + ".png");
            piece.sharedMaterial = material;
            piece.sortingOrder = order;
            return piece;
        }

        private static ParallaxLayer Hills(string name, string sprite, Transform parent, float y, float speed, int order, Material material)
        {
            SpriteRenderer piece = Piece(name, sprite, parent, new Vector3(0f, y), order, material);
            piece.drawMode = SpriteDrawMode.Tiled;
            piece.size = new Vector2(61.44f, 5.12f);
            var layer = piece.gameObject.AddComponent<ParallaxLayer>();
            var data = new SerializedObject(layer);
            data.FindProperty("speed").floatValue = speed;
            data.ApplyModifiedPropertiesWithoutUndo();
            return layer;
        }

        private static ParticleSystem Particles(string name, Transform parent, Color color, float size, float speed, Material material)
        {
            var system = new GameObject(name).AddComponent<ParticleSystem>();
            system.transform.SetParent(parent, false);
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = color;
            main.gravityModifier = 0.5f;
            main.maxParticles = 60;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.15f;
            ParticleSystem.SizeOverLifetimeModule shrink = system.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 12;
            return system;
        }

        private static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/{name}.wav");

        private static void Wire(Object target, params (string field, Object value)[] links)
        {
            var data = new SerializedObject(target);
            foreach ((string field, Object value) in links)
            {
                if (value == null) throw new System.InvalidOperationException($"Missing asset for {target.GetType().Name}.{field}");
                data.FindProperty(field).objectReferenceValue = value;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireArray(Object target, string field, Object[] values)
        {
            var data = new SerializedObject(target);
            SerializedProperty array = data.FindProperty(field);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Lucas";
            PlayerSettings.productName = "Sunset Runner";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            NamedBuildTarget android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, "com.lucasdev.sunsetrunner");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPath + "icon.png");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            // The rules step at 60 Hz, the same rate the tests and the chunk validator use.
            Time.fixedDeltaTime = 1f / 60f;
        }
    }
}
