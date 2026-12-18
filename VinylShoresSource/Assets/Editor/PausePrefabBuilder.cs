using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VinylShores.Rhythm;
using VinylShores.UI;

namespace VinylShores.EditorTools
{
    public static class PausePrefabBuilder
    {
        public const string CanvasPrefabPath = "Assets/Resources/" + ExplorationPauseMenu.PrefabResourcePath + ".prefab";
        private const string FontPath = "Assets/Art/Rhythm/Fonts/Jersey10 SDF.asset";

        private static readonly Color32 Ink = new Color32(7, 17, 29, 255);
        private static readonly Color32 Navy = new Color32(21, 47, 65, 255);
        private static readonly Color32 Header = new Color32(29, 61, 80, 255);
        private static readonly Color32 Cream = new Color32(255, 227, 166, 255);
        private static readonly Color32 Mint = new Color32(110, 255, 194, 255);

        [MenuItem("Tools/Vinyl Shores/Build Pause Prefab")]
        public static void BuildPausePrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play mode before building the pause prefab.");
                return;
            }

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null)
            {
                Debug.LogError("The Jersey10 rhythm UI font is missing at " + FontPath);
                return;
            }

            DialogueArtLibrary.EnsureFolder("Assets/Resources");
            DialogueArtLibrary.EnsureFolder("Assets/Resources/UI");
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath) != null;
            GameObject root = exists ? PrefabUtility.LoadPrefabContents(CanvasPrefabPath)
                : new GameObject("PauseCanvas", typeof(RectTransform), typeof(Canvas),
                    typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(ExplorationPauseMenu));
            try
            {
                ConfigureCanvas(root);
                var panel = FindOrCreate(root.transform, "PausePanel");
                panel.anchorMin = Vector2.zero;
                panel.anchorMax = Vector2.one;
                panel.offsetMin = Vector2.zero;
                panel.offsetMax = Vector2.zero;
                var shade = panel.GetComponent<UnityEngine.UI.Image>() ?? panel.gameObject.AddComponent<UnityEngine.UI.Image>();
                shade.color = new Color32(7, 17, 29, 155);
                shade.raycastTarget = true;

                var box = FindOrCreate(panel, "PauseBox");
                Place(box, Vector2.zero, new Vector2(554, 306));
                StyleFrame(box, Navy);

                var header = FindOrCreate(box, "HeaderFrame");
                Place(header, new Vector2(0, 100), new Vector2(498, 62));
                StyleFrame(header, Header);
                header.SetAsFirstSibling();

                var title = StyleText(box, "PauseTitle", "Paused", font, 54, Mint);
                Place(title, new Vector2(0, 101), new Vector2(460, 58));

                var hint = StyleText(box, "ControlsHint", "WASD / Arrows   Move\nE   Interact\nEsc   Pause / Resume",
                    font, 26, Cream);
                Place(hint, new Vector2(0, 8), new Vector2(470, 103));

                var buttonRect = FindOrCreate(box, "ResumeButton");
                Place(buttonRect, new Vector2(0, -91), new Vector2(330, 56));
                var buttonImage = StyleFrame(buttonRect, Mint);
                buttonImage.raycastTarget = true;
                var resume = buttonRect.GetComponent<UnityEngine.UI.Button>() ??
                    buttonRect.gameObject.AddComponent<UnityEngine.UI.Button>();
                resume.targetGraphic = buttonImage;
                var colors = ColorBlock.defaultColorBlock;
                colors.highlightedColor = new Color32(221, 255, 234, 255);
                colors.selectedColor = colors.highlightedColor;
                colors.pressedColor = new Color32(160, 221, 183, 255);
                resume.colors = colors;

                var label = StyleText(buttonRect, "Label", "Resume", font, 36, Ink);
                Place(label, Vector2.zero, new Vector2(306, 50));

                var menu = new SerializedObject(root.GetComponent<ExplorationPauseMenu>());
                menu.FindProperty("panel").objectReferenceValue = panel.gameObject;
                menu.FindProperty("resumeButton").objectReferenceValue = resume;
                menu.ApplyModifiedPropertiesWithoutUndo();
                panel.gameObject.SetActive(false);

                PrefabUtility.SaveAsPrefabAsset(root, CanvasPrefabPath);
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Pause prefab saved at " + CanvasPrefabPath + ".");
        }

        private static void ConfigureCanvas(GameObject root)
        {
            root.layer = DialogueArtLibrary.UiLayer;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;
        }

        private static RectTransform FindOrCreate(Transform parent, string name)
        {
            if (parent.Find(name) is RectTransform existing) return existing;
            var child = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            child.transform.SetParent(parent, false);
            return (RectTransform)child.transform;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static RhythmPixelImage StyleFrame(RectTransform rect, Color32 fill)
        {
            var image = rect.GetComponent<RhythmPixelImage>();
            if (image == null)
            {
                var oldImage = rect.GetComponent<UnityEngine.UI.Image>();
                if (oldImage != null) Object.DestroyImmediate(oldImage);
                image = rect.gameObject.AddComponent<RhythmPixelImage>();
            }

            image.Shape = RhythmPixelImage.PixelShape.Frame;
            image.color = Cream;
            image.Fill = fill;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform StyleText(Transform parent, string name, string content, TMP_FontAsset font,
            float fontSize, Color32 color)
        {
            var rect = FindOrCreate(parent, name);
            var text = rect.GetComponent<TextMeshProUGUI>();
            if (text == null)
            {
                var oldText = rect.GetComponent<UnityEngine.UI.Text>();
                if (oldText != null) Object.DestroyImmediate(oldText);
                text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            }

            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return rect;
        }
    }
}
