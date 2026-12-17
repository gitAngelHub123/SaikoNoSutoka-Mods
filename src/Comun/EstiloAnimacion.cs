// Estilos de animación: toma la postura ya calculada de cada cuerpo y cambia la MANERA de moverse (no lo que hace).
using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SaikoComun
{
    public static partial class Cine
    {
        static string estilo = "", estiloDe = ""; static float esA, esB; static int cortes;   // cortes: cuántas veces cambió el plano; ahí la postura se toma de nuevo, sin arrastrar la anterior
        class Pose { public Vector3 P; public Quaternion R; public Quaternion[] Q; public Pose(int n) { Q = new Quaternion[n]; } public void De(Pose o) { P = o.P; R = o.R; Array.Copy(o.Q, Q, Q.Length); } }
        class Titere { public Transform Cad; public Transform[] H; public int[] Hondo; public Pose Meta, Ve, A, B, Media; public Vector3 VP; public Vector3[] VQ; public Vector3 VR; public float T0 = -9, Prox = -9, Apl, VApl, AltAnt; public int Corte = -1; public bool Listo; public Vector3 Escala; } static readonly Dictionary<string, Titere> titeres = new();
        // estilo nombre [a] [b] [solo personaje]   |   estilo no
        static void PonerEstilo(string[] p) { QuitarEstilo(); estilo = p[1] == "no" ? "" : p[1]; esA = p.Length > 2 ? N(p[2]) : 0; esB = p.Length > 3 ? N(p[3]) : 0; estiloDe = p.Length > 4 ? p[4] : ""; }
        static void QuitarEstilo() { foreach (var (n, t) in titeres) if (t.Listo && actores.TryGetValue(n, out var a) && a.G != null) a.G.transform.localScale = t.Escala; titeres.Clear(); estilo = ""; }
        static void Estilizar(Actor a)
        {
            if (estilo == "" || a.G == null || a.A == null || (estiloDe != "" && estiloDe != a.Nombre) || a.G.transform.position.y < -30) return; float dt = Mathf.Max(Time.deltaTime, 1e-5f);
            if (!titeres.TryGetValue(a.Nombre, out var t))
            {
                t = new Titere { Escala = a.G.transform.localScale }; var l = new List<Transform>(); if (a.Propio != null) { t.Cad = a.Propio.H[a.Propio.Pelvis]; for (int i = 0; i < a.Propio.H.Length; i++) if (i != a.Propio.Pelvis && a.Propio.H[i] != null) l.Add(a.Propio.H[i]); } else { t.Cad = a.A.GetBoneTransform(HumanBodyBones.Hips); for (int b = 1; b < (int)HumanBodyBones.LastBone; b++) { if (b == (int)HumanBodyBones.LeftEye || b == (int)HumanBodyBones.RightEye || b == (int)HumanBodyBones.Jaw) continue; var x = a.A.GetBoneTransform((HumanBodyBones)b); if (x != null) l.Add(x); } }
                t.H = l.ToArray(); int n = t.H.Length; t.Hondo = new int[n]; for (int i = 0; i < n; i++) { int h = 0; for (var q = t.H[i].parent; q != null && q != t.Cad && h < 12; q = q.parent) h++; t.Hondo[i] = h; } t.Meta = new Pose(n); t.Ve = new Pose(n); t.A = new Pose(n); t.B = new Pose(n); t.Media = new Pose(n); t.VQ = new Vector3[n]; titeres[a.Nombre] = t;
            }
            var m = t.Meta; m.P = t.Cad.position; m.R = t.Cad.rotation; for (int i = 0; i < t.H.Length; i++) m.Q[i] = t.H[i].localRotation;
            bool nuevo = !t.Listo || t.Corte != cortes || (m.P - t.Ve.P).magnitude > 1.6f; if (nuevo) { t.Corte = cortes; t.Listo = true; t.Ve.De(m); t.A.De(m); t.B.De(m); t.Media.De(m); t.VP = t.VR = Vector3.zero; Array.Clear(t.VQ, 0, t.VQ.Length); t.T0 = Reloj; t.Prox = Reloj; t.Apl = t.VApl = 0; t.AltAnt = m.P.y; }
            var v = t.Ve; int N_ = t.H.Length;
            switch (estilo)
            {
                case "pasos":   // a = posturas por segundo, b = temblor de la mano que mueve al muñeco (grados)
                    if (Reloj >= t.Prox - 0.002f) { t.Prox = Mathf.Max(t.Prox + 1f / esA, Reloj); v.De(m); if (esB > 0) { for (int i = 0; i < N_; i++) v.Q[i] *= Quaternion.Euler(Azar(esB), Azar(esB), Azar(esB)); v.P += new Vector3(Azar(0.004f), Azar(0.002f), Azar(0.004f)) * esB; } } break;
                case "anime":   // pocas posturas: sostenidas cuando hay calma, más seguidas en la acción
                    if (Reloj >= t.Prox - 0.002f) { float cambio = (m.P - v.P).magnitude * 3f; for (int i = 0; i < N_; i++) cambio = Mathf.Max(cambio, Quaternion.Angle(v.Q[i], m.Q[i]) / 60f); t.Prox = Reloj + (cambio > 0.55f ? 1f / esA : 1f / esB); Exagera(t, m, v, 1.16f); } else t.Media.P = m.P; break;
                case "robot":   // a = duración de cada movimiento; parte, llega y se detiene en seco; espalda, muñecas y cuello rígidos
                    if (Reloj >= t.T0 + esA) { t.T0 = Reloj; t.A.De(v); t.B.De(m); t.B.R = Grados(m.R, 15); for (int i = 0; i < N_; i++) t.B.Q[i] = Grados(m.Q[i], Rigido(a, t, i) ? 30 : 18); }
                    { float u = Mathf.Clamp01((Reloj - t.T0) / (esA * 0.50f)); v.P = Vector3.Lerp(t.A.P, t.B.P, u); v.R = Quaternion.Slerp(t.A.R, t.B.R, u); for (int i = 0; i < N_; i++) v.Q[i] = Quaternion.Slerp(t.A.Q[i], t.B.Q[i], u); } break;
                case "mecanico":   // muñeco de cuerda: cada articulación espera a la anterior y gira a velocidad pareja, con un pequeño golpe al llegar
                    if (Reloj >= t.T0 + esA) { t.T0 = Reloj; t.A.De(v); t.B.De(m); }
                    { float u = Mathf.Clamp01((Reloj - t.T0) / esA); v.P = Vector3.Lerp(t.A.P, t.B.P, u); v.R = Quaternion.Slerp(t.A.R, t.B.R, u); for (int i = 0; i < N_; i++) { float d = Mathf.Min(t.Hondo[i], 5) * 0.12f, w = Mathf.Clamp01((u - d) / 0.34f), g = w >= 1 ? Mathf.Sin(Mathf.Clamp01((u - d - 0.34f) / 0.10f) * Mathf.PI) * 0.10f : 0; v.Q[i] = Quaternion.SlerpUnclamped(t.A.Q[i], t.B.Q[i], w + g); } } break;
                case "fluido":   // el cuerpo sigue a la cadera: cada parte llega un poco después, con inercia y sin golpes
                    Resorte(t, m, v, dt, 24f, 2.1f, esA > 0 ? esA : 0.92f); break;
                case "caricatura":   // exagerado, elástico, con rebote; el cuerpo se estira y se aplasta
                    bool cerca = camH != null || Camera.main.fieldOfView < 45f; Exagera(t, m, t.A, cerca ? 1.05f : 1.34f); Resorte(t, t.A, v, dt, 19f, 0.9f, cerca ? 0.7f : 0.34f); { float vy = (m.P.y - t.AltAnt) / dt; t.AltAnt = m.P.y; float quiere = Mathf.Clamp(vy * 0.10f, -0.30f, 0.26f); t.VApl += ((quiere - t.Apl) * 260f - t.VApl * 11f) * dt; t.Apl = Mathf.Clamp(t.Apl + t.VApl * dt, -0.32f, 0.32f); if (cerca) t.Apl = t.VApl = 0; if (a.Propio == null) { float e = 1 + t.Apl, z = 1 / Mathf.Sqrt(Mathf.Max(0.5f, e)); a.G.transform.localScale = Vector3.Scale(t.Escala, new Vector3(z, e, z)); } } break;
                case "terror":   // se queda quieta y de pronto ya está en otra postura; la cabeza da tirones
                    if (Reloj >= t.Prox) { float r = UnityEngine.Random.value; t.Prox = Reloj + (r < 0.45f ? 0.033f : r < 0.8f ? 0.12f : 0.26f); v.De(m); int c = IndiceCabeza(a, t); if (c >= 0 && UnityEngine.Random.value < 0.42f) v.Q[c] *= Quaternion.Euler(Azar(14), Azar(18), Azar(30)); if (UnityEngine.Random.value < 0.2f) for (int i = 0; i < N_; i++) if (t.Hondo[i] > 2) v.Q[i] *= Quaternion.Euler(Azar(7), Azar(7), Azar(7)); } break;
            }
            t.Cad.position = v.P; t.Cad.rotation = v.R; for (int i = 0; i < N_; i++) t.H[i].localRotation = v.Q[i];
        }
        static float Azar(float g) => (UnityEngine.Random.value * 2 - 1) * g;
        static Quaternion Grados(Quaternion q, float g) { var e = q.eulerAngles; return Quaternion.Euler(Mathf.Round(e.x / g) * g, Mathf.Round(e.y / g) * g, Mathf.Round(e.z / g) * g); }
        static bool Rigido(Actor a, Titere t, int i) { var n = t.H[i].name.ToLower(); return n.Contains("spine") || n.Contains("chest") || n.Contains("shoulder") || n.Contains("clavicle") || n.Contains("hand") || n.Contains("neck") || n.Contains("toe") || n.Contains("ball") || n.Contains("thumb") || n.Contains("index") || n.Contains("middle") || n.Contains("ring") || n.Contains("pinky"); }
        static int IndiceCabeza(Actor a, Titere t) { for (int i = 0; i < t.H.Length; i++) { var n = t.H[i].name.ToLower(); if (n.EndsWith("head")) return i; } return -1; }
        // empuja la postura más allá del promedio reciente: los gestos se leen mejor
        static void Exagera(Titere t, Pose m, Pose v, float f) { float k = 0.10f; v.P = m.P; v.R = m.R; for (int i = 0; i < t.H.Length; i++) { t.Media.Q[i] = Quaternion.Slerp(t.Media.Q[i], m.Q[i], k); v.Q[i] = Quaternion.SlerpUnclamped(t.Media.Q[i], m.Q[i], t.Hondo[i] > 6 ? 1f : f); } }
        static void Resorte(Titere t, Pose m, Pose v, float dt, float om, float baja, float z)
        {
            int pasos = Mathf.Max(1, Mathf.CeilToInt(dt / 0.009f)); float h = dt / pasos;
            for (int s = 0; s < pasos; s++)
            {
                float o = om * 1.25f; t.VP += ((m.P - v.P) * (o * o) - t.VP * (2 * z * o)) * h; v.P += t.VP * h; Giro(ref v.R, ref t.VR, m.R, o, Mathf.Max(z, 0.6f), h);
                for (int i = 0; i < t.H.Length; i++) Giro(ref v.Q[i], ref t.VQ[i], m.Q[i], Mathf.Max(8f, om - baja * Mathf.Min(t.Hondo[i], 7)), z, h);
            }
        }
        static void Giro(ref Quaternion q, ref Vector3 w, Quaternion meta, float o, float z, float h)
        {
            var d = meta * Quaternion.Inverse(q); if (d.w < 0) d = new Quaternion(-d.x, -d.y, -d.z, -d.w); d.ToAngleAxis(out float g, out var e); if (float.IsInfinity(e.x) || float.IsNaN(e.x)) e = Vector3.zero; var err = e * (g * Mathf.Deg2Rad); w += (err * (o * o) - w * (2 * z * o)) * h; float mag = w.magnitude * h; if (mag > 1e-6f) q = (Quaternion.AngleAxis(mag * Mathf.Rad2Deg, w.normalized) * q).normalized;
        }
        // impacto cuadros : el golpe se marca con cuadros en blanco y negro invertidos, como en el anime
        static int impactos; static bool impactoPuesto; static UnityEngine.PostProcessing.ColorGradingModel.Settings impactoAntes;
        static void Impacto() { if (perfil == null) return; if (impactos <= 0) { if (impactoPuesto) { perfil.colorGrading.settings = impactoAntes; impactoPuesto = false; } return; } if (!impactoPuesto) { impactoAntes = perfil.colorGrading.settings; impactoPuesto = true; } impactos--; var s = perfil.colorGrading.settings; var k = s.basic; k.saturation = 0; k.contrast = 2f; k.postExposure = impactos % 2 == 0 ? 2.6f : -0.6f; s.basic = k; perfil.colorGrading.settings = s; }
        static readonly List<(Material m, float o)> contornos = new(); static void QuitarContorno() { for (int i = contornos.Count - 1; i >= 0; i--) if (contornos[i].m != null) contornos[i].m.SetFloat("_OutlineWidth", contornos[i].o); contornos.Clear(); }
        static bool OrdenEstilo(string[] p)
        {
            switch (p[0])
            {
                case "estilo": PonerEstilo(p); return true;
                case "impacto": impactos = (int)N(p[1]); return true;
                case "contorno": { float f = N(p[1]); foreach (var a in actores.Values) if (a.G != null) foreach (var r in a.G.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.materials) if (m != null && m.HasProperty("_OutlineWidth")) { float o = m.GetFloat("_OutlineWidth"); contornos.Add((m, o)); m.SetFloat("_OutlineWidth", o * f); } return true; }
            }
            return false;
        }
    }
}
