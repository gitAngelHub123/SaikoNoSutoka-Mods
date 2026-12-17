// Órdenes extra del director: objetos, uniformes, brazos, sirenas, humo, llamas, sombras y dibujos en el suelo.
using System;
using System.Collections.Generic;
using System.Globalization;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SaikoComun
{
    public static partial class Cine
    {
        static readonly List<(SkinnedMeshRenderer r, Il2CppReferenceArray<Material> m)> originales = new();
        class Destello { public Transform T; public Vector3 Corre; public Material M; public GameObject G; public Color C; public float Tam; }
        static readonly Dictionary<string, Destello> destellos = new(); static Texture2D brillo;
        class Sirena { public Light Roja, Azul; public Destello GR, GA; public Transform Donde; public Vector3 Corre; public float Fuerza, Fase; }
        class Mota { public GameObject G; public float Nace, Vida, Tam; public Vector3 Vel; public Material M; public Color C; }
        class Humo { public string N; public Vector3 P; public Transform T; public Color C; public float Tam, Ritmo, Alto, Ancho, Debe, Hasta; }
        static readonly Dictionary<string, Sirena> sirenas = new(); static readonly List<Mota> motas = new(); static readonly Dictionary<string, Humo> humos = new(); static Texture2D suave;
        static void LimpiarExtra()
        { QuitarCuerpo();
            QuitarDescarga(); QuitarDemonio(); QuitarAlba(); QuitarBruja(); Recomponer(); entreManos = entreDe = null; dedosPeso.Clear(); corazonDe = null; corazonPeso = corazonMeta = 0; puestas.Clear(); suaves.Clear(); fundidos.Clear(); rampas.Clear(); QuitarEstilo(); QuitarContorno(); impactos = 0; impactoPuesto = false; recorridos.Clear(); subidas.Clear(); barandas.Clear(); QuitarSuelo(); sinParticulas = null; foreach (var (q, e) in particulasOff) if (q != null) q.enabled = e; particulasOff.Clear(); puertasAuto.Clear(); MoverHojas(true);
            foreach (var m in motas) if (m.G != null) Object.Destroy(m.G); motas.Clear(); humos.Clear(); foreach (var s in sirenas.Values) { if (s.Roja != null) Object.Destroy(s.Roja.gameObject); if (s.Azul != null) Object.Destroy(s.Azul.gameObject); if (s.GR != null) Object.Destroy(s.GR.G); if (s.GA != null) Object.Destroy(s.GA.G); } sirenas.Clear(); foreach (var d in destellos.Values) if (d.G != null) Object.Destroy(d.G); destellos.Clear();
            foreach (var (r, m) in originales) if (r != null) r.sharedMaterials = m; originales.Clear();
        }
        static Color Col(string[] p, int i, float a = 1) => new(N(p[i]), N(p[i + 1]), N(p[i + 2]), a);
        static HumanBodyBones Hueso(string n) => (HumanBodyBones)Enum.Parse(typeof(HumanBodyBones), n);
        static void Nuevo(string n, GameObject g, Animator an = null) { if (actores.TryGetValue(n, out var v) && v.Copia) Object.Destroy(v.G); actores[n] = new Actor { Nombre = n, G = g, A = an, Copia = true }; }

        static bool Extra(string[] p, Func<int, string> R, Func<int, float, float> O)
        {
            switch (p[0])
            {
                // modelo propio (.smd1) como personaje quieto: modelo nombre archivo [tamaño]
                case "modelo": { var g = Recursos.Modelo(M, p[2]); g.name = "SaikoMods_" + p[1]; g.transform.localScale = Vector3.one * O(3, 1); Nuevo(p[1], g); EnCapa(actores[p[1]]); g.transform.position = Vector3.down * 50; return true; }
                case "escala": Act(p[1]).G.transform.localScale *= N(p[2]); return true;
                // objeto fijo a un hueso: pegado nombre personaje Hueso x y z rx ry rz   (ejes del personaje, en metros desde el hueso)
                case "pegado": { var o = Act(p[1]); var a = Act(p[2]); var h = HuesoDe(a, Hueso(p[3])); o.Colocado = false; var t = a.G.transform; o.G.SetActive(true); o.G.transform.position = h.position + t.rotation * new Vector3(N(p[4]), N(p[5]), N(p[6])); o.G.transform.rotation = t.rotation * Quaternion.Euler(N(p[7]), N(p[8]), N(p[9])); o.G.transform.SetParent(h, true); return true; }
                case "suelta": { var o = Act(p[1]); o.G.transform.SetParent(null, true); return true; }
                // brazo hacia un punto del propio personaje: alcanza personaje izq|der x y z   |   alcanza personaje izq|der no
                case "alcanza": { var a = Act(p[1]); bool z = p[2] == "izq"; if (p[3] == "no") { if (z) a.MetaIzq = 0; else a.MetaDer = 0; } else { var v = new Vector3(N(p[3]), N(p[4]), N(p[5])); if (z) { a.AlcIzq = v; a.MetaIzq = 1; } else { a.AlcDer = v; a.MetaDer = 1; } } return true; }
                case "flota": { var a = Act(p[1]); a.Flota = N(p[2]); a.FlotaFrec = O(3, 1); return true; }
                case "inclina": { var a = Act(p[1]); a.InclMeta = N(p[2]); a.LadoMeta = N(p[3]); a.InclVel = O(4, 60); if (a.InclVel <= 0) { a.Incl = a.InclMeta; a.Lado = a.LadoMeta; } return true; }
                // policía: camisa azul, pantalón negro
                case "particulas": ParticulasDe(Act(p[1]), p[2] == "1"); return true;   // apaga los efectos del juego pegados al personaje (manchas del ataque)
                case "corazon_manos": { if (p[2] == "no") corazonMeta = 0; else { corazonDe = Act(p[1]); corazonMeta = 1; corazonEn = new Vector3(0, O(3, -0.20f), O(4, 0.27f)); corazonVel = 1f / Mathf.Max(0.05f, N(p[2])); } return true; }   // corazon_manos personaje segundos [alto adelante] | personaje no: junta las manos en forma de corazón, medido desde la cabeza
                case "dedos": dedosPeso[p[1]] = N(p[2]); return true;   // dedos personaje 0 a 1: mano abierta en abanico (junto con agarra)
                case "uniformado": Uniformado(Act(p[1])); return true;
                // silueta de un solo color: sombra personaje r g b opacidad
                case "sombra": Sombra(Act(p[1]), Col(p, 2, N(p[5]))); return true;
                case "tinta": { var a = Act(p[1]); foreach (var r in a.G.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m != null && m.name == "SaikoMods_sombra") m.color = Col(p, 2, N(p[5])); return true; }
                case "sirena": { if (p.Length < 5) { if (sirenas.TryGetValue(p[1], out var v)) { if (v.Roja != null) Object.Destroy(v.Roja.gameObject); if (v.Azul != null) Object.Destroy(v.Azul.gameObject); if (v.GR != null) Object.Destroy(v.GR.G); if (v.GA != null) Object.Destroy(v.GA.G); sirenas.Remove(p[1]); } return true; }
                    if (!sirenas.TryGetValue(p[1], out var s)) { Light L(Color c) { var l = new GameObject("SaikoMods_sirena").AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.renderMode = LightRenderMode.ForcePixel; return l; } sirenas[p[1]] = s = new Sirena { Roja = L(new Color(1, 0.05f, 0.08f)), Azul = L(new Color(0.1f, 0.25f, 1)), Fase = sirenas.Count * 0.37f }; }
                    s.Fuerza = O(5, 2.5f); foreach (var l in new[] { s.Roja, s.Azul }) { l.transform.position = Local(p[2], p[3], p[4]) + Quaternion.Euler(0, escenaGiro, 0) * Vector3.right * (l == s.Roja ? -0.4f : 0.4f); l.range = O(6, 14); } return true; }
                // resplandor que mira a la cámara: destello nombre personaje Hueso|raiz x y z r g b tamaño   |   destello nombre (quitar)
                case "destello": { if (destellos.TryGetValue(p[1], out var v)) { if (v.G != null) Object.Destroy(v.G); destellos.Remove(p[1]); } if (p.Length < 10) return true; var a = Act(p[2]); destellos[p[1]] = NuevoDestello(p[3] == "raiz" ? a.G.transform : HuesoDe(a, Hueso(p[3])), a.G.transform.rotation * new Vector3(N(p[4]), N(p[5]), N(p[6])), Col(p, 7), N(p[10])); return true; }
                case "sirena_de": { var s = sirenas[p[1]]; s.Donde = Act(p[2]).G.transform; s.Corre = new Vector3(N(p[3]), N(p[4]), N(p[5])); s.GR ??= NuevoDestello(null, Vector3.zero, new Color(1, 0.12f, 0.15f), 1.5f); s.GA ??= NuevoDestello(null, Vector3.zero, new Color(0.25f, 0.45f, 1), 1.5f); return true; }
                // linterna encendida en la mano: foco nombre personaje Hueso r g b fuerza alcance ángulo [bajar]
                case "foco": { if (luces.TryGetValue(p[1], out var v) && v != null) Object.Destroy(v.gameObject); var a = Act(p[2]); var l = new GameObject("SaikoMods_foco").AddComponent<Light>(); l.type = LightType.Spot; l.color = Col(p, 4); l.intensity = N(p[7]); l.range = N(p[8]); l.spotAngle = N(p[9]); l.shadows = LightShadows.Soft; l.renderMode = LightRenderMode.ForcePixel; l.transform.SetParent(a.G.transform, false); l.transform.position = HuesoDe(a, Hueso(p[3])).position + a.G.transform.forward * 0.15f; l.transform.rotation = a.G.transform.rotation * Quaternion.Euler(O(10, 4), 0, 0); luces[p[1]] = l; return true; }
                case "zapatos": foreach (var t in Act(p[1]).G.GetComponentsInChildren<Transform>(true)) if (t.name == "left shoes" || t.name == "right shoes") t.gameObject.SetActive(true); return true;
                case "enciende": foreach (var t in Act(p[1]).G.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var q = t.transform; while (q != null && q != Act(p[1]).G.transform) { q.gameObject.SetActive(true); q = q.parent; } t.enabled = true; } return true;
                // humo nombre x y z r g b tamaño porSegundo alto ancho [segundos]   |   humo nombre (apagar)
                case "humo": { if (p.Length < 5) { humos.Remove(p[1]); return true; } humos[p[1]] = new Humo { N = p[1], P = Local(p[2], p[3], p[4]), C = Col(p, 5), Tam = N(p[8]), Ritmo = N(p[9]), Alto = O(10, 1), Ancho = O(11, 0.2f), Hasta = p.Length > 12 ? Reloj + N(p[12]) : float.MaxValue }; return true; }
                case "humo_de": { humos[p[1]].T = HuesoDe(Act(p[2]), Hueso(p[3])); return true; }
                // dibujo en el suelo: suelo nombre archivo x y z tamaño [r g b]   |   suelo nombre (quitar)
                case "suelo": { if (carteles.TryGetValue(p[1], out var v) && v != null) Object.Destroy(v); carteles.Remove(p[1]); if (p.Length < 7) return true; var g = EnSuelo(M, p[2], Local(p[3], p[4], p[5]), N(p[6]), p.Length > 9 ? Col(p, 7) : Color.white); creados.Add(g); carteles[p[1]] = g; return true; }
                case "suelocolor": { if (carteles.TryGetValue(p[1], out var v) && v != null) v.GetComponent<MeshRenderer>().sharedMaterial.color = Col(p, 2, O(5, 1)); return true; }
            }
            return false;
        }
        public static GameObject EnSuelo(string mod, string archivo, Vector3 donde, float tam, Color c)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = "SaikoMods_suelo"; Object.DestroyImmediate(g.GetComponent<Collider>()); var r = g.GetComponent<MeshRenderer>(); r.material = new Material(Shader.Find("Sprites/Default")) { mainTexture = Recursos.Imagen(mod, archivo), hideFlags = HideFlags.HideAndDontSave, color = c }; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.transform.position = donde + Vector3.up * 0.02f; g.transform.rotation = Quaternion.Euler(90, 0, 0); g.transform.localScale = Vector3.one * tam; return g;
        }
        static Destello NuevoDestello(Transform t, Vector3 corre, Color c, float tam)
        {
            if (brillo == null) { const int L = 96; brillo = new Texture2D(L, L, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; var px = new Color32[L * L]; for (int y = 0; y < L; y++) for (int x = 0; x < L; x++) { float u = Mathf.Abs(x - 47.5f) / 48, v = Mathf.Abs(y - 47.5f) / 48, r = Mathf.Sqrt(u * u + v * v), a = Mathf.Pow(Mathf.Clamp01(1 - r), 3) * 0.9f + Mathf.Pow(Mathf.Clamp01(1 - r * 4), 2) + Mathf.Clamp01(1 - v * 26) * Mathf.Pow(Mathf.Clamp01(1 - u), 2) * 0.6f + Mathf.Clamp01(1 - u * 26) * Mathf.Pow(Mathf.Clamp01(1 - v), 3) * 0.3f; px[y * L + x] = new Color(1, 1, 1, Mathf.Clamp01(a)); } brillo.SetPixels32(px); brillo.Apply(); }
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = "SaikoMods_destello"; Object.DestroyImmediate(g.GetComponent<Collider>()); var m = new Material(Shader.Find("Sprites/Default")) { mainTexture = brillo, hideFlags = HideFlags.HideAndDontSave, renderQueue = 3100, color = c }; var r0 = g.GetComponent<MeshRenderer>(); r0.sharedMaterial = m; r0.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return new Destello { T = t, Corre = corre, M = m, G = g, C = c, Tam = tam };
        }
        static void Brillar(Destello d, Vector3 p, float fuerza, Camera cam) { if (d == null || d.G == null) return; var q = cam.transform.position - p; d.G.transform.position = p + q.normalized * 0.12f; d.G.transform.rotation = cam.transform.rotation; d.G.transform.localScale = Vector3.one * d.Tam * (0.75f + 0.25f * fuerza); d.M.color = new Color(d.C.r, d.C.g, d.C.b, d.C.a * Mathf.Clamp01(fuerza)); }
        static void Brazos(float dt)
        {
            VigilarParticulas();
            foreach (var a in actores.Values)
            {
                if (a.G == null) continue; a.Incl = Mathf.MoveTowards(a.Incl, a.InclMeta, dt * Mathf.Max(1, a.InclVel)); a.Lado = Mathf.MoveTowards(a.Lado, a.LadoMeta, dt * Mathf.Max(1, a.InclVel)); if (a.A == null) continue; a.PesoIzq = Mathf.MoveTowards(a.PesoIzq, a.MetaIzq, dt * 2.5f); a.PesoDer = Mathf.MoveTowards(a.PesoDer, a.MetaDer, dt * 2.5f);
                if (a.Propio != null) continue; if (a.Esposada.HasValue) { var ca = a.A.GetBoneTransform(HumanBodyBones.Hips); if (ca != null) { var lo = Quaternion.Inverse(a.G.transform.rotation) * (ca.position - a.G.transform.position); var e = a.Esposada.Value; a.AlcIzq = lo + new Vector3(-e.x, e.y, e.z); a.AlcDer = lo + e; a.MetaIzq = a.MetaDer = a.PesoIzq = a.PesoDer = 1; } } SeguirAgarre(a); if (a.CodoIzq.HasValue || a.CodoDer.HasValue) { foreach (bool z in new[] { true, false }) { var al = z ? a.AlcIzq : a.AlcDer; float w = Mathf.SmoothStep(0, 1, z ? a.PesoIzq : a.PesoDer); if (!al.HasValue || w <= 0) continue; var A = a.A.GetBoneTransform(z ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm); var B = a.A.GetBoneTransform(z ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm); var H = a.A.GetBoneTransform(z ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand); var qa = A.rotation; var qb = B.rotation; var q = a.G.transform.rotation; DosHuesos(A, B, H, a.G.transform.position + q * al.Value, q * ((z ? a.CodoIzq : a.CodoDer) ?? Vector3.down)); var fa = A.rotation; var fb = B.rotation; A.rotation = Quaternion.Slerp(qa, fa, w); B.rotation = Quaternion.Slerp(qb, fb, w); } Palmas(a); continue; }
                if (a.PesoIzq > 0 && a.AlcIzq.HasValue) Brazo(a, true, a.G.transform.position + a.G.transform.rotation * a.AlcIzq.Value, Mathf.SmoothStep(0, 1, a.PesoIzq)); if (a.PesoDer > 0 && a.AlcDer.HasValue) Brazo(a, false, a.G.transform.position + a.G.transform.rotation * a.AlcDer.Value, Mathf.SmoothStep(0, 1, a.PesoDer));
            }
            ManosCorazon(dt);
        }
        // personajes del juego: la mano sigue a un hueso (agarra) con la palma y los dedos orientados, y los dedos se abren (dedos)
        static readonly Dictionary<string, (Vector3 c, Vector3 d, Vector3 l)> suaves = new();   // la mano viaja de una postura a otra, no salta
        static void SeguirAgarre(Actor a)
        {
            foreach (bool z in new[] { true, false }) { var g = z ? a.AgarraIzq : a.AgarraDer; if (g.De == null || g.De.G == null) continue; var ho = HuesoDe(g.De, g.Hueso); var hs = HuesoDe(g.De, g.Hasta); if (ho == null) continue; string cl = a.Nombre + z; float s = 1 - Mathf.Exp(-Time.deltaTime * 9f); if (!suaves.TryGetValue(cl, out var y)) y = (g.Corre, g.Dedos, g.Lado ?? Vector3.forward); else y = (Vector3.Lerp(y.c, g.Corre, s), Vector3.Slerp(y.d, g.Dedos, s), Vector3.Slerp(y.l, g.Lado ?? Vector3.forward, s)); suaves[cl] = y; var v = Quaternion.Inverse(a.G.transform.rotation) * (Vector3.Lerp(ho.position, hs != null ? hs.position : ho.position, g.Entre) - a.G.transform.position) + y.c + new Vector3(Mathf.PerlinNoise(Reloj * 1.7f, z ? 2 : 11) - 0.5f, Mathf.PerlinNoise(Reloj * 2.1f, z ? 5 : 17) - 0.5f, Mathf.PerlinNoise(Reloj * 1.5f, z ? 8 : 23) - 0.5f) * 0.018f; if (z) a.AlcIzq = v; else a.AlcDer = v; }
        }
        // manos en forma de corazón: los dedos se curvan y se tocan arriba, los pulgares bajan y se tocan abajo. La separación se calcula con los dedos de cada personaje.
        static Actor corazonDe; static float corazonPeso, corazonMeta, corazonVel = 3; static Vector3 corazonEn; static readonly float[] corazonAncho = { 0.05f, 0.05f };
        static void ManosCorazon(float dt)
        {
            corazonPeso = Mathf.MoveTowards(corazonPeso, corazonMeta, dt * corazonVel); var a = corazonDe; if (a == null || corazonPeso <= 0) return; if (a.G == null || a.A == null) { corazonDe = null; return; }
            float w = Mathf.SmoothStep(0, 1, corazonPeso); var q = a.G.transform.rotation; var centro = a.A.GetBoneTransform(HumanBodyBones.Head).position + q * (corazonEn + new Vector3(0, 0.006f * Mathf.Sin(Reloj * 5f), 0.02f * Mathf.Max(0, Mathf.Sin(Reloj * 7f))));
            foreach (bool z in new[] { true, false })
            {
                float s = z ? -1 : 1; int n = z ? 0 : 1; Transform T(HumanBodyBones i, HumanBodyBones d) => a.A.GetBoneTransform(z ? i : d);
                var A = T(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm); var B = T(HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm); var H = T(HumanBodyBones.LeftHand, HumanBodyBones.RightHand); int b0 = (int)(z ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal); Transform F(int f, int k) => a.A.GetBoneTransform((HumanBodyBones)(b0 + f * 3 + k)); if (F(1, 0) == null || F(4, 0) == null || F(0, 0) == null) return;
                var qa = A.localRotation; var qb = B.localRotation; var qh = H.localRotation; var antes = new Quaternion[15]; for (int i = 0; i < 15; i++) { var t = F(i / 3, i % 3); if (t != null) antes[i] = t.localRotation; }
                Vector3 V(float x, float y, float f) => q * new Vector3(-s * x, y, f).normalized;   // x positivo = hacia la otra mano
                for (int vez = 0; vez < 3; vez++)
                {
                    DosHuesos(A, B, H, centro + q * new Vector3(s * corazonAncho[n], -0.065f, 0), q * new Vector3(s, -0.75f, -0.1f));
                    var dd = (F(2, 0).position - H.position).normalized; var pal = Vector3.Cross(F(1, 0).position - H.position, F(4, 0).position - H.position).normalized * (z ? -1 : 1); H.rotation = Quaternion.LookRotation(V(0.12f, 1, 0.10f), V(1, 0, -0.15f)) * Quaternion.Inverse(Quaternion.LookRotation(dd, pal)) * H.rotation;
                    for (int f = 1; f < 5; f++) for (int k = 0; k < 3; k++) { var t = F(f, k); if (t == null) continue; var h = k < 2 ? F(f, k + 1) : t.childCount > 0 ? t.GetChild(0) : null; var v = h != null ? h.position - t.position : t.position - F(f, 1).position; t.rotation = Quaternion.FromToRotation(v, k == 0 ? V(0.05f, 1, 0.06f) : k == 1 ? V(1, 0.45f, 0) : V(0.75f, -0.75f, 0)) * t.rotation; }
                    var punta = F(1, 2); var fin = punta.childCount > 0 ? punta.GetChild(0).position : punta.position + (punta.position - F(1, 1).position).normalized * 0.018f; float falta = (Quaternion.Inverse(q) * (fin - centro)).x * s - 0.005f; corazonAncho[n] = Mathf.Clamp(corazonAncho[n] - falta, 0.02f, 0.14f);
                }
                {   // el pulgar baja hasta la punta del corazón
                    var p0 = F(0, 0); var p1 = F(0, 1); var p2 = F(0, 2); float l = (p1.position - p0.position).magnitude + (p2.position - p1.position).magnitude * 1.5f; var lo = Quaternion.Inverse(q) * (p0.position - centro); float dx = Mathf.Abs(lo.x) - 0.004f; var meta = centro + q * new Vector3(s * 0.004f, lo.y - Mathf.Sqrt(Mathf.Max(0.0002f, l * l - dx * dx)), lo.z * 0.6f); foreach (var (t, h) in new[] { (p0, p1), (p1, p2) }) t.rotation = Quaternion.FromToRotation(h.position - t.position, meta - t.position) * t.rotation; var pf = p2.childCount > 0 ? p2.GetChild(0).position - p2.position : p2.position - p1.position; p2.rotation = Quaternion.FromToRotation(pf, meta - p2.position) * p2.rotation;
                }
                if (w < 1) { A.localRotation = Quaternion.Slerp(qa, A.localRotation, w); B.localRotation = Quaternion.Slerp(qb, B.localRotation, w); H.localRotation = Quaternion.Slerp(qh, H.localRotation, w); for (int i = 0; i < 15; i++) { var t = F(i / 3, i % 3); if (t != null) t.localRotation = Quaternion.Slerp(antes[i], t.localRotation, w); } }
            }
        }
        static readonly List<(Renderer r, bool antes)> particulasOff = new(); static Actor sinParticulas; static float proximaPart;
        static void ParticulasDe(Actor a, bool si) { if (!si) { sinParticulas = a; proximaPart = 0; VigilarParticulas(); return; } sinParticulas = null; foreach (var (q, e) in particulasOff) if (q != null) q.enabled = e; particulasOff.Clear(); }
        static void VigilarParticulas()   // el juego las crea sobre la marcha: se revisa varias veces por segundo
        {
            if (sinParticulas == null || sinParticulas.G == null || Reloj < proximaPart) return; proximaPart = Reloj + 0.06f; var c = sinParticulas.G.transform.position;
            foreach (var q in Object.FindObjectsOfType<ParticleSystem>()) { if ((q.transform.position - c).sqrMagnitude > 16) continue; var r = q.GetComponent<Renderer>(); if (r == null || !r.enabled) continue; particulasOff.Add((r, true)); r.enabled = false; MelonLogger.Msg($"Cine: efecto oculto {q.name}"); }
        }
        static readonly Dictionary<string, float> dedosPeso = new();
        // abre la mano: cada dedo se estira hacia donde apunta la mano, en abanico
        static void AbrirDedos(Actor a, bool z, Vector3 dedos, Vector3 palma, float p)
        {
            var lado = Vector3.Cross(palma, dedos).normalized * (z ? -1 : 1); int b0 = (int)(z ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal); float[] abanico = { 52, 13, 2, -9, -21 };
            for (int f = 0; f < 5; f++)
            {
                var dir = (Quaternion.AngleAxis(abanico[f], palma) * dedos); if (Vector3.Dot(dir, lado) * abanico[f] < 0) dir = Quaternion.AngleAxis(-abanico[f], palma) * dedos; dir = (dir + palma * (f == 0 ? 0.25f : 0.08f)).normalized;
                for (int k = 0; k < 3; k++) { var t = a.A.GetBoneTransform((HumanBodyBones)(b0 + f * 3 + k)); if (t == null) continue; var h = k < 2 ? a.A.GetBoneTransform((HumanBodyBones)(b0 + f * 3 + k + 1)) : t.childCount > 0 ? t.GetChild(0) : null; if (h == null) continue; var v = h.position - t.position; if (v.sqrMagnitude < 1e-8f) continue; t.rotation = Quaternion.Slerp(t.rotation, Quaternion.FromToRotation(v, dir) * t.rotation, p); }
            }
        }
        static void Palmas(Actor a)
        {
            foreach (bool z in new[] { true, false })
            {
                var g = z ? a.AgarraIzq : a.AgarraDer; float w = Mathf.SmoothStep(0, 1, z ? a.PesoIzq : a.PesoDer); if (g.De == null || w <= 0) continue; var H = a.A.GetBoneTransform(z ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand); var m = a.A.GetBoneTransform(z ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal); var i = a.A.GetBoneTransform(z ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal); var l = a.A.GetBoneTransform(z ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal); if (m == null || i == null || l == null) continue;
                var q = a.G.transform.rotation; var dedos = (m.position - H.position).normalized; var palma = Vector3.Cross(i.position - H.position, l.position - H.position).normalized * (z ? -1 : 1); var de = Quaternion.LookRotation(dedos, palma); var su = suaves.TryGetValue(a.Nombre + z, out var y) ? y : (g.Corre, g.Dedos, g.Lado ?? Vector3.forward); var meta = Quaternion.LookRotation((q * su.Item2).normalized, q * su.Item3); H.rotation = Quaternion.Slerp(H.rotation, meta * Quaternion.Inverse(de) * H.rotation, w);
                if (dedosPeso.TryGetValue(a.Nombre, out var p) && p > 0) AbrirDedos(a, z, (q * su.Item2).normalized, Vector3.ProjectOnPlane(q * su.Item3, q * su.Item2).normalized, p * w);
            }
        }
        static void Uniformado(Actor a)
        {
            foreach (var r in a.G.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var ms = r.sharedMaterials; bool cambio = false; for (int i = 0; i < ms.Length; i++) if (ms[i] != null && (ms[i].name.StartsWith("Material.004") || ms[i].name.StartsWith("Material.005")))
                {
                    var o = ms[i].GetTexture("_MainTex"); if (o == null) continue; string k = "policia_" + o.name;
                    if (!uniformes.TryGetValue(k, out var t) || t == null)
                    {
                        var rt = RenderTexture.GetTemporary(512, 512, 0, RenderTextureFormat.ARGB32); var antes = RenderTexture.active; Graphics.Blit(o, rt); RenderTexture.active = rt; t = new Texture2D(512, 512, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave }; t.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); RenderTexture.active = antes; RenderTexture.ReleaseTemporary(rt);
                        var px = t.GetPixels32(); for (int q = 0; q < px.Length; q++) { Color c = px[q]; Color.RGBToHSV(c, out float h, out float s, out float v); var n = s < 0.28f && v > 0.22f ? Color.HSVToRGB(0.60f, 0.55f, v * 0.62f) : Color.HSVToRGB(0.63f, 0.45f, v * 0.45f); n.a = 1; px[q] = n; } t.SetPixels32(px); t.Apply(); uniformes[k] = t;
                    }
                    var m = new Material(ms[i]) { hideFlags = HideFlags.HideAndDontSave }; m.SetTexture("_MainTex", t); ms[i] = m; cambio = true;
                }
                if (cambio) r.sharedMaterials = ms;
            }
        }
        static void Sombra(Actor a, Color c)
        {
            var m = new Material(Shader.Find("Hidden/Internal-Colored")) { name = "SaikoMods_sombra", hideFlags = HideFlags.HideAndDontSave, renderQueue = 3000, color = c }; m.SetInt("_SrcBlend", 5); m.SetInt("_DstBlend", 10); m.SetInt("_ZWrite", 1); m.SetInt("_Cull", 2);
            foreach (var r in a.G.GetComponentsInChildren<Renderer>(true)) { var x = new Il2CppReferenceArray<Material>(r.sharedMaterials.Length); for (int i = 0; i < x.Length; i++) x[i] = m; r.sharedMaterials = x; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        }
        static Texture2D Suave()
        {
            if (suave != null) return suave; const int L = 64; suave = new Texture2D(L, L, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; var px = new Color32[L * L];
            for (int y = 0; y < L; y++) for (int x = 0; x < L; x++) { float u = (x - 31.5f) / 32, v = (y - 31.5f) / 32, r = Mathf.Sqrt(u * u + v * v), n = Mathf.PerlinNoise(x * 0.13f, y * 0.13f); px[y * L + x] = new Color(1, 1, 1, Mathf.Clamp01((1 - r) * 1.4f) * Mathf.Clamp01(n * 1.6f) * (r < 1 ? 1 : 0)); } suave.SetPixels32(px); suave.Apply(); return suave;
        }
        static void Efectos(float dt, Camera cam)
        {
            foreach (var s in sirenas.Values) { if (s.Donde != null && s.Roja != null) { var b = s.Donde.position + s.Donde.rotation * s.Corre; s.Roja.transform.position = b - s.Donde.right * 0.4f; s.Azul.transform.position = b + s.Donde.right * 0.4f; } float f = Mathf.Repeat(Reloj * 2.3f + s.Fase, 1); if (s.Roja != null) s.Roja.intensity = s.Fuerza * Mathf.Pow(Mathf.Max(0, Mathf.Sin(f * 2 * Mathf.PI)), 0.6f); if (s.Azul != null) s.Azul.intensity = s.Fuerza * 1.3f * Mathf.Pow(Mathf.Max(0, -Mathf.Sin(f * 2 * Mathf.PI)), 0.6f); if (s.GR != null && s.Roja != null) { Brillar(s.GR, s.Roja.transform.position, Mathf.Max(0, Mathf.Sin(f * 2 * Mathf.PI)), cam); Brillar(s.GA, s.Azul.transform.position, Mathf.Max(0, -Mathf.Sin(f * 2 * Mathf.PI)), cam); } }
            foreach (var d in destellos.Values) if (d.T != null) Brillar(d, d.T.position + d.Corre, 0.9f + 0.1f * Mathf.PerlinNoise(Reloj * 9, d.Tam), cam);
            foreach (var h in humos.Values)
            {
                if (Reloj > h.Hasta) continue; h.Debe += dt * h.Ritmo; var o = h.T != null ? h.T.position : h.P;
                while (h.Debe >= 1 && motas.Count < 220) { h.Debe--; var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = "SaikoMods_humo"; Object.Destroy(g.GetComponent<Collider>()); var r = g.GetComponent<MeshRenderer>(); var m = new Material(Shader.Find("Sprites/Default")) { mainTexture = Suave(), hideFlags = HideFlags.HideAndDontSave, renderQueue = 3050 }; r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var d = UnityEngine.Random.insideUnitSphere; g.transform.position = o + new Vector3(d.x, d.y * 0.4f, d.z) * h.Ancho; g.transform.localScale = Vector3.zero; motas.Add(new Mota { G = g, M = m, Nace = Reloj, Vida = UnityEngine.Random.Range(1.1f, 2.1f), Tam = h.Tam * UnityEngine.Random.Range(0.7f, 1.4f), Vel = new Vector3(d.x * 0.25f, h.Alto * UnityEngine.Random.Range(0.6f, 1.2f), d.z * 0.25f), C = h.C }); }
                if (h.Debe > 3) h.Debe = 0;
            }
            for (int i = motas.Count - 1; i >= 0; i--)
            {
                var m = motas[i]; float e = (Reloj - m.Nace) / m.Vida; if (e >= 1 || m.G == null) { if (m.G != null) Object.Destroy(m.G); Object.Destroy(m.M); motas.RemoveAt(i); continue; }
                m.G.transform.position += (m.Vel + new Vector3(Mathf.Sin(Reloj * 2 + i), 0, Mathf.Cos(Reloj * 1.7f + i)) * 0.12f) * dt; m.G.transform.rotation = cam.transform.rotation * Quaternion.Euler(0, 0, i * 47 + e * 60); m.G.transform.localScale = Vector3.one * m.Tam * (0.4f + e * 1.1f); m.M.color = new Color(m.C.r, m.C.g, m.C.b, Mathf.Clamp01(e * 6) * (1 - e) * 0.85f);
            }
        }
    }
}
