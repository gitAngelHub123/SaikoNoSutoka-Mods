// Personaje propio (.sms1) que se mueve con el esqueleto de una copia del juego: se copian los giros de cada hueso, no las posiciones,
// así conserva su estatura y sus proporciones. También: gestos de la cara, puño, objeto en la mano y descarga eléctrica.
using System;
using System.Collections.Generic;
using System.IO;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SaikoComun
{
    public static partial class Cine
    {
        // el juego no trae los pesos de hueso de Unity (BoneWeight): la piel se calcula aquí, en varios hilos, solo durante la escena
        class Parte { public int[] Tri; public Mesh Malla; public int N; public System.Numerics.Vector4[] P, Q; public float[] P1, Q1; public byte[] Ix; public float[] W; public Il2CppStructArray<Vector3> V, Nn; }
        static void Deformar(Cuerpo c)
        {
            var reloj = System.Diagnostics.Stopwatch.StartNew(); c.Filas ??= new System.Numerics.Vector4[c.H.Length * 3]; var w = c.Raiz.worldToLocalMatrix; var fi = c.Filas;
            for (int i = 0; i < c.H.Length; i++) { var m = w * c.H[i].localToWorldMatrix; var r = c.Rep[i]; int o = i * 3; fi[o] = new(m.m00, m.m01, m.m02, m.m03 - (m.m00 * r.x + m.m01 * r.y + m.m02 * r.z)); fi[o + 1] = new(m.m10, m.m11, m.m12, m.m13 - (m.m10 * r.x + m.m11 * r.y + m.m12 * r.z)); fi[o + 2] = new(m.m20, m.m21, m.m22, m.m23 - (m.m20 * r.x + m.m21 * r.y + m.m22 * r.z)); }
            foreach (var t in c.Partes)
            {
                const int Lote = 2048; System.Threading.Tasks.Parallel.For(0, (t.N + Lote - 1) / Lote, l =>
                {
                    for (int i = l * Lote, f = Math.Min(t.N, i + Lote); i < f; i++)
                    {
                        var x = System.Numerics.Vector4.Zero; var y = x; var z = x; for (int k = 0; k < 4; k++) { float q = t.W[i * 4 + k]; if (q <= 0.0005f) break; int o = t.Ix[i * 4 + k] * 3; x += fi[o] * q; y += fi[o + 1] * q; z += fi[o + 2] * q; }
                        var p = t.P[i]; var n = t.Q[i]; int j = i * 3; t.P1[j] = System.Numerics.Vector4.Dot(x, p); t.P1[j + 1] = System.Numerics.Vector4.Dot(y, p); t.P1[j + 2] = System.Numerics.Vector4.Dot(z, p); t.Q1[j] = System.Numerics.Vector4.Dot(x, n); t.Q1[j + 1] = System.Numerics.Vector4.Dot(y, n); t.Q1[j + 2] = System.Numerics.Vector4.Dot(z, n);
                    }
                });
                System.Runtime.InteropServices.Marshal.Copy(t.P1, 0, t.V.Pointer + 4 * IntPtr.Size, t.N * 3); System.Runtime.InteropServices.Marshal.Copy(t.Q1, 0, t.Nn.Pointer + 4 * IntPtr.Size, t.N * 3); t.Malla.vertices = t.V; t.Malla.normals = t.Nn;
            }
            c.Ms += reloj.Elapsed.TotalMilliseconds; if (++c.Cuadros == 300) { MelonLogger.Msg($"Cine: deformar el cuerpo toma {c.Ms / 300:0.00} ms por cuadro"); c.Ms = 0; c.Cuadros = 0; }
        }
        class Cuerpo
        {
            public Transform Raiz; public Transform[] H; public int[] Padre; public string[] Nombre; public Vector3[] Rep, Fin; public HumanBodyBones[] De; public Transform[] Chico; public Quaternion[] Corr; public float Esc = 1, CaderaChico; public Vector3 CabDe, CabA; public float CabT0, CabDur; public int Pelvis; public readonly List<Parte> Partes = new(); public System.Numerics.Vector4[] Filas; public double Ms; public int Cuadros;
            public readonly Dictionary<string, List<(Parte p, int[] ix, Vector3[] d)>> Gestos = new(); public readonly List<Parte> ConGestos = new(); public readonly List<System.Numerics.Vector4[]> Bases = new(); public readonly Dictionary<string, (float de, float a, float t0, float dur)> Pone = new(); public readonly Dictionary<string, float> Antes = new(); public float Parpadeo = 2;
            public Quaternion MarcoD, MarcoI; public Vector3 EjeD, EjeI; public float PunoD, PunoI, PunoMetaD, PunoMetaI; public bool ApuntaD, ApuntaI;
            public int I(string n) => Array.IndexOf(Nombre, n);
        }
        struct Agarre { public Actor De; public HumanBodyBones Hueso, Hasta; public float Entre; public Vector3 Corre, Dedos; public Vector3? Lado; } static Actor entreManos, entreDe;
        static void Esposas() { if (entreManos == null || entreManos.G == null || entreDe?.A == null) return; var i = HuesoDe(entreDe, HumanBodyBones.LeftHand).position; var d = HuesoDe(entreDe, HumanBodyBones.RightHand).position; entreManos.G.transform.position = (i + d) / 2; if ((d - i).sqrMagnitude > 1e-5f) entreManos.G.transform.rotation = Quaternion.LookRotation(d - i, Vector3.up); }
        static readonly Dictionary<string, HumanBodyBones> Pares = HacerPares();
        static Dictionary<string, HumanBodyBones> HacerPares()
        {
            var d = new Dictionary<string, HumanBodyBones> { ["pelvis"] = HumanBodyBones.Hips, ["spine_01"] = HumanBodyBones.Spine, ["spine_02"] = HumanBodyBones.Chest, ["spine_03"] = HumanBodyBones.UpperChest, ["neck_01"] = HumanBodyBones.Neck, ["head"] = HumanBodyBones.Head };
            foreach (var (s, l) in new[] { ("_l", "Left"), ("_r", "Right") })
            {
                foreach (var (a, b) in new[] { ("clavicle", "Shoulder"), ("upperarm", "UpperArm"), ("lowerarm", "LowerArm"), ("hand", "Hand"), ("thigh", "UpperLeg"), ("calf", "LowerLeg"), ("foot", "Foot"), ("ball", "Toes") }) d[a + s] = (HumanBodyBones)Enum.Parse(typeof(HumanBodyBones), l + b);
                foreach (var (a, b) in new[] { ("thumb", "Thumb"), ("index", "Index"), ("middle", "Middle"), ("ring", "Ring"), ("pinky", "Little") }) { int k = 1; foreach (var f in new[] { "Proximal", "Intermediate", "Distal" }) d[$"{a}_0{k++}{s}"] = (HumanBodyBones)Enum.Parse(typeof(HumanBodyBones), l + b + f); }
            }
            return d;
        }
        // hueso del cuerpo propio si lo tiene; si no, el del juego
        static Transform HuesoDe(Actor a, HumanBodyBones b) { if (a.Propio != null) for (int i = 0; i < a.Propio.De.Length; i++) if (a.Propio.De[i] == b) return a.Propio.H[i]; return a.A.GetBoneTransform(b); }

        static void Vestir(Actor a, string archivo, float esc)
        {
            using var r = new BinaryReader(File.OpenRead(Recursos.Ruta(M, archivo))); if (new string(r.ReadChars(4)) != "SMS1") throw new Exception("personaje desconocido");
            string Texto() => System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); Vector3 V() => new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            var c = new Cuerpo { Esc = esc }; int nh = r.ReadInt32(); c.H = new Transform[nh]; c.Padre = new int[nh]; c.Nombre = new string[nh]; c.Rep = new Vector3[nh]; c.Fin = new Vector3[nh]; c.De = new HumanBodyBones[nh]; c.Chico = new Transform[nh]; c.Corr = new Quaternion[nh];
            for (int i = 0; i < nh; i++) { c.Nombre[i] = Texto(); c.Padre[i] = r.ReadInt32(); c.Rep[i] = V(); c.De[i] = Pares.TryGetValue(c.Nombre[i], out var hb) ? hb : HumanBodyBones.LastBone; } for (int i = 0; i < nh; i++) c.Fin[i] = V();
            var raiz = new GameObject("SaikoMods_cuerpo_" + a.Nombre); c.Raiz = raiz.transform; c.Raiz.SetParent(a.G.transform, false); c.Raiz.position = a.G.transform.position; c.Raiz.rotation = a.G.transform.rotation; float lg = Mathf.Max(0.0001f, a.G.transform.lossyScale.x); c.Raiz.localScale = Vector3.one * (esc / lg);
            for (int i = 0; i < nh; i++) { var t = new GameObject(c.Nombre[i]).transform; c.H[i] = t; t.SetParent(c.Padre[i] < 0 ? c.Raiz : c.H[c.Padre[i]], false); t.localPosition = c.Padre[i] < 0 ? c.Rep[i] : c.Rep[i] - c.Rep[c.Padre[i]]; }
            c.Pelvis = c.I("pelvis");

            // postura de fábrica del chico: giro de cada hueso según la malla
            var fab = new Dictionary<IntPtr, (Quaternion q, Vector3 p)>(); var inv = Quaternion.Inverse(a.G.transform.rotation);
            foreach (var s in a.G.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { if (s.sharedMesh == null) continue; var bs = s.bones; var bp = s.sharedMesh.bindposes; for (int i = 0; i < bs.Length && i < bp.Length; i++) if (bs[i] != null && !fab.ContainsKey(bs[i].Pointer)) { var m = s.transform.localToWorldMatrix * bp[i].inverse; fab[bs[i].Pointer] = (inv * Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1)), inv * ((Vector3)m.GetColumn(3) - a.G.transform.position)); } }
            (Quaternion q, Vector3 p) Fab(Transform t) => fab.TryGetValue(t.Pointer, out var v) ? v : (inv * t.rotation, inv * (t.position - a.G.transform.position)); int sin = 0;
            for (int i = 0; i < nh; i++) { if (c.De[i] == HumanBodyBones.LastBone) continue; var t = a.A.GetBoneTransform(c.De[i]); if (t == null && c.De[i] == HumanBodyBones.UpperChest) t = a.A.GetBoneTransform(HumanBodyBones.Chest); c.Chico[i] = t; if (t == null) { sin++; continue; } if (!fab.ContainsKey(t.Pointer)) sin += 100; }
            for (int i = 0; i < nh; i++)
            {
                if (c.Chico[i] == null) continue; var f = Fab(c.Chico[i]); var al = Quaternion.identity; var n = c.Nombre[i]; bool brazo = n.StartsWith("upperarm") || n.StartsWith("lowerarm") || n.StartsWith("thigh") || n.StartsWith("calf") || n.StartsWith("clavicle") || n.StartsWith("hand") || n.Contains("_0") && !n.StartsWith("spine") && !n.StartsWith("neck");
                if (brazo) { int hijo = -1; if (n.StartsWith("hand")) hijo = c.I("middle_01" + n.Substring(4)); else for (int k = 0; k < nh; k++) if (c.Padre[k] == i) { hijo = k; break; } if (hijo >= 0 && c.Chico[hijo] != null) al = Quaternion.FromToRotation(c.Rep[hijo] - c.Rep[i], Fab(c.Chico[hijo]).p - f.p); else if (c.Padre[i] >= 0 && n.Contains("_03")) al = Quaternion.identity; }
                c.Corr[i] = Quaternion.Inverse(f.q) * al;
            }
            for (int i = 0; i < nh; i++) if (c.Nombre[i].Contains("_03") && !c.Nombre[i].StartsWith("spine") && c.Chico[i] != null) { int p = c.Padre[i]; if (c.Chico[p] != null) c.Corr[i] = Quaternion.Inverse(Fab(c.Chico[i]).q) * (Fab(c.Chico[p]).q * c.Corr[p]); }
            c.CaderaChico = Fab(c.Chico[c.Pelvis]).p.y; MelonLogger.Msg($"Cine: cuerpo {archivo}: huesos {nh}, sin pareja {sin}, cadera chico {c.CaderaChico:0.000} propia {c.Rep[c.Pelvis].y * esc:0.000}, cabeza chico {Fab(a.A.GetBoneTransform(HumanBodyBones.Head)).p.y:0.000} propia {c.Rep[c.I("head")].y * esc:0.000}");
            foreach (bool d in new[] { true, false }) { string s = d ? "_r" : "_l"; var m = c.Rep[c.I("hand" + s)]; var dir = (c.Rep[c.I("middle_01" + s)] - m).normalized; var lado = (c.Rep[c.I("index_01" + s)] - c.Rep[c.I("pinky_01" + s)]).normalized; var marco = Quaternion.LookRotation(dir, lado); var palma = Vector3.Cross(dir, lado).normalized; var pulgar = c.Rep[c.I("thumb_03" + s)] - m; if (Vector3.Dot(palma, pulgar) < 0) palma = -palma; var eje = Vector3.Cross(dir, palma).normalized; if (d) { c.MarcoD = marco; c.EjeD = eje; } else { c.MarcoI = marco; c.EjeI = eje; } }

            foreach (var s in a.G.GetComponentsInChildren<Renderer>(true)) s.enabled = false;
            int np = r.ReadInt32(); 
            for (int p = 0; p < np; p++)
            {
                string nom = Texto(), tex = Texto(); float bri = r.ReadSingle(); int nv = r.ReadInt32(); var t0 = new Parte { N = nv, P = new System.Numerics.Vector4[nv], Q = new System.Numerics.Vector4[nv], P1 = new float[nv * 3], Q1 = new float[nv * 3], Ix = new byte[nv * 4], W = new float[nv * 4], V = new Il2CppStructArray<Vector3>(nv), Nn = new Il2CppStructArray<Vector3>(nv) }; var u = new Il2CppStructArray<Vector2>(nv);
                for (int i = 0; i < nv; i++) { var q = V(); t0.V[i] = q; t0.P[i] = new(q.x, q.y, q.z, 1); } for (int i = 0; i < nv; i++) { var q = V(); t0.Nn[i] = q; t0.Q[i] = new(q.x, q.y, q.z, 0); } for (int i = 0; i < nv; i++) u[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); r.Read(t0.Ix, 0, t0.Ix.Length); for (int i = 0; i < nv * 4; i++) t0.W[i] = r.ReadSingle();
                int ni = r.ReadInt32(); t0.Tri = new int[ni]; var t = new Il2CppStructArray<int>(ni); for (int i = 0; i < ni; i++) t[i] = t0.Tri[i] = r.ReadUInt16();
                var m = new Mesh { hideFlags = HideFlags.HideAndDontSave }; m.MarkDynamic(); m.vertices = t0.V; m.normals = t0.Nn; m.uv = u; m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.up, Vector3.one * 5); t0.Malla = m; c.Partes.Add(t0);
                var o = new GameObject(nom); o.transform.SetParent(c.Raiz, false); o.AddComponent<MeshFilter>().sharedMesh = m; var s = o.AddComponent<MeshRenderer>();
                Material mt; if (nom.StartsWith("brasas")) { s.sharedMaterial = MatBrasa(a, nom, Recursos.Imagen(M, tex)); s.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; continue; } var dibujo = nom == "dientes" || nom == "tendones" || nom == "sangre" || nom == "colmillos" || nom == "ojos" || nom.StartsWith("parche") || nom == "insignia" ? null : Dibujo(); var ima = Recursos.Imagen(M, tex); if (dibujo != null) { mt = new Material(dibujo) { name = "SaikoMods_" + nom, hideFlags = HideFlags.HideAndDontSave }; mt.SetTexture("_MainTex", ima); } else { mt = new Material(Shader.Find("Standard")) { name = "SaikoMods_" + nom, hideFlags = HideFlags.HideAndDontSave, mainTexture = ima }; mt.SetFloat("_Glossiness", bri); mt.SetFloat("_Metallic", 0); } s.sharedMaterial = mt; if (nom == "sangre") { mt.mainTexture = null; mt.color = new Color(0.58f, 0.0f, 0.015f); PrepararLlanto(a, t0, u); }
            }
            int ng = r.ReadInt32(); for (int g = 0; g < ng; g++) { string n = Texto(); int cu = r.ReadInt32(); var l = new List<(Parte, int[], Vector3[])>(); for (int q = 0; q < cu; q++) { var pa = c.Partes[r.ReadInt32()]; int k = r.ReadInt32(); var ix = new int[k]; var d = new Vector3[k]; for (int i = 0; i < k; i++) ix[i] = r.ReadInt32(); for (int i = 0; i < k; i++) d[i] = V(); l.Add((pa, ix, d)); if (!c.ConGestos.Contains(pa)) { c.ConGestos.Add(pa); c.Bases.Add((System.Numerics.Vector4[])pa.P.Clone()); } } c.Gestos[n] = l; }
            a.Propio = c; Mover(a); a.TieneCara = false; EnCapa(a);
        }
        // material de dibujo animado (RealToon, con contorno) tomado de la ropa de Saiko
        static Material Dibujo() { if (ella == null) return null; foreach (var r in ella.GetComponentsInChildren<SkinnedMeshRenderer>(true)) foreach (var m in r.sharedMaterials) if (m != null && m.name.StartsWith("nagacloth") && m.shader.name.StartsWith("RealToon")) return m; return null; }
        static void Mover(Actor a)
        {
            var c = a.Propio; if (c == null || c.Raiz == null || a.G.transform.position.y < -30) return; c.Raiz.position = a.G.transform.position; c.Raiz.rotation = a.G.transform.rotation;
            var cad = Quaternion.Inverse(a.G.transform.rotation) * (c.Chico[c.Pelvis].position - a.G.transform.position) * (c.Rep[c.Pelvis].y * c.Esc / c.CaderaChico); c.H[c.Pelvis].position = a.G.transform.position + a.G.transform.rotation * cad;
            for (int i = 0; i < c.H.Length; i++) if (c.Chico[i] != null) c.H[i].rotation = c.Chico[i].rotation * c.Corr[i];
            { float kc = c.CabDur <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - c.CabT0) / c.CabDur)); var cb = Vector3.Lerp(c.CabDe, c.CabA, kc); if (cb != Vector3.zero) foreach (var (n, f) in new[] { ("neck_01", 0.35f), ("head", 0.65f) }) { var t = c.H[c.I(n)]; var q = a.G.transform.rotation; t.rotation = q * Quaternion.Euler(cb * f) * Quaternion.Inverse(q) * t.rotation; } }
            Subir(a, c);
            foreach (bool d in new[] { true, false })
            {
                string s = d ? "_r" : "_l"; float peso = d ? a.PesoDer : a.PesoIzq; var alc = d ? a.AlcDer : a.AlcIzq; int hb = c.I("upperarm" + s), ha = c.I("lowerarm" + s), hm = c.I("hand" + s);
                var ag = d ? a.AgarraDer : a.AgarraIzq; if (ag.De != null && ag.De.G != null) { var ho = HuesoDe(ag.De, ag.Hueso); var hs = HuesoDe(ag.De, ag.Hasta); if (ho != null) alc = Quaternion.Inverse(a.G.transform.rotation) * (Vector3.Lerp(ho.position, hs != null ? hs.position : ho.position, ag.Entre) - a.G.transform.position) + ag.Corre; }
                if (peso > 0 && alc.HasValue)
                {
                    float k = Mathf.SmoothStep(0, 1, peso); Transform A = c.H[hb], B = c.H[ha], H = c.H[hm]; var q = a.G.transform.rotation; var qa = A.rotation; var qb = B.rotation; var qh = H.rotation; var polo = (d ? a.CodoDer : a.CodoIzq) ?? new Vector3(d ? 0.55f : -0.55f, -1f, -0.35f);
                    DosHuesos(A, B, H, a.G.transform.position + q * alc.Value, q * polo); var ante = (H.position - B.position).normalized; var marco = d ? c.MarcoD : c.MarcoI; Quaternion mano;
                    if (d ? c.ApuntaD : c.ApuntaI) mano = Quaternion.LookRotation(Vector3.Slerp(ante, a.G.transform.forward, 0.75f), Vector3.up);
                    else if (ag.De != null) mano = Quaternion.LookRotation(q * ag.Dedos, ag.Lado.HasValue ? q * ag.Lado.Value : Vector3.up);
                    else mano = Quaternion.LookRotation(ante, Vector3.Slerp(Vector3.up, q * new Vector3(d ? -1 : 1, 0, 0), 0.25f));
                    var fa = A.rotation; var fb = B.rotation; var fh = mano * Quaternion.Inverse(marco); A.rotation = Quaternion.Slerp(qa, fa, k); B.rotation = Quaternion.Slerp(qb, fb, k); H.rotation = Quaternion.Slerp(qh, fh, k);
                }
                float pu = Mathf.MoveTowards(d ? c.PunoD : c.PunoI, d ? c.PunoMetaD : c.PunoMetaI, Time.deltaTime * 4); if (d) c.PunoD = pu; else c.PunoI = pu; if (pu <= 0) continue; var eje = d ? c.EjeD : c.EjeI;
                foreach (var f in new[] { "index", "middle", "ring", "pinky" }) for (int q = 1; q <= 3; q++) { var t = c.H[c.I($"{f}_0{q}{s}")]; float g = (q == 1 ? 55f : q == 2 ? 70f : 45f) * (f == "index" ? 0.55f : 1); t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.AngleAxis(g, eje), pu); }
            }
            Estilizar(a); Gestos(a, c); Deformar(c);
        }
        // brazo de dos huesos: el codo se dobla hacia "polo", como un codo de verdad
        static void DosHuesos(Transform A, Transform B, Transform H, Vector3 meta, Vector3 polo)
        {
            float a = (B.position - A.position).magnitude, b = (H.position - B.position).magnitude; var d = meta - A.position; float L = Mathf.Clamp(d.magnitude, Mathf.Abs(a - b) + 0.02f, a + b - 0.004f); var n = d.normalized; var p = Vector3.ProjectOnPlane(polo, n).normalized; float x = (a * a - b * b + L * L) / (2 * L), y = Mathf.Sqrt(Mathf.Max(0, a * a - x * x)); var codo = A.position + n * x + p * y;
            A.rotation = Quaternion.FromToRotation(B.position - A.position, codo - A.position) * A.rotation; B.rotation = Quaternion.FromToRotation(H.position - B.position, A.position + n * L - B.position) * B.rotation;
        }
        static void Gestos(Actor a, Cuerpo c)
        {
            if (c.Gestos.Count == 0) return; var v = new Dictionary<string, float>(); foreach (var g in c.Pone) v[g.Key] = Mathf.Lerp(g.Value.de, g.Value.a, Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - g.Value.t0) / g.Value.dur)));
            if (a.HablaHasta > 0) { if (Reloj < a.HablaHasta) v["boca"] = (v.TryGetValue("boca", out var b) ? b : 0) + Mathf.Clamp01(Mathf.PerlinNoise(Reloj * 12f, 3) * 1.8f - 0.4f); else a.HablaHasta = 0; }
            if (Reloj > c.Parpadeo) { float e = (Reloj - c.Parpadeo) / 0.16f; if (e >= 1) c.Parpadeo = Reloj + 1.8f + 2.4f * Mathf.PerlinNoise(Reloj * 3.1f, 7); else v["parpadeo"] = Mathf.Sin(e * Mathf.PI); }
            bool cambio = false; foreach (var g in c.Gestos.Keys) { float n = v.TryGetValue(g, out var x) ? x : 0, o = c.Antes.TryGetValue(g, out var y) ? y : 0; if (Mathf.Abs(n - o) > 0.004f) cambio = true; } if (!cambio) return;
            foreach (var g in c.Gestos) foreach (var (pa, ix, _) in g.Value) { var ba = c.Bases[c.ConGestos.IndexOf(pa)]; foreach (int i in ix) pa.P[i] = ba[i]; } foreach (var g in c.Gestos) { float n = v.TryGetValue(g.Key, out var x) ? x : 0; c.Antes[g.Key] = n; if (n == 0) continue; foreach (var (pa, ix, d) in g.Value) for (int i = 0; i < ix.Length; i++) pa.P[ix[i]] += new System.Numerics.Vector4(d[i].x * n, d[i].y * n, d[i].z * n, 0); }
        }

        // ---------- electricidad ----------
        class Arco
        {
            const int Tr = 16; public GameObject G; readonly Mesh malla; readonly Vector3[] forma = new Vector3[Tr + 1]; float proximo; readonly Il2CppStructArray<Vector3> v = new((Tr + 1) * 4);
            static Material Mat(Color c) { var m = new Material(Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("Mobile/Particles/Additive") ?? Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave, mainTexture = Recursos.Imagen(M, "rayo.png") }; if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", c); else m.color = c; return m; }
            public Arco()
            {
                G = new GameObject("SaikoMods_arco"); malla = new Mesh { hideFlags = HideFlags.HideAndDontSave }; malla.MarkDynamic(); int n = Tr + 1; var uv = new Il2CppStructArray<Vector2>(n * 4); var t = new[] { new Il2CppStructArray<int>(Tr * 6), new Il2CppStructArray<int>(Tr * 6) };
                for (int c = 0; c < 2; c++) { for (int i = 0; i < n; i++) { uv[c * n * 2 + i * 2] = new Vector2(i / (float)Tr, 0); uv[c * n * 2 + i * 2 + 1] = new Vector2(i / (float)Tr, 1); } for (int i = 0; i < Tr; i++) { int a = c * n * 2 + i * 2, k = i * 6; t[c][k] = a; t[c][k + 1] = a + 1; t[c][k + 2] = a + 2; t[c][k + 3] = a + 2; t[c][k + 4] = a + 1; t[c][k + 5] = a + 3; } }
                malla.vertices = v; malla.uv = uv; malla.subMeshCount = 2; malla.SetTriangles(t[0], 0); malla.SetTriangles(t[1], 1); G.AddComponent<MeshFilter>().sharedMesh = malla; var r = G.AddComponent<MeshRenderer>(); var ms = new Il2CppReferenceArray<Material>(2); ms[0] = Mat(new Color(0.10f, 0.28f, 1f, 0.55f)); ms[1] = Mat(new Color(1.3f, 1.7f, 2.4f, 0.8f)); r.sharedMaterials = ms; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; G.SetActive(false);
            }
            public void Entre(Vector3 a, Vector3 b, float ancho, float desorden, Vector3 ojo)
            {
                G.SetActive(true); if (Reloj >= proximo) { proximo = Reloj + 0.04f; for (int i = 1; i < Tr; i++) { float bolsa = Mathf.Sin(i / (float)Tr * Mathf.PI); forma[i] = forma[i - 1] * 0.55f + UnityEngine.Random.insideUnitSphere * desorden * (0.35f + bolsa); if (i > Tr - 4) forma[i] *= (Tr - i) / 4f; } }
                int n = Tr + 1; for (int i = 0; i < n; i++) { var p = Vector3.Lerp(a, b, i / (float)Tr) + forma[i]; var q = i < Tr ? Vector3.Lerp(a, b, (i + 1) / (float)Tr) + forma[i + 1] : p + b - a; var lado = Vector3.Cross(q - p, ojo - p).normalized * ancho; v[i * 2] = p - lado * 3.2f; v[i * 2 + 1] = p + lado * 3.2f; v[n * 2 + i * 2] = p - lado * 0.8f; v[n * 2 + i * 2 + 1] = p + lado * 0.8f; }
                malla.vertices = v; malla.bounds = new Bounds((a + b) / 2, new Vector3(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y), Mathf.Abs(a.z - b.z)) + Vector3.one * 2);
            }
        }
        class Descarga { public Actor Quien, Desde; public Vector3 Corre; public float Ini, Hasta, RigidoHasta, Cambio; public readonly Arco[] Cuerpo = new Arco[5]; public readonly Arco[] Cable = new Arco[2]; public readonly int[] A = new int[5], B = new int[5]; public Transform[] H; public Light Luz; public AudioSource Son; public bool Cables; }
        static Descarga desc;
        static void QuitarDescarga() { if (desc == null) return; foreach (var x in desc.Cuerpo) if (x?.G != null) Object.Destroy(x.G); foreach (var x in desc.Cable) if (x?.G != null) Object.Destroy(x.G); if (desc.Luz != null) Object.Destroy(desc.Luz.gameObject); desc = null; }
        static readonly HumanBodyBones[] Puntos = { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.Neck, HumanBodyBones.Head, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg };
        static void Electrizar(Actor q, Actor arma, Vector3 corre, float seg, float rigido)
        {
            QuitarDescarga(); desc = new Descarga { Quien = q, Desde = arma, Corre = corre, Ini = Reloj, Hasta = Reloj + seg, RigidoHasta = Reloj + rigido, Cables = arma != null }; var l = new List<Transform>(); foreach (var b in Puntos) { var t = HuesoDe(q, b); if (t != null) l.Add(t); } desc.H = l.ToArray(); for (int i = 0; i < 5; i++) desc.Cuerpo[i] = new Arco(); for (int i = 0; i < 2; i++) desc.Cable[i] = new Arco();
            desc.Luz = new GameObject("SaikoMods_luz_descarga").AddComponent<Light>(); desc.Luz.type = LightType.Point; desc.Luz.range = 6; desc.Luz.color = new Color(0.45f, 0.7f, 1f); desc.Luz.renderMode = LightRenderMode.ForcePixel; desc.Son = Recursos.SonidoEn(M, "arco.wav", desc.Luz.transform, 0.9f); if (desc.Son != null) desc.Son.spatialBlend = 0.2f;
        }
        // rigidez y temblor: se suma a la animación, antes de dibujar
        static void Temblar()
        {
            if (desc == null || Reloj > desc.RigidoHasta || caido == desc.Quien) return; float f = Mathf.Clamp01((Reloj - desc.Ini) * 9); void G(HumanBodyBones b, float x, float te) { var q = HuesoDe(desc.Quien, b); if (q != null) q.localRotation *= Quaternion.Euler(x * f + UnityEngine.Random.Range(-te, te) * f, UnityEngine.Random.Range(-te, te) * f, UnityEngine.Random.Range(-te, te) * f); }
            G(HumanBodyBones.Spine, -8, 3); G(HumanBodyBones.Chest, -10, 4); G(HumanBodyBones.Neck, -12, 6); G(HumanBodyBones.Head, -14, 8); foreach (var b in new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand }) G(b, 0, 12); foreach (var b in new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg }) G(b, 0, 3);
        }
        static void Chispas(Camera cam)
        {
            if (desc == null) return; if (Reloj > desc.Hasta || desc.H.Length < 3) { QuitarDescarga(); return; } var ojo = cam.transform.position; bool fuerte = Reloj < desc.RigidoHasta; int activos = fuerte ? 5 : Mathf.PerlinNoise(Reloj * 1.9f, 4) > 0.5f ? 2 : 0;
            if (Reloj > desc.Cambio) { desc.Cambio = Reloj + 0.08f; for (int i = 0; i < 5; i++) { desc.A[i] = UnityEngine.Random.Range(0, desc.H.Length); for (int k = 0; k < 7; k++) { desc.B[i] = UnityEngine.Random.Range(0, desc.H.Length); float d = Vector3.Distance(desc.H[desc.A[i]].position, desc.H[desc.B[i]].position); if (d > 0.12f && d < 0.65f) break; } } }
            for (int i = 0; i < 5; i++) if (i < activos) desc.Cuerpo[i].Entre(desc.H[desc.A[i]].position, desc.H[desc.B[i]].position, fuerte ? 0.008f : 0.005f, 0.05f, ojo); else desc.Cuerpo[i].G.SetActive(false);
            var pecho = HuesoDe(desc.Quien, HumanBodyBones.Chest).position; for (int i = 0; i < 2; i++) if (desc.Cables && fuerte && desc.Desde?.G != null) { var t = desc.Desde.G.transform; desc.Cable[i].Entre(t.position + t.rotation * (desc.Corre + Vector3.right * (i == 0 ? -0.012f : 0.012f)), pecho + Vector3.up * (i == 0 ? 0.06f : -0.1f) + (t.position - pecho).normalized * 0.1f, 0.006f, 0.02f, ojo); } else desc.Cable[i].G.SetActive(false);
            desc.Luz.transform.position = pecho + Vector3.up * 0.3f + (ojo - pecho).normalized * 0.5f; desc.Luz.intensity = activos == 0 ? 0 : UnityEngine.Random.Range(0.35f, fuerte ? 1.15f : 0.5f); if (desc.Son != null) desc.Son.volume = activos == 0 ? 0 : fuerte ? 0.9f : 0.3f;
        }

        static bool OrdenPersona(string[] p, Func<int, string> R, Func<int, float, float> O)
        {
            switch (p[0])
            {
                // persona nombre archivo.sms1 [tamaño]: viste a un alumno ya copiado con un cuerpo propio
                case "persona": Vestir(Act(p[1]), p[2], O(3, 1)); return true;
                case "gesto": { var c = Act(p[1]).Propio; c.Pone[p[2]] = (c.Antes.TryGetValue(p[2], out var v) ? v : 0, N(p[3]), Reloj, Mathf.Max(0.02f, O(4, 0.25f))); return true; }   // gesto nombre boca|grito|enojo|calma valor [segundos]
                case "desploma": Desplomar(Act(p[1]), new Vector3(O(2, 0), O(3, 0), O(4, 0))); return true;   // cae con física; empuje en los ejes del personaje
                case "recompone": Recomponer(); return true;
                // codo personaje izq|der x y z: hacia dónde se dobla el codo (ejes del personaje)
                case "codo": { var a = Act(p[1]); var v = p[3] == "no" ? (Vector3?)null : new Vector3(N(p[3]), N(p[4]), N(p[5])); if (p[2] == "izq") a.CodoIzq = v; else a.CodoDer = v; return true; }
                // agarra personaje izq|der otro Hueso HastaHueso entre(0-1) dx dy dz dedosx dedosy dedosz [peso inicial] [hacia dónde queda el lado del índice: x y z]
                case "agarra": { var a = Act(p[1]); bool z = p[2] == "izq"; var g = p[3] == "no" ? default : new Agarre { De = Act(p[3]), Hueso = Hueso(p[4]), Hasta = Hueso(p[5]), Entre = N(p[6]), Corre = new Vector3(N(p[7]), N(p[8]), N(p[9])), Dedos = new Vector3(N(p[10]), N(p[11]), N(p[12])), Lado = p.Length > 16 ? new Vector3(N(p[14]), N(p[15]), N(p[16])) : null }; if (z) { a.AgarraIzq = g; a.MetaIzq = g.De != null ? 1 : 0; a.AlcIzq ??= Vector3.up; if (g.De != null) a.PesoIzq = O(13, 1); } else { a.AgarraDer = g; a.MetaDer = g.De != null ? 1 : 0; a.AlcDer ??= Vector3.up; if (g.De != null) a.PesoDer = O(13, 1); } return true; }
                // entre_manos objeto personaje: el objeto queda entre las dos muñecas (esposas)
                case "entre_manos": { entreManos = p[1] == "no" ? null : Act(p[1]); entreDe = entreManos != null ? Act(p[2]) : null; if (entreManos != null) entreManos.Colocado = false; return true; }
                // cabeza personaje abajo izquierda ladeo segundos (grados): inclina la cabeza y el cuello
                case "cabeza": { var c = Act(p[1]).Propio; float k = c.CabDur <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - c.CabT0) / c.CabDur)); c.CabDe = Vector3.Lerp(c.CabDe, c.CabA, k); c.CabA = new Vector3(N(p[2]), -N(p[3]), N(p[4])); c.CabT0 = Reloj; c.CabDur = O(5, 0.4f); return true; }
                case "puno": { var c = Act(p[1]).Propio; if (p[2] == "izq") c.PunoMetaI = N(p[3]); else c.PunoMetaD = N(p[3]); return true; }
                case "apunta": { var c = Act(p[1]).Propio; if (p[2] == "izq") c.ApuntaI = p[3] == "1"; else c.ApuntaD = p[3] == "1"; return true; }   // la mano queda recta hacia adelante
                // en_mano objeto personaje izq|der x y z rx ry rz   (ejes de la mano: Z hacia los dedos, Y hacia el índice)
                case "en_mano": { var o = Act(p[1]); var c = Act(p[2]).Propio; bool d = p[3] != "izq"; var h = c.H[c.I(d ? "hand_r" : "hand_l")]; var m = d ? c.MarcoD : c.MarcoI; o.Colocado = false; o.G.SetActive(true); var e = o.G.transform.lossyScale; o.G.transform.SetParent(h, false); o.G.transform.localScale = e / Mathf.Max(0.001f, h.lossyScale.x); o.G.transform.localPosition = m * new Vector3(O(4, 0), O(5, 0), O(6, 0)); o.G.transform.localRotation = m * Quaternion.Euler(O(7, 0), O(8, 0), O(9, 0)); return true; }
                // electro personaje segundos rigidez [arma x y z]   |   electro no
                case "electro": if (p[1] == "no") QuitarDescarga(); else Electrizar(Act(p[1]), p.Length > 4 ? Act(p[4]) : null, new Vector3(O(5, 0), O(6, 0), O(7, 0)), N(p[2]), N(p[3])); return true;
            }
            return false;
        }
    }
}
