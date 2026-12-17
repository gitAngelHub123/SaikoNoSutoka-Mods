// El cuerpo se apoya de verdad: se busca su punto más bajo (malla ya deformada, no huesos) y se lo deja justo sobre el piso. Las manos tampoco lo atraviesan.
using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SaikoComun
{
    public static partial class Cine
    {
        class Apoyo { public float Piso, Corr, Meta = 1, Peso, Rapidez = 5; public List<(SkinnedMeshRenderer r, Mesh m)> Mallas = new(); } static readonly Dictionary<string, Apoyo> apoyos = new(); static readonly System.Diagnostics.Stopwatch cronoSuelo = new(); static int vecesSuelo;
        // apoya personaje altura [rapidez] : altura del piso medida desde la escena   |   apoya personaje no
        static void Apoyar(Actor a, string[] p)
        {
            if (p[2] == "no") { if (apoyos.TryGetValue(a.Nombre, out var q)) q.Meta = 0; return; }
            if (!apoyos.TryGetValue(a.Nombre, out var s)) { s = new Apoyo(); bool solo = a.Nombre == "yo"; foreach (var r in a.G.GetComponentsInChildren<SkinnedMeshRenderer>(false)) if (r.enabled && r.sharedMesh != null && (!solo || r.name == "Plane" || r.name == "foot")) s.Mallas.Add((r, new Mesh { hideFlags = HideFlags.HideAndDontSave })); apoyos[a.Nombre] = s; }
            s.Piso = escena.y + N(p[2]); s.Meta = 1; s.Rapidez = p.Length > 3 ? N(p[3]) : 5;
        }
        static unsafe float MasBajo(Apoyo s)
        {
            float min = 999; foreach (var (r, m) in s.Mallas)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue; r.BakeMesh(m); var v = m.vertices; int n = v.Length; if (n == 0) continue; var q = r.transform.rotation; var f = Vector3.zero; f.x = 2 * (q.x * q.y + q.w * q.z); f.y = 1 - 2 * (q.x * q.x + q.z * q.z); f.z = 2 * (q.y * q.z - q.w * q.x); float py = r.transform.position.y, b = 999;
                var e = (float*)(v.Pointer + 4 * IntPtr.Size); for (int i = 0; i < n; i++, e += 3) { float y = f.x * e[0] + f.y * e[1] + f.z * e[2]; if (y < b) b = y; } min = Mathf.Min(min, py + b);
            }
            return min;
        }
        static void AplicarSuelo(float dt)
        {
            foreach (var (n, s) in apoyos)
            {
                if (!actores.TryGetValue(n, out var a) || a.G == null || a.A == null) continue; s.Peso = Mathf.MoveTowards(s.Peso, s.Meta, dt * 6f); if (s.Peso <= 0) { s.Corr = 0; continue; }
                cronoSuelo.Start(); float min = MasBajo(s); cronoSuelo.Stop(); if (++vecesSuelo == 200) { MelonLogger.Msg($"Cine: apoyar el cuerpo toma {cronoSuelo.Elapsed.TotalMilliseconds / 200:F2} ms"); } if (min > 900) continue;
                float falta = s.Piso - min; s.Corr = falta > s.Corr ? Mathf.Lerp(s.Corr, falta, 1 - Mathf.Exp(-dt * 30f)) : Mathf.Lerp(s.Corr, falta, 1 - Mathf.Exp(-dt * s.Rapidez));   // hundido: se corrige al tiro; en el aire: baja suave, para no matar el rebote al correr
                var h = a.A.GetBoneTransform(HumanBodyBones.Hips); h.position += Vector3.up * (s.Corr * s.Peso);
            }
        }
        // manos y antebrazos por encima del piso
        static void AplicarManosSuelo()
        {
            foreach (var (n, s) in apoyos)
            {
                if (s.Peso <= 0 || !actores.TryGetValue(n, out var a) || a.G == null || a.A == null || a.Propio != null) continue;
                foreach (bool z in new[] { true, false })
                {
                    var H = a.A.GetBoneTransform(z ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand); var B = a.A.GetBoneTransform(z ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm); float baja = H.position.y - 0.035f; for (int b = 0; b < 15; b++) { var t = a.A.GetBoneTransform((HumanBodyBones)((int)(z ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal) + b)); if (t != null) baja = Mathf.Min(baja, t.position.y - 0.016f); }
                    float sube = (s.Piso - baja) * s.Peso; if (sube > 0.002f) { var qh = H.rotation; Brazo(a, z, H.position + Vector3.up * Mathf.Min(sube, 0.9f), 1); H.rotation = qh; } if (B.position.y - 0.05f < s.Piso) { var A = a.A.GetBoneTransform(z ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm); var d = B.position - A.position; var m = d + Vector3.up * ((s.Piso + 0.05f - B.position.y) * s.Peso); var mano = H.position; var qh = H.rotation; A.rotation = Quaternion.FromToRotation(d, m) * A.rotation; B.rotation = Quaternion.FromToRotation(H.position - B.position, mano - B.position) * B.rotation; H.rotation = qh; }
                }
            }
        }
        static void QuitarSuelo() { foreach (var s in apoyos.Values) foreach (var (_, m) in s.Mallas) if (m != null) UnityEngine.Object.Destroy(m); apoyos.Clear(); cronoSuelo.Reset(); vecesSuelo = 0; }
    }
}
