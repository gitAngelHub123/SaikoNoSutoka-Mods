// Movimiento capturado: direcciones de cada hueso (tronco, hombros, brazos, manos, cabeza), cuadro por cuadro, encima de las piernas de la animación del juego.
using System;
using System.IO;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SaikoComun
{
    public static partial class Cine
    {
        class Toma { public int N, K; public Vector3[] V; public Vector3 En(float c, int k, bool vuelta = false) { if (!vuelta) c = Mathf.Clamp(c, 0, N - 1.001f); int i = (int)c, j = vuelta ? (i + 1) % N : Mathf.Min(N - 1, i + 1); i %= N; return Vector3.Slerp(V[i * K + k], V[j * K + k], c - (int)c); } }
        class Puesta { public Toma T; public float T0, Ini, Fin, Vel, Peso, Meta, PesoVel; public bool Ciclo, Cabeza; public float Giro; public Animator Fase; public Toma Antes; public float AntesC, Cruce, CruceDur; }
        static readonly Dictionary<string, Toma> tomas = new(); static readonly Dictionary<string, Puesta> puestas = new();
        static Toma TomaDe(string f)
        {
            if (tomas.TryGetValue(M + f, out var t)) return t; var b = File.ReadAllBytes(Recursos.Ruta(M, f)); t = new Toma { N = BitConverter.ToInt32(b, 4), K = BitConverter.ToInt32(b, 8) }; t.V = new Vector3[t.N * t.K];
            for (int i = 0; i < t.V.Length; i++) t.V[i] = new Vector3(BitConverter.ToSingle(b, 12 + i * 12), BitConverter.ToSingle(b, 16 + i * 12), BitConverter.ToSingle(b, 20 + i * 12)); return tomas[M + f] = t;
        }
        // captura personaje archivo [desde s] [hasta s] [velocidad] [mezcla s] [ciclo 0|1] [cabeza 0|1] [cabeceo en grados: negativo = echado hacia atrás]   |   captura personaje no [s]
        static void Capturar(string[] p)
        {
            float O(int i, float d) => p.Length > i ? N(p[i]) : d;
            if (p[2] == "no") { if (puestas.TryGetValue(p[1], out var q)) { q.Meta = 0; q.PesoVel = 1f / Mathf.Max(0.02f, O(3, 0.3f)); } return; }
            var ac = Act(p[1]); if (!ac.TieneCara) Mirada(ac, 0); var t = TomaDe(p[2]); float mez = Mathf.Max(0.02f, O(6, 0.3f)), fin = O(4, 0); var n = new Puesta { T = t, T0 = Reloj, Ini = O(3, 0) * 30f, Fin = fin > 0 ? Mathf.Min(fin * 30f, t.N - 1) : t.N - 1, Vel = O(5, 1), Meta = 1, PesoVel = 1f / mez, Ciclo = O(7, 0) > 0, Cabeza = O(8, 1) > 0, Giro = O(9, 0), Fase = O(5, 1) < 0 ? ac.A : null };   // velocidad negativa = va con la fase de las piernas, no con el reloj
            if (puestas.TryGetValue(p[1], out var v) && v.Peso > 0.05f) { n.Peso = v.Peso; n.Antes = v.T; n.AntesC = Cuadro(v); n.Cruce = Reloj; n.CruceDur = mez; } puestas[p[1]] = n;
        }
        static float Cuadro(Puesta c) { if (c.Fase != null) return Mathf.Repeat(c.Fase.GetCurrentAnimatorStateInfo(0).normalizedTime, 1) * c.T.N; float x = (Reloj - c.T0) * 30f * c.Vel, L = Mathf.Max(1, c.Fin - c.Ini); if (c.Ciclo) { x = Mathf.PingPong(x, L); float u = x / L; x = Mathf.Lerp(x, Mathf.SmoothStep(0, 1, u) * L, 0.5f); } else x = Mathf.Clamp(x, 0, L); return c.Ini + x; }
        static void AplicarCapturas(float dt)
        {
            foreach (var (nom, c) in puestas)
            {
                c.Peso = Mathf.MoveTowards(c.Peso, c.Meta, dt * c.PesoVel); if (c.Peso <= 0 || !actores.TryGetValue(nom, out var a) || a.G == null || a.A == null) continue; float w = Mathf.SmoothStep(0, 1, c.Peso), cu = Cuadro(c), x = c.Antes != null ? Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - c.Cruce) / c.CruceDur)) : 1; var g = a.G.transform.rotation;
                Vector3 D(int k) { var v = c.T.En(cu, k, c.Fase != null); if (x < 1) v = Vector3.Slerp(c.Antes.En(c.AntesC, k), v, x); return g * (Quaternion.AngleAxis(c.Giro, Vector3.right) * v); }
                Transform H(HumanBodyBones b) => a.A.GetBoneTransform(b); var ca = H(HumanBodyBones.Hips); var bi = H(HumanBodyBones.LeftUpperArm); var bd = H(HumanBodyBones.RightUpperArm); if (ca == null || bi == null || bd == null) continue;
                // tronco: se reparte entre todas las vértebras
                var hoy = Marco((bi.position + bd.position) / 2 - ca.position, bd.position - bi.position); var q = Marco(D(1), D(2)) * Quaternion.Inverse(hoy); var col = new List<Transform>(); foreach (var b in new[] { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest }) { var t = H(b); if (t != null) col.Add(t); } if (col.Count == 0) continue; var paso = Quaternion.Slerp(Quaternion.identity, q, w / col.Count); foreach (var t in col) t.rotation = paso * t.rotation;
                // brazos: clavícula, hombro, codo y muñeca
                foreach (bool z in new[] { true, false })
                {
                    var cl = H(z ? HumanBodyBones.LeftShoulder : HumanBodyBones.RightShoulder); var A = z ? bi : bd; var B = H(z ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm); var C = H(z ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand); var m = H(z ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal); int k = z ? 3 : 6;
                    if (cl != null) cl.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(B.position - A.position, D(k)), 0.20f * w) * cl.rotation;
                    A.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(B.position - A.position, D(k)), w) * A.rotation; B.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(C.position - B.position, D(k + 1)), w) * B.rotation; if (m != null) C.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(m.position - C.position, D(k + 2)), w * 0.7f) * C.rotation;
                }
                // cuello y cabeza
                var he = H(HumanBodyBones.Head); var cu2 = H(HumanBodyBones.Neck); if (he == null || !c.Cabeza || !a.TieneCara) continue; var lado = D(10); var fr = D(9); var meta = Quaternion.LookRotation(fr, Vector3.Cross(fr, lado)); Quaternion Cara() => he.rotation * a.CaraLocal; var dq = meta * Quaternion.Inverse(Cara()); if (cu2 != null) cu2.rotation = Quaternion.Slerp(Quaternion.identity, dq, 0.4f * w) * cu2.rotation; dq = meta * Quaternion.Inverse(Cara()); he.rotation = Quaternion.Slerp(Quaternion.identity, dq, w) * he.rotation;
            }
        }
        static Quaternion Marco(Vector3 arriba, Vector3 derecha) => Quaternion.LookRotation(Vector3.Cross(derecha, arriba), arriba);
    }
}
