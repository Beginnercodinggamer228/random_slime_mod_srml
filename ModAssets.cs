using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace RndSlimeMod
{
    internal static class ModAssets
    {
        private const int IconSize = 512;

        private static readonly Assembly Asm = typeof(ModAssets).Assembly;
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Texture2D> TextureCache = new Dictionary<string, Texture2D>();
        public static Sprite LoadSprite(string name, Sprite fallback = null)
        {
            Sprite sprite;
            if (SpriteCache.TryGetValue(name, out sprite))
                return sprite;

            Texture2D raw = LoadTexture(name);
            sprite = raw != null ? MakeIcon(raw) : fallback;
            if (raw != null)
            {
                UnityEngine.Object.Destroy(raw);
                TextureCache[name] = null;
            }

            SpriteCache[name] = sprite;
            return sprite;
        }

        public static Texture2D LoadTexture(string name)
        {
            Texture2D tex;
            if (TextureCache.TryGetValue(name, out tex))
                return tex;

            byte[] png = ReadPng(name);
            if (png != null)
            {
                tex = new Texture2D(2, 2, TextureFormat.ARGB32, false);
                if (ImageConversion.LoadImage(tex, png))
                    tex.name = name;
                else
                    tex = null;
            }

            TextureCache[name] = tex;
            return tex;
        }

        private static Sprite MakeIcon(Texture2D raw)
        {
            int side = Mathf.Max(raw.width, raw.height);
            Color32[] source = raw.GetPixels32();
            Color32[] square = source;
            if (raw.width != raw.height)
            {
                square = new Color32[side * side];
                int offsetX = (side - raw.width) / 2;
                int offsetY = (side - raw.height) / 2;
                for (int y = 0; y < raw.height; y++)
                    Array.Copy(source, y * raw.width, square, (y + offsetY) * side + offsetX, raw.width);
            }

            int target = Mathf.Min(side, IconSize);
            Color32[] pixels = target == side ? square : Downscale(square, side, target);

            Texture2D icon = new Texture2D(target, target, TextureFormat.ARGB32, true);
            icon.name = raw.name + "_icon";
            icon.wrapMode = TextureWrapMode.Clamp;
            icon.filterMode = FilterMode.Trilinear;
            icon.SetPixels32(pixels);
            icon.Apply(true);

            return Sprite.Create(icon, new Rect(0f, 0f, target, target), new Vector2(0.5f, 0.5f));
        }

        private static Color32[] Downscale(Color32[] src, int srcSize, int dstSize)
        {
            Color32[] dst = new Color32[dstSize * dstSize];
            float ratio = srcSize / (float)dstSize;

            for (int y = 0; y < dstSize; y++)
            {
                int y0 = (int)(y * ratio);
                int y1 = Mathf.Min(srcSize, Mathf.Max(y0 + 1, (int)((y + 1) * ratio)));

                for (int x = 0; x < dstSize; x++)
                {
                    int x0 = (int)(x * ratio);
                    int x1 = Mathf.Min(srcSize, Mathf.Max(x0 + 1, (int)((x + 1) * ratio)));

                    float r = 0f, g = 0f, b = 0f, a = 0f;
                    int count = 0;
                    for (int sy = y0; sy < y1; sy++)
                    {
                        for (int sx = x0; sx < x1; sx++)
                        {
                            Color32 c = src[sy * srcSize + sx];
                            float alpha = c.a / 255f;
                            r += c.r * alpha;
                            g += c.g * alpha;
                            b += c.b * alpha;
                            a += alpha;
                            count++;
                        }
                    }

                    if (a <= 1e-5f || count == 0)
                    {
                        dst[y * dstSize + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    dst[y * dstSize + x] = new Color32(
                        (byte)Mathf.Clamp(r / a, 0f, 255f),
                        (byte)Mathf.Clamp(g / a, 0f, 255f),
                        (byte)Mathf.Clamp(b / a, 0f, 255f),
                        (byte)Mathf.Clamp(a / count * 255f, 0f, 255f));
                }
            }
            return dst;
        }

        private static byte[] ReadPng(string name)
        {
            string suffix = "." + name + ".png";
            foreach (string resource in Asm.GetManifestResourceNames())
            {
                if (!resource.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                    continue;
                using (Stream stream = Asm.GetManifestResourceStream(resource))
                using (MemoryStream copy = new MemoryStream())
                {
                    stream.CopyTo(copy);
                    return copy.ToArray();
                }
            }

            string folder = Path.GetDirectoryName(Asm.Location);
            string path = Path.Combine(Path.Combine(folder, "Resources"), name + ".png");
            return File.Exists(path) ? File.ReadAllBytes(path) : null;
        }
    }
}
