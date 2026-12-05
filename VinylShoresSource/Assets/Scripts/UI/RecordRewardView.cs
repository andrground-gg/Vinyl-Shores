using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace VinylShores.UI
{
    /// <summary>A temporary celebration on the exploration canvas, anchored to the player's sprite.</summary>
    internal sealed class RecordRewardView
    {
        private const float RiseDuration = .67f;
        private const float HoldDuration = 1.26f;
        private const float ShrinkDuration = .52f;
        private const float Duration = RiseDuration + HoldDuration + ShrinkDuration;
        private const int InnerSparkles = 5;
        private static readonly Color Gold = new Color(1f, .83f, .33f);
        private static readonly Color Cream = new Color(1f, .98f, .82f);
        private static readonly Color Mint = new Color(.65f, 1f, .83f);
        private static readonly string[] SparklePattern =
        {
            "....x....",
            "...xox...",
            "...xox...",
            ".xxoooxx.",
            "xooooooox",
            ".xxoooxx.",
            "...xox...",
            "...xox...",
            "....x...."
        };
        private readonly RectTransform canvas;
        private readonly Transform player;
        private readonly SpriteRenderer playerArt;
        private readonly Camera camera;
        private readonly RectTransform root;
        private readonly Image record;
        private readonly Image glow;
        private readonly Image[] sparkles = new Image[12];
        private readonly Sprite glowSprite;
        private readonly Sprite sparkleSprite;
        private RecordRewardDance dance;

        public RecordRewardView(RectTransform canvas, Transform player, Camera camera, Sprite artwork, Sprite jump, Sprite lift)
        {
            this.canvas = canvas;
            this.player = player;
            this.camera = camera;
            playerArt = player.GetComponentInChildren<SpriteRenderer>();
            dance = RecordRewardDance.TryCreate(player, playerArt, jump, lift);

            var container = new GameObject("Record Reward", typeof(RectTransform));
            root = (RectTransform)container.transform;
            root.SetParent(canvas, false);
            root.sizeDelta = Vector2.zero;
            root.localScale = Vector3.zero;

            glowSprite = CreateGlowSprite();
            sparkleSprite = CreateSparkleSprite();
            glow = AddImage("Glow", 184);
            glow.sprite = glowSprite;
            record = AddImage("Record", 80);
            record.sprite = artwork;
            record.preserveAspect = true;
            for (int i = 0; i < sparkles.Length; i++)
            {
                var sparkle = AddImage("Sparkle", i < InnerSparkles ? 29 - i % 3 * 3 : 21 - i % 3 * 3);
                sparkle.sprite = sparkleSprite;
                sparkles[i] = sparkle;
            }
        }

        public IEnumerator Play()
        {
            for (float time = 0; time < Duration && root != null && root.gameObject.activeInHierarchy &&
                player != null && camera != null; time += Time.deltaTime)
            {
                float rise = Mathf.SmoothStep(0, 1, time / RiseDuration);
                float shrink = Mathf.SmoothStep(1, 0, (time - RiseDuration - HoldDuration) / ShrinkDuration);
                float lift = 24f + 56f * rise;
                if (!TryPosition(lift + 4f * rise * Mathf.Sin(time * 6f))) yield break;
                if (dance != null && (time >= RiseDuration + HoldDuration || !dance.Pose(time))) CloseDance();

                root.localScale = Vector3.one * Mathf.Lerp(.35f, 1f, rise) * shrink;
                record.color = Alpha(Color.white, Mathf.Clamp01(time / .18f) * shrink);
                glow.color = Alpha(Gold, rise * shrink * (.78f + .2f * Mathf.Sin(time * 10f)));
                DrawSparkles(time, rise, shrink);
                yield return null;
            }
        }

        private void DrawSparkles(float time, float rise, float shrink)
        {
            for (int i = 0; i < sparkles.Length; i++)
            {
                bool inner = i < InnerSparkles;
                int index = inner ? i : i - InnerSparkles;
                int ringSize = inner ? InnerSparkles : sparkles.Length - InnerSparkles;
                float angle = (index + (inner ? .4f : .65f)) * Mathf.PI * 2f / ringSize + time * (inner ? .48f : -.31f);
                float flash = .5f + .5f * Mathf.Sin(time * 11f + i * 1.7f);
                float radius = Mathf.Lerp(inner ? 24f : 30f, inner ? 59f : 87f, rise) + 6f * flash;
                Image sparkle = sparkles[i];
                sparkle.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                sparkle.rectTransform.localScale = Vector3.one * Mathf.Lerp(.62f, 1.22f, flash);
                Color tint = i % 4 == 0 ? Mint : i % 2 == 0 ? Cream : Gold;
                float appear = Mathf.Clamp01((time - i % 4 * .055f) / .32f);
                sparkle.color = Alpha(tint, appear * shrink * Mathf.Lerp(.57f, 1f, flash));
            }
        }

        public void Close()
        {
            CloseDance();
            if (root != null)
            {
                root.gameObject.SetActive(false);
                Object.Destroy(root.gameObject);
            }
            DestroySprite(glowSprite);
            DestroySprite(sparkleSprite);
        }

        private void CloseDance()
        {
            dance?.Close();
            dance = null;
        }

        private static void DestroySprite(Sprite sprite)
        {
            if (sprite == null) return;
            Object.Destroy(sprite.texture);
            Object.Destroy(sprite);
        }

        private bool TryPosition(float lift)
        {
            Bounds bounds = playerArt != null ? playerArt.bounds : new Bounds(player.position, Vector3.up);
            Vector3 head = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            Vector3 screenPoint = camera.WorldToScreenPoint(head);
            if (screenPoint.z <= 0 ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screenPoint, null, out Vector2 position))
                return false;

            Rect edges = canvas.rect;
            const float margin = 106f;
            root.localPosition = new Vector2(Mathf.Clamp(position.x, edges.xMin + margin, edges.xMax - margin),
                Mathf.Clamp(position.y + lift, edges.yMin + margin, edges.yMax - margin));
            return true;
        }

        private Image AddImage(string name, float size)
        {
            var part = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            var rect = (RectTransform)part.transform;
            rect.SetParent(root, false);
            rect.sizeDelta = Vector2.one * size;
            var image = part.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private static Sprite CreateSparkleSprite()
        {
            int size = SparklePattern.Length;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Record Reward Sparkle",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = SparklePattern[y][x] switch
                    {
                        'x' => new Color32(38, 28, 36, 255),
                        'o' => new Color32(255, 255, 255, 255),
                        _ => new Color32(0, 0, 0, 0)
                    };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
        }

        private static Sprite CreateGlowSprite()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Record Reward Glow",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 offset = new Vector2(x + .5f, y + .5f) / (size * .5f) - Vector2.one;
                    byte opacity = (byte)Mathf.RoundToInt(255f * Mathf.Pow(Mathf.Clamp01(1f - offset.magnitude), 1.25f));
                    pixels[y * size + x] = new Color32(255, 255, 255, opacity);
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
        }

        private static Color Alpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
