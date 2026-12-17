// Amanecer en vivo: el cielo pasa de la madrugada al alba mientras el sol se asoma entre los edificios. Y "tuerce": inclinar una articulación (para abrazos y posturas).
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
        class Amanecer { public float De, A, T0, Dur, Rumbo, Alto0, Alto1, Hecho = -1; public Mesh Malla; public Vector3[] Dir; public Il2CppStructArray<Color32> C; public GameObject Cielo, Sol; public Material Disco, Halo; }
        static Amanecer alba; const float AlbaR = 900;
        static Color Mez(Color a, Color b, float k) => Color.Lerp(a, b, k);
        // alba desde(0 madrugada - 1 sol afuera) hasta segundos [rumbo] [altura inicial] [altura final]   (rumbo en grados, en los ejes de la escena: 0 = adelante)
        static void PonerAlba(string[] p)
        {
            float O(int i, float d) => p.Length > i ? N(p[i]) : d;
            if (alba == null)
            {
                Hora("tarde"); if (cupula != null) Object.Destroy(cupula); cupula = null; alba = new Amanecer { Rumbo = escenaGiro + O(4, 0), Alto0 = O(5, -3), Alto1 = O(6, 6) };
                const int N_ = 72, K = 22; var v = new Il2CppStructArray<Vector3>((N_ + 1) * (K + 1)); alba.Dir = new Vector3[v.Length]; alba.C = new Il2CppStructArray<Color32>(v.Length); int j = 0; for (int k = 0; k <= K; k++) for (int n = 0; n <= N_; n++) { float e = -0.12f + (Mathf.PI / 2 + 0.12f) * Mathf.Pow(k / (float)K, 1.4f), a = 2 * Mathf.PI * n / N_; var d = new Vector3(Mathf.Cos(e) * Mathf.Sin(a), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Cos(a)); alba.Dir[j] = d; v[j++] = d * AlbaR; }
                var t = new Il2CppStructArray<int>(N_ * K * 6); int q = 0; for (int k = 0; k < K; k++) for (int n = 0; n < N_; n++) { int i = k * (N_ + 1) + n; foreach (int x in new[] { i, i + 1, i + N_ + 2, i, i + N_ + 2, i + N_ + 1 }) t[q++] = x; }
                Material Pintura(int cola, bool suma) { var m = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave, renderQueue = cola, color = Color.white }; m.SetInt("_SrcBlend", suma ? 5 : 1); m.SetInt("_DstBlend", suma ? 1 : 0); m.SetInt("_Cull", 0); m.SetInt("_ZWrite", 0); return m; }
                GameObject Pieza(string n, Mesh m, Material mt, Transform pa) { var g = new GameObject("SaikoMods_" + n) { layer = 1 }; g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mt; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; if (pa != null) g.transform.SetParent(pa, false); return g; }
                alba.Malla = new Mesh { hideFlags = HideFlags.HideAndDontSave }; alba.Malla.MarkDynamic(); alba.Malla.vertices = v; alba.Malla.colors32 = alba.C; alba.Malla.SetTriangles(t, 0); alba.Malla.bounds = new Bounds(Vector3.zero, Vector3.one * 2500); alba.Cielo = Pieza("alba", alba.Malla, Pintura(1000, false), null); alba.Cielo.transform.position = Camera.main.transform.position; cupula = alba.Cielo;
                Mesh Disco(float r, bool difuso) { const int L = 64; var vv = new Il2CppStructArray<Vector3>(L + 2); var cc = new Il2CppStructArray<Color32>(L + 2); var tt = new Il2CppStructArray<int>(L * 3); cc[0] = new Color32(255, 255, 255, 255); for (int n = 0; n <= L; n++) { float a = 2 * Mathf.PI * n / L; vv[n + 1] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0); cc[n + 1] = new Color32(255, 255, 255, (byte)(difuso ? 0 : 255)); } for (int n = 0; n < L; n++) { tt[n * 3] = 0; tt[n * 3 + 1] = n + 1; tt[n * 3 + 2] = n + 2; } var m = new Mesh { hideFlags = HideFlags.HideAndDontSave }; m.vertices = vv; m.colors32 = cc; m.SetTriangles(tt, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 800); return m; }
                alba.Sol = new GameObject("SaikoMods_sol"); alba.Sol.transform.SetParent(alba.Cielo.transform, false); alba.Halo = Pintura(1001, true); alba.Disco = Pintura(1002, false); Pieza("halo", Disco(120, true), alba.Halo, alba.Sol.transform); Pieza("disco", Disco(34, false), alba.Disco, alba.Sol.transform); Camera.main.cullingMask |= 1 << 1;
            }
            alba.De = N(p[1]); alba.A = N(p[2]); alba.T0 = Reloj; alba.Dur = O(3, 0); alba.Hecho = -1; Amanecer_();
        }
        static void Amanecer_()
        {
            if (alba == null) return; if (alba.Cielo == null) { alba = null; return; } float k = Mathf.Lerp(alba.De, alba.A, alba.Dur <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - alba.T0) / alba.Dur))); if (Mathf.Abs(k - alba.Hecho) < 0.0015f) return; alba.Hecho = k;
            float al = Mathf.Lerp(alba.Alto0, alba.Alto1, k); var sol = Quaternion.Euler(-al, alba.Rumbo, 0) * Vector3.forward; var plano = new Vector3(sol.x, 0, sol.z).normalized;
            var cenit = Mez(new Color(0.03f, 0.05f, 0.17f), new Color(0.20f, 0.34f, 0.66f), k); var medio = Mez(new Color(0.12f, 0.12f, 0.33f), new Color(0.66f, 0.46f, 0.62f), k); var borde = Mez(new Color(0.25f, 0.17f, 0.37f), new Color(0.93f, 0.60f, 0.54f), k); var brasa = Mez(new Color(0.62f, 0.27f, 0.28f), new Color(1.0f, 0.70f, 0.34f), k);
            for (int i = 0; i < alba.Dir.Length; i++)
            {
                var d = alba.Dir[i]; float e = Mathf.Clamp01(d.y), h = Mathf.Pow(Mathf.Clamp01(0.5f + 0.5f * Vector3.Dot(new Vector3(d.x, 0, d.z).normalized, plano)), 2.4f); var b = Mez(borde, brasa, h); var c = e < 0.20f ? Mez(b, medio, e / 0.20f) : Mez(medio, cenit, Mathf.Clamp01((e - 0.20f) / 0.55f)); float g = Mathf.Clamp01(Vector3.Dot(d, sol)); c += new Color(0.30f, 0.17f, 0.06f) * (Mathf.Pow(g, 16) * (0.25f + 0.75f * k)) + new Color(0.26f, 0.18f, 0.08f) * (Mathf.Pow(g, 120) * k); c.a = 1; alba.C[i] = c;
            }
            alba.Malla.colors32 = alba.C; alba.Sol.transform.localPosition = sol * (AlbaR - 15); alba.Sol.transform.rotation = Quaternion.LookRotation(sol); alba.Disco.color = Mez(new Color(1f, 0.52f, 0.28f), new Color(1.25f, 1.08f, 0.78f), k); alba.Halo.color = new Color(1f, 0.66f, 0.34f, 0.18f + 0.30f * k);
            foreach (var (l, _, _, _, _) in soles) if (l != null) { l.color = Mez(new Color(0.55f, 0.45f, 0.75f), new Color(1f, 0.66f, 0.40f), k); l.intensity = Mathf.Lerp(0.22f, 0.92f, k); l.transform.rotation = Quaternion.LookRotation(-sol + Vector3.down * Mathf.Lerp(0.30f, 0.16f, k)); }
            RenderSettings.ambientLight = Mez(new Color(0.24f, 0.25f, 0.46f), new Color(0.62f, 0.50f, 0.55f), k); RenderSettings.fogColor = Mez(new Color(0.27f, 0.21f, 0.42f), new Color(0.97f, 0.68f, 0.54f), k); Camera.main.backgroundColor = RenderSettings.fogColor; foreach (var (m, _) in tonos) if (m != null) m.color = Mez(new Color(0.85f, 0.80f, 1.10f), new Color(1.8f, 1.25f, 1.05f), k);
        }

        // tuerce personaje Hueso adelante derecha ladeo segundos: se suma a la animación, en los ejes del personaje
        class Torsion { public HumanBodyBones H; public Vector3 De, A; public float T0, Dur; } static readonly Dictionary<string, Torsion> torsiones = new();
        static Vector3 VaTorsion(Torsion t) => Vector3.Lerp(t.De, t.A, t.Dur <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - t.T0) / t.Dur)));
        static void Torcer()
        {
            foreach (var (n, t) in torsiones) { if (!actores.TryGetValue(n.Substring(0, n.IndexOf('/')), out var a) || a.G == null || a.A == null) continue; var b = a.A.GetBoneTransform(t.H); if (b == null) continue; var v = VaTorsion(t); if (v == Vector3.zero) continue; var q = a.G.transform.rotation; b.rotation = q * Quaternion.Euler(v) * Quaternion.Inverse(q) * b.rotation; }
        }
        static void QuitarAlbaCielo() { if (alba != null) { if (alba.Cielo != null) Object.Destroy(alba.Cielo); alba = null; } }
        static void QuitarAlba() { torsiones.Clear(); if (alba != null) { if (alba.Cielo != null) Object.Destroy(alba.Cielo); alba = null; } }
        static bool OrdenAlba(string[] p)
        {
            switch (p[0])
            {
                case "alba": PonerAlba(p); return true;
                case "tuerce": { string n = p[1] + "/" + p[2]; if (!torsiones.TryGetValue(n, out var t)) torsiones[n] = t = new Torsion { H = Hueso(p[2]) }; t.De = VaTorsion(t); t.A = new Vector3(N(p[3]), N(p[4]), N(p[5])); t.T0 = Reloj; t.Dur = p.Length > 6 ? N(p[6]) : 0; return true; }
            }
            return false;
        }
    }
}
