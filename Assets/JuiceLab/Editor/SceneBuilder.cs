using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using JuiceLab.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace JuiceLab.EditorTools
{
    /// <summary>
    /// Builds the project from code: stand-in art, materials, particle prefabs, data assets and the Game scene.
    /// Nothing in the scene was placed by hand, so the project can be rebuilt on any machine, with no Editor window
    /// open (see README, "Build it from nothing"). Data assets an artist tunes (Feel Settings, presets, the
    /// Reward Sequence, the Art Theme, the budget, the rules) are only created when missing, never overwritten.
    /// </summary>
    public static class SceneBuilder
    {
        public const string Root = "Assets/JuiceLab";
        public const string ScenePath = Root + "/Scenes/Game.unity";
        public const string SettingsFolder = Root + "/Settings";
        public const string PresetsFolder = SettingsFolder + "/Presets";
        public const string MaterialsFolder = Root + "/Materials";
        public const string PrefabsFolder = Root + "/Prefabs";
        public const string VfxFolder = PrefabsFolder + "/Vfx";

        // Where things stand in the world, in units. The play area is 6.4 wide and 11.2 tall, centred on (0, 0).
        static readonly Vector2 PlayArea = new Vector2(6.4f, 11.2f);
        static readonly Vector2 BoardCentre = new Vector2(0f, 0.3f);
        static readonly Vector2 ChestGround = new Vector2(0f, -1.2f);
        static readonly Vector2 RaysCentre = new Vector2(0f, 0f);
        static readonly Vector2 TapPlace = new Vector2(0f, -1.95f);
        const float RaysSize = 11f;
        const float FullScreenSize = 60f;

        // The HUD is laid out for a 1080 x 1920 screen and scales from there.
        static readonly Vector2 HudReference = new Vector2(1080f, 1920f);
        const float HudMargin = 24f;

        [MenuItem("Juice Lab/Rebuild/Everything (art, prefabs, scene)", priority = 100)]
        public static void BuildAll()
        {
            foreach (string folder in new[] { Root + "/Scenes", SettingsFolder, PresetsFolder, MaterialsFolder, PrefabsFolder, VfxFolder })
                Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();

            StandInArt.Generate();
            BuildSceneOnly();

            AssetDatabase.SaveAssets();
            Debug.Log("Juice Lab: rebuilt art, materials, prefabs, data assets and " + ScenePath);
        }

        [MenuItem("Juice Lab/Rebuild/Scene only", priority = 101)]
        public static void BuildSceneOnly()
        {
            // The empty scene comes first: opening a scene unloads every asset nothing points at yet,
            // and a reference to an unloaded asset would be saved as "None".
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Materials materials = BuildMaterials();
            Data data = BuildData();
            BuildScene(scene, materials, data, BuildPrefabs(materials, data));
            AssetDatabase.SaveAssets();
        }

        /// <summary>Batch mode: Unity -batchmode -quit -projectPath . -executeMethod JuiceLab.EditorTools.SceneBuilder.BuildFromCommandLine</summary>
        public static void BuildFromCommandLine() => BuildAll();

        // ---- materials -------------------------------------------------------------------------------------------

        sealed class Materials
        {
            public Material sprite, dissolve, shine, rays, uiShine, particleCoin, particleSpark, particlePuff;
        }

        static Materials BuildMaterials()
        {
            Texture2D noise = AssetDatabase.LoadAssetAtPath<Texture2D>(StandInArt.PathOf("fx_noise"));
            return new Materials
            {
                sprite = Mat("SpriteUnlit", "Universal Render Pipeline/2D/Sprite-Unlit-Default", null),
                dissolve = Mat("SpriteDissolve", "JuiceLab/Sprite Dissolve", m => m.SetTexture("_NoiseTex", noise)),
                shine = Mat("SpriteShine", "JuiceLab/Sprite Shine", null),
                rays = Mat("GodRays", "JuiceLab/God Rays", m =>
                {
                    // A rebuild puts the shader's own defaults back, so the look is tuned in one place: the shader file.
                    foreach (string property in new[] { "_RayColor", "_Sharpness", "_Falloff", "_Core" })
                        if (m.shader.FindPropertyIndex(property) is int index && index >= 0)
                        {
                            if (property == "_RayColor") m.SetColor(property, m.shader.GetPropertyDefaultVectorValue(index));
                            else m.SetFloat(property, m.shader.GetPropertyDefaultFloatValue(index));
                        }
                }),
                uiShine = Mat("UiShine", "JuiceLab/UI Shine", null),
                particleCoin = Mat("ParticleCoin", "JuiceLab/Particle", m => Particle(m, "coin", false)),
                particleSpark = Mat("ParticleSpark", "JuiceLab/Particle", m => Particle(m, "fx_spark", true)),
                particlePuff = Mat("ParticlePuff", "JuiceLab/Particle", m => Particle(m, "fx_puff", false)),
            };
        }

        static void Particle(Material material, string texture, bool additive)
        {
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(StandInArt.PathOf(texture));
            material.SetFloat("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        }

        /// <summary>Makes the material, or updates the one that is there (so what already points at it keeps pointing at it).</summary>
        static Material Mat(string name, string shaderName, Action<Material> setup)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException($"Shader not found: {shaderName}");
            string path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            setup?.Invoke(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---- data assets -----------------------------------------------------------------------------------------

        sealed class Data
        {
            public FeelSettings feel;
            public RewardSequence sequence;
            public ArtTheme theme;
            public PerfBudget budget;
            public GameRules rules;
        }

        static Data BuildData()
        {
            var data = new Data
            {
                budget = GetOrCreate<PerfBudget>($"{SettingsFolder}/PerfBudget.asset", null),
                rules = GetOrCreate<GameRules>($"{SettingsFolder}/GameRules.asset", null),
                sequence = GetOrCreate<RewardSequence>($"{SettingsFolder}/RewardSequence.asset", s => s.SetSteps(RewardSequence.DefaultSteps())),
                theme = GetOrCreate<ArtTheme>($"{SettingsFolder}/ArtTheme.asset", FillTheme),
            };

            FeelPreset[] presets = FeelPresets.All().Select(p => GetOrCreate<FeelPreset>($"{PresetsFolder}/{p.name}.asset", made =>
            {
                made.note = p.note;
                made.values = p.values;
            })).ToArray();
            data.feel = GetOrCreate<FeelSettings>($"{SettingsFolder}/FeelSettings.asset", made =>
            {
                made.SetPresets(presets);
                made.Apply(presets.First(p => p.name == FeelPresets.Default));
            });
            return data;
        }

        static void FillTheme(ArtTheme theme)
        {
            theme.items = StandInArt.ItemNames.Select(StandInArt.Sprite).ToArray();
            theme.cell = StandInArt.Sprite("cell");
            theme.boardFrame = StandInArt.Sprite("board_frame");
            theme.background = StandInArt.Sprite("background");
            theme.chestBase = StandInArt.Sprite("chest_base");
            theme.chestLid = StandInArt.Sprite("chest_lid");
            theme.chestShadow = StandInArt.Sprite("chest_shadow");
            theme.prize = StandInArt.Sprite("prize_star");
            theme.coin = StandInArt.Sprite("coin");
            theme.glow = StandInArt.Sprite("fx_glow");
            theme.spark = StandInArt.Sprite("fx_spark");
            theme.puff = StandInArt.Sprite("fx_puff");
            theme.white = StandInArt.Sprite("fx_white");
            theme.noise = AssetDatabase.LoadAssetAtPath<Texture2D>(StandInArt.PathOf("fx_noise"));
            theme.panel = StandInArt.Sprite("ui_panel");
            theme.button = StandInArt.Sprite("ui_button");
        }

        static T GetOrCreate<T>(string path, Action<T> fill) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            fill?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // ---- prefabs ---------------------------------------------------------------------------------------------

        sealed class Prefabs
        {
            public ItemView item;
            public SpriteRenderer cell, coin;
            public ParticleSystem[] vfx;
        }

        static Prefabs BuildPrefabs(Materials materials, Data data)
        {
            var prefabs = new Prefabs();

            var item = new GameObject("Item", typeof(SpriteRenderer), typeof(ItemView));
            Sprite(item, data.theme.Item(1), materials.sprite, SortOrder.Item);
            prefabs.item = SavePrefab(item, $"{PrefabsFolder}/Item.prefab").GetComponent<ItemView>();

            var cell = new GameObject("Cell", typeof(SpriteRenderer));
            Sprite(cell, data.theme.cell, materials.sprite, SortOrder.Cell);
            prefabs.cell = SavePrefab(cell, $"{PrefabsFolder}/Cell.prefab").GetComponent<SpriteRenderer>();

            var coin = new GameObject("Coin", typeof(SpriteRenderer));
            Sprite(coin, data.theme.coin, materials.sprite, SortOrder.FlyingCoin);
            prefabs.coin = SavePrefab(coin, $"{PrefabsFolder}/Coin.prefab").GetComponent<SpriteRenderer>();

            prefabs.vfx = VfxPrefabs.Build(VfxFolder, materials.particleCoin, materials.particleSpark, materials.particlePuff);
            return prefabs;
        }

        static GameObject SavePrefab(GameObject built, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(built, path);
            UnityEngine.Object.DestroyImmediate(built);
            return prefab;
        }

        // ---- the scene -------------------------------------------------------------------------------------------

        static void BuildScene(UnityEngine.SceneManagement.Scene scene, Materials materials, Data data, Prefabs prefabs)
        {
            ArtTheme theme = data.theme;

            Transform logic = new GameObject("--- LOGIC ---").transform;
            Transform cameraSection = new GameObject("--- CAMERA ---").transform;
            Transform screen = new GameObject("--- SCREEN ---").transform;

            // CAMERA
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(CameraFit)) { tag = "MainCamera" };
            cameraObject.transform.SetParent(cameraSection, false);
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.165f, 0.145f, 0.32f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 50f;
            var cameraFit = cameraObject.GetComponent<CameraFit>();
            Wire(cameraFit, "playArea", PlayArea);

            // SCREEN: scenery
            Canvas scenery = MakeCanvas("SceneryCanvas", screen, camera, SortOrder.Scenery, false);
            Image background = MakeImage("Background", scenery.transform, theme.background, Color.white);
            Stretch(background.rectTransform);

            // SCREEN: the board (world sprites)
            var boardObject = new GameObject("Board", typeof(BoardView));
            boardObject.transform.SetParent(screen, false);
            boardObject.transform.position = BoardCentre;
            var frame = new GameObject("BoardFrame", typeof(SpriteRenderer));
            frame.transform.SetParent(boardObject.transform, false);
            SpriteRenderer frameRenderer = Sprite(frame, theme.boardFrame, materials.sprite, SortOrder.BoardFrame);
            frameRenderer.drawMode = SpriteDrawMode.Sliced;
            frameRenderer.size = new Vector2(data.rules.width * data.rules.cellSize + 0.3f, data.rules.height * data.rules.cellSize + 0.3f);
            var board = boardObject.GetComponent<BoardView>();
            Wire(board, "theme", theme);
            Wire(board, "rules", data.rules);
            Wire(board, "feel", data.feel);
            Wire(board, "itemPrefab", prefabs.item);
            Wire(board, "cellPrefab", prefabs.cell);
            Wire(board, "boardFrame", frameRenderer);

            // SCREEN: the reward stage (world sprites, drawn over the board)
            Transform stage = new GameObject("Stage").transform;
            stage.SetParent(screen, false);

            SpriteRenderer dim = FullScreen("StageDim", stage, theme.white, materials.sprite, SortOrder.Dim, new Color(0.05f, 0.03f, 0.12f, 0f));

            var raysObject = new GameObject("GodRays", typeof(SpriteRenderer), typeof(GodRays));
            raysObject.transform.SetParent(stage, false);
            raysObject.transform.position = RaysCentre;
            raysObject.transform.localScale = Vector3.one * RaysSize;
            SpriteRenderer raysRenderer = Sprite(raysObject, theme.white, materials.rays, SortOrder.Rays);
            Wire(raysObject.GetComponent<GodRays>(), "feel", data.feel);

            var chestObject = new GameObject("Chest", typeof(ChestView));
            chestObject.transform.SetParent(stage, false);
            chestObject.transform.position = ChestGround;
            SpriteRenderer chestShadow = Part("ChestShadow", chestObject.transform, theme.chestShadow, materials.sprite, SortOrder.ChestShadow, new Vector2(0f, 0.06f));
            SpriteRenderer chestBase = Part("ChestBase", chestObject.transform, theme.chestBase, materials.sprite, SortOrder.ChestBase, new Vector2(0f, 0.81f));
            SpriteRenderer chestLid = Part("ChestLid", chestObject.transform, theme.chestLid, materials.sprite, SortOrder.ChestLid, new Vector2(0f, 1.91f));
            var chest = chestObject.GetComponent<ChestView>();
            Wire(chest, "feel", data.feel);
            Wire(chest, "chestBase", chestBase);
            Wire(chest, "chestLid", chestLid);
            Wire(chest, "chestShadow", chestShadow);

            var prizeObject = new GameObject("Prize", typeof(SpriteRenderer), typeof(DissolveSprite), typeof(ShineSweep), typeof(PrizeView));
            prizeObject.transform.SetParent(stage, false);
            prizeObject.transform.position = ChestGround + Vector2.up * 2f;
            Sprite(prizeObject, theme.prize, materials.dissolve, SortOrder.Prize);
            Wire(prizeObject.GetComponent<DissolveSprite>(), "noise", theme.noise);
            var prize = prizeObject.GetComponent<PrizeView>();
            Wire(prize, "feel", data.feel);
            Wire(prize, "dissolveMaterial", materials.dissolve);
            Wire(prize, "shineMaterial", materials.shine);

            var payoutObject = new GameObject("Payout", typeof(Payout));
            payoutObject.transform.SetParent(stage, false);
            var payout = payoutObject.GetComponent<Payout>();
            Wire(payout, "feel", data.feel);
            Wire(payout, "budget", data.budget);
            Wire(payout, "coinPrefab", prefabs.coin);

            var tapObject = new GameObject("TapSign", typeof(TapSign));
            tapObject.transform.SetParent(stage, false);
            tapObject.transform.position = TapPlace;
            var tapTextObject = new GameObject("TapText", typeof(TextMeshPro));
            tapTextObject.transform.SetParent(tapObject.transform, false);
            var tapText = tapTextObject.GetComponent<TextMeshPro>();
            tapText.text = "Tap to open";
            tapText.fontSize = 5.2f;
            tapText.fontStyle = FontStyles.Bold;
            tapText.alignment = TextAlignmentOptions.Center;
            tapText.color = new Color(1f, 0.953f, 0.84f);
            tapText.rectTransform.sizeDelta = new Vector2(6f, 1f);
            tapText.sortingOrder = SortOrder.Prize;
            Wire(tapObject.GetComponent<TapSign>(), "tapText", tapText);

            SpriteRenderer flash = FullScreen("StageFlash", stage, theme.white, materials.sprite, SortOrder.Flash, new Color(1f, 1f, 1f, 0f));

            // SCREEN: the HUD
            Canvas hud = MakeCanvas("HudCanvas", screen, camera, SortOrder.Hud, true);
            var safeObject = new GameObject("HudSafeArea", typeof(RectTransform), typeof(SafeArea));
            safeObject.transform.SetParent(hud.transform, false);
            Transform safe = safeObject.transform;

            // The order, top left.
            Image orderPanel = MakePanel("OrderSign", safe, theme.panel, new Vector2(0f, 1f), new Vector2(HudMargin, -HudMargin), new Vector2(430f, 140f));
            Image orderIcon = MakeImage("OrderIcon", orderPanel.transform, theme.Item(2), Color.white);
            Place(orderIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(104f, 104f));
            TMP_Text orderNumber = MakeText("OrderNumber", orderPanel.transform, "0/1", 54f, TextAlignmentOptions.Left);
            Place(orderNumber.rectTransform, new Vector2(0f, 0.5f), new Vector2(146f, 22f), new Vector2(260f, 64f));
            Image orderBar = MakeImage("OrderBar", orderPanel.transform, theme.white, new Color(1f, 1f, 1f, 0.18f));
            Place(orderBar.rectTransform, new Vector2(0f, 0.5f), new Vector2(146f, -34f), new Vector2(256f, 24f));
            Image orderFill = MakeImage("OrderBarFill", orderBar.transform, theme.white, new Color(0.357f, 0.816f, 0.541f));
            Stretch(orderFill.rectTransform);
            orderFill.type = Image.Type.Filled;
            orderFill.fillMethod = Image.FillMethod.Horizontal;
            orderFill.fillAmount = 0f;
            var orderSign = orderPanel.gameObject.AddComponent<OrderSign>();
            Wire(orderSign, "feel", data.feel);
            Wire(orderSign, "orderIcon", orderIcon);
            Wire(orderSign, "orderNumber", orderNumber);
            Wire(orderSign, "orderBarFill", orderFill);

            // The wallet, top right.
            Image coinsPanel = MakePanel("CoinsSign", safe, theme.panel, new Vector2(1f, 1f), new Vector2(-HudMargin, -HudMargin), new Vector2(330f, 110f));
            Image coinsIcon = MakeImage("CoinsIcon", coinsPanel.transform, theme.coin, Color.white);
            Place(coinsIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(80f, 80f));
            coinsIcon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            coinsIcon.rectTransform.anchoredPosition = new Vector2(58f, 0f);
            coinsIcon.material = materials.uiShine;
            var coinsShine = coinsIcon.gameObject.AddComponent<UiShine>();
            TMP_Text coinsNumber = MakeText("CoinsNumber", coinsPanel.transform, "0", 56f, TextAlignmentOptions.Right);
            Place(coinsNumber.rectTransform, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(200f, 70f));
            var coinsSign = coinsPanel.gameObject.AddComponent<CoinsSign>();
            Wire(coinsSign, "feel", data.feel);
            Wire(coinsSign, "coinsNumber", coinsNumber);
            Wire(coinsSign, "coinsIcon", coinsIcon.rectTransform);
            Wire(coinsSign, "coinsShine", coinsShine);

            // Replay, bottom right.
            Image replayImage = MakePanel("ReplayButton", safe, theme.button, new Vector2(1f, 0f), new Vector2(-HudMargin, HudMargin), new Vector2(340f, 110f));
            replayImage.raycastTarget = true;
            var replayUnityButton = replayImage.gameObject.AddComponent<Button>();
            replayUnityButton.targetGraphic = replayImage;
            var replayButton = replayImage.gameObject.AddComponent<ReplayButton>();
            TMP_Text replayText = MakeText("ReplayText", replayImage.transform, "Replay reward", 36f, TextAlignmentOptions.Center);
            Stretch(replayText.rectTransform);

            // The performance overlay, bottom left.
            Image perfPanel = MakePanel("PerfSign", safe, theme.panel, new Vector2(0f, 0f), new Vector2(HudMargin, HudMargin), new Vector2(470f, 190f));
            perfPanel.raycastTarget = true;
            var perfButton = perfPanel.gameObject.AddComponent<Button>();
            perfButton.targetGraphic = perfPanel;
            perfButton.transition = Selectable.Transition.None;
            TMP_Text perfText = MakeText("PerfText", perfPanel.transform, "60 fps", 27f, TextAlignmentOptions.TopLeft);
            Stretch(perfText.rectTransform);
            perfText.rectTransform.offsetMin = new Vector2(22f, 14f);
            perfText.rectTransform.offsetMax = new Vector2(-14f, -16f);
            perfText.fontStyle = FontStyles.Normal;
            perfText.richText = true;
            var perfSign = perfPanel.gameObject.AddComponent<PerfSign>();

            // LOGIC
            var particles = Logic<Particles>("Particles", logic);
            Wire(particles, "budget", data.budget);
            WireList(particles, "prefabs", prefabs.vfx);

            var audioManager = Logic<AudioManager>("AudioManager", logic);
            Wire(audioManager, "feel", data.feel);

            var screenShake = Logic<ScreenShake>("ScreenShake", logic);
            Wire(screenShake, "feel", data.feel);
            Wire(screenShake, "cameraFit", cameraFit);

            var hitStop = Logic<HitStop>("HitStop", logic);
            Wire(hitStop, "feel", data.feel);

            var director = Logic<RewardDirector>("RewardDirector", logic);
            Wire(director, "sequence", data.sequence);
            Wire(director, "feel", data.feel);
            Wire(director, "chest", chest);
            Wire(director, "prize", prize);
            Wire(director, "payout", payout);
            Wire(director, "godRays", raysObject.GetComponent<GodRays>());
            Wire(director, "stageDim", dim);
            Wire(director, "stageFlash", flash);
            Wire(director, "particles", particles);
            Wire(director, "screenShake", screenShake);
            Wire(director, "hitStop", hitStop);
            Wire(director, "sound", audioManager);

            var manager = Logic<GameManager>("GameManager", logic);
            var dragInput = Logic<DragInput>("DragInput", manager.transform);
            Wire(dragInput, "view", camera);
            Wire(manager, "rules", data.rules);
            Wire(manager, "feel", data.feel);
            Wire(manager, "theme", theme);
            Wire(manager, "budget", data.budget);
            Wire(manager, "board", board);
            Wire(manager, "dragInput", dragInput);
            Wire(manager, "reward", director);
            Wire(manager, "particles", particles);
            Wire(manager, "sound", audioManager);
            Wire(manager, "coinsSign", coinsSign);
            Wire(manager, "orderSign", orderSign);
            Wire(manager, "tapSign", tapObject.GetComponent<TapSign>());
            Wire(manager, "replayButton", replayButton);
            manager.transform.SetAsFirstSibling();

            Wire(perfSign, "budget", data.budget);
            Wire(perfSign, "particles", particles);
            Wire(perfSign, "perfText", perfText);
            Wire(perfSign, "perfButton", perfButton);
            WireList(perfSign, "fullScreenLayers", new[] { dim, flash, raysRenderer });

            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(logic, false);
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // ---- small helpers ---------------------------------------------------------------------------------------

        static T Logic<T>(string name, Transform parent) where T : Component
        {
            var made = new GameObject(name, typeof(T));
            made.transform.SetParent(parent, false);
            return made.GetComponent<T>();
        }

        static SpriteRenderer Sprite(GameObject on, Sprite sprite, Material material, int order)
        {
            var renderer = on.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return renderer;
        }

        static SpriteRenderer Part(string name, Transform parent, Sprite sprite, Material material, int order, Vector2 at)
        {
            var part = new GameObject(name, typeof(SpriteRenderer));
            part.transform.SetParent(parent, false);
            part.transform.localPosition = at;
            return Sprite(part, sprite, material, order);
        }

        static SpriteRenderer FullScreen(string name, Transform parent, Sprite white, Material material, int order, Color color)
        {
            SpriteRenderer layer = Part(name, parent, white, material, order, Vector2.zero);
            layer.transform.localScale = Vector3.one * FullScreenSize;
            layer.color = color;
            return layer;
        }

        static Canvas MakeCanvas(string name, Transform parent, Camera camera, int order, bool takesTaps)
        {
            var made = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));
            made.transform.SetParent(parent, false);
            var canvas = made.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10f;
            canvas.sortingOrder = order;
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
            var scaler = made.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = HudReference;
            scaler.matchWidthOrHeight = 0.5f;
            if (takesTaps) made.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        static Image MakeImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var made = new GameObject(name, typeof(RectTransform), typeof(Image));
            made.transform.SetParent(parent, false);
            var image = made.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Image MakePanel(string name, Transform parent, Sprite sprite, Vector2 corner, Vector2 offset, Vector2 size)
        {
            Image panel = MakeImage(name, parent, sprite, Color.white);
            panel.type = Image.Type.Sliced;
            panel.pixelsPerUnitMultiplier = 1f;
            RectTransform rect = panel.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            return panel;
        }

        static TMP_Text MakeText(string name, Transform parent, string words, float size, TextAlignmentOptions alignment)
        {
            var made = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            made.transform.SetParent(parent, false);
            var text = made.GetComponent<TextMeshProUGUI>();
            text.text = words;
            text.fontSize = size;
            text.fontStyle = FontStyles.Bold;
            text.alignment = alignment;
            text.color = new Color(1f, 0.953f, 0.84f);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        /// <summary>Pins a rect to a point of its parent (anchor and pivot share it) with an offset and a size.</summary>
        static void Place(RectTransform rect, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>Sets a private [SerializeField] by name, the way the Inspector would.</summary>
        static void Wire(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field) ?? throw new MissingFieldException(target.GetType().Name, field);
            if (value == null) throw new ArgumentNullException(field, $"Nothing to put in {target.GetType().Name}.{field}.");
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (property.objectReferenceValue == null) throw new InvalidCastException($"{target.GetType().Name}.{field} does not take a {value.GetType().Name}.");
        }

        static void Wire(UnityEngine.Object target, string field, Vector2 value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field) ?? throw new MissingFieldException(target.GetType().Name, field);
            property.vector2Value = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void WireList(UnityEngine.Object target, string field, IReadOnlyList<UnityEngine.Object> values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field) ?? throw new MissingFieldException(target.GetType().Name, field);
            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
