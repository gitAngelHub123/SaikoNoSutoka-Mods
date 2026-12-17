// Lenguaje de película: cámara de grúa que vuela por puntos sin detenerse, foco que viaja, cámara lenta gradual, franjas que se abren, viñeta y grano, luces que fallan.
using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SaikoComun
{
    public static partial class Cine
    {
        static readonly List<(float t, Vector3 p, Vector3 m, float f)> vuelo = new(); static float vueloT0; static bool vueloLanzado; static Actor miraActor; static HumanBodyBones miraHueso; static float miraRapidez; static Vector3 miraPunto; static bool miraLista; static Actor ojosDe; static float franjasMeta = 1;
        static float tiDe = 1, tiA = 1, tiT0, tiDur; static readonly Dictionary<string, (float baseI, float sem)> fallan = new(); static float focoDe, focoViajeT0 = -9, focoViajeDur; static UnityEngine.PostProcessing.GrainModel grano; static UnityEngine.PostProcessing.GrainModel.Settings granoAntes; static bool granoOn;
        static bool OrdenPelicula(string[] p)
        {
            float O(int i, float d) => p.Length > i ? N(p[i]) : d;
            switch (p[0])
            {
                // vuelo t  x y z  mx my mz  apertura : un punto por línea; "vuelo 0" empieza uno nuevo
                case "vuelo": { float t = N(p[1]); if (t <= 0) { vuelo.Clear(); miraActor = ojosDe = null; vueloT0 = Reloj; vueloLanzado = p.Length > 9 && p[9] == "lanzado"; } var a = Local(p[2], p[3], p[4]); var b = Local(p[5], p[6], p[7]); if (t <= 0) { Camara(a, b, N(p[8]), 0); } vuelo.Add((t, a, b, N(p[8]))); return true; }
                case "ojos_de": ojosDe = p[1] == "no" ? null : Act(p[1]); return true;   // ojos_de personaje: la cámara del vuelo va en sus ojos (primera persona)
                case "sin_cabeza": { var h = Act(p[1]).A.GetBoneTransform(HumanBodyBones.Head); if (h != null) h.localScale = Vector3.one * (p[2] == "1" ? 0.001f : 1f); return true; }
                case "sigue": miraActor = Act(p[1]); miraHueso = Hueso(p[2]); miraRapidez = O(3, 6); miraLista = false; return true;   // sigue personaje hueso [rapidez]: la cámara del vuelo gira suave para no perderlo
                case "franjas": franjasMeta = p[1] == "si" ? 1 : 0; if (p.Length > 2) franjas = franjasMeta; sinFranjas = false; return true;   // franjas si|no [ya]
                case "lento": tiDe = Time.timeScale; tiA = N(p[1]); tiT0 = RelojReal; tiDur = Mathf.Max(0.01f, O(2, 0.2f)); tiempoMeta = tiA; return true;   // lento velocidad [segundos reales]
                case "falla": { if (p[2] == "no") { if (fallan.TryGetValue(p[1], out var v) && luces.TryGetValue(p[1], out var l) && l != null) l.intensity = v.baseI; fallan.Remove(p[1]); } else if (luces.TryGetValue(p[1], out var q) && q != null) fallan[p[1]] = (q.intensity, fallan.Count * 7.3f + 1); return true; }   // falla luz si|no
                case "pelicula": { if (perfil == null) return true; var s = perfil.vignette.settings; s.mode = UnityEngine.PostProcessing.VignetteModel.Mode.Classic; s.color = Color.black; s.center = new Vector2(0.5f, 0.5f); s.intensity = N(p[1]); s.smoothness = 0.55f; s.roundness = 1; perfil.vignette.settings = s; perfil.vignette.enabled = N(p[1]) > 0; if (grano == null && perfil.grain != null) { grano = perfil.grain; granoAntes = grano.settings; granoOn = grano.enabled; } if (grano != null) { var g = grano.settings; g.colored = false; g.intensity = O(2, 0); g.size = 1.1f; g.luminanceContribution = 0.75f; grano.settings = g; grano.enabled = O(2, 0) > 0; } return true; }   // pelicula viñeta grano
            }
            return false;
        }
        static void ActualizarPelicula()
        {
            if (tiDur > 0) { float k = Mathf.Clamp01((RelojReal - tiT0) / tiDur); Time.timeScale = Mathf.Lerp(tiDe, tiA, Mathf.SmoothStep(0, 1, k)); if (k >= 1) tiDur = 0; }
            foreach (var (n, v) in fallan) if (luces.TryGetValue(n, out var l) && l != null) { float r = Mathf.PerlinNoise(Reloj * 6.5f, v.sem), q = Mathf.PerlinNoise(Reloj * 23f, v.sem + 3); l.intensity = v.baseI * (r > 0.52f ? 1 : r > 0.40f ? (q > 0.5f ? 0.85f : 0.15f) : 0.04f); }
        }
        static bool Volar(out Vector3 p, out Vector3 m, out float f)
        {
            p = m = Vector3.zero; f = 50; int n = vuelo.Count; if (n == 0) return false; float t = Reloj - vueloT0; int i = 0; while (i < n - 2 && t > vuelo[i + 1].t) i++; if (n == 1) { (_, p, m, f) = vuelo[0]; return true; }
            var A = vuelo[i]; var B = vuelo[i + 1]; float h = B.t - A.t, u = Mathf.Clamp01((t - A.t) / h), u2 = u * u, u3 = u2 * u; float a = 2 * u3 - 3 * u2 + 1, b = u3 - 2 * u2 + u, c = -2 * u3 + 3 * u2, d = u3 - u2;
            Vector3 T(int k, bool mira) { if (k <= 0 && vueloLanzado) return ((mira ? vuelo[1].m : vuelo[1].p) - (mira ? vuelo[0].m : vuelo[0].p)) / (vuelo[1].t - vuelo[0].t); if (k <= 0 || k >= n - 1) return Vector3.zero; var x = vuelo[k - 1]; var y = vuelo[k + 1]; return ((mira ? y.m : y.p) - (mira ? x.m : x.p)) / (y.t - x.t); }
            p = A.p * a + T(i, false) * (b * h) + B.p * c + T(i + 1, false) * (d * h); m = A.m * a + T(i, true) * (b * h) + B.m * c + T(i + 1, true) * (d * h); f = Mathf.Lerp(A.f, B.f, Mathf.SmoothStep(0, 1, u));
            if (miraActor != null && miraActor.G != null) { var o = HuesoDe(miraActor, miraHueso).position; miraPunto = miraLista ? Vector3.Lerp(miraPunto, o, 1 - Mathf.Exp(-Time.deltaTime * miraRapidez)) : o; miraLista = true; m = miraPunto; }
            if (ojosDe != null && ojosDe.G != null) { var o = HuesoDe(ojosDe, HumanBodyBones.Head); var hacia = (m - o.position).normalized; p = o.position + Vector3.up * 0.10f + hacia * 0.06f; } return true;
        }
        static void QuitarPelicula() { vuelo.Clear(); miraActor = ojosDe = null; fallan.Clear(); tiDur = 0; franjasMeta = 1; focoViajeT0 = -9; if (grano != null) { try { grano.settings = granoAntes; grano.enabled = granoOn; } catch (Exception e) { MelonLogger.Warning("Cine: grano: " + e.Message); } grano = null; } }
    }
}
