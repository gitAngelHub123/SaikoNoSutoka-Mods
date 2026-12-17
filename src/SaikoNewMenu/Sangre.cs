// Texturas de sangre generadas por código (diseño propio): pincelada roja con relieve, brillo húmedo y gotas que escurren.
using UnityEngine;

namespace SaikoNewMenu
{
    internal static class Sangre
    {
        static Texture2D boton;
        static float Ruido(float x, float y, int sem) { return Mathf.PerlinNoise(x + sem * 17.31f, y + sem * 9.77f); }

        // Sprite para los botones: 512x128, bordes rasgados, gotas hacia abajo y una franja de brillo arriba.
        internal static Texture2D Boton()
        {
            if (boton != null) return boton;
            const int W = 512, H = 160, top = 18, alto = 104; var rnd = new System.Random(1234);
            var px = new Color32[W * H];
            float[] gotaLargo = new float[W];
            for (int x = 0; x < W; x++) gotaLargo[x] = 0;
            for (int g = 0; g < 9; g++)   // gotas que escurren desde el borde inferior
            {
                int cx = 30 + rnd.Next(W - 60), ancho = 4 + rnd.Next(7); float largo = 10 + rnd.Next(36);
                for (int x = cx - ancho; x <= cx + ancho; x++) if (x >= 0 && x < W) { float k = 1 - Mathf.Abs(x - cx) / (float)(ancho + 1); gotaLargo[x] = Mathf.Max(gotaLargo[x], largo * Mathf.Sqrt(k)); }
            }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int yy = H - 1 - y;   // 0 = arriba
                    float u = x / (float)W;
                    float bordeSup = top + (Ruido(u * 9, 0.3f, 1) - 0.5f) * 14 + (Ruido(u * 40, 1.1f, 2) - 0.5f) * 6;
                    float bordeInf = top + alto + (Ruido(u * 8, 2.2f, 3) - 0.5f) * 12 + (Ruido(u * 45, 3.3f, 4) - 0.5f) * 6;
                    float izq = 10 + (Ruido(yy * 0.08f, 5.5f, 5) - 0.5f) * 16, der = W - 10 + (Ruido(yy * 0.08f, 6.6f, 6) - 0.5f) * 16;
                    bool dentro = yy >= bordeSup && yy <= bordeInf + gotaLargo[x] && x >= izq && x <= der;
                    if (yy > bordeInf && yy <= bordeInf + gotaLargo[x]) dentro = true;
                    if (!dentro) { px[y * W + x] = new Color32(0, 0, 0, 0); continue; }
                    // color: rojo oscuro con vetas, más oscuro hacia los bordes y en las gotas
                    float veta = Ruido(u * 6, yy * 0.05f, 7) * 0.6f + Ruido(u * 30, yy * 0.2f, 8) * 0.4f;
                    float r = 0.42f + veta * 0.25f, gC = 0.01f + veta * 0.02f, b = 0.02f + veta * 0.025f;
                    float distBorde = Mathf.Min(yy - bordeSup, bordeInf - yy, x - izq, der - x);
                    if (distBorde < 8) { float k = Mathf.Clamp01(distBorde / 8f); r *= 0.55f + 0.45f * k; }
                    if (yy > bordeInf) r *= 0.75f;
                    // brillo húmedo cerca del borde superior
                    float brillo = Mathf.Clamp01(1 - Mathf.Abs(yy - (bordeSup + 14)) / 7f) * (0.25f + Ruido(u * 12, 9.9f, 9) * 0.35f);
                    r += brillo * 0.5f; gC += brillo * 0.18f; b += brillo * 0.18f;
                    byte a = (byte)(distBorde < 1.5f ? 170 : 255);
                    px[y * W + x] = new Color32((byte)(Mathf.Clamp01(r) * 255), (byte)(Mathf.Clamp01(gC) * 255), (byte)(Mathf.Clamp01(b) * 255), a);
                }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px); tex.Apply(); tex.hideFlags = HideFlags.HideAndDontSave;
            boton = tex;
            return boton;
        }
    }
}
