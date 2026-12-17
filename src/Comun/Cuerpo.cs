// Gestos de cuerpo que las animaciones del juego no traen: una patada de fútbol con la pierna derecha, un pie que llega a un punto exacto y cubrirse la cara con los dos brazos.
using System.Collections.Generic;
using UnityEngine;

namespace SaikoComun
{
    public static partial class Cine
    {
        class Pie { public Actor De; public HumanBodyBones Hueso; public Vector3 Corre, Rodilla; public float T0, Entra, Peso, Meta = 1, Sale = 0.25f; public Vector3 Fijo; public bool Clavado; public float Sigue, Llego = -1; } static readonly Dictionary<(string, bool), Pie> pies = new();
        class Cubierta { public float Peso, Meta, Vel, Abre, Alto, Frente, DeAbre, DeAlto, DeFrente, T0, Dur; public float Va(float de, float a) => Dur <= 0 ? a : Mathf.Lerp(de, a, Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - T0) / Dur))); } static readonly Dictionary<string, Cubierta> cubiertas = new();
        static void QuitarCuerpo() { patadas.Clear(); pies.Clear(); cubiertas.Clear(); }

        // ---------- patada de fútbol ----------
        class Patada { public float T0; public Actor A; public HumanBodyBones Hueso; public Vector3 Planta, Corre; public bool Plantada; } static readonly Dictionary<string, Patada> patadas = new();
        internal const float Carga = 0.20f, Contacto = 0.31f, Alto_ = 0.47f, FinPatada = 0.95f;
        // valores en: partida, pierna cargada atrás, contacto, punto más alto, vuelta. El latigazo acelera hasta el contacto y después se frena de a poco
        static float Clave(float t, float a, float b, float c, float d, float e)
        {
            if (t <= Carga) return Mathf.Lerp(a, b, Mathf.SmoothStep(0, 1, t / Carga)); if (t <= Contacto) { float k = (t - Carga) / (Contacto - Carga); return Mathf.Lerp(b, c, k * k * (1.35f - 0.35f * k)); }
            if (t <= Alto_) { float k = (t - Contacto) / (Alto_ - Contacto); return Mathf.Lerp(c, d, 1 - (1 - k) * (1 - k)); } return Mathf.Lerp(d, e, Mathf.SmoothStep(0, 1, (t - Alto_) / (FinPatada - Alto_)));
        }
        static Vector3 ClaveV(float t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 e) => new(Clave(t, a.x, b.x, c.x, d.x, e.x), Clave(t, a.y, b.y, c.y, d.y, e.y), Clave(t, a.z, b.z, c.z, d.z, e.z));
        static void AplicarPatadas()
        {
            foreach (var (n, p) in patadas)
            {
                if (!actores.TryGetValue(n, out var a) || a.G == null || a.A == null) continue; float t = Reloj - p.T0; if (t < 0 || t >= FinPatada) continue; Transform T(HumanBodyBones b) => a.A.GetBoneTransform(b); var q = a.G.transform.rotation; float w = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 0.10f)) * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 0.62f) / (FinPatada - 0.62f))));
                var cad = T(HumanBodyBones.Hips); var mus = T(HumanBodyBones.RightUpperLeg); var can = T(HumanBodyBones.RightLowerLeg); var pie = T(HumanBodyBones.RightFoot); var ded = T(HumanBodyBones.RightToes); var mi = T(HumanBodyBones.LeftUpperLeg); var ci = T(HumanBodyBones.LeftLowerLeg); var pi = T(HumanBodyBones.LeftFoot); var di = T(HumanBodyBones.LeftToes); if (cad == null || mus == null || can == null || pie == null || mi == null || ci == null || pi == null) continue;
                var antes = new List<(Transform t, Quaternion r)>(); foreach (var b in new[] { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm }) { var x = T(b); if (x != null) antes.Add((x, x.localRotation)); }
                var pos0 = cad.position; float largo = (ci.position - mi.position).magnitude + (pi.position - ci.position).magnitude, tobillo = 0.085f;
                if (!p.Plantada) { p.Plantada = true; p.Planta = a.G.transform.position + q * new Vector3(-0.10f, 0, 0.30f); p.Planta.y = escena.y + tobillo; }   // el pie izquierdo se planta un paso adelante, como al lado de la pelota
                // cadera: baja un poco, gira hacia atrás al cargar y acompaña el golpe
                var derecha = q * Vector3.right; float yaw = Clave(t, 0, 34, -14, -50, 0), incl = Clave(t, 6, -4, 5, -5, 4), lado = Clave(t, 0, 12, 15, 4, 0);
                // postura erguida de base, para no arrastrar la inclinación de la carrera
                var hoy = ((mi.position + mus.position) / 2 - (T(HumanBodyBones.LeftUpperArm).position + T(HumanBodyBones.RightUpperArm).position) / 2); cad.rotation = Quaternion.FromToRotation(hoy, Vector3.down) * cad.rotation; var lin = Vector3.ProjectOnPlane(mus.position - mi.position, Vector3.up); cad.rotation = Quaternion.FromToRotation(lin, derecha) * cad.rotation;
                cad.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(incl * 0.5f, derecha) * Quaternion.AngleAxis(lado * 0.4f, q * Vector3.forward) * cad.rotation; var cp = a.G.transform.position; cp.y = escena.y + tobillo + largo * Clave(t, 0.96f, 0.925f, 0.955f, 0.975f, 0.97f) + (cad.position.y - (mi.position.y + mus.position.y) / 2); cad.position = Vector3.Lerp(pos0, cp, w);
                var col = T(HumanBodyBones.Chest) ?? T(HumanBodyBones.Spine); var esp = T(HumanBodyBones.Spine); float contra = -yaw * 1.1f; foreach (var x in new[] { esp, col }) if (x != null) x.rotation = Quaternion.AngleAxis(contra * 0.5f, Vector3.up) * Quaternion.AngleAxis(Clave(t, 4, -10, 14, -8, 3) * 0.5f, derecha) * Quaternion.AngleAxis(lado * 0.4f, q * Vector3.forward) * x.rotation;
                // pierna derecha: muslo y rodilla en grados desde la vertical
                Vector3 Dir(float g, float afuera) => (q * new Vector3(Mathf.Sin(afuera * Mathf.Deg2Rad), -Mathf.Cos(g * Mathf.Deg2Rad), Mathf.Sin(g * Mathf.Deg2Rad))).normalized; float mu = Clave(t, 2, -30, 26, 30, 6), ro = Clave(t, 14, 78, 8, 12, 12), ab = Clave(t, 3, 36, 2, -44, 2);   // se abre hacia afuera y entra en arco, de derecha a izquierda, a ras del piso
                mus.rotation = Quaternion.FromToRotation(can.position - mus.position, Dir(mu, ab)) * mus.rotation; can.rotation = Quaternion.FromToRotation(pie.position - can.position, Dir(mu - ro, ab)) * can.rotation;
                float cerca = Mathf.Exp(-Mathf.Pow((t - Contacto) / 0.032f, 2)); if (p.A != null && p.A.G != null && cerca > 0.05f) { var ho = HuesoDe(p.A, p.Hueso); if (ho != null) { var rm = mus.rotation; var rc = can.rotation; DosHuesos(mus, can, pie, Vector3.Lerp(pie.position, ho.position + Quaternion.Euler(0, escenaGiro, 0) * p.Corre, cerca * 0.9f), q * new Vector3(0.1f, 0.2f, 1f)); } }
                if (ded != null) pie.rotation = Quaternion.FromToRotation(ded.position - pie.position, Dir(mu - ro + 90 - Clave(t, 5, 40, 42, 34, 5), ab)) * pie.rotation;
                // pierna izquierda: plantada, aguanta todo el peso
                DosHuesos(mi, ci, pi, p.Planta, q * new Vector3(-0.15f, 0.2f, 1f)); if (di != null) pi.rotation = Quaternion.FromToRotation(di.position - pi.position, q * new Vector3(-0.12f, -0.22f, 1f)) * pi.rotation;
                // brazos: el izquierdo va adelante cuando la pierna carga, y se cruzan con el golpe
                foreach (bool z in new[] { true, false })
                {
                    var A = T(z ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm); var B = T(z ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm); var H = T(z ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand); if (A == null || B == null || H == null) continue;
                    var br = z ? ClaveV(t, new Vector3(-0.35f, -0.9f, 0.1f), new Vector3(-0.80f, -0.10f, 0.60f), new Vector3(-0.85f, -0.35f, 0.05f), new Vector3(-0.65f, -0.45f, -0.60f), new Vector3(-0.25f, -0.95f, 0f)) : ClaveV(t, new Vector3(0.35f, -0.9f, -0.1f), new Vector3(0.62f, -0.45f, -0.64f), new Vector3(0.60f, -0.72f, 0f), new Vector3(0.38f, -0.55f, 0.72f), new Vector3(0.25f, -0.95f, 0f));
                    var an = z ? ClaveV(t, new Vector3(-0.2f, -0.6f, 0.7f), new Vector3(-0.35f, 0.30f, 0.90f), new Vector3(-0.60f, -0.10f, 0.70f), new Vector3(-0.40f, -0.75f, 0.10f), new Vector3(-0.1f, -0.9f, 0.3f)) : ClaveV(t, new Vector3(0.2f, -0.6f, 0.7f), new Vector3(0.45f, -0.60f, -0.40f), new Vector3(0.25f, -0.45f, 0.80f), new Vector3(-0.15f, 0.25f, 0.95f), new Vector3(0.1f, -0.9f, 0.3f));
                    A.rotation = Quaternion.FromToRotation(B.position - A.position, q * br) * A.rotation; B.rotation = Quaternion.FromToRotation(H.position - B.position, q * an) * B.rotation;
                }
                if (w < 1) foreach (var (x, r) in antes) x.localRotation = Quaternion.Slerp(r, x.localRotation, w);
            }
        }
        static void AplicarPies(float dt)
        {
            foreach (var (c, p) in pies)
            {
                if (!actores.TryGetValue(c.Item1, out var a) || a.G == null || a.A == null) continue; p.Peso = Mathf.MoveTowards(p.Peso, p.Meta, dt / Mathf.Max(0.02f, p.Meta > 0 ? p.Entra : p.Sale)); float w = Mathf.SmoothStep(0, 1, p.Peso); if (w <= 0) continue; bool z = c.Item2; var ge = Quaternion.Euler(0, escenaGiro, 0);
                if (p.De != null && p.De.G != null && !p.Clavado) { var h = HuesoDe(p.De, p.Hueso); if (h != null) p.Fijo = h.position + ge * p.Corre; } if (p.Peso >= 1 && p.Llego < 0) p.Llego = Reloj; if (p.Llego >= 0 && Reloj >= p.Llego + p.Sigue) p.Clavado = true;   // al llegar se queda donde tocó: el otro sigue de largo
                var A = a.A.GetBoneTransform(z ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg); var B = a.A.GetBoneTransform(z ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg); var H = a.A.GetBoneTransform(z ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); var T = a.A.GetBoneTransform(z ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes); if (A == null || B == null || H == null) continue;
                var qa = A.rotation; var qb = B.rotation; var qh = H.rotation; var q = a.G.transform.rotation; var meta = Vector3.Lerp(H.position, p.Fijo, w); meta.y += 0.10f * Mathf.Sin(w * Mathf.PI) * (p.Meta > 0 ? 1 : 0); DosHuesos(A, B, H, meta, q * p.Rodilla); var fa = A.rotation; var fb = B.rotation;
                A.rotation = Quaternion.Slerp(qa, fa, w); B.rotation = Quaternion.Slerp(qb, fb, w); H.rotation = qh;
                // la punta del pie hacia adelante y un poco levantada, con el talón barriendo
                if (T != null) { var punta = (T.position - H.position).normalized; var quiere = (q * new Vector3(z ? 0.35f : -0.35f, 0.18f, 1f)).normalized; H.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(punta, quiere), w) * H.rotation; }
            }
        }
        // los dos antebrazos suben delante de la cara y las manos siguen al antebrazo, con las palmas hacia afuera: la muñeca nunca se tuerce
        static void Cubrir(float dt)
        {
            foreach (var (n, c) in cubiertas)
            {
                if (!actores.TryGetValue(n, out var a) || a.G == null || a.A == null) continue; c.Peso = Mathf.MoveTowards(c.Peso, c.Meta, dt * c.Vel); float w = Mathf.SmoothStep(0, 1, c.Peso); if (w <= 0) continue; Transform T(HumanBodyBones b) => a.A.GetBoneTransform(b);
                var cab = T(HumanBodyBones.Head); var hi = T(HumanBodyBones.LeftUpperArm); var hd = T(HumanBodyBones.RightUpperArm); if (cab == null || hi == null || hd == null) continue; float abre = c.Va(c.DeAbre, c.Abre), alto = c.Va(c.DeAlto, c.Alto), frente = c.Va(c.DeFrente, c.Frente);
                // ejes del torso, no de la cabeza: así la cabeza puede girar detrás de los brazos
                var der = (hd.position - hi.position).normalized; var arr = Vector3.ProjectOnPlane(cab.position - (hi.position + hd.position) / 2, der).normalized; var ade = Vector3.Cross(der, arr).normalized; var cara = cab.position + arr * 0.07f;
                foreach (bool z in new[] { true, false })
                {
                    float s = z ? -1 : 1; var A = z ? hi : hd; var B = T(z ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm); var H = T(z ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand); int b0 = (int)(z ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal); Transform F(int f, int k) => T((HumanBodyBones)(b0 + f * 3 + k)); if (B == null || H == null || F(1, 0) == null || F(2, 0) == null || F(4, 0) == null) continue;
                    var qa = A.localRotation; var qb = B.localRotation; var qh = H.localRotation; var tiembla = new Vector3(Mathf.PerlinNoise(Reloj * 2.3f, z ? 3 : 19) - 0.5f, Mathf.PerlinNoise(Reloj * 2.7f, z ? 7 : 29) - 0.5f, 0) * 0.014f;
                    var mu = cara + der * (s * abre + tiembla.x) + arr * (alto + (z ? 0.015f : -0.015f) + tiembla.y) + ade * (frente + (z ? 0.035f : 0)); DosHuesos(A, B, H, mu, der * (s * 0.75f) - arr * 0.85f + ade * 0.45f);
                    var ante = (H.position - B.position).normalized; var dedos = Vector3.Slerp(ante, (arr * 0.90f - der * (s * 0.30f) + ade * 0.55f).normalized, 0.55f).normalized; var palma = Vector3.ProjectOnPlane(ade - der * (s * 0.15f), dedos).normalized;
                    var dd = (F(2, 0).position - H.position).normalized; var pa = Vector3.Cross(F(4, 0).position - H.position, F(1, 0).position - H.position).normalized * (z ? -1 : 1); H.rotation = Quaternion.LookRotation(dedos, palma) * Quaternion.Inverse(Quaternion.LookRotation(dd, pa)) * H.rotation;
                    // dedos algo separados y con una curva natural
                    float[] abanico = { 46, 10, 2, -7, -16 };
                    for (int f = 0; f < 5; f++) for (int k = 0; k < 3; k++)
                    { var t = F(f, k); if (t == null) continue; var h = k < 2 ? F(f, k + 1) : t.childCount > 0 ? t.GetChild(0) : null; if (h == null) continue; var v = h.position - t.position; if (v.sqrMagnitude < 1e-8f) continue; var dir = Quaternion.AngleAxis(-abanico[f] * s, palma) * dedos; var dobla = f == 0 ? 0.20f + 0.10f * k : 0.06f + 0.13f * k; t.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(v, (dir + palma * dobla).normalized), w) * t.rotation; }
                    if (w < 1) { A.localRotation = Quaternion.Slerp(qa, A.localRotation, w); B.localRotation = Quaternion.Slerp(qb, B.localRotation, w); H.localRotation = Quaternion.Slerp(qh, H.localRotation, w); }
                }
            }
        }
        static bool OrdenCuerpo(string[] p)
        {
            switch (p[0])
            {
                // patea personaje otro hueso x y z : patada con la derecha, en curva de derecha a izquierda; el pie pasa por ese hueso a los 0,31 s
                case "patea": { var a = Act(p[1]); patadas[p[1]] = new Patada { T0 = Reloj, A = Act(p[2]), Hueso = Hueso(p[3]), Corre = p.Length > 6 ? new Vector3(N(p[4]), N(p[5]), N(p[6])) : Vector3.zero }; return true; }
                // pie personaje izq|der otro hueso x y z segundos [sigue s] : el pie llega a ese hueso (más x y z en los ejes de la escena), lo acompaña "sigue" segundos y ahí se queda   |   pie personaje izq|der no [segundos]
                case "pie":
                {
                    Act(p[1]); var k = (p[1], p[2] == "izq"); if (p[3] == "no") { if (pies.TryGetValue(k, out var v)) { v.Meta = 0; v.Sale = p.Length > 4 ? N(p[4]) : 0.25f; } return true; }
                    pies[k] = new Pie { De = Act(p[3]), Hueso = Hueso(p[4]), Corre = new Vector3(N(p[5]), N(p[6]), N(p[7])), Entra = N(p[8]), Sigue = p.Length > 9 ? N(p[9]) : 0, Rodilla = new Vector3(0, 0.4f, 1f) }; return true;
                }
                // cubre personaje separación alto frente segundos : antebrazos delante de la cara (metros desde el centro de la cara)   |   cubre personaje no [segundos]
                case "cubre":
                {
                    Act(p[1]); if (!cubiertas.TryGetValue(p[1], out var c)) cubiertas[p[1]] = c = new Cubierta(); if (p[2] == "no") { c.Meta = 0; c.Vel = 1f / Mathf.Max(0.02f, p.Length > 3 ? N(p[3]) : 0.3f); return true; }
                    bool nueva = c.Peso <= 0; float d = p.Length > 5 ? N(p[5]) : 0.3f; (c.DeAbre, c.DeAlto, c.DeFrente) = nueva ? (N(p[2]), N(p[3]), N(p[4])) : (c.Va(c.DeAbre, c.Abre), c.Va(c.DeAlto, c.Alto), c.Va(c.DeFrente, c.Frente)); (c.Abre, c.Alto, c.Frente) = (N(p[2]), N(p[3]), N(p[4])); c.T0 = Reloj; c.Dur = d; c.Meta = 1; c.Vel = 1f / Mathf.Max(0.02f, d); if (nueva && d <= 0) c.Peso = 1; return true;
                }
            }
            return false;
        }
    }
}
