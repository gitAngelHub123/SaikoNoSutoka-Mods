// Transiciones sin saltos: el cuerpo viaja de la última postura que se vio a la nueva, aunque cambie de animación, de lugar o de giro.
using System.Collections.Generic;
using UnityEngine;

namespace SaikoComun
{
    public static partial class Cine
    {
        class Fundido { public float T0, Dur; public Quaternion R; public Vector3 P, Largo; public (Transform t, Quaternion q)[] L; public bool Aqui; } static readonly Dictionary<string, Fundido> fundidos = new();
        class Rampa { public Animator A; public string N; public float De, A_, T0, Dur; } static readonly List<Rampa> rampas = new();
        // funde personaje segundos [aqui]: "aqui" = la postura nueva parte con la cadera donde estaba
        static void Fundir(Actor a, float dur, bool aqui)
        {
            var h = a.A.GetBoneTransform(HumanBodyBones.Hips); var c = a.A.GetBoneTransform(HumanBodyBones.Head); var l = new List<(Transform, Quaternion)>(); for (int b = 1; b < (int)HumanBodyBones.LastBone; b++) { var t = a.A.GetBoneTransform((HumanBodyBones)b); if (t != null) l.Add((t, t.localRotation)); }
            fundidos[a.Nombre] = new Fundido { T0 = Reloj, Dur = Mathf.Max(0.02f, dur), R = h.rotation, P = h.position, Largo = (c.position - h.position).normalized, L = l.ToArray(), Aqui = aqui };
        }
        static void AplicarFundidos()
        {
            List<string> fin = null;
            foreach (var (n, f) in fundidos)
            {
                if (!actores.TryGetValue(n, out var a) || a.G == null || Reloj - f.T0 >= f.Dur) { (fin ??= new()).Add(n); continue; } var h = a.A.GetBoneTransform(HumanBodyBones.Hips); float k = (Reloj - f.T0) / f.Dur; k = k * k * k * (k * (k * 6 - 15) + 10);
                if (f.Aqui) { if (k <= 0) { } else { f.Aqui = false; var d = f.P - h.position; d.y = 0; a.Pos += d; a.Meta += d; a.G.transform.position += d; } }
                var r = h.rotation; var p = h.position; var dif = r * Quaternion.Inverse(f.R); float ang = Quaternion.Angle(r, f.R);
                if (ang > 130) { var g = Quaternion.AngleAxis(180, f.Largo); var resto = r * Quaternion.Inverse(g * f.R); h.rotation = Quaternion.Slerp(Quaternion.identity, resto, k) * Quaternion.AngleAxis(180 * k, f.Largo) * f.R; p = Vector3.Lerp(f.P, p, k) + Vector3.up * 0.10f * Mathf.Sin(k * Mathf.PI); }   // se da vuelta rodando sobre su costado
                else { h.rotation = Quaternion.Slerp(f.R, r, k); p = Vector3.Lerp(f.P, p, k); } h.position = p;
                foreach (var (t, q) in f.L) if (t != null) t.localRotation = Quaternion.Slerp(q, t.localRotation, k);
            }
            if (fin != null) foreach (var n in fin) fundidos.Remove(n);
        }
        static void AplicarRampas() { for (int i = rampas.Count - 1; i >= 0; i--) { var r = rampas[i]; if (r.A == null) { rampas.RemoveAt(i); continue; } float k = Mathf.Clamp01((Reloj - r.T0) / r.Dur); r.A.SetFloat(r.N, Mathf.Lerp(r.De, r.A_, Mathf.SmoothStep(0, 1, k))); if (k >= 1) rampas.RemoveAt(i); } }
        static void Valor(Animator a, string n, float v, float s) { rampas.RemoveAll(r => r.A == a && r.N == n); if (s <= 0) { a.SetFloat(n, v); return; } rampas.Add(new Rampa { A = a, N = n, De = a.GetFloat(n), A_ = v, T0 = Reloj, Dur = s }); }
    }
}
