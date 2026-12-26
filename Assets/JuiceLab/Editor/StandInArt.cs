using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace JuiceLab.EditorTools
{
    /// <summary>
    /// Draws the stand-in art with code and saves it as PNG files in Art/StandIn. Every shape is described by a
    /// distance function (how far a pixel is from the shape's border), which gives smooth edges and one consistent
    /// outline for free. The look: flat colours, one dark outline, a soft highlight top left, a shade at the bottom.
    /// It is stand-in art: an artist replaces it by putting real sprites into the ArtTheme asset.
    /// </summary>
    public static class StandInArt
    {
        public const string Folder = "Assets/JuiceLab/Art/StandIn";
        const float Outline = 5f;

        // The whole palette. Limited on purpose, so everything belongs together.
        static readonly Color Ink = Hex("2B2440");
        static readonly Color Cream = Hex("FFF3D6");
        static readonly Color[] Body = { Hex("FF6B5E"), Hex("FFA23A"), Hex("FFD447"), Hex("5BD08A"), Hex("9B7BFF") };
        static readonly Color[] Shade = { Hex("D94A45"), Hex("E07A1F"), Hex("E5A823"), Hex("35A566"), Hex("6E4FD6") };
        static readonly Color Gold = Hex("FFC83D"), GoldShade = Hex("E0952A");
        static readonly Color Wood = Hex("B9703C"), WoodLight = Hex("CF8648"), WoodShade = Hex("8C4F28");
        static readonly Color Teal = Hex("3FD0D4");
        static readonly Color SkyTop = Hex("2A2552"), SkyBottom = Hex("5A3E8A");

        public static readonly string[] ItemNames = { "item_1_berry", "item_2_block", "item_3_wedge", "item_4_hex", "item_5_gem" };

        delegate float Shape(Vector2 p);

        /// <summary>Draws every picture again and sets its import settings. Returns the paths it wrote.</summary>
        public static List<string> Generate()
        {
            Directory.CreateDirectory(Folder);
            var sprites = new List<string>();

            Shape[] items =
            {
                Circle(44f),
                Box(new Vector2(40f, 40f), 14f),
                Poly(6f, new Vector2(0f, 42f), new Vector2(-42f, -32f), new Vector2(42f, -32f)),
                Poly(6f, Ring(6, 40f, 30f)),
                Poly(5f, new Vector2(-26f, 38f), new Vector2(26f, 38f), new Vector2(44f, 12f), new Vector2(0f, -42f), new Vector2(-44f, 12f)),
            };
            for (int i = 0; i < items.Length; i++)
            {
                var item = new Painter(128, 128);
                Solid(item, items[i], Body[i], Shade[i]);
                sprites.Add(Save(item, ItemNames[i]));
            }

            var prize = new Painter(192, 192);
            Solid(prize, Poly(8f, Star(5, 66f, 32f)), Gold, GoldShade);
            prize.Fill(Circle(19f), Ink);
            prize.Fill(Circle(14f), Teal);
            prize.Fill(Move(Circle(5f), new Vector2(-4f, 4f)), new Color(1f, 1f, 1f, 0.7f));
            sprites.Add(Save(prize, "prize_star"));

            var coin = new Painter(64, 64);
            coin.Fill(Circle(29f), Ink);
            coin.Fill(Circle(25f), Gold);
            coin.Fill(Cut(Circle(25f), Move(Circle(25f), new Vector2(0f, 4f))), GoldShade);
            coin.Fill(Cut(Circle(17f), Circle(13.5f)), GoldShade);
            coin.Fill(Move(Circle(5f), new Vector2(-9f, 10f)), new Color(1f, 1f, 1f, 0.6f));
            sprites.Add(Save(coin, "coin"));

            var chestBase = new Painter(256, 176);
            Shape box = Move(Box(new Vector2(112f, 72f), 16f), new Vector2(0f, -4f));
            Solid(chestBase, box, Wood, WoodShade);
            chestBase.Fill(Both(box, Move(Box(new Vector2(130f, 9f), 0f), new Vector2(0f, 60f))), WoodShade);
            foreach (float x in new[] { -72f, 72f })
            {
                chestBase.Fill(Both(box, Move(Box(new Vector2(13f, 90f), 0f), new Vector2(x, 0f))), Ink);
                chestBase.Fill(Both(box, Move(Box(new Vector2(9f, 90f), 0f), new Vector2(x, 0f))), Gold);
            }
            chestBase.Fill(Move(Box(new Vector2(24f, 28f), 8f), new Vector2(0f, 34f)), Ink);
            chestBase.Fill(Move(Box(new Vector2(20f, 24f), 6f), new Vector2(0f, 34f)), Gold);
            chestBase.Fill(Move(Circle(6f), new Vector2(0f, 38f)), Ink);
            chestBase.Fill(Move(Box(new Vector2(2.5f, 8f), 1f), new Vector2(0f, 30f)), Ink);
            sprites.Add(Save(chestBase, "chest_base"));

            var chestLid = new Painter(256, 112);
            Shape lid = Box(new Vector2(114f, 44f), 28f);
            Solid(chestLid, lid, WoodLight, Wood);
            chestLid.Fill(Both(lid, Move(Box(new Vector2(130f, 8f), 0f), new Vector2(0f, -36f))), WoodShade);
            foreach (float x in new[] { -72f, 72f })
            {
                chestLid.Fill(Both(lid, Move(Box(new Vector2(13f, 60f), 0f), new Vector2(x, 0f))), Ink);
                chestLid.Fill(Both(lid, Move(Box(new Vector2(9f, 60f), 0f), new Vector2(x, 0f))), Gold);
            }
            sprites.Add(Save(chestLid, "chest_lid"));

            var shadow = new Painter(128, 40);
            shadow.Each((p, old) => new Color(0f, 0f, 0f, 0.42f * Mathf.Pow(Mathf.Clamp01(1f - new Vector2(p.x / 60f, p.y / 16f).magnitude), 1.3f)));
            sprites.Add(Save(shadow, "chest_shadow"));

            var cell = new Painter(64, 64);
            cell.Fill(Box(new Vector2(30f, 30f), 12f), new Color(1f, 1f, 1f, 0.12f));
            sprites.Add(Save(cell, "cell"));

            var frame = new Painter(64, 64);
            frame.Fill(Box(new Vector2(31f, 31f), 16f), Ink);
            frame.Fill(Box(new Vector2(27f, 27f), 12f), Hex("3D3270"));
            sprites.Add(Save(frame, "board_frame"));

            var panel = new Painter(64, 64);
            panel.Fill(Box(new Vector2(31f, 31f), 18f), new Color(Ink.r, Ink.g, Ink.b, 0.86f));
            sprites.Add(Save(panel, "ui_panel"));

            var button = new Painter(64, 64);
            Shape pill = Box(new Vector2(27f, 27f), 15f);
            button.Fill(Grow(pill, 4f), Ink);
            button.Fill(pill, Body[0]);
            button.Fill(Cut(pill, Move(pill, new Vector2(0f, 5f))), Shade[0]);
            sprites.Add(Save(button, "ui_button"));

            var glow = new Painter(128, 128);
            glow.Each((p, old) => new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - p.magnitude / 62f), 2f)));
            sprites.Add(Save(glow, "fx_glow"));

            var spark = new Painter(64, 64);
            spark.Each((p, old) =>
            {
                // A four-point star: the corners of the square are pulled in, so only the arms stay bright.
                float arms = Mathf.Sqrt(Mathf.Abs(p.x) / 30f) + Mathf.Sqrt(Mathf.Abs(p.y) / 30f);
                return new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - arms), 1.4f) * 1.6f);
            });
            sprites.Add(Save(spark, "fx_spark"));

            var puff = new Painter(64, 64);
            puff.Each((p, old) => new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((29f - p.magnitude) / 12f))));
            sprites.Add(Save(puff, "fx_puff"));

            var white = new Painter(4, 4);
            white.Each((p, old) => Color.white);
            sprites.Add(Save(white, "fx_white"));

            var sky = new Painter(8, 256);
            sky.Each((p, old) => Color.Lerp(SkyBottom, SkyTop, Mathf.SmoothStep(0f, 1f, (p.y + 128f) / 256f)));
            sprites.Add(Save(sky, "background"));

            string noisePath = Save(Noise(128), "fx_noise");

            AssetDatabase.Refresh();
            ImportSprites(sprites);
            ImportNoise(noisePath);
            return sprites;
        }

        public static string PathOf(string name) => $"{Folder}/{name}.png";

        public static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(PathOf(name));

        // ---- import settings -------------------------------------------------------------------------------------

        static void ImportSprites(List<string> paths)
        {
            // The same recipe the Sprite Batch tool offers: the project's own art goes through the project's own tool.
            SpriteBatch.Apply(paths, new SpriteRecipe());

            Tune("chest_base", ppu: 100f);
            Tune("chest_lid", ppu: 100f);
            Tune("chest_shadow", ppu: 50f);
            Tune("fx_white", ppu: 4f, fullRect: true, filter: FilterMode.Point);
            Tune("fx_glow", fullRect: true);
            Tune("board_frame", border: 24f, fullRect: true);
            Tune("ui_panel", border: 24f, fullRect: true);
            Tune("ui_button", border: 24f, fullRect: true);
            Tune("background", ppu: 8f, fullRect: true);
        }

        static void Tune(string name, float ppu = 0f, float border = 0f, bool fullRect = false, FilterMode filter = FilterMode.Bilinear)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(PathOf(name));
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (ppu > 0f) settings.spritePixelsPerUnit = ppu;
            if (border > 0f) settings.spriteBorder = new Vector4(border, border, border, border);
            if (fullRect) settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.filterMode = filter;
            settings.wrapMode = TextureWrapMode.Clamp;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        static void ImportNoise(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 128;
            importer.textureCompression = TextureImporterCompression.Uncompressed; // one small grey texture; blocks would show in the dissolve edge
            importer.SaveAndReimport();
        }

        // ---- drawing ---------------------------------------------------------------------------------------------

        /// <summary>The house style for a solid object: outline, body, shade at the bottom, highlight top left.</summary>
        static void Solid(Painter painter, Shape shape, Color body, Color shade)
        {
            painter.Fill(Grow(shape, Outline), Ink);
            painter.Fill(shape, body);
            painter.Fill(Cut(shape, Move(shape, new Vector2(0f, 7f))), shade);
            float reach = Mathf.Min(painter.Width, painter.Height) * 0.2f;
            Shape shine = p => new Vector2((p.x + reach) / (reach * 0.55f), (p.y - reach) / (reach * 0.3f)).magnitude * reach * 0.3f - reach * 0.3f;
            painter.Fill(Both(Grow(shape, -7f), shine), new Color(1f, 1f, 1f, 0.38f));
        }

        static string Save(Painter painter, string name)
        {
            string path = PathOf(name);
            File.WriteAllBytes(path, painter.ToPng());
            return path;
        }

        /// <summary>Grey noise that tiles: random values on a grid that wraps around, blended smoothly, three sizes added up.</summary>
        static Painter Noise(int size)
        {
            var values = new float[size * size];
            float low = float.MaxValue, high = float.MinValue;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float n = Lattice(u, v, 4, 11) * 0.55f + Lattice(u, v, 8, 23) * 0.3f + Lattice(u, v, 16, 37) * 0.15f;
                values[y * size + x] = n;
                low = Mathf.Min(low, n);
                high = Mathf.Max(high, n);
            }
            var painter = new Painter(size, size);
            // Stretch to the full 0 to 1 range, so the dissolve uses its whole slider.
            painter.EachIndex(i =>
            {
                float n = Mathf.InverseLerp(low, high, values[i]);
                return new Color(n, n, n, 1f);
            });
            return painter;
        }

        static float Lattice(float u, float v, int cells, int seed)
        {
            float x = u * cells, y = v * cells;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = Mathf.SmoothStep(0f, 1f, x - x0), fy = Mathf.SmoothStep(0f, 1f, y - y0);
            float a = Hash(x0 % cells, y0 % cells, seed), b = Hash((x0 + 1) % cells, y0 % cells, seed);
            float c = Hash(x0 % cells, (y0 + 1) % cells, seed), d = Hash((x0 + 1) % cells, (y0 + 1) % cells, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Hash(int x, int y, int seed)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 2246822519u);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }

        // ---- shapes: each returns the distance to its border, below 0 inside ---------------------------------------

        static Shape Circle(float radius) => p => p.magnitude - radius;

        static Shape Box(Vector2 half, float round) => p =>
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - half + new Vector2(round, round);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - round;
        };

        /// <summary>A polygon with rounded corners.</summary>
        static Shape Poly(float round, params Vector2[] points) => p =>
        {
            float best = Vector2.Dot(p - points[0], p - points[0]);
            float sign = 1f;
            for (int i = 0, j = points.Length - 1; i < points.Length; j = i, i++)
            {
                Vector2 edge = points[j] - points[i], toPoint = p - points[i];
                Vector2 away = toPoint - edge * Mathf.Clamp01(Vector2.Dot(toPoint, edge) / Vector2.Dot(edge, edge));
                best = Mathf.Min(best, Vector2.Dot(away, away));
                bool a = p.y >= points[i].y, b = p.y < points[j].y, c = edge.x * toPoint.y > edge.y * toPoint.x;
                if ((a && b && c) || (!a && !b && !c)) sign = -sign;
            }
            return sign * Mathf.Sqrt(best) - round;
        };

        static Vector2[] Ring(int corners, float radius, float startDegrees)
        {
            var points = new Vector2[corners];
            for (int i = 0; i < corners; i++)
            {
                float angle = (startDegrees + i * 360f / corners) * Mathf.Deg2Rad;
                points[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }
            return points;
        }

        static Vector2[] Star(int arms, float outer, float inner)
        {
            var points = new Vector2[arms * 2];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = (90f + i * 180f / arms) * Mathf.Deg2Rad;
                points[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (i % 2 == 0 ? outer : inner);
            }
            return points;
        }

        static Shape Move(Shape shape, Vector2 by) => p => shape(p - by);
        static Shape Grow(Shape shape, float by) => p => shape(p) - by;
        static Shape Both(Shape a, Shape b) => p => Mathf.Max(a(p), b(p));
        static Shape Cut(Shape from, Shape hole) => p => Mathf.Max(from(p), -hole(p));

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out Color color) ? color : Color.magenta;

        /// <summary>A small canvas of pixels. (0,0) is its centre, Y points up.</summary>
        sealed class Painter
        {
            readonly Color[] pixels;

            public int Width { get; }
            public int Height { get; }

            public Painter(int width, int height)
            {
                Width = width;
                Height = height;
                pixels = new Color[width * height];
            }

            /// <summary>Paints a shape in one colour over what is there, with a one pixel soft edge.</summary>
            public void Fill(Shape shape, Color color) => Each((p, old) =>
            {
                float cover = Mathf.Clamp01(0.5f - shape(p)) * color.a;
                if (cover <= 0f) return old;
                float alpha = cover + old.a * (1f - cover);
                Color mixed = (color * cover + old * (old.a * (1f - cover))) / Mathf.Max(alpha, 0.0001f);
                mixed.a = alpha;
                return mixed;
            });

            public void Each(Func<Vector2, Color, Color> paint)
            {
                for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var p = new Vector2(x + 0.5f - Width * 0.5f, y + 0.5f - Height * 0.5f);
                    pixels[y * Width + x] = paint(p, pixels[y * Width + x]);
                }
            }

            public void EachIndex(Func<int, Color> paint)
            {
                for (int i = 0; i < pixels.Length; i++) pixels[i] = paint(i);
            }

            public byte[] ToPng()
            {
                var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
                texture.SetPixels(pixels);
                texture.Apply();
                byte[] png = texture.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(texture);
                return png;
            }
        }
    }
}
