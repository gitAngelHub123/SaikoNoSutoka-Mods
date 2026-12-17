// Estilo visual común de los mods (cartoon con sangre): pincelada de sangre e íconos dibujados por código (diseño propio).
using UnityEngine;

namespace SaikoComun
{
    public static class Estilo
    {
        static Texture2D pincel, mancha, llave, taser, bateria, bateriaVacia, celular;
        static float R(float x, float y, int s) => Mathf.PerlinNoise(x + s * 13.7f, y + s * 7.3f);
        static Texture2D Nueva(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        static Color32 C(float r, float g, float b, float a = 1) => new Color32((byte)(Mathf.Clamp01(r) * 255), (byte)(Mathf.Clamp01(g) * 255), (byte)(Mathf.Clamp01(b) * 255), (byte)(Mathf.Clamp01(a) * 255));

        // cuadro con bordes rasgados, contorno negro grueso y gotas que escurren (para casillas y paneles)
        public static Texture2D Pincel()
        {
            if (pincel != null) return pincel;
            const int N = 160; var t = Nueva(N, N); var px = new Color32[N * N];
            var rnd = new System.Random(77); float[] gota = new float[N];
            for (int g = 0; g < 5; g++) { int cx = 15 + rnd.Next(N - 30), an = 3 + rnd.Next(4); float lg = 8 + rnd.Next(18); for (int x = cx - an; x <= cx + an; x++) if (x >= 0 && x < N) gota[x] = Mathf.Max(gota[x], lg * Mathf.Sqrt(1 - Mathf.Abs(x - cx) / (float)(an + 1))); }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int yy = N - 1 - y; float u = x / (float)N, v = yy / (float)N;
                float borde = 10 + (R(u * 8, v * 8, 1) - 0.5f) * 10;
                float bajo = N - 28 + (R(u * 9, 3, 2) - 0.5f) * 8;
                float d = Mathf.Min(x - borde, N - 1 - borde - x, yy - borde, bajo - yy);
                bool enGota = yy > bajo && yy < bajo + gota[x];
                if (d < -4 && !enGota) { px[y * N + x] = new Color32(0, 0, 0, 0); continue; }
                if (d < 0 || (enGota && (x == 0 || gota[x - 1] < yy - bajo || (x < N - 1 && gota[x + 1] < yy - bajo)))) { px[y * N + x] = C(0.04f, 0, 0); continue; }   // contorno cartoon
                float veta = R(u * 5, v * 5, 3) * 0.6f + R(u * 22, v * 22, 4) * 0.4f;
                float r = 0.42f + veta * 0.22f; float brillo = Mathf.Clamp01(1 - Mathf.Abs(d - 8) / 4f) * (v < 0.4f ? 0.35f : 0.08f);
                px[y * N + x] = C(r + brillo, 0.02f + brillo * 0.4f, 0.03f + brillo * 0.4f);
            }
            t.SetPixels32(px); t.Apply(); return pincel = t;
        }

        // salpicadura para decorar paneles
        public static Texture2D Mancha()
        {
            if (mancha != null) return mancha;
            const int N = 128; var t = Nueva(N, N); var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float dx = (x - N / 2f) / (N / 2f), dy = (y - N / 2f) / (N / 2f), r = Mathf.Sqrt(dx * dx + dy * dy), ang = Mathf.Atan2(dy, dx);
                float forma = 0.45f + 0.18f * Mathf.Sin(ang * 7) * R(ang, 1, 5) + 0.12f * R(dx * 3, dy * 3, 6);
                bool gotita = R(dx * 9, dy * 9, 7) > 0.78f && r < 0.95f;
                px[y * N + x] = r < forma || gotita ? C(0.45f, 0, 0.01f, 0.9f) : new Color32(0, 0, 0, 0);
            }
            t.SetPixels32(px); t.Apply(); return mancha = t;
        }

        // ---------- íconos (64x64, contorno negro, colores planos tipo cartoon) ----------
        delegate bool Forma(float u, float v);
        static Texture2D Icono(Forma relleno, Color col, Forma detalle = null, Color colDetalle = default)
        {
            const int N = 64; var t = Nueva(N, N); var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = 1 - y / (float)N; bool dentro = relleno(u, v), cerca = false;
                if (!dentro) for (int k = 0; k < 8 && !cerca; k++) { float a = k * 0.785f; cerca = relleno(u + Mathf.Cos(a) * 0.045f, v + Mathf.Sin(a) * 0.045f); }
                Color32 c = new Color32(0, 0, 0, 0);
                if (cerca) c = C(0.03f, 0.01f, 0.01f);
                if (dentro) c = (detalle != null && detalle(u, v)) ? (Color32)colDetalle : (Color32)col;
                px[y * N + x] = c;
            }
            t.SetPixels32(px); t.Apply(); return t;
        }
        public static Texture2D Llave() => llave ??= Icono((u, v) =>
        {
            float dx = u - 0.3f, dy = v - 0.32f, r = Mathf.Sqrt(dx * dx + dy * dy);
            bool aro = r < 0.17f && r > 0.08f, cana = u > 0.42f && u < 0.86f && Mathf.Abs(v - 0.32f) < 0.05f;
            bool dientes = (u > 0.68f && u < 0.74f || u > 0.78f && u < 0.84f) && v > 0.32f && v < 0.47f;
            return aro || cana || dientes;
        }, new Color(0.95f, 0.75f, 0.2f));
        public static Texture2D Taser() => taser ??= Icono((u, v) =>
            (u > 0.12f && u < 0.78f && v > 0.32f && v < 0.52f) || (u > 0.2f && u < 0.42f && v > 0.5f && v < 0.84f && u < 0.42f - (v - 0.5f) * 0.25f) || (u > 0.78f && u < 0.9f && (Mathf.Abs(v - 0.36f) < 0.03f || Mathf.Abs(v - 0.48f) < 0.03f)),
            new Color(0.15f, 0.15f, 0.18f), (u, v) => u > 0.62f && u < 0.78f && v > 0.32f && v < 0.52f, new Color(0.98f, 0.82f, 0.1f));
        public static Texture2D Bateria(bool llena) => llena ? (bateria ??= IconoBat(true)) : (bateriaVacia ??= IconoBat(false));
        static Texture2D IconoBat(bool llena) => Icono((u, v) => (u > 0.3f && u < 0.7f && v > 0.16f && v < 0.86f) || (u > 0.42f && u < 0.58f && v > 0.08f && v < 0.18f),
            llena ? new Color(0.2f, 0.2f, 0.24f) : new Color(0.22f, 0.22f, 0.24f, 0.45f), (u, v) => llena && u > 0.36f && u < 0.64f && v > 0.5f && v < 0.8f, new Color(0.25f, 0.95f, 0.35f));
        public static Texture2D Celular() => celular ??= Icono((u, v) => u > 0.3f && u < 0.7f && v > 0.1f && v < 0.9f,
            new Color(0.08f, 0.08f, 0.1f), (u, v) => u > 0.35f && u < 0.65f && v > 0.18f && v < 0.8f, new Color(0.3f, 0.55f, 0.85f));

        // texto con contorno negro (estilo cartoon)
        public static void Texto(Rect r, string s, GUIStyle e, Color c)
        {
            var orig = e.normal.textColor; e.normal.textColor = new Color(0.03f, 0, 0, c.a);
            for (int k = 0; k < 8; k++) { float a = k * 0.785f; GUI.Label(new Rect(r.x + Mathf.Cos(a) * 2, r.y + Mathf.Sin(a) * 2, r.width, r.height), s, e); }
            e.normal.textColor = c; GUI.Label(r, s, e); e.normal.textColor = orig;
        }
    }
}
