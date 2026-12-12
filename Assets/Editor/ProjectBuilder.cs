using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MergeConflict.EditorTools
{
    public static class ProjectBuilder
    {
        private static readonly Color BgBlack = new Color(0f, 0f, 0f, 1f);                      // #000000
        private static readonly Color PanelDark = new Color(0.02f, 0.04f, 0.02f, 0.96f);
        private static readonly Color NeonGreen = new Color(0.224f, 1f, 0.078f, 1f);            // #39FF14
        private static readonly Color BorderGreen = new Color(0.224f, 1f, 0.078f, 0.7f);
        private static readonly Color DimGreen = new Color(0.05f, 0.2f, 0.03f, 1f);
        private static readonly Color SoftGreen = new Color(0.55f, 0.95f, 0.45f, 1f);
        private static readonly Color ErrorRed = new Color(1f, 0.102f, 0.2f, 1f);               // #FF1A33
        private static readonly Color LockedGray = new Color(0.25f, 0.3f, 0.25f, 1f);

        [MenuItem("MergeConflict/Rebuild All Project Assets")]
        public static void BuildAll()
        {
            EnsureFolder("Assets/Textures");
            EnsureFolder("Assets/Audio");

            TMP_FontAsset mainFont = BuildFonts();
            Sprite whiteSprite = CreateWhiteSprite();
            Sprite circleSprite = CreateCircleSprite();
            AudioClip[] keyClips = CreateKeyClickClips();
            Material crtMaterial = CreateCrtMaterial();
            PostProcessProfile ppProfile = CreatePostProcessProfile();

            ConflictBlockUI blockPrefab = CreateConflictBlockPrefab(mainFont);
            TMP_Text fileHeaderPrefab = CreateFileHeaderPrefab(mainFont);

            CommitNodeUI commitNodePrefab = CreateCommitNodePrefab(mainFont, circleSprite);
            Image commitEdgePrefab = CreateCommitEdgePrefab();
            TMP_Text branchLabelPrefab = CreateBranchLabelPrefab(mainFont);

            List<LevelData> levels = CreateAllLevels();
            LevelCatalog catalog = CreateOrUpdateCatalog(levels);
            LevelButtonUI levelBtnPrefab = CreateLevelButtonPrefab(mainFont);

            BuildMainMenuScene(mainFont, crtMaterial, ppProfile, catalog);
            BuildLevelSelectScene(mainFont, crtMaterial, ppProfile, catalog, levelBtnPrefab);
            BuildGameScene(
                "Assets/Scenes/Game.unity",
                mainFont,
                whiteSprite,
                keyClips,
                crtMaterial,
                ppProfile,
                blockPrefab,
                fileHeaderPrefab,
                commitNodePrefab,
                commitEdgePrefab,
                branchLabelPrefab,
                levels);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/LevelSelect.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Game.unity", true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectBuilder] All MergeConflict assets, MainMenu, HintSystem, GlitchEffect, CommitGraphView, Levels 1-4, LevelSelect, and Game built successfully.");
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string parent = Path.GetDirectoryName(folderPath).Replace("\\", "/");
            string name = Path.GetFileName(folderPath);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static TMP_FontAsset BuildFonts()
        {
            TMP_FontAsset fallbackFont = CreateOrLoadTmpFont(
                "Assets/Fonts/CascadiaMono.ttf",
                "Assets/Fonts/CascadiaMono SDF.asset");

            TMP_FontAsset vt323Font = CreateOrLoadTmpFont(
                "Assets/Fonts/VT323-Regular.ttf",
                "Assets/Fonts/VT323-Regular SDF.asset");

            if (fallbackFont != null)
            {
                fallbackFont.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,;:!?/\\-_()[]{}\"'+*=<>@#$%&~\n\u2588", out _);
                EditorUtility.SetDirty(fallbackFont);
            }

            TMP_FontAsset primary = vt323Font != null ? vt323Font : fallbackFont;
            if (primary != null)
            {
                primary.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,;:!?/\\-_()[]{}\"'+*=<>@#$%&~\n\u2588", out _);
                if (fallbackFont != null && primary != fallbackFont)
                {
                    if (primary.fallbackFontAssetTable == null)
                        primary.fallbackFontAssetTable = new List<TMP_FontAsset>();

                    if (!primary.fallbackFontAssetTable.Contains(fallbackFont))
                        primary.fallbackFontAssetTable.Add(fallbackFont);
                }
                EditorUtility.SetDirty(primary);
            }
            return primary;
        }

        private static TMP_FontAsset CreateOrLoadTmpFont(string ttfPath, string assetPath)
        {
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;

            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null) return null;

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont);
            if (fontAsset == null) return null;

            fontAsset.name = Path.GetFileNameWithoutExtension(assetPath);
            AssetDatabase.CreateAsset(fontAsset, assetPath);

            if (fontAsset.material != null)
            {
                fontAsset.material.name = fontAsset.name + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    if (fontAsset.atlasTextures[i] != null)
                    {
                        fontAsset.atlasTextures[i].name = fontAsset.name + " Atlas " + i;
                        AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[i], fontAsset);
                    }
                }
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        private static Sprite CreateWhiteSprite()
        {
            const string texPath = "Assets/Textures/WhiteSquare.png";
            if (!File.Exists(texPath))
            {
                Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(texPath);
        }

        private static Sprite CreateCircleSprite()
        {
            const string texPath = "Assets/Textures/CircleNode.png";
            if (!File.Exists(texPath))
            {
                const int size = 64;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float center = (size - 1) * 0.5f;
                float radius = size * 0.45f;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                        float alpha = Mathf.Clamp01(radius - dist + 0.75f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }

                tex.Apply();
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(texPath);
        }

        private static AudioClip[] CreateKeyClickClips()
        {
            float[] freqs = { 1250f, 1420f, 1120f };
            var clips = new AudioClip[freqs.Length];

            for (int i = 0; i < freqs.Length; i++)
            {
                string wavPath = $"Assets/Audio/key_click_{i + 1}.wav";
                if (!File.Exists(wavPath))
                {
                    WriteClickWav(wavPath, freqs[i]);
                    AssetDatabase.ImportAsset(wavPath, ImportAssetOptions.ForceUpdate);
                }
                clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(wavPath);
            }

            return clips;
        }

        private static void WriteClickWav(string path, float baseFreq)
        {
            const int sampleRate = 22050;
            const float duration = 0.028f;
            int sampleCount = Mathf.RoundToInt(sampleRate * duration);
            short[] pcm = new short[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-t * 140f);
                float tone = Mathf.Sin(2f * Mathf.PI * baseFreq * t) * 0.55f +
                             Mathf.Sin(2f * Mathf.PI * baseFreq * 2.3f * t) * 0.25f;
                float val = Mathf.Clamp(tone * env, -1f, 1f);
                pcm[i] = (short)(val * short.MaxValue * 0.6f);
            }

            using var fs = new FileStream(path, FileMode.Create);
            using var bw = new BinaryWriter(fs);
            int subchunk2Size = sampleCount * 2;
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + subchunk2Size);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)1);
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(subchunk2Size);
            for (int i = 0; i < sampleCount; i++) bw.Write(pcm[i]);
        }

        private static Material CreateCrtMaterial()
        {
            const string matPath = "Assets/Materials/CRTScanlines.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader shader = Shader.Find("Hidden/MergeConflict/CRTScanlines");

            if (mat == null)
            {
                mat = new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (shader != null)
            {
                mat.shader = shader;
            }

            mat.SetFloat("_Curvature", 0.012f);
            mat.SetFloat("_ScanlineCount", 360f);
            mat.SetFloat("_ScanlineIntensity", 0.16f);
            mat.SetFloat("_VignetteIntensity", 0.2f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static PostProcessProfile CreatePostProcessProfile()
        {
            const string profilePath = "Assets/PostProcessing/CyberpunkProfile.asset";
            PostProcessProfile profile = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<PostProcessProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            if (!profile.TryGetSettings(out Bloom bloom))
                bloom = profile.AddSettings<Bloom>();
            bloom.enabled.Override(true);
            bloom.intensity.Override(1.6f);
            bloom.threshold.Override(0.85f);
            bloom.softKnee.Override(0.5f);

            if (!profile.TryGetSettings(out ChromaticAberration ca))
                ca = profile.AddSettings<ChromaticAberration>();
            ca.enabled.Override(true);
            ca.intensity.Override(0.14f);
            ca.fastMode.Override(false);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static CommitNodeUI CreateCommitNodePrefab(TMP_FontAsset font, Sprite circleSprite)
        {
            const string prefabPath = "Assets/Prefabs/CommitNode.prefab";

            GameObject root = new GameObject("CommitNode", typeof(RectTransform), typeof(CanvasGroup), typeof(CommitNodeUI));
            var rootRt = root.GetComponent<RectTransform>();
            rootRt.sizeDelta = Vector2.zero; // center coincides with Position(c) so edges hit circle center

            // Circle (36 px)
            GameObject circleGo = CreateUIObject("circle", root.transform, typeof(Image));
            var circleRt = circleGo.GetComponent<RectTransform>();
            circleRt.anchorMin = circleRt.anchorMax = circleRt.pivot = new Vector2(0.5f, 0.5f);
            circleRt.anchoredPosition = Vector2.zero;
            circleRt.sizeDelta = new Vector2(36f, 36f);
            Image circleImg = circleGo.GetComponent<Image>();
            circleImg.sprite = circleSprite;
            circleImg.color = NeonGreen;

            // Hash below circle
            TMP_Text hashTmp = CreateLabel("HashText", "a1b2c3d", root.transform, font, 18f, Color.white, TextAlignmentOptions.Center);
            var hashRt = hashTmp.rectTransform;
            hashRt.anchorMin = hashRt.anchorMax = hashRt.pivot = new Vector2(0.5f, 0.5f);
            hashRt.anchoredPosition = new Vector2(0f, -29f);
            hashRt.sizeDelta = new Vector2(120f, 22f);

            // Message below hash
            TMP_Text msgTmp = CreateLabel("MessageText", "commit msg", root.transform, font, 16f, SoftGreen, TextAlignmentOptions.Top);
            msgTmp.enableWordWrapping = true;
            var msgRt = msgTmp.rectTransform;
            msgRt.anchorMin = msgRt.anchorMax = msgRt.pivot = new Vector2(0.5f, 0.5f);
            msgRt.anchoredPosition = new Vector2(0f, -52f);
            msgRt.sizeDelta = new Vector2(138f, 30f);

            // Optional HEAD badge above circle
            GameObject headGo = CreateUIObject("HEAD", root.transform, typeof(Image));
            var headRt = headGo.GetComponent<RectTransform>();
            headRt.anchorMin = headRt.anchorMax = headRt.pivot = new Vector2(0.5f, 0.5f);
            headRt.anchoredPosition = new Vector2(0f, 29f);
            headRt.sizeDelta = new Vector2(58f, 20f);
            headGo.GetComponent<Image>().color = NeonGreen;

            TMP_Text headTxt = CreateLabel("Label", "HEAD", headGo.transform, font, 16f, BgBlack, TextAlignmentOptions.Center);
            StretchFull(headTxt.rectTransform, 0f, 0f);
            headGo.SetActive(false);

            CommitNodeUI nodeUi = root.GetComponent<CommitNodeUI>();
            SerializedObject so = new SerializedObject(nodeUi);
            so.FindProperty("circle").objectReferenceValue = circleImg;
            so.FindProperty("hashText").objectReferenceValue = hashTmp;
            so.FindProperty("messageText").objectReferenceValue = msgTmp;
            so.FindProperty("headBadge").objectReferenceValue = headGo;
            so.FindProperty("errorColor").colorValue = ErrorRed;
            so.FindProperty("ghostAlpha").floatValue = 0.28f;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved.GetComponent<CommitNodeUI>();
        }

        private static Image CreateCommitEdgePrefab()
        {
            const string prefabPath = "Assets/Prefabs/CommitEdge.prefab";
            GameObject go = new GameObject("CommitEdge", typeof(RectTransform), typeof(Image));
            Image img = go.GetComponent<Image>();
            img.sprite = null;
            img.color = Color.white;
            img.raycastTarget = false;

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return saved.GetComponent<Image>();
        }

        private static TMP_Text CreateBranchLabelPrefab(TMP_FontAsset font)
        {
            const string prefabPath = "Assets/Prefabs/BranchLabel.prefab";
            GameObject go = new GameObject("BranchLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(142f, 34f);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = 21f;
            tmp.color = NeonGreen;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.enableWordWrapping = true;
            tmp.text = "main";

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return saved.GetComponent<TMP_Text>();
        }

        private static LevelCatalog CreateOrUpdateCatalog(List<LevelData> levels)
        {
            const string catalogPath = "Assets/ScriptableObjects/MainLevelCatalog.asset";
            LevelCatalog catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(catalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<LevelCatalog>();
                AssetDatabase.CreateAsset(catalog, catalogPath);
            }

            catalog.levels = new List<LevelData>(levels);
            catalog.menuSceneName = "LevelSelect";
            catalog.gameSceneName = "Game";
            catalog.unlockAll = false;
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static LevelButtonUI CreateLevelButtonPrefab(TMP_FontAsset font)
        {
            const string prefabPath = "Assets/Prefabs/LevelButton.prefab";

            GameObject root = new GameObject("LevelButton",
                typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(LevelButtonUI));

            Image borderImg = root.GetComponent<Image>();
            borderImg.color = BorderGreen;

            var le = root.GetComponent<LayoutElement>();
            le.minHeight = 98f;
            le.preferredHeight = 98f;

            Button btn = root.GetComponent<Button>();
            btn.targetGraphic = borderImg;
            ColorBlock colors = btn.colors;
            colors.normalColor = BorderGreen;
            colors.highlightedColor = NeonGreen;
            colors.pressedColor = SoftGreen;
            colors.disabledColor = new Color(0.25f, 0.25f, 0.25f, 0.6f);
            btn.colors = colors;

            GameObject inner = CreateUIObject("Inner", root.transform, typeof(Image));
            StretchFull(inner.GetComponent<RectTransform>(), 3f, 3f);
            inner.GetComponent<Image>().color = PanelDark;

            TMP_Text titleTmp = CreateLabel("TitleText", "01  Nivel 1", inner.transform, font, 30f, NeonGreen, TextAlignmentOptions.Left);
            SetRect(titleTmp.rectTransform, new Vector2(0f, 0.52f), new Vector2(0.72f, 0.96f), new Vector2(18f, 0f), Vector2.zero);

            TMP_Text detailTmp = CreateLabel("DetailText", "git merge feature -> main", inner.transform, font, 21f, SoftGreen, TextAlignmentOptions.TopLeft);
            SetRect(detailTmp.rectTransform, new Vector2(0f, 0.06f), new Vector2(0.72f, 0.52f), new Vector2(18f, 4f), Vector2.zero);

            TMP_Text starsTmp = CreateLabel("StarsText", "[*][*][ ]", inner.transform, font, 28f, NeonGreen, TextAlignmentOptions.Right);
            SetRect(starsTmp.rectTransform, new Vector2(0.73f, 0.1f), new Vector2(0.98f, 0.9f), Vector2.zero, new Vector2(-18f, 0f));

            GameObject lockedOverlay = CreateUIObject("LockedOverlay", root.transform, typeof(Image));
            StretchFull(lockedOverlay.GetComponent<RectTransform>(), 0f, 0f);
            var lockImg = lockedOverlay.GetComponent<Image>();
            lockImg.color = new Color(0f, 0f, 0f, 0.68f);
            lockImg.raycastTarget = false;
            lockedOverlay.SetActive(false);

            LevelButtonUI ui = root.GetComponent<LevelButtonUI>();
            SerializedObject so = new SerializedObject(ui);
            so.FindProperty("button").objectReferenceValue = btn;
            so.FindProperty("titleText").objectReferenceValue = titleTmp;
            so.FindProperty("detailText").objectReferenceValue = detailTmp;
            so.FindProperty("starsText").objectReferenceValue = starsTmp;
            so.FindProperty("lockedOverlay").objectReferenceValue = lockedOverlay;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved.GetComponent<LevelButtonUI>();
        }

        private static TMP_Text CreateFileHeaderPrefab(TMP_FontAsset font)
        {
            const string prefabPath = "Assets/Prefabs/FileHeader.prefab";
            GameObject go = new GameObject("FileHeader", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));

            var le = go.GetComponent<LayoutElement>();
            le.minHeight = 36f;
            le.preferredHeight = 36f;

            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = 26f;
            tmp.color = NeonGreen;
            tmp.alignment = TextAlignmentOptions.BottomLeft;
            tmp.text = "// main.cs";

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return saved.GetComponent<TMP_Text>();
        }

        private static ConflictBlockUI CreateConflictBlockPrefab(TMP_FontAsset font)
        {
            const string prefabPath = "Assets/Prefabs/ConflictBlock.prefab";

            GameObject root = new GameObject("ConflictBlock",
                typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(ConflictBlockUI));

            Image borderImg = root.GetComponent<Image>();
            borderImg.color = BorderGreen;

            var rootVlg = root.GetComponent<VerticalLayoutGroup>();
            rootVlg.padding = new RectOffset(3, 3, 3, 3);
            rootVlg.childControlWidth = true;
            rootVlg.childForceExpandWidth = true;
            rootVlg.childControlHeight = true;
            rootVlg.childForceExpandHeight = false;

            root.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject inner = CreateUIObject("InnerPanel", root.transform, typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            inner.GetComponent<Image>().color = PanelDark;

            var innerVlg = inner.GetComponent<VerticalLayoutGroup>();
            innerVlg.padding = new RectOffset(14, 14, 12, 12);
            innerVlg.spacing = 8f;
            innerVlg.childControlWidth = true;
            innerVlg.childForceExpandWidth = true;
            innerVlg.childControlHeight = true;
            innerVlg.childForceExpandHeight = false;
            inner.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_Text currentTmp = CreateCodeBox("HeadBox", "CurrentCodeText", inner.transform, font, new Color(0.03f, 0.10f, 0.03f, 1f), new Color(0.45f, 1f, 0.55f, 1f));
            TMP_Text incomingTmp = CreateCodeBox("IncomingBox", "IncomingCodeText", inner.transform, font, new Color(0.02f, 0.08f, 0.11f, 1f), NeonGreen);
            TMP_InputField manualField = CreateManualInputField(inner.transform, font);

            GameObject btnRow = CreateUIObject("ButtonsRow", inner.transform, typeof(HorizontalLayoutGroup));
            var hlg = btnRow.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = false;

            Button acceptCurrentBtn = CreateCyberButton("AcceptCurrentBtn", "[ ACEPTAR HEAD ]", btnRow.transform, font, DimGreen, NeonGreen, 36f);
            Button acceptIncomingBtn = CreateCyberButton("AcceptIncomingBtn", "[ ACEPTAR ENTRANTE ]", btnRow.transform, font, DimGreen, NeonGreen, 36f);
            Button manualMergeBtn = CreateCyberButton("ManualMergeBtn", "[ MERGE MANUAL ]", btnRow.transform, font, new Color(0.08f, 0.14f, 0.02f, 1f), NeonGreen, 36f);

            // 4.º botón: pista — arranca oculto; ConflictBlockUI lo muestra solo si el bloque tiene hint
            Color hintBg  = new Color(0.10f, 0.08f, 0.00f, 1f);
            Color hintFg  = new Color(1.00f, 0.85f, 0.00f, 1f);  // amarillo neón
            Button hintBtn = CreateCyberButton("HintBtn", "[ ? PISTA ]", btnRow.transform, font, hintBg, hintFg, 36f);

            // Ajuste de tamaño: el botón de pista ocupa menos espacio
            var hintLE = hintBtn.gameObject.AddComponent<LayoutElement>();
            hintLE.preferredWidth = 120f;
            hintLE.flexibleWidth  = 0f;

            ConflictBlockUI blockUI = root.GetComponent<ConflictBlockUI>();
            SerializedObject so = new SerializedObject(blockUI);
            so.FindProperty("currentText").objectReferenceValue = currentTmp;
            so.FindProperty("incomingText").objectReferenceValue = incomingTmp;
            so.FindProperty("manualInput").objectReferenceValue = manualField;
            so.FindProperty("acceptCurrentBtn").objectReferenceValue = acceptCurrentBtn;
            so.FindProperty("acceptIncomingBtn").objectReferenceValue = acceptIncomingBtn;
            so.FindProperty("manualMergeBtn").objectReferenceValue = manualMergeBtn;
            so.FindProperty("hintButton").objectReferenceValue = hintBtn;
            so.FindProperty("border").objectReferenceValue = borderImg;
            so.FindProperty("neonGreen").colorValue = NeonGreen;
            so.FindProperty("errorRed").colorValue = ErrorRed;
            so.FindProperty("lockedColor").colorValue = LockedGray;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return savedPrefab.GetComponent<ConflictBlockUI>();
        }

        private static TMP_Text CreateCodeBox(string boxName, string textName, Transform parent, TMP_FontAsset font, Color bgColor, Color textColor)
        {
            GameObject box = CreateUIObject(boxName, parent, typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            box.GetComponent<Image>().color = bgColor;
            var vlg = box.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 8, 8);
            vlg.childControlWidth = true;
            vlg.childForceExpandWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;
            box.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject txtGo = CreateUIObject(textName, box.transform, typeof(TextMeshProUGUI));
            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = 22f;
            tmp.color = textColor;
            tmp.enableWordWrapping = true;
            tmp.text = "// code";
            return tmp;
        }

        private static TMP_InputField CreateManualInputField(Transform parent, TMP_FontAsset font)
        {
            GameObject inputGo = CreateUIObject("ManualInputField", parent, typeof(Image), typeof(TMP_InputField), typeof(LayoutElement));
            inputGo.GetComponent<Image>().color = BgBlack;
            var le = inputGo.GetComponent<LayoutElement>();
            le.minHeight = 96f;
            le.preferredHeight = 110f;

            GameObject textArea = CreateUIObject("Text Area", inputGo.transform, typeof(RectMask2D));
            StretchFull(textArea.GetComponent<RectTransform>(), 10f, 8f);

            GameObject placeholderGo = CreateUIObject("Placeholder", textArea.transform, typeof(TextMeshProUGUI));
            StretchFull(placeholderGo.GetComponent<RectTransform>(), 0f, 0f);
            var placeholder = placeholderGo.GetComponent<TextMeshProUGUI>();
            if (font != null) placeholder.font = font;
            placeholder.fontSize = 21f;
            placeholder.color = new Color(0.224f, 1f, 0.078f, 0.35f);
            placeholder.text = "// Escribe el codigo resuelto aqui y pulsa MERGE MANUAL de nuevo...";

            GameObject textGo = CreateUIObject("Text", textArea.transform, typeof(TextMeshProUGUI));
            StretchFull(textGo.GetComponent<RectTransform>(), 0f, 0f);
            var textTmp = textGo.GetComponent<TextMeshProUGUI>();
            if (font != null) textTmp.font = font;
            textTmp.fontSize = 21f;
            textTmp.color = NeonGreen;
            textTmp.enableWordWrapping = true;

            TMP_InputField field = inputGo.GetComponent<TMP_InputField>();
            field.textViewport = textArea.GetComponent<RectTransform>();
            field.textComponent = textTmp;
            field.placeholder = placeholder;
            field.lineType = TMP_InputField.LineType.MultiLineNewline;
            field.caretColor = NeonGreen;
            field.customCaretColor = true;
            field.selectionColor = new Color(0.224f, 1f, 0.078f, 0.3f);

            return field;
        }

        private static List<LevelData> CreateAllLevels()
        {
            // Ensure sample Level 3 & Level 4 exist via CreateSampleLevels if needed
            const string lvl3SamplePath = "Assets/MergeConflict/Levels/Level03_CherryPick.asset";
            LevelData level3 = AssetDatabase.LoadAssetAtPath<LevelData>(lvl3SamplePath);
            if (level3 == null)
            {
                CreateSampleLevels.CreateLevel3();
                level3 = AssetDatabase.LoadAssetAtPath<LevelData>(lvl3SamplePath);
            }

            const string lvl4SamplePath = "Assets/MergeConflict/Levels/Level04_DivergentHistory.asset";
            LevelData level4 = AssetDatabase.LoadAssetAtPath<LevelData>(lvl4SamplePath);
            if (level4 == null)
            {
                CreateSampleLevels.CreateLevel4();
                level4 = AssetDatabase.LoadAssetAtPath<LevelData>(lvl4SamplePath);
            }

            var level1 = CreateOrUpdateLevel("Assets/ScriptableObjects/Levels/Level_01_BasicMerge.asset", lvl =>
            {
                lvl.levelName = "Nivel 1 - Tu Primer Merge";
                lvl.operation = GitOperation.Merge;
                lvl.branchCurrent = "main";
                lvl.branchIncoming = "feature/salto";
                lvl.maxIntegrity = 3;
                lvl.timeLimitSeconds = 0f;
                lvl.freeHints = true;
                lvl.preSteps = new List<string>();
                lvl.tutorialLines = new List<string>
                {
                    "// TUTORIAL: Vas a unir feature/salto dentro de main.",
                    "// <<<<<<< HEAD = tu codigo actual en main.",
                    "// >>>>>>> incoming = cambios nuevos que vienen de feature.",
                    "// ACEPTAR HEAD = conservas tu codigo.",
                    "// ACEPTAR ENTRANTE = aceptas el cambio nuevo.",
                    "// MERGE MANUAL = editas y pulsas de nuevo para confirmar."
                };
                lvl.graph = new CommitGraphData();
                lvl.files = new List<FileConflict>
                {
                    new FileConflict
                    {
                        fileName = "Jugador.cs",
                        conflicts = new List<ConflictBlock>
                        {
                            new ConflictBlock
                            {
                                id = "n1_vida",
                                currentCode = "int vidaMaxima = 100;",
                                incomingCode = "int vidaMaxima = 9999; // prueba temporal",
                                correctResolution = Resolution.AcceptCurrent,
                                hint = "HEAD tiene el valor real del juego (100). El otro es una prueba temporal.",
                                damageOnFail = 1
                            },
                            new ConflictBlock
                            {
                                id = "n1_velocidad",
                                currentCode = "int velocidad = 0; // bug: no se mueve",
                                incomingCode = "int velocidad = 6; // fix: movimiento fluido",
                                correctResolution = Resolution.AcceptIncoming,
                                hint = "Tu rama tiene un bug (velocidad = 0). Acepta el arreglo de incoming.",
                                damageOnFail = 1
                            },
                            new ConflictBlock
                            {
                                id = "n1_salto",
                                currentCode = "fuerzaSalto = 8;",
                                incomingCode = "ReproducirSonido(\"salto\");",
                                correctResolution = Resolution.ManualMerge,
                                requiredTokens = new List<string> { "fuerzaSalto=8;", "ReproducirSonido(\"salto\");" },
                                hint = "Necesitas ambas lineas: fuerzaSalto = 8; y ReproducirSonido(\"salto\");.",
                                damageOnFail = 1
                            }
                        }
                    }
                };
            });

            var level2 = CreateOrUpdateLevel("Assets/ScriptableObjects/Levels/Level_02_MultiFile.asset", lvl =>
            {
                lvl.levelName = "Nivel 2 - Varios Archivos";
                lvl.operation = GitOperation.Merge;
                lvl.branchCurrent = "main";
                lvl.branchIncoming = "feature/tienda";
                lvl.maxIntegrity = 3;
                lvl.timeLimitSeconds = 0f;
                lvl.freeHints = false;
                lvl.preSteps = new List<string> { "git status --short" };
                lvl.tutorialLines = new List<string>
                {
                    "// Un merge real puede tener conflictos en varios archivos.",
                    "// Debes resolver todos los archivos antes de hacer commit."
                };
                lvl.graph = new CommitGraphData();
                lvl.files = new List<FileConflict>
                {
                    new FileConflict
                    {
                        fileName = "Config.cs",
                        conflicts = new List<ConflictBlock>
                        {
                            new ConflictBlock
                            {
                                id = "n2_servidor",
                                currentCode = "string servidor = \"produccion.juego.com\";",
                                incomingCode = "string servidor = \"localhost:3000\"; // prueba local",
                                correctResolution = Resolution.AcceptCurrent,
                                hint = "No subas localhost a main; conserva el servidor de produccion.",
                                damageOnFail = 1
                            }
                        }
                    },
                    new FileConflict
                    {
                        fileName = "Tienda.cs",
                        conflicts = new List<ConflictBlock>
                        {
                            new ConflictBlock
                            {
                                id = "n2_precio",
                                currentCode = "int precioEspada = 100;",
                                incomingCode = "int precioEspada = 75; // nuevo balance tienda",
                                correctResolution = Resolution.AcceptIncoming,
                                hint = "Acepta el nuevo precio balanceado que viene de feature/tienda.",
                                damageOnFail = 1
                            },
                            new ConflictBlock
                            {
                                id = "n2_compra",
                                currentCode = "oro -= precio;",
                                incomingCode = "inventario.Agregar(item);",
                                correctResolution = Resolution.ManualMerge,
                                requiredTokens = new List<string> { "oro-=precio;", "inventario.Agregar(item);" },
                                hint = "Al comprar necesitas cobrar el oro y agregar el objeto al inventario.",
                                damageOnFail = 1
                            }
                        }
                    }
                };
            });

            return new List<LevelData> { level1, level2, level3, level4 };
        }

        private static LevelData CreateOrUpdateLevel(string assetPath, System.Action<LevelData> configure)
        {
            LevelData level = AssetDatabase.LoadAssetAtPath<LevelData>(assetPath);
            if (level == null)
            {
                level = ScriptableObject.CreateInstance<LevelData>();
                AssetDatabase.CreateAsset(level, assetPath);
            }
            configure(level);
            EditorUtility.SetDirty(level);
            return level;
        }

        private static Camera CreateCyberpunkCamera(Material crtMaterial, PostProcessProfile ppProfile)
        {
            GameObject camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(PostProcessLayer), typeof(PostProcessVolume), typeof(CRTEffect));
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            Camera cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BgBlack;
            cam.allowHDR = true;

            PostProcessLayer ppLayer = camGo.GetComponent<PostProcessLayer>();
            ppLayer.volumeTrigger = camGo.transform;
            ppLayer.volumeLayer = ~0;
            ppLayer.antialiasingMode = PostProcessLayer.Antialiasing.None;

            PostProcessVolume ppVol = camGo.GetComponent<PostProcessVolume>();
            ppVol.isGlobal = true;
            ppVol.priority = 1f;
            ppVol.sharedProfile = ppProfile;

            CRTEffect crt = camGo.GetComponent<CRTEffect>();
            SerializedObject crtSo = new SerializedObject(crt);
            crtSo.FindProperty("crtMaterial").objectReferenceValue = crtMaterial;
            crtSo.ApplyModifiedPropertiesWithoutUndo();

            return cam;
        }

        private static GameObject CreateCyberCanvas(Camera cam)
        {
            GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10f;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            GameObject rootBg = CreateUIObject("Background", canvasGo.transform, typeof(Image));
            StretchFull(rootBg.GetComponent<RectTransform>(), 0f, 0f);
            rootBg.GetComponent<Image>().color = BgBlack;

            return canvasGo;
        }

        private static void BuildMainMenuScene(
            TMP_FontAsset font,
            Material crtMaterial,
            PostProcessProfile ppProfile,
            LevelCatalog catalog)
        {
            const string scenePath = "Assets/Scenes/MainMenu.unity";
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Camera cam = CreateCyberpunkCamera(crtMaterial, ppProfile);
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            GameObject canvasGo = CreateCyberCanvas(cam);

            GameObject card = CreatePanelWithBorder("MainMenuPanel", canvasGo.transform, BorderGreen, out Transform inner);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.22f, 0.16f), new Vector2(0.78f, 0.84f), Vector2.zero, Vector2.zero);

            TMP_Text cmdLine = CreateLabel("CommandLine", "$ ./merge_conflict --init", inner, font, 24f, SoftGreen, TextAlignmentOptions.Left);
            SetRect(cmdLine.rectTransform, new Vector2(0.08f, 0.85f), new Vector2(0.92f, 0.94f), Vector2.zero, Vector2.zero);

            TMP_Text title = CreateLabel("GameTitle", "MERGE CONFLICT", inner, font, 72f, NeonGreen, TextAlignmentOptions.Center);
            SetRect(title.rectTransform, new Vector2(0.06f, 0.68f), new Vector2(0.94f, 0.85f), Vector2.zero, Vector2.zero);

            TMP_Text subtitle = CreateLabel(
                "Subtitle",
                "Aprende Git resolviendo conflictos reales antes de corromper el repo.",
                inner,
                font,
                28f,
                new Color(0.75f, 1f, 0.75f, 1f),
                TextAlignmentOptions.Center);
            subtitle.enableWordWrapping = true;
            SetRect(subtitle.rectTransform, new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.68f), Vector2.zero, Vector2.zero);

            TMP_Text statusText = CreateLabel("StatusText", "$ git status  // 0/4 ramas fusionadas", inner, font, 26f, SoftGreen, TextAlignmentOptions.Center);
            SetRect(statusText.rectTransform, new Vector2(0.08f, 0.48f), new Vector2(0.92f, 0.56f), Vector2.zero, Vector2.zero);

            GameObject btnCol = CreateUIObject("ButtonsColumn", inner, typeof(VerticalLayoutGroup));
            SetRect(btnCol.GetComponent<RectTransform>(), new Vector2(0.20f, 0.12f), new Vector2(0.80f, 0.45f), Vector2.zero, Vector2.zero);
            var vlg = btnCol.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 16f;
            vlg.childControlWidth = true;
            vlg.childForceExpandWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = true;

            Button playBtn = CreateCyberButton("PlayButton", "[ JUGAR ]", btnCol.transform, font, DimGreen, NeonGreen, 58f, 30f);
            TMP_Text playLabel = playBtn.GetComponentInChildren<TMP_Text>();
            Button levelsBtn = CreateCyberButton("LevelSelectButton", "[ SELECCIONAR NIVEL ]", btnCol.transform, font, PanelDark, NeonGreen, 58f, 30f);
            Button quitBtn = CreateCyberButton("QuitButton", "[ SALIR ]", btnCol.transform, font, new Color(0.18f, 0.02f, 0.04f, 1f), ErrorRed, 58f, 30f);

            TMP_Text footer = CreateLabel("Footer", "CYBER_GIT_TERMINAL // v1.0", inner, font, 22f, new Color(0.35f, 0.75f, 0.35f, 0.8f), TextAlignmentOptions.Center);
            SetRect(footer.rectTransform, new Vector2(0.08f, 0.03f), new Vector2(0.92f, 0.10f), Vector2.zero, Vector2.zero);

            GameObject menuObj = new GameObject("MainMenuController", typeof(MainMenuController));
            MainMenuController controller = menuObj.GetComponent<MainMenuController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("statusText").objectReferenceValue = statusText;
            so.FindProperty("playButton").objectReferenceValue = playBtn;
            so.FindProperty("playButtonLabel").objectReferenceValue = playLabel;
            so.FindProperty("levelSelectButton").objectReferenceValue = levelsBtn;
            so.FindProperty("quitButton").objectReferenceValue = quitBtn;
            so.FindProperty("levelSelectSceneName").stringValue = "LevelSelect";
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildLevelSelectScene(
            TMP_FontAsset font,
            Material crtMaterial,
            PostProcessProfile ppProfile,
            LevelCatalog catalog,
            LevelButtonUI levelBtnPrefab)
        {
            const string scenePath = "Assets/Scenes/LevelSelect.unity";
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Camera cam = CreateCyberpunkCamera(crtMaterial, ppProfile);
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            GameObject canvasGo = CreateCyberCanvas(cam);

            GameObject header = CreatePanelWithBorder("HeaderPanel", canvasGo.transform, BorderGreen, out Transform headerInner);
            SetRect(header.GetComponent<RectTransform>(), new Vector2(0.10f, 0.84f), new Vector2(0.90f, 0.96f), Vector2.zero, Vector2.zero);

            TMP_Text title = CreateLabel("MenuTitle", "MERGE_CONFLICT // SELECCIONAR_RAMA", headerInner, font, 36f, NeonGreen, TextAlignmentOptions.Left);
            SetRect(title.rectTransform, new Vector2(0.02f, 0.45f), new Vector2(0.58f, 0.95f), Vector2.zero, Vector2.zero);

            TMP_Text progressText = CreateLabel("ProgressText", "$ git log --merged\n0/4 ramas fusionadas", headerInner, font, 23f, SoftGreen, TextAlignmentOptions.Left);
            SetRect(progressText.rectTransform, new Vector2(0.02f, 0.05f), new Vector2(0.58f, 0.50f), Vector2.zero, Vector2.zero);

            Button backButton = CreateCyberButton("BackButton", "[ MENU ]", headerInner, font, PanelDark, NeonGreen, 44f);
            SetRect(backButton.GetComponent<RectTransform>(), new Vector2(0.60f, 0.22f), new Vector2(0.76f, 0.78f), Vector2.zero, Vector2.zero);

            Button resetButton = CreateCyberButton("ResetButton", "rm -rf progreso", headerInner, font, new Color(0.18f, 0.02f, 0.04f, 1f), ErrorRed, 44f);
            SetRect(resetButton.GetComponent<RectTransform>(), new Vector2(0.78f, 0.22f), new Vector2(0.98f, 0.78f), Vector2.zero, Vector2.zero);
            TMP_Text resetLabel = resetButton.GetComponentInChildren<TMP_Text>();

            GameObject listPanel = CreatePanelWithBorder("LevelsPanel", canvasGo.transform, BorderGreen, out Transform listInner);
            SetRect(listPanel.GetComponent<RectTransform>(), new Vector2(0.10f, 0.08f), new Vector2(0.90f, 0.81f), Vector2.zero, Vector2.zero);

            CreateScrollArea("LevelsScroll", listInner, new Vector2(18f, 18f), new Vector2(-18f, -18f), false, true, out RectTransform buttonsContainer);
            var vlg = buttonsContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.padding = new RectOffset(6, 6, 6, 6);
            vlg.childControlWidth = true;
            vlg.childForceExpandWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;
            buttonsContainer.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject menuObj = new GameObject("LevelSelectMenu", typeof(LevelSelectMenu));
            LevelSelectMenu menu = menuObj.GetComponent<LevelSelectMenu>();
            SerializedObject menuSo = new SerializedObject(menu);
            menuSo.FindProperty("catalog").objectReferenceValue = catalog;
            menuSo.FindProperty("buttonsContainer").objectReferenceValue = buttonsContainer;
            menuSo.FindProperty("levelButtonPrefab").objectReferenceValue = levelBtnPrefab;
            menuSo.FindProperty("progressText").objectReferenceValue = progressText;
            menuSo.FindProperty("resetButton").objectReferenceValue = resetButton;
            menuSo.FindProperty("resetButtonLabel").objectReferenceValue = resetLabel;
            menuSo.FindProperty("backButton").objectReferenceValue = backButton;
            menuSo.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildGameScene(
            string scenePath,
            TMP_FontAsset font,
            Sprite whiteSprite,
            AudioClip[] keyClips,
            Material crtMaterial,
            PostProcessProfile ppProfile,
            ConflictBlockUI blockPrefab,
            TMP_Text fileHeaderPrefab,
            CommitNodeUI commitNodePrefab,
            Image commitEdgePrefab,
            TMP_Text branchLabelPrefab,
            List<LevelData> levels)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Camera cam = CreateCyberpunkCamera(crtMaterial, ppProfile);

            GameObject gmGo = new GameObject("GameManager", typeof(GameManager));
            GameManager gm = gmGo.GetComponent<GameManager>();
            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("level").objectReferenceValue = levels[0];
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject uiGo = new GameObject("UI", typeof(UIController), typeof(AudioSource), typeof(HintSystem), typeof(GlitchEffect));
            AudioSource audioSource = uiGo.GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            GameObject canvasGo = CreateCyberCanvas(cam);

            // HUD Top Bar
            GameObject hudBar = CreateUIObject("HUD", canvasGo.transform, typeof(Image));
            SetRect(hudBar.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -86f), new Vector2(-20f, -14f));
            hudBar.GetComponent<Image>().color = PanelDark;

            TMP_Text hudTitle = CreateLabel("TitleLabel", "MERGE_CONFLICT // TERMINAL_GIT", hudBar.transform, font, 28f, NeonGreen, TextAlignmentOptions.Left);
            SetRect(hudTitle.rectTransform, new Vector2(0f, 0f), new Vector2(0.44f, 1f), new Vector2(16f, 0f), Vector2.zero);

            TMP_Text integrityLabel = CreateLabel("IntegrityLabel", "INTEGRIDAD DEL REPO 3/3", hudBar.transform, font, 22f, NeonGreen, TextAlignmentOptions.Right);
            SetRect(integrityLabel.rectTransform, new Vector2(0.46f, 0.48f), new Vector2(0.84f, 0.96f), Vector2.zero, Vector2.zero);

            GameObject barBg = CreateUIObject("IntegrityBarBg", hudBar.transform, typeof(Image));
            SetRect(barBg.GetComponent<RectTransform>(), new Vector2(0.46f, 0.14f), new Vector2(0.84f, 0.44f), Vector2.zero, Vector2.zero);
            barBg.GetComponent<Image>().color = new Color(0.16f, 0.03f, 0.04f, 1f);

            GameObject barFillGo = CreateUIObject("IntegrityFill", barBg.transform, typeof(Image));
            StretchFull(barFillGo.GetComponent<RectTransform>(), 2f, 2f);
            Image integrityFill = barFillGo.GetComponent<Image>();
            integrityFill.sprite = whiteSprite;
            integrityFill.type = Image.Type.Filled;
            integrityFill.fillMethod = Image.FillMethod.Horizontal;
            integrityFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            integrityFill.fillAmount = 1f;
            integrityFill.color = NeonGreen;

            Button backBtn = CreateCyberButton("BackButton", "[ VOLVER ]", hudBar.transform, font, PanelDark, NeonGreen, 44f, 22f);
            SetRect(backBtn.GetComponent<RectTransform>(), new Vector2(0.855f, 0.16f), new Vector2(0.988f, 0.84f), Vector2.zero, Vector2.zero);

            // Left Terminal Panel
            GameObject terminalPanel = CreatePanelWithBorder("TerminalPanel", canvasGo.transform, BorderGreen, out Transform terminalInner);
            SetRect(terminalPanel.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0.38f, 1f), new Vector2(20f, 20f), new Vector2(-8f, -100f));

            TMP_Text termHeader = CreateLabel("TerminalHeader", "// TERMINAL_GIT", terminalInner, font, 24f, NeonGreen, TextAlignmentOptions.Left);
            SetRect(termHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -42f), new Vector2(-14f, -8f));

            ScrollRect terminalScroll = CreateScrollArea("TerminalScroll", terminalInner, new Vector2(12f, 12f), new Vector2(-12f, -48f), false, true, out RectTransform termContent);
            GameObject termTextGo = CreateUIObject("TerminalText", termContent, typeof(TextMeshProUGUI), typeof(ContentSizeFitter));
            var termTextRt = termTextGo.GetComponent<RectTransform>();
            termTextRt.anchorMin = new Vector2(0f, 1f);
            termTextRt.anchorMax = new Vector2(1f, 1f);
            termTextRt.pivot = new Vector2(0.5f, 1f);
            termTextRt.offsetMin = Vector2.zero;
            termTextRt.offsetMax = Vector2.zero;
            termTextGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var terminalText = termTextGo.GetComponent<TextMeshProUGUI>();
            if (font != null) terminalText.font = font;
            terminalText.fontSize = 22f;
            terminalText.color = NeonGreen;
            terminalText.richText = true;
            terminalText.overflowMode = TextOverflowModes.Overflow;
            terminalText.enableWordWrapping = true;
            terminalText.text = "";

            // Right Column (VerticalLayoutGroup: CommitGraphPanel auto-hides on levels 1-2 so BoardPanel expands to 100%)
            GameObject rightCol = CreateUIObject("RightColumn", canvasGo.transform, typeof(VerticalLayoutGroup));
            SetRect(rightCol.GetComponent<RectTransform>(), new Vector2(0.38f, 0f), new Vector2(1f, 1f), new Vector2(8f, 20f), new Vector2(-20f, -100f));
            var rightVlg = rightCol.GetComponent<VerticalLayoutGroup>();
            rightVlg.spacing = 12f;
            rightVlg.childControlWidth = true;
            rightVlg.childForceExpandWidth = true;
            rightVlg.childControlHeight = true;
            rightVlg.childForceExpandHeight = true;

            // Commit Graph Panel (hidden automatically when graph has no content)
            GameObject graphPanel = CreatePanelWithBorder("CommitGraphPanel", rightCol.transform, BorderGreen, out Transform graphInner);
            var graphLe = graphPanel.AddComponent<LayoutElement>();
            graphLe.minHeight = 320f;
            graphLe.flexibleHeight = 0.45f;

            TMP_Text graphTitle = CreateLabel("GraphTitle", "$ git cherry-pick", graphInner, font, 22f, NeonGreen, TextAlignmentOptions.Left);
            SetRect(graphTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -40f), new Vector2(-14f, -6f));

            CreateScrollArea("GraphScroll", graphInner, new Vector2(10f, 10f), new Vector2(-10f, -44f), true, true, out RectTransform graphContent);
            GameObject edgesRootGo = CreateUIObject("edgesRoot", graphContent);
            GameObject nodesRootGo = CreateUIObject("nodesRoot", graphContent);

            // Board Panel (Conflict Blocks)
            GameObject boardPanel = CreatePanelWithBorder("BoardPanel", rightCol.transform, BorderGreen, out Transform boardInner);
            var boardLe = boardPanel.AddComponent<LayoutElement>();
            boardLe.flexibleHeight = 0.55f;

            TMP_Text boardHeader = CreateLabel("BoardHeader", "// BLOQUES_DE_CONFLICTO", boardInner, font, 24f, NeonGreen, TextAlignmentOptions.Left);
            SetRect(boardHeader.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -42f), new Vector2(-14f, -8f));

            CreateScrollArea("BlocksScroll", boardInner, new Vector2(12f, 12f), new Vector2(-12f, -48f), false, true, out RectTransform blocksContainer);
            var blocksVlg = blocksContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            blocksVlg.spacing = 12f;
            blocksVlg.padding = new RectOffset(4, 4, 4, 4);
            blocksVlg.childControlWidth = true;
            blocksVlg.childForceExpandWidth = true;
            blocksVlg.childControlHeight = true;
            blocksVlg.childForceExpandHeight = false;
            blocksContainer.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Victory Panel & Defeat Panel
            GameObject victoryPanel = CreateEndModal(
                "VictoryPanel", canvasGo.transform, font, NeonGreen,
                "MERGE CONFIRMADO // EXITO",
                "Todos los conflictos resueltos. Rama integrada limpiamente.",
                includeNextButton: true);
            victoryPanel.SetActive(false);

            GameObject defeatPanel = CreateEndModal(
                "DefeatPanel", canvasGo.transform, font, ErrorRed,
                "FATAL: REPOSITORIO CORRUPTO",
                "La integridad del repositorio llego a 0 o se agoto el tiempo.",
                includeNextButton: false);
            defeatPanel.SetActive(false);

            // Wire CommitGraphView on dedicated object
            GameObject graphViewObj = new GameObject("CommitGraphView", typeof(CommitGraphView));
            CommitGraphView graphView = graphViewObj.GetComponent<CommitGraphView>();
            SerializedObject gvSo = new SerializedObject(graphView);
            gvSo.FindProperty("panelRoot").objectReferenceValue = graphPanel;
            gvSo.FindProperty("content").objectReferenceValue = graphContent;
            gvSo.FindProperty("edgesRoot").objectReferenceValue = edgesRootGo.GetComponent<RectTransform>();
            gvSo.FindProperty("nodesRoot").objectReferenceValue = nodesRootGo.GetComponent<RectTransform>();
            gvSo.FindProperty("titleText").objectReferenceValue = graphTitle;
            gvSo.FindProperty("nodePrefab").objectReferenceValue = commitNodePrefab;
            gvSo.FindProperty("edgePrefab").objectReferenceValue = commitEdgePrefab;
            gvSo.FindProperty("branchLabelPrefab").objectReferenceValue = branchLabelPrefab;
            gvSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire UIController
            UIController uiController = uiGo.GetComponent<UIController>();
            SerializedObject uiSo = new SerializedObject(uiController);
            uiSo.FindProperty("terminalText").objectReferenceValue = terminalText;
            uiSo.FindProperty("terminalScroll").objectReferenceValue = terminalScroll;
            uiSo.FindProperty("charsPerSecond").floatValue = 60f;
            uiSo.FindProperty("lineDelay").floatValue = 0.08f;
            uiSo.FindProperty("cursorBlinkRate").floatValue = 0.5f;
            uiSo.FindProperty("keySound").objectReferenceValue = audioSource;

            SerializedProperty clipsProp = uiSo.FindProperty("keyClips");
            clipsProp.arraySize = keyClips.Length;
            for (int i = 0; i < keyClips.Length; i++)
                clipsProp.GetArrayElementAtIndex(i).objectReferenceValue = keyClips[i];

            uiSo.FindProperty("blocksContainer").objectReferenceValue = blocksContainer;
            uiSo.FindProperty("blockPrefab").objectReferenceValue = blockPrefab;
            uiSo.FindProperty("fileHeaderPrefab").objectReferenceValue = fileHeaderPrefab;

            uiSo.FindProperty("integrityFill").objectReferenceValue = integrityFill;
            uiSo.FindProperty("integrityLabel").objectReferenceValue = integrityLabel;
            uiSo.FindProperty("backButton").objectReferenceValue = backBtn;
            uiSo.FindProperty("victoryPanel").objectReferenceValue = victoryPanel;
            uiSo.FindProperty("defeatPanel").objectReferenceValue = defeatPanel;

            uiSo.FindProperty("neon").stringValue = "#39FF14";
            uiSo.FindProperty("error").stringValue = "#FF1A33";
            uiSo.FindProperty("dim").stringValue = "#1F9A0A";
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            // ── HintPanel ───────────────────────────────────────────────────────
            // Panel flotante en el borde inferior derecho que muestra la pista activa
            GameObject hintPanel = CreateUIObject("HintPanel", canvasGo.transform, typeof(Image));
            SetRect(hintPanel.GetComponent<RectTransform>(),
                new Vector2(0.38f, 0f), new Vector2(0.98f, 0f),
                new Vector2(0f, 14f), new Vector2(0f, 120f));
            hintPanel.GetComponent<Image>().color = new Color(0.07f, 0.06f, 0.00f, 0.95f);
            hintPanel.SetActive(false);

            // Texto de pista
            TMP_Text hintTxt = CreateLabel("HintText", "// hint text here",
                hintPanel.transform, font, 20f,
                new Color(1f, 0.85f, 0f, 1f), TextAlignmentOptions.TopLeft);
            StretchFull(hintTxt.rectTransform, 10f, 36f);
            hintTxt.margin = new Vector4(10f, 6f, 90f, 6f);
            hintTxt.enableWordWrapping = true;

            // Botón de cerrar
            Button hintClose = CreateCyberButton("CloseHintBtn", "[ X ]", hintPanel.transform, font,
                new Color(0.15f, 0.00f, 0.00f, 1f), ErrorRed, 24f);
            SetRect(hintClose.GetComponent<RectTransform>(),
                new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(-80f, 4f), new Vector2(-4f, -4f));

            // Wire HintSystem
            HintSystem hs = uiGo.GetComponent<HintSystem>();
            SerializedObject hsSo = new SerializedObject(hs);
            hsSo.FindProperty("hintCostIntegrity").intValue = 1;
            hsSo.FindProperty("hintPanel").objectReferenceValue = hintPanel;
            hsSo.FindProperty("hintText").objectReferenceValue = hintTxt;
            hsSo.FindProperty("closeButton").objectReferenceValue = hintClose;
            hsSo.FindProperty("autoCloseSeconds").floatValue = 0f;
            hsSo.ApplyModifiedPropertiesWithoutUndo();

            // ── FlashOverlay (para GlitchEffect) ───────────────────────────────
            GameObject flashGo = CreateUIObject("FlashOverlay", canvasGo.transform, typeof(Image));
            StretchFull(flashGo.GetComponent<RectTransform>(), 0f, 0f);
            flashGo.GetComponent<Image>().color = Color.clear;
            flashGo.GetComponent<Image>().raycastTarget = false;
            flashGo.SetActive(false);

            // Wire GlitchEffect
            GlitchEffect glitch = uiGo.GetComponent<GlitchEffect>();
            SerializedObject glitchSo = new SerializedObject(glitch);
            glitchSo.FindProperty("flashOverlay").objectReferenceValue = flashGo.GetComponent<Image>();
            glitchSo.FindProperty("shakeCameraOnDefeat").boolValue = true;
            glitchSo.FindProperty("shakeDuration").floatValue = 0.6f;
            glitchSo.FindProperty("shakeMagnitude").floatValue = 0.18f;
            glitchSo.FindProperty("flashDuration").floatValue = 0.4f;
            glitchSo.FindProperty("volume").floatValue = 0.85f;
            glitchSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static GameObject CreateEndModal(
            string name,
            Transform parent,
            TMP_FontAsset font,
            Color accent,
            string title,
            string subtitle,
            bool includeNextButton)
        {
            GameObject overlay = CreateUIObject(name, parent, typeof(Image), typeof(EndPanelButtons));
            StretchFull(overlay.GetComponent<RectTransform>(), 0f, 0f);
            overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.84f);

            GameObject modal = CreatePanelWithBorder("Box", overlay.transform, accent, out Transform inner);
            SetRect(modal.GetComponent<RectTransform>(), new Vector2(0.26f, 0.32f), new Vector2(0.74f, 0.68f), Vector2.zero, Vector2.zero);

            TMP_Text t = CreateLabel("Title", title, inner, font, 38f, accent, TextAlignmentOptions.Center);
            SetRect(t.rectTransform, new Vector2(0.06f, 0.58f), new Vector2(0.94f, 0.92f), Vector2.zero, Vector2.zero);

            TMP_Text sub = CreateLabel("Subtitle", subtitle, inner, font, 23f, new Color(0.85f, 1f, 0.85f, 1f), TextAlignmentOptions.Center);
            SetRect(sub.rectTransform, new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.56f), Vector2.zero, Vector2.zero);

            GameObject btnRow = CreateUIObject("ButtonsRow", inner, typeof(HorizontalLayoutGroup));
            SetRect(btnRow.GetComponent<RectTransform>(), new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.25f), Vector2.zero, Vector2.zero);
            var hlg = btnRow.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;
            hlg.childControlHeight = true;

            Button nextBtn = includeNextButton
                ? CreateCyberButton("NextButton", "[ SIGUIENTE NIVEL ]", btnRow.transform, font, DimGreen, NeonGreen, 44f)
                : null;
            Button retryBtn = CreateCyberButton("RetryButton", "[ REINTENTAR ]", btnRow.transform, font, new Color(0.14f, 0.04f, 0.04f, 1f), accent, 44f);
            Button menuBtn = CreateCyberButton("MenuButton", "[ ELEGIR NIVEL ]", btnRow.transform, font, PanelDark, NeonGreen, 44f);

            EndPanelButtons endBtns = overlay.GetComponent<EndPanelButtons>();
            SerializedObject so = new SerializedObject(endBtns);
            so.FindProperty("nextButton").objectReferenceValue = nextBtn;
            so.FindProperty("retryButton").objectReferenceValue = retryBtn;
            so.FindProperty("menuButton").objectReferenceValue = menuBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            return overlay;
        }

        private static GameObject CreatePanelWithBorder(string name, Transform parent, Color borderColor, out Transform innerTransform)
        {
            GameObject borderGo = CreateUIObject(name, parent, typeof(Image));
            borderGo.GetComponent<Image>().color = borderColor;

            GameObject innerGo = CreateUIObject("Inner", borderGo.transform, typeof(Image));
            StretchFull(innerGo.GetComponent<RectTransform>(), 2f, 2f);
            innerGo.GetComponent<Image>().color = PanelDark;

            innerTransform = innerGo.transform;
            return borderGo;
        }

        private static ScrollRect CreateScrollArea(string name, Transform parent, Vector2 offsetMin, Vector2 offsetMax, bool horizontal, bool vertical, out RectTransform content)
        {
            GameObject scrollGo = CreateUIObject(name, parent, typeof(ScrollRect));
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = offsetMin;
            scrollRt.offsetMax = offsetMax;

            GameObject viewport = CreateUIObject("Viewport", scrollGo.transform, typeof(Image), typeof(Mask));
            StretchFull(viewport.GetComponent<RectTransform>(), 0f, 0f);
            viewport.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            GameObject contentGo = CreateUIObject("Content", viewport.transform);
            content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.viewport = viewport.GetComponent<RectTransform>();
            sr.content = content;
            sr.horizontal = horizontal;
            sr.vertical = vertical;
            sr.scrollSensitivity = 28f;
            sr.movementType = ScrollRect.MovementType.Clamped;
            return sr;
        }

        private static Button CreateCyberButton(string name, string text, Transform parent, TMP_FontAsset font, Color bgColor, Color txtColor, float height, float fontSize = 20f)
        {
            GameObject btnGo = CreateUIObject(name, parent, typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.GetComponent<Image>().color = bgColor;
            var le = btnGo.GetComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            GameObject labelGo = CreateUIObject("Text", btnGo.transform, typeof(TextMeshProUGUI));
            StretchFull(labelGo.GetComponent<RectTransform>(), 6f, 2f);
            var tmp = labelGo.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = txtColor;
            tmp.text = text;

            return btnGo.GetComponent<Button>();
        }

        private static TMP_Text CreateLabel(string name, string text, Transform parent, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
        {
            GameObject go = CreateUIObject(name, parent, typeof(TextMeshProUGUI));
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.text = text;
            return tmp;
        }

        private static GameObject CreateUIObject(string name, Transform parent, params System.Type[] components)
        {
            var allTypes = new List<System.Type> { typeof(RectTransform) };
            foreach (var t in components)
            {
                if (t != typeof(RectTransform)) allTypes.Add(t);
            }
            GameObject go = new GameObject(name, allTypes.ToArray());
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }
    }
}
