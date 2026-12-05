using UnityEngine;
using UnityEngine.UI;

namespace VinylShores.Dialogue
{
    public enum DialogueLocation { Beach, Forest, Mountains }

    /// <summary>Draws the pixel borders for the dialogue and its controls.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DialogueFrameGraphic : MaskableGraphic
    {
        [SerializeField] private DialogueLocation location;
        [SerializeField] private bool nameplate;
        [SerializeField] private bool interactionPrompt;
        [SerializeField] private bool materialBorder;
        public DialogueLocation Location { get => location; set { location = value; SetVerticesDirty(); } }
        public bool Nameplate { get => nameplate; set { nameplate = value; SetVerticesDirty(); } }
        private static Color Hex(uint rgb) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
        private static readonly Color Ink = Hex(0x0B202A);
        private static readonly Color Navy = Hex(0x173243);
        private static readonly Color Cream = Hex(0xFFE6AC);
        // The 38 × 38 faces are drawn at 114 × 114 in the dialogue canvas.
        private const int Pixel = 3;
        private static readonly Color StoneOutline = Hex(0x34312B);
        private static readonly int[] SandHeights = { 0, 0, 0, 0, 3, 3, 3, 3, 3, 3, 0, 0, 0, 0, 3, 3, 3 };
        private static readonly int[] BlockLengths = { 39, 27, 45, 33, 36, 30, 42 };
        private static readonly Color[] Stones = { Hex(0x8D8472), Hex(0xA29A85), Hex(0x77766A), Hex(0x918E7F) };
        private static readonly string[] SandCorner =
        {
            "....dddddd",
            "..ddlLllll",
            ".dlLRRrRRR",
            ".dlRRsssss",
            "dlRRs.....",
            "dlRrs.....",
            "dlRs......",
            "dlRs......",
            "dlRs......",
            "dlRs......"
        };
        private static readonly string[] Vine =
        {
            "...lll.....LLL......",
            "..llls..LLLLs...LLL.",
            ".ss.sss.ssss.s.ssss.",
            ".s.LLL...LL...lll...",
            "s.LLLL..LL..........",
            "s.LL................",
            "ss..................",
            ".s.ll...............",
            ".s.lll..............",
            "s.LL................",
            "s.LLL...............",
            "..LL................"
        };

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = GetPixelAdjustedRect();
            if (r.width < 24 || r.height < 24) return;
            bool stone = location == DialogueLocation.Mountains;
            bool forest = location == DialogueLocation.Forest;
            Color dark = Hex(stone ? 0x423D36u : forest ? 0x4A2C22u : 0x855937u);
            Color rail = Hex(stone ? 0x8B8477u : forest ? 0x99572Fu : 0xDEA966u);
            Color light = Hex(stone ? 0xBBB2A1u : forest ? 0xCB9255u : 0xF5D393u);
            if (interactionPrompt)
            {
                Color face = stone ? Hex(0xE2DFE9) : forest ? Hex(0xDBE3AB) : Cream;
                DrawPrompt(mesh, r, rail, face);
                return;
            }

            // Round the far edges so the last tile also ends on the portrait's grid.
            r.width = Mathf.Floor(r.width / Pixel) * Pixel;
            r.height = Mathf.Floor(r.height / Pixel) * Pixel;
            if (materialBorder)
            {
                DrawMaterialBorder(mesh, r, dark, rail, light);
                return;
            }

            Step(mesh, r, Ink, 6);
            Step(mesh, Inset(r, Pixel), dark, 6);
            if (nameplate)
            {
                Step(mesh, Inset(r, 6), Cream, Pixel);
                return;
            }
            Step(mesh, Inset(r, 6), light, Pixel);
            Step(mesh, Inset(r, 9), rail, Pixel);
            Step(mesh, Inset(r, 12), dark, Pixel);
            Step(mesh, Inset(r, 15), Navy, Pixel);
        }

        private void DrawMaterialBorder(VertexHelper mesh, Rect r, Color dark, Color rail, Color light)
        {
            Step(mesh, Inset(r, Pixel), Navy, 6);
            for (int side = 0; side < 4; side++)
            {
                var edge = new Edge(r, side);
                switch (location)
                {
                    case DialogueLocation.Forest: DrawWood(mesh, edge, dark, rail, light); break;
                    case DialogueLocation.Mountains: DrawStone(mesh, edge, dark, light); break;
                    default: DrawSand(mesh, edge, dark, rail, light); break;
                }
            }

            for (int corner = 0; corner < 4; corner++)
            {
                bool right = (corner & 1) != 0;
                bool top = corner < 2;
                switch (location)
                {
                    case DialogueLocation.Beach: DrawSandCorner(mesh, r, right, top, dark, rail, light); break;
                    case DialogueLocation.Forest: DrawWoodCorner(mesh, r, right, top, dark, rail, light); break;
                    case DialogueLocation.Mountains: DrawStoneCorner(mesh, r, right, top, light); break;
                }
            }
        }

        private void DrawSand(VertexHelper mesh, Edge edge, Color dark, Color rail, Color light)
        {
            int previousCrest = 0;
            for (int i = 0, x = 24; x < edge.Length - 24; i++, x += 6)
            {
                float width = Mathf.Min(6, edge.Length - 24 - x);
                bool atCorner = x < 36 || x + width > edge.Length - 36;
                int crest = atCorner ? 0 : SandHeights[(i + i / SandHeights.Length + edge.Side * 4) % SandHeights.Length];
                int inside = edge.Side == 0 || atCorner ? 12 : 15;
                Quad(mesh, edge.Place(x, crest, width, inside - crest), dark);
                Quad(mesh, edge.Place(x, crest + Pixel, width, inside - crest - 2 * Pixel), rail);
                Quad(mesh, edge.Place(x, crest + Pixel, width, Pixel), light);
                if (i % 5 == 1) Quad(mesh, edge.Place(x, inside - 2 * Pixel, Pixel, Pixel), light);
                if (i % 9 == 4 && width >= 2 * Pixel)
                    Quad(mesh, edge.Place(x + Pixel, inside - 2 * Pixel, Pixel, Pixel), Hex(0xB27B46));
                if (crest != previousCrest)
                    Quad(mesh, edge.Place(x, Mathf.Min(crest, previousCrest), Pixel, 2 * Pixel), dark);
                previousCrest = crest;
            }
        }

        private void DrawSandCorner(VertexHelper mesh, Rect r, bool right, bool top, Color dark, Color rail, Color light)
        {
            for (int y = 0; y < SandCorner.Length; y++)
            {
                for (int x = 0; x < SandCorner[y].Length; x++)
                {
                    char pixel = SandCorner[y][x];
                    if (pixel == '.') continue;
                    Color shade = pixel switch
                    {
                        'd' or 's' => dark,
                        'l' => light,
                        'L' => Hex(0xFFE0A1),
                        'r' => Hex(0xB27B46),
                        _ => rail
                    };
                    Quad(mesh, Corner(r, right, top, x * Pixel, y * Pixel, Pixel, Pixel), shade);
                }
            }
        }

        private void DrawWood(VertexHelper mesh, Edge edge, Color dark, Color rail, Color light)
        {
            const int start = 18;
            float length = edge.Length - start * 2;
            int depth = edge.Side == 0 ? 12 : 18;
            Color bevel = Hex(0x6B3B27);
            Color grain = Hex(0x7B452B);
            Quad(mesh, edge.Place(start, -6, length, depth + 6), Ink);
            Quad(mesh, edge.Place(start, -Pixel, length, depth), bevel);
            Quad(mesh, edge.Place(start, -Pixel, length, Pixel), edge.OuterFaceLit ? light : dark);
            Quad(mesh, edge.Place(start, 0, length, depth - 6), rail);
            Quad(mesh, edge.Place(start, depth - 6, length, Pixel), edge.OuterFaceLit ? grain : light);

            for (int i = edge.Side, x = 33; x < edge.Length - 45; i++, x += 42 + i % 4 * 12)
            {
                float width = Mathf.Min(24 + i % 4 * 6, edge.Length - x - 30);
                int row = edge.Side == 0 ? 0 : i % 2 * Pixel;
                Quad(mesh, edge.Place(x, row, width - 9, Pixel), grain);
                Quad(mesh, edge.Place(x + width - 12, row + Pixel, 12, Pixel), grain);
                Quad(mesh, edge.Place(x + 6, row + 6, width - 12, Pixel), edge.Side == 0 ? bevel : light);
                if (i % 5 != 2) continue;

                Step(mesh, edge.Place(x + 3, -Pixel, 21, 12), grain, Pixel);
                Step(mesh, edge.Place(x + 6, 0, 15, 6), light, Pixel);
                Quad(mesh, edge.Place(x + 12, 0, Pixel, Pixel), dark);
            }
        }

        private void DrawWoodCorner(VertexHelper mesh, Rect r, bool right, bool top, Color dark, Color rail, Color light)
        {
            Step(mesh, Corner(r, right, top, -6, -6, 27, 27), Ink, 6);
            Step(mesh, Corner(r, right, top, -Pixel, -Pixel, 21, 21), dark, 6);
            Step(mesh, Corner(r, right, top, 0, 0, 15, 15), rail, Pixel);
            Quad(mesh, Corner(r, right, top, Pixel, 0, 9, Pixel), light);
            Quad(mesh, Corner(r, right, top, 6, 6, 6, 6), dark);
            Quad(mesh, Corner(r, right, top, 6, 6, Pixel, Pixel), light);
            if (!top) return;

            for (int y = 0; y < Vine.Length; y++)
            {
                for (int x = 0; x < Vine[y].Length; x++)
                {
                    char pixel = Vine[y][x];
                    if (pixel == '.') continue;
                    Color shade = pixel == 's' ? Hex(0x364429) : pixel == 'l' ? Hex(0x6E9344) : Hex(0xA9BD60);
                    Quad(mesh, Corner(r, right, true, (x + 1) * Pixel, (y + 1) * Pixel, Pixel, Pixel), shade);
                }
            }
        }

        private void DrawStone(VertexHelper mesh, Edge edge, Color dark, Color light)
        {
            const int start = 24;
            int end = Mathf.RoundToInt(edge.Length) - start;
            int depth = edge.Side == 0 ? 12 : 18;
            Quad(mesh, edge.Place(start - Pixel, 3, end - start + 2 * Pixel, depth - 3), dark);
            for (int i = edge.Side * 2, x = start; x < end; i++)
            {
                int span = Mathf.Min(BlockLengths[i % BlockLengths.Length], end - x);
                // Fold a short remainder into the last block so its outline keeps a full tile.
                if (end - x - span < 18) span = end - x;
                int width = span - Pixel;
                int outside = i % 3 == 0 ? -6 : -3;
                Color face = Stones[i % Stones.Length];
                Color shadow = Color.Lerp(StoneOutline, face, .48f);
                Color highlight = Color.Lerp(light, face, .3f);
                Rect outline = edge.Place(x, outside, width, depth - outside);
                Step(mesh, outline, StoneOutline, Pixel);
                Step(mesh, Inset(outline, Pixel), shadow, Pixel);
                Rect surface = edge.Place(x + Pixel, outside + Pixel, width - 2 * Pixel, depth - outside - 3 * Pixel);
                Step(mesh, surface, face, Pixel);

                int bevel = edge.OuterFaceLit ? outside + Pixel : depth - 2 * Pixel;
                int facet = Mathf.Min(width - 12, 9 + i % 3 * 3);
                Quad(mesh, edge.Place(x + 6, bevel, facet, Pixel), highlight);
                Quad(mesh, edge.Place(x + width - 9, depth - 6, Pixel, Pixel), shadow);
                if (i % 3 == 1)
                    Quad(mesh, edge.Place(x + 9, outside + 6, 6, Pixel), shadow);
                x += span;
            }
        }

        private void DrawStoneCorner(VertexHelper mesh, Rect r, bool right, bool top, Color light)
        {
            Rect outline = Corner(r, right, top, -6, -6, 30, 30);
            Step(mesh, outline, StoneOutline, 6);
            Step(mesh, Inset(outline, Pixel), Stones[2], 6);
            Step(mesh, Corner(r, right, top, -3, -3, 21, 21), Stones[top ? 1 : 0], 6);
            Quad(mesh, Corner(r, right, top, 3, -3, 9, Pixel), light);
            Quad(mesh, Corner(r, right, top, 6, 6, 6, Pixel), Stones[2]);
            Quad(mesh, Corner(r, right, top, 9, 9, 6, Pixel), Stones[2]);
        }

        private static Rect Corner(Rect r, bool right, bool top, float x, float y, float width, float height) =>
            new Rect(right ? r.xMax - x - width : r.xMin + x, top ? r.yMax - y - height : r.yMin + y, width, height);

        private readonly struct Edge
        {
            private readonly Rect rect;
            public readonly int Side;
            public float Length => Side < 2 ? rect.width : rect.height;
            public bool OuterFaceLit => Side is 1 or 2;

            public Edge(Rect rect, int side)
            {
                this.rect = rect;
                Side = side;
            }

            public Rect Place(float along, float inset, float width, float depth) => Side switch
            {
                0 => new Rect(rect.xMin + along, rect.yMin + inset, width, depth),
                1 => new Rect(rect.xMin + along, rect.yMax - inset - depth, width, depth),
                2 => new Rect(rect.xMin + inset, rect.yMin + along, depth, width),
                _ => new Rect(rect.xMax - inset - depth, rect.yMin + along, depth, width)
            };
        }

        private void DrawPrompt(VertexHelper mesh, Rect r, Color rail, Color face)
        {
            // The pointer occupies the bottom eight units of the same rectangle.
            float x = r.center.x;
            Quad(mesh, new Rect(x - 2, r.yMin, 4, 2), Ink);
            Quad(mesh, new Rect(x - 4, r.yMin + 2, 8, 2), Ink);
            Quad(mesh, new Rect(x - 6, r.yMin + 4, 12, 4), Ink);
            Rect body = new Rect(r.x, r.y + 8, r.width, r.height - 8);
            Step(mesh, body, Ink, 4);
            Step(mesh, Inset(body, 2), rail, 2);
            Step(mesh, Inset(body, 4), face, 2);
            Quad(mesh, new Rect(x - 2, r.yMin + 4, 4, 2), rail);
            Quad(mesh, new Rect(x - 4, r.yMin + 6, 8, 6), rail);
        }

        private static Rect Inset(Rect r, float n) => new Rect(r.x + n, r.y + n, r.width - n * 2, r.height - n * 2);
        private void Step(VertexHelper mesh, Rect r, Color c, float s)
        {
            Quad(mesh, new Rect(r.x + s, r.y, r.width - s * 2, r.height), c);
            Quad(mesh, new Rect(r.x, r.y + s, r.width, r.height - s * 2), c);
        }
        private void Quad(VertexHelper mesh, Rect r, Color c)
        {
            if (r.width <= 0 || r.height <= 0) return;
            c.a *= color.a;
            int n = mesh.currentVertCount;
            mesh.AddVert(new Vector3(r.xMin, r.yMin), c, Vector2.zero);
            mesh.AddVert(new Vector3(r.xMin, r.yMax), c, Vector2.zero);
            mesh.AddVert(new Vector3(r.xMax, r.yMax), c, Vector2.zero);
            mesh.AddVert(new Vector3(r.xMax, r.yMin), c, Vector2.zero);
            mesh.AddTriangle(n, n + 1, n + 2); mesh.AddTriangle(n, n + 2, n + 3);
        }
    }
}
