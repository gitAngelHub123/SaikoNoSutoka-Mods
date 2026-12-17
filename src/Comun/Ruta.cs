// Recorridos a pie: el personaje corre por una línea de puntos, dobla las esquinas en curva y sube o baja siguiendo el piso real.
using System.Collections.Generic;
using UnityEngine;

namespace SaikoComun
{
    public static partial class Cine
    {
        class Recorrido { public List<Vector3> P = new(); public List<float> L = new(); public float V, Y, S, Freno = 1, Incl, Ritmo = 1; } static readonly Dictionary<string, Recorrido> recorridos = new();
        // ruta personaje velocidad alturaInicial  x z  x z ...
        static void Recorrer(Actor a, string[] p)
        {
            var r = new Recorrido { V = N(p[2]), Ritmo = a.A.speed }; float y0 = N(p[3]), l = 0; for (int i = 4; i + 1 < p.Length; i += 2) { var q = Local(p[i], "0", p[i + 1]); if (r.P.Count > 0) l += (q - r.P[^1]).magnitude; r.P.Add(q); r.L.Add(l); } r.Y = escena.y + y0; a.Dur = 0; a.Colocado = true; a.G.SetActive(true); recorridos[a.Nombre] = r; EnRuta(a, r, true);
        }
        static Vector3 Punto(Recorrido r, float s) { if (s <= 0) return r.P[0] + (r.P[0] - r.P[1]).normalized * -s; for (int i = 1; i < r.P.Count; i++) if (s <= r.L[i]) return Vector3.Lerp(r.P[i - 1], r.P[i], (s - r.L[i - 1]) / (r.L[i] - r.L[i - 1])); return r.P[^1]; }
        static Vector3 Curva(Recorrido r, float s) { var v = Vector3.zero; for (int i = -2; i <= 2; i++) v += Punto(r, Mathf.Min(s + i * 0.32f, r.L[^1])); return v / 5f; }
        static float PisoEn(Vector3 q, float y) { float piso = float.MinValue; foreach (var h in Physics.RaycastAll(new Vector3(q.x, y + 1.0f, q.z), Vector3.down, 4f)) if (!h.collider.isTrigger && h.normal.y > 0.5f && h.point.y > piso && h.collider.GetComponentInParent<Animator>() == null) piso = h.point.y; return piso > float.MinValue ? piso : y; }
        static void EnRuta(Actor a, Recorrido r, bool ya)
        {
            // en los peldaños va más lento y se echa hacia adelante, como cualquiera que sube corriendo
            if (!ya) { float sube = (PisoEn(Curva(r, r.S + 0.45f), r.Y) - PisoEn(Curva(r, r.S - 0.20f), r.Y)) / 0.65f, k = 1 - Mathf.Exp(-Time.deltaTime * 9f); bool esc = Mathf.Abs(sube) > 0.25f; r.Freno = Mathf.Lerp(r.Freno, esc ? 0.55f : 1f, k); r.Incl = Mathf.Lerp(r.Incl, esc ? 5f : 0f, k); r.S = Mathf.Min(r.S + Time.deltaTime * r.V * r.Freno, r.L[^1]); a.A.speed = r.Ritmo * Mathf.Lerp(1.12f, 1f, (r.Freno - 0.55f) / 0.45f); }
            float s = r.S; var q = Curva(r, s); float piso = PisoEn(q, r.Y);
            if (piso > float.MinValue) r.Y = ya ? piso : Mathf.Lerp(r.Y, piso, 1 - Mathf.Exp(-Time.deltaTime * 13f)); var d = Curva(r, Mathf.Min(s + 0.30f, r.L[^1])) - Curva(r, s - 0.30f); d.y = 0; q.y = r.Y - 0.05f; a.G.transform.position = a.Pos = a.Meta = q; if (d.sqrMagnitude > 1e-5f) { a.Giro = a.MetaGiro = Quaternion.LookRotation(d).eulerAngles.y; a.G.transform.rotation = Quaternion.Euler(r.Incl, a.Giro, 0); }
        }
    }
}
