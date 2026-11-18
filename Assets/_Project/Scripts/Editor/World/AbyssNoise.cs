using UnityEngine;

namespace Abyss.EditorTools.World
{
    /// <summary>Deterministic gradient noise for world generation (editor only): 2D/3D Perlin, fBm and ridged fBm.</summary>
    public static class AbyssNoise
    {
        private static readonly int[] perm = BuildPermutation(1337);

        private static int[] BuildPermutation(int seed)
        {
            int[] p = new int[512];
            System.Random random = new System.Random(seed);
            int[] source = new int[256];
            for (int i = 0; i < 256; i++) source[i] = i;
            for (int i = 255; i > 0; i--) { int j = random.Next(i + 1); (source[i], source[j]) = (source[j], source[i]); }
            for (int i = 0; i < 512; i++) p[i] = source[i & 255];
            return p;
        }

        private static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

        private static float Grad(int hash, float x, float y, float z)
        {
            int h = hash & 15;
            float u = h < 8 ? x : y, v = h < 4 ? y : h == 12 || h == 14 ? x : z;
            return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v);
        }

        /// <summary>Classic 3D Perlin noise in [-1, 1].</summary>
        public static float Perlin(float x, float y, float z)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y), zi = Mathf.FloorToInt(z);
            float xf = x - xi, yf = y - yi, zf = z - zi;
            xi &= 255; yi &= 255; zi &= 255;
            float u = Fade(xf), v = Fade(yf), w = Fade(zf);
            int a = perm[xi] + yi, aa = perm[a] + zi, ab = perm[a + 1] + zi;
            int b = perm[xi + 1] + yi, ba = perm[b] + zi, bb = perm[b + 1] + zi;
            float x1 = Mathf.Lerp(Grad(perm[aa], xf, yf, zf), Grad(perm[ba], xf - 1, yf, zf), u);
            float x2 = Mathf.Lerp(Grad(perm[ab], xf, yf - 1, zf), Grad(perm[bb], xf - 1, yf - 1, zf), u);
            float y1 = Mathf.Lerp(x1, x2, v);
            x1 = Mathf.Lerp(Grad(perm[aa + 1], xf, yf, zf - 1), Grad(perm[ba + 1], xf - 1, yf, zf - 1), u);
            x2 = Mathf.Lerp(Grad(perm[ab + 1], xf, yf - 1, zf - 1), Grad(perm[bb + 1], xf - 1, yf - 1, zf - 1), u);
            return Mathf.Lerp(y1, Mathf.Lerp(x1, x2, v), w);
        }

        /// <summary>Fractal Brownian motion of 3D Perlin, roughly in [-1, 1].</summary>
        public static float Fbm(Vector3 p, int octaves, float lacunarity = 2f, float gain = 0.5f)
        {
            float sum = 0f, amp = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Perlin(p.x, p.y, p.z) * amp; norm += amp;
                p = p * lacunarity + new Vector3(17.3f, 9.1f, 3.7f); amp *= gain;
            }
            return sum / norm;
        }

        /// <summary>Ridged fBm in [0, 1]: sharp crests, good for mountains and ice ridges.</summary>
        public static float Ridged(Vector3 p, int octaves)
        {
            float sum = 0f, amp = 0.5f, weight = 1f;
            for (int i = 0; i < octaves; i++)
            {
                float n = 1f - Mathf.Abs(Perlin(p.x, p.y, p.z));
                n *= n * weight; weight = Mathf.Clamp01(n * 2f);
                sum += n * amp; p = p * 2.03f + new Vector3(5.1f, 1.7f, 8.3f); amp *= 0.5f;
            }
            return Mathf.Clamp01(sum);
        }

        /// <summary>Stable hash in [0, 1) for scatter decisions.</summary>
        public static float Hash(int a, int b, int c = 0)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263 + c * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
            }
        }
    }
}
