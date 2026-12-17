// El demonio y su aura: brasas que laten en la piel, cuerpo que se forma y se deshace en ceniza, llamas oscuras alrededor de un personaje, sombra larga en el suelo y velas que se apagan.
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SaikoComun
{
    public static partial class Cine
    {
        // ---------- velas del ritual (las dibuja el mod del exorcismo) ----------
        public static int VelasVivas = 5; public static float VelasAlto = 1; public static Color VelasColor = Color.white;

        // ---------- brasas: partes del cuerpo que se dibujan sumando luz ----------
        class Brasas { public readonly List<(Material m, bool ojos)> M = new(); public float De = 1, A = 1, T0, Dur, OjosDe = 1, OjosA = 1; public Color C = Color.white; }
        static readonly Dictionary<string, Brasas> brasas = new();
        static Material MatBrasa(Actor a, string nom, Texture ima)
        {
            var m = new Material(Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("Mobile/Particles/Additive") ?? Shader.Find("Sprites/Default")) { name = "SaikoMods_" + nom, hideFlags = HideFlags.HideAndDontSave, mainTexture = ima, renderQueue = 3010 };
            if (!brasas.TryGetValue(a.Nombre, out var b)) brasas[a.Nombre] = b = new Brasas(); b.M.Add((m, nom.Contains("ojos"))); return m;
        }
        static void Latir()
        {
            foreach (var b in brasas.Values)
            {
                float k = b.Dur <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - b.T0) / b.Dur)), f = Mathf.Lerp(b.De, b.A, k), o = Mathf.Lerp(b.OjosDe, b.OjosA, k); float c = Mathf.Repeat(Reloj * 1.25f, 1), pulso = 0.72f + 0.5f * Mathf.Exp(-Mathf.Pow((c - 0.10f) * 11, 2)) + 0.32f * Mathf.Exp(-Mathf.Pow((c - 0.34f) * 11, 2));   // late como un corazón
                foreach (var (m, ojos) in b.M) if (m != null) { float v = ojos ? o * (0.92f + 0.08f * Mathf.PerlinNoise(Reloj * 14, 2)) : f * pulso; var q = new Color(b.C.r * v * 0.5f, b.C.g * v * 0.5f, b.C.b * v * 0.5f, 0.5f); if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", q); else m.color = q * 2; }
            }
        }

        // ---------- formarse y deshacerse ----------
        class Trozos { public int[] T; public float[] Clave; public int Van = -1; }
        static readonly Dictionary<Parte, Trozos> trozos = new(); class Deshecho { public float De, A, T0, Dur, Ceniza, Debe, Ahora; } static readonly Dictionary<string, Deshecho> deshechos = new();
        static float Ruido3(Vector3 p) => (Mathf.PerlinNoise(p.x + 11.3f, p.y + 4.1f) + Mathf.PerlinNoise(p.y * 1.1f + 31.7f, p.z + 8.9f) + Mathf.PerlinNoise(p.z + 2.7f, p.x * 1.1f + 51.3f)) / 3f;
        static void Deshacer(Actor a, float meta, float seg, float ceniza)
        {
            if (a.Propio == null) return; if (!deshechos.TryGetValue(a.Nombre, out var d)) deshechos[a.Nombre] = d = new Deshecho(); d.De = d.Ahora; d.A = meta; d.T0 = Reloj; d.Dur = seg; d.Ceniza = ceniza; if (seg <= 0) { d.De = d.A; AplicarDeshecho(0); }
        }
        static void AplicarDeshecho(float dt)
        {
            foreach (var (n, d) in deshechos)
            {
                if (!actores.TryGetValue(n, out var a) || a.Propio == null || a.G == null) continue; float k = d.Dur <= 0 ? 1 : Mathf.Clamp01((Reloj - d.T0) / d.Dur), f = Mathf.Lerp(d.De, d.A, k); bool cambia = Mathf.Abs(f - d.Ahora) > 1e-5f || trozos.Count == 0; d.Ahora = f; var c = a.Propio;
                if (cambia) foreach (var p in c.Partes)
                    {
                        if (p.Tri == null) continue; if (!trozos.TryGetValue(p, out var t))
                        {
                            int nt = p.Tri.Length / 3; var cl = new float[nt]; var ix = new int[nt]; for (int i = 0; i < nt; i++) { var u = p.P[p.Tri[i * 3]]; var v = new Vector3(u.X, u.Y, u.Z); cl[i] = Mathf.Clamp01(0.03f + 0.94f * (0.46f * Mathf.Clamp01(1 - (v.y - 0.35f) / 1.95f) + 0.54f * Mathf.Clamp01((Ruido3(v * 9f) - 0.28f) * 2.2f))); ix[i] = i; }
                            Array.Sort(ix, (x, y) => cl[y].CompareTo(cl[x])); t = new Trozos { T = new int[nt * 3], Clave = new float[nt] }; for (int i = 0; i < nt; i++) { t.Clave[i] = cl[ix[i]]; for (int q = 0; q < 3; q++) t.T[i * 3 + q] = p.Tri[ix[i] * 3 + q]; } trozos[p] = t;
                        }
                        int lo = 0, hi = t.Clave.Length; if (f <= 0) lo = hi; else while (lo < hi) { int m = (lo + hi) / 2; if (t.Clave[m] >= f) lo = m + 1; else hi = m; } if (lo == t.Van) continue; t.Van = lo; var arr = new Il2CppStructArray<int>(lo * 3); if (lo > 0) System.Runtime.InteropServices.Marshal.Copy(t.T, 0, arr.Pointer + 4 * IntPtr.Size, lo * 3); p.Malla.SetTriangles(arr, 0, false);
                    }
                if (d.Ceniza <= 0 || k >= 1 || dt <= 0) continue; d.Debe += dt * d.Ceniza; int vueltas = 0; while (d.Debe >= 1 && vueltas++ < 200)   // del borde que se quema saltan brasas y ceniza
                {
                    d.Debe--; var p = c.Partes[UnityEngine.Random.Range(0, c.Partes.Count)]; if (!trozos.TryGetValue(p, out var t) || t.Van < 0 || t.Clave.Length < 40) continue; int i = Mathf.Clamp(t.Van + UnityEngine.Random.Range(-30, 60), 0, t.Clave.Length - 1), v = t.T[i * 3] * 3; var w = c.Raiz.TransformPoint(new Vector3(p.P1[v], p.P1[v + 1], p.P1[v + 2])); bool brasa = UnityEngine.Random.value < 0.6f;
                    particulas.Add(new Pavesa { P = w, V = UnityEngine.Random.insideUnitSphere * 0.5f + Vector3.up * UnityEngine.Random.Range(0.4f, 1.6f), Nace = Reloj, Vida = UnityEngine.Random.Range(0.5f, 1.5f), Tam = brasa ? UnityEngine.Random.Range(0.010f, 0.030f) : UnityEngine.Random.Range(0.03f, 0.09f), C = brasa ? new Color(1f, 0.45f, 0.12f, 1) : new Color(0.03f, 0.02f, 0.03f, 0.9f), Suma = brasa, Celda = brasa ? 4 : 7 });
                }
            }
        }

        // ---------- aura: lenguas de fuego oscuro que nacen del cuerpo, detrás de la silueta ----------
        class Aura { public Actor De; public float Fu, FuDe, FuA, T0, Dur, Alto = 1, Ancho = 1, Debe, DebeB; public Color C; public List<(Transform a, Transform b, float peso)> Tramos; public float Total; }
        class Lengua { public Aura S; public Transform A, B; public float U, Nace, Vida, W, H, Sube, Fase; public Vector3 Corre; public bool Oscura, Delante; public int Celda; }
        class Pavesa { public Vector3 P, V; public float Nace, Vida, Tam; public Color C; public bool Suma, Cae; public int Celda; }
        static readonly Dictionary<string, Aura> auras = new(); static readonly List<Lengua> lenguas = new(); static readonly List<Pavesa> particulas = new(); static Fogata fogSuma, fogTapa; static Texture2D auraTx;
        static readonly (HumanBodyBones, HumanBodyBones, float)[] Segmentos = { (HumanBodyBones.Hips, HumanBodyBones.Chest, 2.2f), (HumanBodyBones.Chest, HumanBodyBones.Head, 2.6f), (HumanBodyBones.Head, HumanBodyBones.Head, 1.8f), (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, 1.1f), (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, 1.1f), (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 1f), (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 1f), (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, 1.2f), (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, 1.2f), (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 1.1f), (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 1.1f) };
        // una sola malla con todas las lenguas: cuadros que miran a la cámara
        class Fogata
        {
            const int Max = 520; public GameObject G; readonly Mesh malla; readonly float[] v = new float[Max * 12], u = new float[Max * 8]; readonly int[] c = new int[Max * 4]; readonly Il2CppStructArray<Vector3> V = new(Max * 4); readonly Il2CppStructArray<Vector2> U = new(Max * 4); readonly Il2CppStructArray<Color32> C = new(Max * 4); public int N; int antes;
            public Fogata(bool suma)
            {
                G = new GameObject("SaikoMods_fogata"); malla = new Mesh { hideFlags = HideFlags.HideAndDontSave }; malla.MarkDynamic(); var t = new Il2CppStructArray<int>(Max * 6); for (int i = 0; i < Max; i++) { int a = i * 4, k = i * 6; t[k] = a; t[k + 1] = a + 1; t[k + 2] = a + 2; t[k + 3] = a; t[k + 4] = a + 2; t[k + 5] = a + 3; }
                malla.vertices = V; malla.uv = U; malla.colors32 = C; malla.SetTriangles(t, 0); malla.bounds = new Bounds(Vector3.zero, Vector3.one * 4000); G.AddComponent<MeshFilter>().sharedMesh = malla; var r = G.AddComponent<MeshRenderer>(); var m = new Material((suma ? Shader.Find("Legacy Shaders/Particles/Additive") : null) ?? Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave, mainTexture = auraTx, renderQueue = suma ? 3060 : 3040 }; if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f)); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            }
            // centro de la base, eje hacia arriba (con largo), eje al lado (medio ancho), celda 0-7 de aura.png
            public void Pon(Vector3 b, Vector3 ar, Vector3 la, int celda, Color col)
            {
                if (N >= Max) return; int i = N++ * 12, j = i / 12 * 8, k = i / 3; void P(int q, Vector3 p) { v[i + q * 3] = p.x; v[i + q * 3 + 1] = p.y; v[i + q * 3 + 2] = p.z; } P(0, b - la); P(1, b - la + ar); P(2, b + la + ar); P(3, b + la);
                float x = (celda % 4) / 4f, y = celda < 4 ? 0.5f : 0; const float e = 0.004f; u[j] = x + e; u[j + 1] = y + e; u[j + 2] = x + e; u[j + 3] = y + 0.5f - e; u[j + 4] = x + 0.25f - e; u[j + 5] = y + 0.5f - e; u[j + 6] = x + 0.25f - e; u[j + 7] = y + e;
                Color32 z = col; int w = z.r | z.g << 8 | z.b << 16 | z.a << 24; c[k] = c[k + 1] = c[k + 2] = c[k + 3] = w;
            }
            public void Dibujar()
            {
                for (int i = N * 12; i < antes * 12; i++) v[i] = 0; antes = N; System.Runtime.InteropServices.Marshal.Copy(v, 0, V.Pointer + 4 * IntPtr.Size, v.Length); System.Runtime.InteropServices.Marshal.Copy(u, 0, U.Pointer + 4 * IntPtr.Size, u.Length); System.Runtime.InteropServices.Marshal.Copy(c, 0, C.Pointer + 4 * IntPtr.Size, c.Length); malla.vertices = V; malla.uv = U; malla.colors32 = C; N = 0;
            }
        }
        static void PonerAura(string[] p)   // aura nombre personaje fuerza segundos [alto ancho r g b]   |   aura nombre no
        {
            if (p[2] == "no") { auras.Remove(p[1]); return; } float O(int i, float d) => p.Length > i ? N(p[i]) : d;
            if (!auras.TryGetValue(p[1], out var s) || s.De != Act(p[2])) { s = new Aura { De = Act(p[2]), Tramos = new() }; foreach (var (a, b, w) in Segmentos) { if (s.De.Propio != null && (Array.IndexOf(s.De.Propio.De, a) < 0 || Array.IndexOf(s.De.Propio.De, b) < 0)) continue; var x = HuesoDe(s.De, a); var y = HuesoDe(s.De, b); if (x != null && y != null) { s.Tramos.Add((x, y, w)); s.Total += w; } } auras[p[1]] = s; }
            s.FuDe = s.Fu; s.FuA = N(p[3]); s.T0 = Reloj; s.Dur = O(4, 0); s.Alto = O(5, s.Alto); s.Ancho = O(6, s.Ancho); s.C = p.Length > 9 ? Col(p, 7) : s.C == default ? new Color(1f, 0.10f, 0.05f) : s.C;
        }
        static void Arder(float dt, Camera cam)
        {
            if (auras.Count == 0 && lenguas.Count == 0 && particulas.Count == 0 && fogSuma == null) return; if (auraTx == null) auraTx = Recursos.Imagen(M, "aura.png"); fogSuma ??= new Fogata(true); fogTapa ??= new Fogata(false); var ojo = cam.transform.position;
            foreach (var s in auras.Values)
            {
                if (s.De.G == null || s.De.G.transform.position.y < -30) continue; s.Fu = Mathf.Lerp(s.FuDe, s.FuA, s.Dur <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - s.T0) / s.Dur))); s.Debe += dt * s.Fu * 150; s.DebeB += dt * s.Fu * 16; if (s.Debe > 60) s.Debe = 60;
                while (s.Debe >= 1) { s.Debe--; float q = UnityEngine.Random.value * s.Total; var t = s.Tramos[0]; foreach (var x in s.Tramos) { t = x; q -= x.peso; if (q <= 0) break; } bool os = UnityEngine.Random.value < 0.54f; var d = UnityEngine.Random.insideUnitSphere; d.y *= 0.4f; lenguas.Add(new Lengua { S = s, A = t.a, B = t.b, U = UnityEngine.Random.value, Nace = Reloj, Vida = UnityEngine.Random.Range(0.38f, 0.85f) * (os ? 1.35f : 1), W = UnityEngine.Random.Range(0.055f, 0.125f) * s.Ancho * (os ? 2.1f : 1), H = UnityEngine.Random.Range(0.22f, 0.62f) * s.Alto * (os ? 1.45f : 1), Sube = UnityEngine.Random.Range(0.25f, 0.75f) * s.Alto, Corre = d * 0.075f * s.Ancho, Fase = UnityEngine.Random.value * 9, Oscura = os, Delante = !os && UnityEngine.Random.value < 0.09f, Celda = UnityEngine.Random.Range(0, 4) }); }
                while (s.DebeB >= 1) { s.DebeB--; var t = s.Tramos[UnityEngine.Random.Range(0, s.Tramos.Count)]; particulas.Add(new Pavesa { P = Vector3.Lerp(t.a.position, t.b.position, UnityEngine.Random.value) + UnityEngine.Random.insideUnitSphere * 0.22f * s.Ancho, V = new Vector3(UnityEngine.Random.Range(-0.25f, 0.25f), UnityEngine.Random.Range(0.5f, 1.5f), UnityEngine.Random.Range(-0.25f, 0.25f)), Nace = Reloj, Vida = UnityEngine.Random.Range(0.6f, 1.6f), Tam = UnityEngine.Random.Range(0.006f, 0.018f), C = new Color(Mathf.Min(1, s.C.r + 0.1f), s.C.g + 0.28f, s.C.b + 0.05f, 1), Suma = true, Celda = 4 }); }
            }
            for (int i = lenguas.Count - 1; i >= 0; i--)
            {
                var l = lenguas[i]; float e = (Reloj - l.Nace) / l.Vida; if (e >= 1 || l.A == null || l.S.De.G == null) { lenguas.RemoveAt(i); continue; } float forma = Mathf.Sin(Mathf.Pow(e, 0.6f) * Mathf.PI); var b = Vector3.Lerp(l.A.position, l.B.position, l.U) + l.Corre + Vector3.up * (l.Sube * e * l.Vida - l.H * 0.10f); var hacia = (b - ojo); float dis = hacia.magnitude; hacia /= Mathf.Max(0.01f, dis); b += hacia * (l.Delante ? -0.10f : l.Oscura ? 0.21f : 0.17f);
                var ar = (Vector3.up + l.Corre.normalized * 0.16f + new Vector3(Mathf.Sin(Reloj * 5 + l.Fase), 0, Mathf.Cos(Reloj * 4 + l.Fase)) * 0.12f).normalized * l.H * (0.35f + 0.85f * Mathf.Sqrt(e)); var la = Vector3.Cross(ar, hacia).normalized * l.W * (0.45f + 0.75f * forma) * (((int)(l.Fase * 10) & 1) == 0 ? 1 : -1); int ce = (l.Celda + (int)((Reloj - l.Nace) * 11)) % 4;
                if (l.Oscura) fogTapa.Pon(b, ar, la, ce, new Color(0.025f, 0.004f, 0.020f, 0.95f * forma)); else fogSuma.Pon(b, ar, la, ce, new Color(l.S.C.r, l.S.C.g, l.S.C.b, (l.Delante ? 0.20f : 0.85f) * forma));
            }
            for (int i = particulas.Count - 1; i >= 0; i--)
            {
                var q = particulas[i]; float e = (Reloj - q.Nace) / q.Vida; if (e >= 1) { particulas.RemoveAt(i); continue; } if (q.Cae) q.V += Vector3.down * 9.8f * dt; else q.V += (new Vector3(Mathf.PerlinNoise(q.P.y * 2, Reloj) - 0.5f, 0, Mathf.PerlinNoise(Reloj, q.P.y * 2) - 0.5f) * 3.4f - q.V * 0.7f) * dt; q.P += q.V * dt; var ar = cam.transform.up * q.Tam * 2; var la = cam.transform.right * q.Tam; float alfa = q.Cae ? 1 : Mathf.Clamp01(e * 8) * (1 - e) * (q.Suma ? 0.75f + 0.25f * Mathf.Sin(Reloj * 23 + i) : 1); if (q.Cae) ar *= 1.7f; else if (!q.Suma) { var g = Quaternion.AngleAxis(Reloj * 160 + i * 31, cam.transform.forward); ar = g * ar; la = g * la; } (q.Suma ? fogSuma : fogTapa).Pon(q.P - ar / 2, ar, la, q.Celda, new Color(q.C.r, q.C.g, q.C.b, q.C.a * alfa));
            }
            fogSuma.Dibujar(); fogTapa.Dibujar();
        }

        // ---------- sombra larga: un dibujo que nace de los pies y se estira por el suelo ----------
        class Umbra { public GameObject G; public Material M; public Vector3 P; public float Giro, An, La, AlDe, AlA, LaDe, LaA, T0, Dur; } static readonly Dictionary<string, Umbra> umbras = new();
        static void PonerUmbra(string[] p)   // umbra nombre archivo x y z giro ancho largo opacidad [segundos]   |   umbra nombre largo opacidad segundos   |   umbra nombre no
        {
            if (p[2] == "no") { if (umbras.TryGetValue(p[1], out var v)) { if (v.G != null) Object.Destroy(v.G); umbras.Remove(p[1]); } return; }
            if (p.Length < 7) { var u = umbras[p[1]]; float k = u.Dur <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - u.T0) / u.Dur)); u.LaDe = Mathf.Lerp(u.LaDe, u.LaA, k); u.AlDe = Mathf.Lerp(u.AlDe, u.AlA, k); u.LaA = N(p[2]); u.AlA = N(p[3]); u.T0 = Reloj; u.Dur = N(p[4]); return; }
            if (umbras.TryGetValue(p[1], out var w) && w.G != null) Object.Destroy(w.G); var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = "SaikoMods_umbra"; Object.DestroyImmediate(g.GetComponent<Collider>()); var m = new Material(Shader.Find("Sprites/Default")) { mainTexture = Recursos.Imagen(M, p[2]), hideFlags = HideFlags.HideAndDontSave, renderQueue = 2990, color = new Color(1, 1, 1, 0) }; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            umbras[p[1]] = new Umbra { G = g, M = m, P = Local(p[3], p[4], p[5]), Giro = escenaGiro + N(p[6]), An = N(p[7]), LaDe = N(p[8]), LaA = N(p[8]), AlDe = 0, AlA = N(p[9]), T0 = Reloj, Dur = p.Length > 10 ? N(p[10]) : 0 };
        }
        static void Umbras()
        {
            foreach (var u in umbras.Values) { if (u.G == null) continue; float k = u.Dur <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - u.T0) / u.Dur)), la = Mathf.Lerp(u.LaDe, u.LaA, k) * (1 + 0.02f * Mathf.Sin(Reloj * 1.9f)), al = Mathf.Lerp(u.AlDe, u.AlA, k) * (0.94f + 0.06f * Mathf.PerlinNoise(Reloj * 5, 3)); var q = Quaternion.Euler(0, u.Giro + 1.2f * Mathf.Sin(Reloj * 1.3f), 0); u.G.transform.rotation = q * Quaternion.Euler(90, 0, 0); u.G.transform.position = u.P + q * Vector3.forward * (la / 2) + Vector3.up * 0.032f; u.G.transform.localScale = new Vector3(u.An, la, 1); u.M.color = new Color(1, 1, 1, al); }
        }

        static void QuitarDemonio()
        {
            brasas.Clear(); trozos.Clear(); deshechos.Clear(); auras.Clear(); lenguas.Clear(); particulas.Clear(); if (fogSuma?.G != null) Object.Destroy(fogSuma.G); if (fogTapa?.G != null) Object.Destroy(fogTapa.G); fogSuma = fogTapa = null; auraTx = null; foreach (var u in umbras.Values) if (u.G != null) Object.Destroy(u.G); umbras.Clear(); VelasVivas = 5; VelasAlto = 1; VelasColor = Color.white;
        }
        static void EfectosDemonio(float dt, Camera cam) { Latir(); AplicarDeshecho(dt); Llorar(dt); Arder(dt, cam); Umbras(); }
        static bool OrdenDemonio(string[] p)
        {
            float O(int i, float d) => p.Length > i ? N(p[i]) : d;
            switch (p[0])
            {
                // brasas personaje fuerza segundos [ojos] [r g b]: cuánto brillan las grietas y los ojos
                case "brasas": { if (!brasas.TryGetValue(p[1], out var b)) { MelonLogger.Warning("Cine: " + p[1] + " no tiene brasas"); return true; } float k = b.Dur <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - b.T0) / b.Dur)); b.De = Mathf.Lerp(b.De, b.A, k); b.OjosDe = Mathf.Lerp(b.OjosDe, b.OjosA, k); b.A = N(p[2]); b.T0 = Reloj; b.Dur = O(3, 0); b.OjosA = O(4, b.OjosA); if (p.Length > 7) b.C = Col(p, 5); return true; }
                case "deshace": Deshacer(Act(p[1]), N(p[2]), O(3, 1), O(4, 0)); return true;   // deshace personaje hasta(0 entero, 1 nada) segundos [ceniza por segundo]
                case "aura": PonerAura(p); return true;
                case "umbra": PonerUmbra(p); return true;
                case "velas": VelasVivas = (int)N(p[1]); VelasAlto = O(2, VelasAlto); if (p.Length > 5) VelasColor = Col(p, 3); return true;   // velas encendidas(0-5) [alto] [r g b]
            }
            return false;
        }
    }
}
