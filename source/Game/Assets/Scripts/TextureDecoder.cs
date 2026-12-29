using System;
using UnityEngine;

namespace Tsukikage
{
    /// <summary>
    /// 运行时贴图解码：Unity 的 Texture2D.LoadImage 只吃 PNG/JPG，
    /// 而 MMD 模型常用 TGA / BMP / DDS。这里补齐常见格式，避免整件衣服或头发变成纯白。
    /// </summary>
    public static class TextureDecoder
    {
        public static Texture2D Decode(byte[] bytes, string ext)
        {
            if (bytes == null || bytes.Length < 16) return null;
            ext = (ext ?? "").ToLowerInvariant();
            try
            {
                if (ext == ".tga") return DecodeTga(bytes);
                if (ext == ".bmp" || ext == ".dib") return DecodeBmp(bytes);
                if (ext == ".dds") return DecodeDds(bytes);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[3D] 贴图解码失败 " + ext + " : " + e.Message);
            }
            return null;
        }

        private static Texture2D Make(int w, int h, Color32[] pixels, bool linear)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true, linear);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixels32(pixels);
            tex.Apply(true, false);
            return tex;
        }

        private static Texture2D DecodeBmp(byte[] b)
        {
            if (b[0] != 'B' || b[1] != 'M') return null;
            int dataOffset = BitConverter.ToInt32(b, 10);
            int headerSize = BitConverter.ToInt32(b, 14);
            int width = BitConverter.ToInt32(b, 18);
            int height = BitConverter.ToInt32(b, 22);
            int bpp = BitConverter.ToInt16(b, 28);
            int compression = BitConverter.ToInt32(b, 30);
            if (width <= 0 || height == 0 || (bpp != 24 && bpp != 32 && bpp != 8) || compression != 0) return null;
            bool bottomUp = height > 0;
            int h = Mathf.Abs(height);
            int stride = ((width * bpp + 31) / 32) * 4;
            if (dataOffset + stride * h > b.Length) return null;

            // 8 位调色板
            Color32[] palette = null;
            if (bpp == 8)
            {
                int colors = headerSize >= 40 ? BitConverter.ToInt32(b, 46) : 256;
                if (colors <= 0) colors = 256;
                int palStart = 14 + headerSize;
                palette = new Color32[colors];
                for (int i = 0; i < colors; i++)
                {
                    int o = palStart + i * 4;
                    if (o + 3 >= b.Length) break;
                    palette[i] = new Color32(b[o + 2], b[o + 1], b[o], 255);
                }
            }

            var px = new Color32[width * h];
            for (int y = 0; y < h; y++)
            {
                int srcRow = bottomUp ? (h - 1 - y) : y;
                int o = dataOffset + srcRow * stride;
                for (int x = 0; x < width; x++)
                {
                    Color32 c;
                    if (bpp == 8)
                    {
                        byte idx = b[o + x];
                        c = palette != null && idx < palette.Length ? palette[idx] : new Color32(255, 255, 255, 255);
                    }
                    else if (bpp == 24)
                    {
                        int p = o + x * 3;
                        c = new Color32(b[p + 2], b[p + 1], b[p], 255);
                    }
                    else
                    {
                        int p = o + x * 4;
                        c = new Color32(b[p + 2], b[p + 1], b[p], b[p + 3]);
                    }
                    px[y * width + x] = c;
                }
            }
            return Make(width, h, px, false);
        }

        private static Texture2D DecodeTga(byte[] b)
        {
            int idLen = b[0];
            int cmapType = b[1];
            int imgType = b[2];
            int width = b[12] | (b[13] << 8);
            int height = b[14] | (b[15] << 8);
            int bpp = b[16];
            int desc = b[17];
            if (width <= 0 || height <= 0 || width > 8192 || height > 8192) return null;
            if (imgType != 2 && imgType != 10 && imgType != 3 && imgType != 11) return null;
            bool rle = imgType == 10 || imgType == 11;
            bool gray = imgType == 3 || imgType == 11;
            int bytesPerPixel = bpp / 8;
            if (gray) bytesPerPixel = Mathf.Max(1, bytesPerPixel);
            if (bytesPerPixel != 1 && bytesPerPixel != 3 && bytesPerPixel != 4) return null;

            int offset = 18 + idLen;
            if (cmapType != 0) offset += b[5] | (b[6] << 8); // 跳过调色板
            int total = width * height;
            var raw = new byte[total * 4];
            int count = 0;
            int p = offset;
            while (count < total)
            {
                int run = 1;
                bool rawPacket = true;
                if (rle)
                {
                    if (p >= b.Length) break;
                    byte packet = b[p++];
                    run = (packet & 0x7F) + 1;
                    rawPacket = (packet & 0x80) == 0;
                }
                if (rawPacket)
                {
                    for (int i = 0; i < run && count < total; i++)
                    {
                        if (p + bytesPerPixel > b.Length) break;
                        WritePixel(raw, count * 4, b, p, bytesPerPixel, gray);
                        p += bytesPerPixel;
                        count++;
                    }
                }
                else
                {
                    if (p + bytesPerPixel > b.Length) break;
                    Color32 c = ReadPixel(b, p, bytesPerPixel, gray);
                    p += bytesPerPixel;
                    for (int i = 0; i < run && count < total; i++)
                    {
                        raw[count * 4] = c.r; raw[count * 4 + 1] = c.g; raw[count * 4 + 2] = c.b; raw[count * 4 + 3] = c.a;
                        count++;
                    }
                }
            }

            bool bottomUp = (desc & 0x20) == 0;
            bool rightToLeft = (desc & 0x10) != 0;
            bool alphaBits = (desc & 0x0F) > 0;
            var px = new Color32[total];
            for (int y = 0; y < height; y++)
            {
                int srcY = bottomUp ? (height - 1 - y) : y;
                for (int x = 0; x < width; x++)
                {
                    int srcX = rightToLeft ? (width - 1 - x) : x;
                    int s = (srcY * width + srcX) * 4;
                    byte a = (bytesPerPixel == 4 && alphaBits) ? raw[s + 3] : (byte)255;
                    px[y * width + x] = new Color32(raw[s], raw[s + 1], raw[s + 2], a);
                }
            }
            return Make(width, height, px, false);
        }

        private static Color32 ReadPixel(byte[] b, int p, int bpp, bool gray)
        {
            if (gray) { byte g = b[p]; return new Color32(g, g, g, 255); }
            if (bpp == 3) return new Color32(b[p + 2], b[p + 1], b[p], 255);
            return new Color32(b[p + 2], b[p + 1], b[p], b[p + 3]);
        }

        private static void WritePixel(byte[] raw, int o, byte[] b, int p, int bpp, bool gray)
        {
            Color32 c = ReadPixel(b, p, bpp, gray);
            raw[o] = c.r; raw[o + 1] = c.g; raw[o + 2] = c.b; raw[o + 3] = c.a;
        }

        private static Texture2D DecodeDds(byte[] b)
        {
            if (b[0] != 'D' || b[1] != 'D' || b[2] != 'S' || b[3] != ' ') return null;
            int height = BitConverter.ToInt32(b, 12);
            int width = BitConverter.ToInt32(b, 16);
            int pfFlags = BitConverter.ToInt32(b, 80);
            string fourCC = "" + (char)b[84] + (char)b[85] + (char)b[86] + (char)b[87];
            if (width <= 0 || height <= 0) return null;
            int offset = 128;
            int blocksW = Mathf.Max(1, (width + 3) / 4);
            int blocksH = Mathf.Max(1, (height + 3) / 4);
            var px = new Color32[width * height];

            if (fourCC == "DXT1" || fourCC == "DXT3" || fourCC == "DXT5")
            {
                int blockBytes = fourCC == "DXT1" ? 8 : 16;
                if (offset + blocksW * blocksH * blockBytes > b.Length) return null;
                for (int by = 0; by < blocksH; by++)
                {
                    for (int bx = 0; bx < blocksW; bx++)
                    {
                        int p = offset + (by * blocksW + bx) * blockBytes;
                        Color32[] block = DecodeBlock(b, p, fourCC);
                        for (int y = 0; y < 4; y++)
                        {
                            int py = by * 4 + y;
                            if (py >= height) break;
                            for (int x = 0; x < 4; x++)
                            {
                                int pxx = bx * 4 + x;
                                if (pxx >= width) break;
                                px[py * width + pxx] = block[y * 4 + x];
                            }
                        }
                    }
                }
                return Make(width, height, px, true);
            }
            if ((pfFlags & 0x40) != 0 && (pfFlags & 0x1) != 0)
            {
                int bpp = BitConverter.ToInt32(b, 88);
                int bytesPer = bpp / 8;
                if (bytesPer < 3 || offset + width * height * bytesPer > b.Length) return null;
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        int p = offset + (y * width + x) * bytesPer;
                        px[y * width + x] = new Color32(b[p + 2], b[p + 1], b[p], bytesPer == 4 ? b[p + 3] : (byte)255);
                    }
                return Make(width, height, px, true);
            }
            return null;
        }

        private static Color32[] DecodeBlock(byte[] b, int p, string fourCC)
        {
            var outPx = new Color32[16];
            var colors = new Color32[4];
            byte c0 = b[p], c1 = b[p + 1], c2 = b[p + 2], c3 = b[p + 3];
            ushort v0 = (ushort)(c0 | (c1 << 8));
            ushort v1 = (ushort)(c2 | (c3 << 8));
            colors[0] = Rgb565(v0);
            colors[1] = Rgb565(v1);
            if (v0 > v1 || fourCC != "DXT1")
            {
                colors[2] = Lerp(colors[0], colors[1], 1f / 3f);
                colors[3] = Lerp(colors[0], colors[1], 2f / 3f);
            }
            else
            {
                colors[2] = Lerp(colors[0], colors[1], 0.5f);
                colors[3] = new Color32(0, 0, 0, 0);
            }
            int bitOffset = p + 4;
            if (fourCC == "DXT3")
            {
                for (int i = 0; i < 16; i++)
                {
                    int alphaByte = b[bitOffset + i / 2];
                    int a = (i % 2 == 0) ? (alphaByte & 0x0F) : (alphaByte >> 4);
                    outPx[i].a = (byte)(a * 17);
                }
                bitOffset += 8;
            }
            else if (fourCC == "DXT5")
            {
                int a0 = b[bitOffset], a1 = b[bitOffset + 1];
                var alphas = new int[8];
                alphas[0] = a0; alphas[1] = a1;
                if (a0 > a1)
                {
                    for (int i = 2; i < 8; i++) alphas[i] = ((7 - i) * a0 + (i - 1) * a1) / 7;
                }
                else
                {
                    for (int i = 2; i < 6; i++) alphas[i] = ((5 - i) * a0 + (i - 1) * a1) / 5;
                    alphas[6] = 0; alphas[7] = 255;
                }
                ulong bits = 0;
                for (int i = 0; i < 6; i++) bits |= ((ulong)b[bitOffset + 2 + i]) << (8 * i);
                for (int i = 0; i < 16; i++)
                    outPx[i].a = (byte)alphas[(int)((bits >> (3 * i)) & 7)];
                bitOffset += 8;
            }
            else
            {
                for (int i = 0; i < 16; i++) outPx[i].a = 255;
            }

            uint indices = 0;
            for (int i = 0; i < 4; i++) indices |= ((uint)b[bitOffset + i]) << (8 * i);
            for (int i = 0; i < 16; i++)
            {
                int idx = (int)((indices >> (2 * i)) & 3);
                Color32 c = colors[idx];
                c.a = outPx[i].a;
                if (fourCC == "DXT1" && idx == 3 && v0 <= v1) c.a = 0;
                outPx[i] = c;
            }
            return outPx;
        }

        private static Color32 Rgb565(ushort v)
        {
            int r = (v >> 11) & 0x1F;
            int g = (v >> 5) & 0x3F;
            int b = v & 0x1F;
            return new Color32((byte)(r * 255 / 31), (byte)(g * 255 / 63), (byte)(b * 255 / 31), 255);
        }

        private static Color32 Lerp(Color32 a, Color32 b, float t)
        {
            return new Color32(
                (byte)Mathf.RoundToInt(a.r + (b.r - a.r) * t),
                (byte)Mathf.RoundToInt(a.g + (b.g - a.g) * t),
                (byte)Mathf.RoundToInt(a.b + (b.b - a.b) * t),
                255);
        }
    }
}
