// El auto de policía del juego es una sola pieza con los vidrios pintados. Aquí se recorta en vivo (no se distribuye el modelo):
// la puerta trasera del costado +X queda suelta y con bisagra, su ventana pasa a ser un vidrio de verdad y se agrega un interior con asientos.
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
        struct Vt { public Vector3 P, N; public Vector2 U; }
        class PuertaAuto { public Transform T; public float De, A, T0, Dur; } static readonly Dictionary<string, PuertaAuto> puertasAuto = new();
        // medidas en el espacio del auto: (z, y)
        static readonly Vector2[] Ventana = { new(-1.125f, 1.058f), new(-0.275f, 1.058f), new(-0.352f, 1.425f), new(-0.905f, 1.425f), new(-1.02f, 1.36f) };
        static readonly Vector2[][] HojaPuerta = { new Vector2[] { new(-1.285f, 0.92f), new(-0.200f, 0.92f), new(-0.285f, 1.472f), new(-1.02f, 1.43f), new(-1.17f, 1.25f) }, new Vector2[] { new(-1.285f, 0.92f), new(-1.0f, 0.72f), new(-0.195f, 0.72f), new(-0.200f, 0.92f) }, new Vector2[] { new(-1.0f, 0.72f), new(-0.88f, 0.21f), new(-0.190f, 0.21f), new(-0.195f, 0.72f) } };

        static Vt Mezcla(Vt a, Vt b, float t) => new() { P = Vector3.Lerp(a.P, b.P, t), N = Vector3.Lerp(a.N, b.N, t), U = Vector2.Lerp(a.U, b.U, t) };
        // separa un polígono en la parte de dentro y las de fuera de una figura convexa
        static List<Vt> Dentro(List<Vt> pol, Vector2[] fig, List<List<Vt>> fuera)
        {
            var c = Vector2.zero; foreach (var f in fig) c += f; c /= fig.Length; var r = pol;
            for (int i = 0; i < fig.Length && r.Count > 2; i++)
            {
                var a = fig[i]; var b = fig[(i + 1) % fig.Length]; var n = new Vector2(a.y - b.y, b.x - a.x); if (Vector2.Dot(c - a, n) < 0) n = -n; n /= n.magnitude; var si = new List<Vt>(); var no = new List<Vt>();
                for (int k = 0; k < r.Count; k++)
                {
                    var p = r[k]; var q = r[(k + 1) % r.Count]; float dp = (p.P.z - a.x) * n.x + (p.P.y - a.y) * n.y, dq = (q.P.z - a.x) * n.x + (q.P.y - a.y) * n.y; (dp >= 0 ? si : no).Add(p);
                    if (dp >= 0 != dq >= 0) { var m = Mezcla(p, q, dp / (dp - dq)); si.Add(m); no.Add(m); }
                }
                if (no.Count > 2) fuera.Add(no); r = si;
            }
            return r;
        }
        static Mesh Armar(List<List<Vt>> pols, Vector3 origen, float fondo = 0)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
            foreach (var p in pols) { if (p.Count < 3) continue; int o = v.Count; foreach (var x in p) { v.Add(x.P - origen - (fondo > 0 ? Vector3.right * fondo : Vector3.zero)); n.Add(fondo > 0 ? -x.N : x.N); u.Add(x.U); } for (int i = 1; i < p.Count - 1; i++) { t.Add(o); t.Add(fondo > 0 ? o + i + 1 : o + i); t.Add(fondo > 0 ? o + i : o + i + 1); } }
            var m = new Mesh { hideFlags = HideFlags.HideAndDontSave }; m.vertices = new Il2CppStructArray<Vector3>(v.ToArray()); m.normals = new Il2CppStructArray<Vector3>(n.ToArray()); m.uv = new Il2CppStructArray<Vector2>(u.ToArray()); m.SetTriangles(new Il2CppStructArray<int>(t.ToArray()), 0); m.RecalculateBounds(); return m;
        }
        static GameObject Pone(Transform padre, string n, Mesh m, Material mt, Vector3 p) { var g = new GameObject("SaikoMods_" + n); g.transform.SetParent(padre, false); g.transform.localPosition = p; g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mt; return g; }
        // caja (o tronco de pirámide: 'techo' = cuánto se angosta arriba); sin = caras que no se dibujan (x+, y+, y-)
        static void Bloque(Transform padre, string n, Vector3 a, Vector3 b, Material m, bool haciaAdentro, string sin = "", float techo = 1)
        {
            var l = new List<List<Vt>>(); for (int e = 0; e < 3; e++) foreach (int s in new[] { -1, 1 }) { if (sin.Contains("xyz"[e] + (s > 0 ? "+" : "-"))) continue; int x = (e + 1) % 3, y = (e + 2) % 3; var q = new List<Vt>(); foreach (var (i, j) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) { var p = Vector3.zero; p[e] = s; p[x] = i; p[y] = j; var nn = Vector3.zero; nn[e] = haciaAdentro ? -s : s; if (p.y > 0) p.x *= techo; q.Add(new Vt { P = (a + b) / 2 + Vector3.Scale(p, (b - a) / 2), N = nn }); } if ((s > 0) == haciaAdentro) q.Reverse(); l.Add(q); }
            Pone(padre, n, Armar(l, Vector3.zero), m, Vector3.zero);
        }
        static void PrepararAuto(Actor a)
        {
            MeshFilter mf = null; foreach (var f in a.G.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name.StartsWith("Interceptor")) mf = f; if (mf == null) { MelonLogger.Warning("Cine: no encontré la malla del auto"); return; }
            var ms = mf.sharedMesh; var V = ms.vertices; var N = ms.normals; var U = ms.uv; var T = ms.triangles; if (V.Length == 0) { MelonLogger.Warning("Cine: la malla del auto no se puede leer"); return; }
            var cuerpo = new List<List<Vt>>(); var hoja = new List<List<Vt>>(); var vidrio = new List<List<Vt>>();
            for (int i = 0; i < T.Length; i += 3)
            {
                var p = new List<Vt>(); for (int k = 0; k < 3; k++) { int q = T[i + k]; p.Add(new Vt { P = V[q], N = N[q], U = U[q] }); } var nn = Vector3.Cross(p[1].P - p[0].P, p[2].P - p[0].P).normalized; if (nn.x < 0.25f || p[0].P.x < 0.5f || p[1].P.x < 0.5f || p[2].P.x < 0.5f) { cuerpo.Add(p); continue; }
                var resto = new List<List<Vt>>(); var d = Dentro(p, Ventana, resto); if (d.Count > 2) vidrio.Add(d);
                foreach (var fig in HojaPuerta) { var sig = new List<List<Vt>>(); foreach (var r in resto) { var h = Dentro(r, fig, sig); if (h.Count > 2) hoja.Add(h); } resto = sig; } cuerpo.AddRange(resto);
            }
            float bx = 0; int nb = 0; foreach (var h in hoja) foreach (var x in h) if (x.P.z > -0.3f && x.P.y < 0.9f) { bx += x.P.x; nb++; } var eje = new Vector3(nb > 0 ? bx / nb : 1.05f, 0, -0.2f);
            var pintura = mf.GetComponent<MeshRenderer>().sharedMaterial; mf.sharedMesh = Armar(cuerpo, Vector3.zero); var raiz = mf.transform;
            Material Liso(Color c, float g) { var m = new Material(Shader.Find("Standard")) { hideFlags = HideFlags.HideAndDontSave, color = c }; m.SetFloat("_Glossiness", g); m.SetFloat("_Metallic", 0); return m; }
            var tapiz = Liso(new Color(0.11f, 0.11f, 0.14f), 0.25f); var oscuro = Liso(new Color(0.05f, 0.05f, 0.07f), 0.1f);
            var pu = new GameObject("SaikoMods_puerta").transform; pu.SetParent(raiz, false); pu.localPosition = eje; Pone(pu, "hoja", Armar(hoja, eje), pintura, Vector3.zero); Pone(pu, "forro", Armar(hoja, eje, 0.05f), tapiz, Vector3.zero);
            var gl = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave, color = new Color(0.45f, 0.62f, 0.85f, 0.13f), renderQueue = 3050 }; var v = Pone(pu, "vidrio", Armar(vidrio, eje), gl, Vector3.zero); v.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Bloque(raiz, "cabina", new Vector3(-0.92f, 0.30f, -1.16f), new Vector3(0.92f, 1.0f, 0.35f), oscuro, true, "x+y+"); Bloque(raiz, "cabina_alta", new Vector3(-0.92f, 1.0f, -1.16f), new Vector3(0.92f, 1.455f, 0.30f), oscuro, true, "x+y-", 0.72f); Bloque(raiz, "asiento", new Vector3(-0.88f, 0.30f, -0.86f), new Vector3(0.88f, 0.60f, -0.46f), tapiz, false); Bloque(raiz, "respaldo", new Vector3(-0.84f, 0.86f, -1.14f), new Vector3(0.84f, 1.17f, -0.98f), tapiz, false); Bloque(raiz, "respaldo_bajo", new Vector3(-0.53f, 0.58f, -1.12f), new Vector3(0.53f, 0.87f, -0.96f), tapiz, false); foreach (float x in new[] { -0.45f, 0.45f }) Bloque(raiz, "delantero", new Vector3(x - 0.27f, 0.30f, -0.10f), new Vector3(x + 0.27f, 1.15f, 0.06f), tapiz, false);
            puertasAuto[a.Nombre] = new PuertaAuto { T = pu }; foreach (var r in a.G.GetComponentsInChildren<Renderer>(true)) r.gameObject.layer = 0;   // la luz de los personajes no quema la carrocería
 MelonLogger.Msg($"Cine: auto recortado: cuerpo {cuerpo.Count}, puerta {hoja.Count}, vidrio {vidrio.Count}, bisagra {eje.ToString()}");
        }
        // las dos hojas de vidrio de la entrada, que en el juego no se mueven: giran por el borde de afuera
        class Hoja { public Transform T; public Vector3 P, Eje; public Quaternion R; public float De, A, T0, Dur; } static readonly Dictionary<bool, Hoja> hojas = new();
        static Hoja HojaDe(bool izq)
        {
            if (hojas.TryGetValue(izq, out var h) && h.T != null) return h; foreach (var r in Object.FindObjectsOfType<MeshRenderer>()) { if (r.name != "door" || r.transform.parent == null || !r.transform.parent.name.StartsWith("set_entrance_door")) continue; var b = r.bounds; bool i = b.center.x < r.transform.position.x; hojas[i] = new Hoja { T = r.transform, P = r.transform.position, R = r.transform.rotation, Eje = new Vector3(i ? b.min.x : b.max.x, 0, b.center.z) }; }
            return hojas.TryGetValue(izq, out h) ? h : null;
        }
        // puertas normales del colegio (giran por su propia bisagra): batiente x y z ángulo [segundos], el punto es el centro de la puerta
        static readonly List<Hoja> batientes = new();
        static void Batiente(Vector3 c, float ang, float seg)
        {
            MeshRenderer m = null; float mejor = 1.5f; foreach (var r in Object.FindObjectsOfType<MeshRenderer>()) { if (!r.name.StartsWith("door", StringComparison.OrdinalIgnoreCase) || r.name.Contains("frame")) continue; float d = (r.bounds.center - c).magnitude; if (d < mejor) { mejor = d; m = r; } } if (m == null) { MelonLogger.Warning("Cine: no hay puerta en " + c.ToString()); return; }
            var h = batientes.Find(x => x.T == m.transform); if (h == null) { h = new Hoja { T = m.transform, R = m.transform.rotation }; batientes.Add(h); } h.De = h.Dur <= 0 ? h.A : Mathf.Lerp(h.De, h.A, Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - h.T0) / h.Dur))); h.A = ang; h.T0 = Reloj; h.Dur = seg;
        }
        static void MoverBatientes(bool cerrar) { foreach (var h in batientes) if (h.T != null) h.T.rotation = cerrar ? h.R : Quaternion.Euler(0, h.Dur <= 0 ? h.A : Mathf.Lerp(h.De, h.A, Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - h.T0) / h.Dur))), 0) * h.R; if (cerrar) batientes.Clear(); }
        static void MoverHojas(bool cerrar = false)
        { MoverBatientes(cerrar);
            foreach (var h in hojas.Values) { if (h.T == null) continue; float g = cerrar ? 0 : Mathf.Lerp(h.De, h.A, h.Dur <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - h.T0) / h.Dur))); var q = Quaternion.Euler(0, g, 0); var e = new Vector3(h.Eje.x, h.P.y, h.Eje.z); h.T.position = e + q * (h.P - e); h.T.rotation = q * h.R; foreach (var v in h.T.GetComponentsInChildren<MeshRenderer>(true)) if (v.name.StartsWith("door_b_glass")) v.enabled = Mathf.Abs(g) < 4; }   // abierta, ese vidrio se ve celeste puro if (cerrar) hojas.Clear();
        }
        static void MoverPuertas() { foreach (var p in puertasAuto.Values) if (p.T != null) { float k = p.Dur <= 0 ? 1 : Mathf.Clamp01((Reloj - p.T0) / p.Dur); p.T.localRotation = Quaternion.Euler(0, -Mathf.Lerp(p.De, p.A, k * k * (3 - 2 * k)), 0); } }
        // los que van arriba de otro se colocan después, para no ir un cuadro atrasados
        static void Encima() { foreach (var a in actores.Values) if (a.Sobre != null && a.Sobre.G != null && a.G != null) { var t = a.Sobre.G.transform; float k = a.SobreDur <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - a.SobreT0) / a.SobreDur)); var meta = t.position + t.rotation * a.SobreEn; a.G.transform.rotation = Quaternion.Slerp(a.SobreDeR, t.rotation * Quaternion.Euler(0, a.SobreGiro, 0), k) * Quaternion.Euler(a.Incl, 0, a.Lado); var ca = a.A != null ? a.A.GetBoneTransform(HumanBodyBones.Hips) : null; if (ca == null) a.G.transform.position = meta; else a.G.transform.position += Vector3.Lerp(a.SobreDeP, meta, k) - ca.position; } }

        // piernas dobladas de verdad: cada pie va a un punto (separación desde la cadera, altura sobre el suelo, adelante de la cadera) y la rodilla apunta hacia adelante y arriba
        static void Piernas(float dt)
        {
            foreach (var a in actores.Values)
            {
                if (a.A == null || a.G == null || (a.PiernasPeso <= 0 && a.PiernasMeta <= 0)) continue; a.PiernasPeso = Mathf.MoveTowards(a.PiernasPeso, a.PiernasMeta, dt * a.PiernasVel); float w = Mathf.SmoothStep(0, 1, a.PiernasPeso); if (w <= 0) continue; float k = a.PiDur <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - a.PiT0) / a.PiDur)); var v = Vector3.Lerp(a.PiDe, a.PiA, k);
                var cad = a.A.GetBoneTransform(HumanBodyBones.Hips).position; var giro = Quaternion.Euler(0, a.G.transform.eulerAngles.y, 0); float suelo = a.Sobre != null ? a.Sobre.G.transform.position.y : escena.y;
                foreach (bool z in new[] { true, false })
                {
                    var A = a.A.GetBoneTransform(z ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg); var B = a.A.GetBoneTransform(z ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg); var H = a.A.GetBoneTransform(z ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); if (A == null || B == null || H == null) continue; var qa = A.rotation; var qb = B.rotation; var qh = H.rotation;
                    var meta = cad + giro * new Vector3(z ? -v.x : v.x, 0, v.z); meta.y = suelo + v.y; DosHuesos(A, B, H, meta, giro * new Vector3(z ? -0.12f : 0.12f, 0.55f, 1f)); var fa = A.rotation; var fb = B.rotation; var fh = a.PieListo ? giro * (z ? a.PieI : a.PieD) : H.rotation; A.rotation = Quaternion.Slerp(qa, fa, w); B.rotation = Quaternion.Slerp(qb, fb, w); H.rotation = Quaternion.Slerp(qh, fh, w);
                }
            }
        }
        // los ojos completan la mirada que la cabeza no alcanza (mirar de reojo), hasta 34 grados
        static void Reojo(float dt, Camera cam)
        {
            foreach (var a in actores.Values)
            {
                if (a.A == null || (a.OjosA == null && !a.OjosCam && a.OjosPeso <= 0)) continue; a.OjosPeso = Mathf.MoveTowards(a.OjosPeso, a.OjosMeta, dt * 3.2f); if (a.OjosPeso <= 0 || !a.TieneCara || (a.OjosA == null && !a.OjosCam)) continue; var h = a.A.GetBoneTransform(HumanBodyBones.Head); if (h == null) continue; var frente = h.rotation * a.CaraLocal * Vector3.forward;
                foreach (bool z in new[] { true, false }) { var o = a.A.GetBoneTransform(z ? HumanBodyBones.LeftEye : HumanBodyBones.RightEye); if (o == null) continue; var meta = (a.OjosCam ? cam.transform.position : HuesoDe(a.OjosA, HumanBodyBones.Head).position + Vector3.up * 0.1f) - o.position; Quaternion.FromToRotation(frente, meta).ToAngleAxis(out float g, out var eje); if (g > 180) g -= 360; g = Mathf.Clamp(g, -34, 34) * Mathf.SmoothStep(0, 1, a.OjosPeso); o.rotation = Quaternion.AngleAxis(g, eje) * (h.rotation * (z ? a.OjoI : a.OjoD)); }
            }
        }
        static bool OrdenAuto(string[] p, Func<int, string> R, Func<int, float, float> O)
        {
            switch (p[0])
            {
                // ojos_derechos personaje guarda|1|0: algunas animaciones mueven los ojos; con 1 quedan mirando de frente, como estaban al guardar
                case "batiente": Batiente(Local(p[1], p[2], p[3]), N(p[4]), O(5, 0)); return true;
                case "hoja": { var h = HojaDe(p[1] == "izq"); if (h == null) return true; float k = h.Dur <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - h.T0) / h.Dur)); h.De = Mathf.Lerp(h.De, h.A, k); h.A = N(p[2]); h.T0 = Reloj; h.Dur = O(3, 0); return true; }   // hoja izq|der ángulo [segundos]: puerta de vidrio de la entrada
                case "ojos_derechos": { var a = Act(p[1]); if (p[2] == "guarda") { var gy = Quaternion.Inverse(Quaternion.Euler(0, a.G.transform.eulerAngles.y, 0)); var pi = a.A.GetBoneTransform(HumanBodyBones.LeftFoot); var pd = a.A.GetBoneTransform(HumanBodyBones.RightFoot); if (pi != null && pd != null) { a.PieI = gy * pi.rotation; a.PieD = gy * pd.rotation; a.PieListo = true; } foreach (var (b, z) in new[] { (HumanBodyBones.LeftEye, true), (HumanBodyBones.RightEye, false) }) { var t = a.A.GetBoneTransform(b); if (t != null) { if (z) a.OjoI = t.localRotation; else a.OjoD = t.localRotation; } } } else a.OjosFijos = p[2] == "1"; return true; }
                case "auto_abierto": PrepararAuto(Act(p[1])); return true;
                case "puerta": { var d = puertasAuto[p[1]]; float k = d.Dur <= 0 ? 1 : Mathf.Clamp01((Reloj - d.T0) / d.Dur); d.De = Mathf.Lerp(d.De, d.A, k); d.A = N(p[2]); d.T0 = Reloj; d.Dur = O(3, 0); return true; }   // puerta auto grados segundos
                case "encima": { var a = Act(p[1]); if (p[2] == "no") { a.Sobre = null; a.Colocado = true; return true; } a.Colocado = false; a.Sobre = Act(p[2]); var ch = a.A != null ? a.A.GetBoneTransform(HumanBodyBones.Hips) : null; a.SobreDeP = ch != null ? ch.position : a.G.transform.position; a.SobreDeR = a.G.transform.rotation; a.SobreT0 = Reloj; a.SobreDur = O(7, 0); a.SobreEn = new Vector3(N(p[3]), N(p[4]), N(p[5])); a.SobreGiro = O(6, 0); return true; }   // encima personaje auto x y z giro: la cadera queda ahí (metros, en los ejes del auto); con segundos, llega de a poco desde donde está
                // manos_atras personaje separación altura atrás: las manos siguen a la cadera por la espalda (de pie o sentada)  |  manos_atras personaje no
                case "manos_atras": { var a = Act(p[1]); if (p[2] == "no") { a.Esposada = null; a.MetaIzq = a.MetaDer = 0; } else a.Esposada = new Vector3(N(p[2]), N(p[3]), N(p[4])); return true; }
                // piernas personaje separación altura adelante segundos [velocidad de entrada]  |  piernas personaje no
                case "piernas": { var a = Act(p[1]); if (p[2] == "no") { a.PiernasMeta = 0; return true; } float k = a.PiDur <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - a.PiT0) / a.PiDur)); var v = new Vector3(N(p[2]), N(p[3]), N(p[4])); a.PiDe = a.PiernasPeso > 0 ? Vector3.Lerp(a.PiDe, a.PiA, k) : v; a.PiA = v; a.PiT0 = Reloj; a.PiDur = O(5, 0); a.PiernasVel = O(6, 3); a.PiernasMeta = 1; return true; }
                case "ya": { var a = Act(p[1]); a.Mirar = a.MirarMeta; a.OjosPeso = a.OjosMeta; return true; }   // la mirada queda puesta al instante, sin movimiento
                case "mira_max": Act(p[1]).MiraMax = N(p[2]); return true;   // cuánto puede girar el cuello, en grados
                case "reojo": { var a = Act(p[1]); if (p[2] == "no") { a.OjosMeta = 0; a.OjosCam = false; a.OjosA = null; } else { a.OjosCam = p[2] == "camara"; a.OjosA = a.OjosCam ? null : Act(p[2]); a.OjosMeta = O(3, 1); } return true; }   // reojo personaje camara|otro|no
            }
            return false;
        }
    }
}
