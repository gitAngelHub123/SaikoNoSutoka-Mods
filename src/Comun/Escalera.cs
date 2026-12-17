// Subir corriendo como una persona: cada pie busca su peldaño, el tronco se inclina y gira, y la mano se toma de la baranda, se impulsa y la suelta.
using System.Collections.Generic;
using UnityEngine;

namespace SaikoComun
{
    public static partial class Cine
    {
        class Subida { public float K, PisoI = -999, PisoD = -999, T0 = -9; public bool Tomada; public Vector3 G, Desde; public int Seg = -1; public float Mano; public Vector3? AlcI; } static readonly Dictionary<string, Subida> subidas = new(); static readonly Dictionary<string, List<(Vector3 a, Vector3 b)>> barandas = new();
        // baranda personaje x y z  x y z : un tramo de pasamanos, en el sentido en que sube
        static void Baranda(string[] p) { if (p[2] == "no") { barandas.Remove(p[1]); return; } if (!barandas.TryGetValue(p[1], out var l)) barandas[p[1]] = l = new(); l.Add((Local(p[2], p[3], p[4]), Local(p[5], p[6], p[7]))); }
        static void Subir(Actor a, Cuerpo c)
        {
            if (!recorridos.TryGetValue(a.Nombre, out var r)) { if (subidas.TryGetValue(a.Nombre, out var v)) { subidas.Remove(a.Nombre); a.MetaDer = 0; a.CodoDer = null; c.PunoMetaD = 0; if (v.AlcI.HasValue) a.AlcIzq = v.AlcI; } return; } if (!subidas.TryGetValue(a.Nombre, out var s)) subidas[a.Nombre] = s = new Subida { AlcI = a.AlcIzq };
            float dt = Time.deltaTime; s.K = Mathf.MoveTowards(s.K, r.Freno < 0.9f ? 1 : 0, dt * 5f); float fase = a.A.GetCurrentAnimatorStateInfo(0).normalizedTime * Mathf.PI * 2, onda = Mathf.Sin(fase - 1.7f), doble = Mathf.Sin(fase * 2); var g = a.G.transform; var ade = Vector3.ProjectOnPlane(g.forward, Vector3.up).normalized; var der = Vector3.Cross(Vector3.up, ade); float raiz = g.position.y + 0.05f;
            // tronco: se echa adelante, gira los hombros y bambolea con cada paso
            float incl = Mathf.Lerp(5f, 17f, s.K), gira = Mathf.Lerp(5f, 11f, s.K) * onda, ladea = Mathf.Lerp(1.5f, 5f, s.K) * onda; foreach (var n in new[] { "spine_01", "spine_02", "spine_03" }) { int i = c.I(n); if (i >= 0) c.H[i].rotation = Quaternion.AngleAxis(incl / 3f, der) * Quaternion.AngleAxis(gira / 3f, Vector3.up) * Quaternion.AngleAxis(ladea / 3f, ade) * c.H[i].rotation; }
            { int i = c.I("head"); if (i >= 0) c.H[i].rotation = Quaternion.AngleAxis(-incl * 0.75f, der) * Quaternion.AngleAxis(-gira * 0.8f, Vector3.up) * c.H[i].rotation; }
            // pies: cada uno sobre su peldaño; el que viaja levanta la rodilla para no tropezar
            if (s.K > 0.01f)
            {
                var pel = c.H[c.Pelvis]; pel.position += Vector3.up * (-0.05f + 0.035f * doble) * s.K;
                foreach (bool z in new[] { true, false })
                {
                    string q = z ? "_l" : "_r"; int im = c.I("thigh" + q), ir = c.I("calf" + q), ip = c.I("foot" + q); if (im < 0 || ir < 0 || ip < 0) continue; var P = c.H[ip]; var f = P.position; float alto = Mathf.Max(0, f.y - raiz - 0.13f); bool vuela = alto > 0.07f; float piso = PisoEn(f + ade * 0.06f, raiz + 0.3f); if (vuela) piso = Mathf.Max(piso, PisoEn(f + ade * 0.30f, raiz + 0.3f)); ref float ac = ref (z ? ref s.PisoI : ref s.PisoD); ac = ac < -900 ? piso : Mathf.Lerp(ac, piso, 1 - Mathf.Exp(-dt * (vuela ? 16f : 26f)));
                    var meta = new Vector3(f.x, ac + 0.13f + alto * 0.9f, f.z) + ade * 0.04f; var rot = P.rotation; DosHuesos(c.H[im], c.H[ir], P, Vector3.Lerp(f, meta, s.K), ade + Vector3.up * 0.25f); P.rotation = rot;
                }
            }
            else s.PisoI = s.PisoD = -999;
            // mano derecha: toma la baranda adelante, el cuerpo pasa, la suelta y la vuelve a tomar
            var b = g.position + Vector3.up * 1.1f; int seg = -1; float tp = 0; Vector3 dir = Vector3.zero; if (barandas.TryGetValue(a.Nombre, out var L)) for (int i = 0; i < L.Count; i++) { var d = L[i].b - L[i].a; float len = d.magnitude; d /= len; float t = Vector3.Dot(b + ade * 0.42f - L[i].a, d); var pu = L[i].a + d * Mathf.Clamp(t, 0, len); if (t > -0.15f && t < len + 0.25f && Vector3.Distance(new Vector3(pu.x, 0, pu.z), new Vector3(b.x, 0, b.z)) < 1.25f && Vector3.Dot(d, ade) > 0.5f) { seg = i; tp = Mathf.Clamp(t, 0, len); dir = d; } }
            if (seg >= 0) { var nuevo = L[seg].a + dir * tp; if (!s.Tomada || s.Seg != seg) { s.Tomada = true; s.Seg = seg; s.G = nuevo; s.T0 = Reloj; s.Desde = c.H[c.I("hand_r")].position; } else if (Vector3.Dot(b - s.G, dir) > 0.18f && (nuevo - s.G).magnitude > 0.25f) { s.Desde = s.G; s.G = nuevo; s.T0 = Reloj; } }
            else s.Tomada = false;
            s.Mano = Mathf.MoveTowards(s.Mano, s.Tomada ? 1 : 0, dt * 7f); if (s.Mano > 0) { float v = Mathf.Clamp01((Reloj - s.T0) / 0.16f); var m = Vector3.Lerp(s.Desde, s.G, Mathf.SmoothStep(0, 1, v)) + (Vector3.up * 0.10f - der * 0.04f) * Mathf.Sin(v * Mathf.PI) + Vector3.up * 0.045f; a.AlcDer = Quaternion.Inverse(g.rotation) * (m - g.position); a.CodoDer = new Vector3(0.9f, -0.5f, -0.5f); c.PunoMetaD = v > 0.75f ? 0.7f : 0.15f; } a.MetaDer = a.PesoDer = s.Mano;
            // la linterna rebota con la carrera
            if (s.AlcI.HasValue) a.AlcIzq = s.AlcI.Value + new Vector3(0.03f * onda, 0.035f * doble + 0.05f * s.K, 0.06f * onda);
        }
    }
}
