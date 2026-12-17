// Construcción: cajas con textura agrupadas en mallas, puertas, navegación para Saiko y hoyos en las paredes del colegio.
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;
using UnityEngine.AI;

namespace SaikoComun
{
    public class Obra
    {
        class Parte { public readonly List<Vector3> V = new(), N = new(); public readonly List<Vector2> U = new(); public readonly List<int> T = new(); }
        public readonly GameObject Raiz, Choques; public readonly string Mod; public float Bloque = 8f; public bool Sombras = true; readonly Dictionary<(string, int, int), Parte> partes = new(); readonly Dictionary<string, Material> mats = new(); public readonly Dictionary<string, (Color color, float brillo, float metal, float metros)> Tonos = new();
        public Obra(string mod, string nombre) { Mod = mod; Raiz = new GameObject("SaikoMods_" + nombre); Choques = new GameObject("choques"); Choques.transform.SetParent(Raiz.transform, false); }
        // material "ladrillo" o con tono propio "ladrillo#oscuro" (Tonos["ladrillo#oscuro"])
        Material Mat(string n)
        {
            if (mats.TryGetValue(n, out var m)) return m; var t = n.Split('#')[0]; m = new Material(Shader.Find("Standard")) { hideFlags = HideFlags.HideAndDontSave, name = "SaikoMods_" + n }; var tex = Recursos.Imagen(Mod, t + ".png"); if (tex != null) { tex.wrapMode = TextureWrapMode.Repeat; tex.anisoLevel = 6; tex.filterMode = FilterMode.Trilinear; m.mainTexture = tex; }
            var o = Tonos.TryGetValue(n, out var q) ? q : (Color.white, 0.12f, 0f, 2f); m.color = o.Item1; m.SetFloat("_Glossiness", o.Item2); m.SetFloat("_Metallic", o.Item3); mats[n] = m; return m;
        }
        float Metros(string n) => Tonos.TryGetValue(n, out var q) && q.metros > 0 ? q.metros : 2f;
        // caja recta de esquina a esquina. caras: 1 arriba, 2 abajo, 4 x-, 8 x+, 16 z-, 32 z+
        public void Caja(string mat, float x0, float y0, float z0, float x1, float y1, float z1, bool choque = true, int caras = 63) => Girada(mat, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), Quaternion.identity, choque, caras);
        public void Girada(string mat, Vector3 c, Vector3 t, Quaternion q, bool choque = true, int caras = 63)
        {
            if (mat != null)
            {
                var clave = (mat, Mathf.FloorToInt(c.x / Bloque), Mathf.FloorToInt(c.z / Bloque)); if (!partes.TryGetValue(clave, out var p)) partes[clave] = p = new Parte(); float e = 1f / Metros(mat); var h = t / 2;
                void Cara(int bit, Vector3 n, Vector3 u, Vector3 v, float lu, float lv) { if ((caras & bit) == 0) return; int b = p.V.Count; var o = Vector3.Scale(n, h); var eu = u * lu / 2; var ev = v * lv / 2; foreach (var (a, d) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) { var l = o + eu * a + ev * d; p.V.Add(c + q * l); p.N.Add(q * n); var w = q == Quaternion.identity ? c + l : l; p.U.Add(new Vector2(Vector3.Dot(w, u), Vector3.Dot(w, v)) * e); } bool dir = Vector3.Dot(Vector3.Cross(v, u), n) > 0; foreach (int i in dir ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }) p.T.Add(b + i); }
                Cara(1, Vector3.up, Vector3.right, Vector3.forward, t.x, t.z); Cara(2, Vector3.down, Vector3.right, Vector3.forward, t.x, t.z); Cara(4, Vector3.left, Vector3.forward, Vector3.up, t.z, t.y); Cara(8, Vector3.right, Vector3.forward, Vector3.up, t.z, t.y); Cara(16, Vector3.back, Vector3.right, Vector3.up, t.x, t.y); Cara(32, Vector3.forward, Vector3.right, Vector3.up, t.x, t.y);
            }
            if (choque) Choque(c, t, q);
        }
        public BoxCollider Choque(Vector3 c, Vector3 t, Quaternion q) { var g = new GameObject("c"); g.transform.SetParent(Choques.transform, false); g.transform.SetPositionAndRotation(c, q); var b = g.AddComponent<BoxCollider>(); b.size = t; return b; }
        public void Tubo(string mat, Vector3 a, Vector3 b, float r, int lados = 8)
        {
            var clave = (mat, Mathf.FloorToInt(a.x / Bloque), Mathf.FloorToInt(a.z / Bloque)); if (!partes.TryGetValue(clave, out var p)) partes[clave] = p = new Parte(); var d = (b - a).normalized; var u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var v = Vector3.Cross(d, u); int i0 = p.V.Count; float l = (b - a).magnitude;
            for (int k = 0; k <= lados; k++) { float an = 2 * Mathf.PI * k / lados; var n = u * Mathf.Cos(an) + v * Mathf.Sin(an); p.V.Add(a + n * r); p.N.Add(n); p.U.Add(new Vector2((float)k / lados, 0)); p.V.Add(b + n * r); p.N.Add(n); p.U.Add(new Vector2((float)k / lados, l / 2)); }
            for (int k = 0; k < lados; k++) { int q = i0 + k * 2; bool ok = Vector3.Dot(Vector3.Cross(p.V[q + 1] - p.V[q], p.V[q + 2] - p.V[q]), p.N[q]) > 0; foreach (int i in ok ? new[] { 0, 1, 2, 2, 1, 3 } : new[] { 0, 2, 1, 2, 3, 1 }) p.T.Add(q + i); }
        }
        // convierte lo juntado en mallas
        public void Cerrar()
        {
            foreach (var ((mat, _, _), p) in partes)
            {
                var g = new GameObject(mat); g.transform.SetParent(Raiz.transform, false); var m = new Mesh { hideFlags = HideFlags.HideAndDontSave }; if (p.V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.vertices = new Il2CppStructArray<Vector3>(p.V.ToArray()); m.normals = new Il2CppStructArray<Vector3>(p.N.ToArray()); m.uv = new Il2CppStructArray<Vector2>(p.U.ToArray()); m.triangles = new Il2CppStructArray<int>(p.T.ToArray()); m.RecalculateBounds();
                g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Mat(mat); r.shadowCastingMode = Sombras ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            partes.Clear();
        }
        // quita un módulo de pared del colegio (aunque esté apagado): el que tenga su centro dentro de la caja y cuyo nombre empiece así
        public static int Quitar(string empieza, Vector3 a, Vector3 b, List<GameObject> quitados = null)
        {
            var caja = new Bounds(); caja.SetMinMax(Vector3.Min(a, b), Vector3.Max(a, b)); int n = 0;
            foreach (var r in Resources.FindObjectsOfTypeAll<MeshRenderer>()) { if (!r.name.StartsWith(empieza, StringComparison.Ordinal) || !r.gameObject.scene.IsValid()) continue; var q = r.bounds; if (!Dentro(caja, q.center) || q.size.z > caja.size.z + 0.3f || q.size.x > caja.size.x + 0.3f) continue; n++; Ocultar(r.gameObject); quitados?.Add(r.gameObject); } return n;
        }
        // Bounds.Contains de Unity no sirve en este juego (siempre responde que sí): se compara a mano
        public static bool Dentro(Bounds b, Vector3 p) { var c = b.center; var e = b.extents; return Mathf.Abs(p.x - c.x) <= e.x && Mathf.Abs(p.y - c.y) <= e.y && Mathf.Abs(p.z - c.z) <= e.z; }
        public static void Ocultar(GameObject g) { if (g == null) return; var r = g.GetComponent<MeshRenderer>(); if (r != null && r.enabled) r.enabled = false; foreach (var c in g.GetComponents<Collider>()) if (c.enabled) c.enabled = false; }
    }

    // navegación: la malla se construye en vivo a partir de cajas y se une a la del colegio con enlaces
    public static class Navega
    {
        // cajas: por donde se camina; tope: obstáculos (arriba de ellos no se camina, para no crear islas sobre los muebles)
        public static bool Malla(Transform padre, List<(Vector3 c, Vector3 t, Quaternion q)> cajas, List<(Vector3 c, Vector3 t, Quaternion q)> tope, string nombre)
        {
            try
            {
                var lista = new Il2CppSystem.Collections.Generic.List<NavMeshBuildSource>(); var b = new Bounds(cajas[0].c, cajas[0].t);
                for (int k = 0; k < cajas.Count + tope.Count; k++) { var (c, t, q) = k < cajas.Count ? cajas[k] : tope[k - cajas.Count]; var s = new NavMeshBuildSource(); s.transform = Matrix4x4.TRS(c, q, Vector3.one); s.size = t; s.shape = NavMeshBuildSourceShape.Box; s.area = k < cajas.Count ? 0 : 1; lista.Add(s); b.Encapsulate(new Bounds(c, Vector3.one * t.magnitude)); }
                var aj = NavMesh.GetSettingsByID(0); var d = NavMeshBuilder.BuildNavMeshData(aj, lista, b, Vector3.zero, Quaternion.identity); if (d == null) { MelonLogger.Warning($"Navega: {nombre}: sin malla"); return false; } d.hideFlags = HideFlags.None; var i = NavMesh.AddNavMeshData(d); MelonLogger.Msg($"Navega: {nombre} con {cajas.Count} pisos y {tope.Count} obstáculos, válida {i.valid}"); return i.valid;
            }
            catch (Exception e) { MelonLogger.Error("Navega: " + e); return false; }
        }
        static readonly List<(Vector3 a, Vector3 b)> enlaces = new(); static int escena = -1;
        // une dos mallas. Los puntos se dan ya buscados con Borde y Punto
        public static void Enlace(Transform padre, Vector3 a, Vector3 b, float ancho, int costo = -1)
        {
            int e = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle; if (e != escena) { escena = e; enlaces.Clear(); } enlaces.Add((a, b));
            var g = new GameObject("SaikoMods_enlace"); g.SetActive(false); g.transform.SetParent(padre, false); g.transform.position = a; var l = g.AddComponent<NavMeshLink>(); l.agentTypeID = 0; l.startPoint = Vector3.zero; l.endPoint = b - a; l.width = ancho; l.bidirectional = true; l.costModifier = costo; l.area = 0; g.SetActive(true);
        }
        // camina desde p hacia dir hasta tocar la malla que ya existe (hay que llamarlo antes de agregar la propia)
        public static Vector3 Borde(Vector3 p, Vector3 dir, float max = 3.5f) { for (float d = 0; d < max; d += 0.08f) { var q = p + dir * d; if (NavMesh.SamplePosition(q, out var h, 0.4f, -1) && Mathf.Abs(h.position.x - q.x) < 0.04f && Mathf.Abs(h.position.z - q.z) < 0.04f) return h.position + dir * 0.06f; } MelonLogger.Warning($"Navega: no hay malla desde {p} hacia {dir}"); return p + dir * max; }
        public static Vector3 Punto(Vector3 p, float lejos = 0.8f) { if (NavMesh.SamplePosition(p, out var h, lejos, -1)) return h.position; MelonLogger.Warning($"Navega: sin malla en {p}"); return p; }
        static int cuadro = -1; static bool baja; static float cruce = -1, dura; static Vector3 de, hasta;
        // el agente del juego no cruza solo los enlaces nuevos: aquí se lo lleva caminando al otro lado
        public static void Cruzar(Il2Cpp.YandereController ella)
        {
            if (ella == null || cuadro == Time.frameCount) return; cuadro = Time.frameCount; var ag = ella.playerAgent; if (ag == null || !ag.enabled || !ella.enabled || !ag.isOnOffMeshLink) { cruce = -1; return; }
            if (cruce < 0) { var d = ag.currentOffMeshLinkData; if (!d.valid) return; bool mio = false; foreach (var (a, b) in enlaces) if ((a - d.endPos).magnitude < 1.4f || (b - d.endPos).magnitude < 1.4f) mio = true; if (!mio) return; de = ella.transform.position; hasta = d.endPos + Vector3.up * ag.baseOffset; cruce = 0; baja = Mathf.Abs(hasta.y - de.y) > 2.5f; if (baja) DelJuego.Sonar("GATE_Metal_Open_01_stereo", de, 1f); dura = baja ? 1.7f : Mathf.Max(0.05f, (hasta - de).magnitude / Mathf.Clamp(ag.speed, 1.2f, 6f)); }
            cruce += Time.deltaTime; float k = Mathf.Clamp01(cruce / dura); ella.transform.position = baja ? (k < 1 ? de : hasta) : Vector3.Lerp(de, hasta, k); var r = Vector3.ProjectOnPlane(hasta - de, Vector3.up); if (r.sqrMagnitude > 0.01f) ella.transform.rotation = Quaternion.RotateTowards(ella.transform.rotation, Quaternion.LookRotation(r), Time.deltaTime * 540); if (k < 1) return; if (baja) DelJuego.Sonar("GATE_Metal_Close_01_stereo", hasta, 1f); ag.CompleteOffMeshLink(); cruce = -1;
        }
        public static bool Llega(Vector3 a, Vector3 b) { var p = new NavMeshPath(); return NavMesh.SamplePosition(a, out var ha, 1.5f, -1) && NavMesh.SamplePosition(b, out var hb, 1.5f, -1) && NavMesh.CalculatePath(ha.position, hb.position, -1, p) && p.status == NavMeshPathStatus.PathComplete; }
        // los choques sólidos del colegio dentro de una caja, como obstáculos
        public static void Juntar(List<(Vector3, Vector3, Quaternion)> l, Vector3 min, Vector3 max, Func<Collider, bool> sirve)
        {
            var caja = new Bounds(); caja.SetMinMax(min, max); foreach (var c in UnityEngine.Object.FindObjectsOfType<Collider>()) { if (!c.enabled || c.isTrigger || !c.gameObject.activeInHierarchy || c.attachedRigidbody != null || c.TryCast<CharacterController>() != null) continue; var b = c.bounds; if (!b.Intersects(caja) || !sirve(c)) continue; l.Add((b.center, b.size, Quaternion.identity)); }
        }
    }

    // puerta de bisagra: E la abre y la cierra; Saiko la abre sola al acercarse
    public class Puerta
    {
        public GameObject Eje; public Vector3 Centro; public float Cerrada, Abierta; public bool EstaAbierta, ConLlave; public string SonidoAbrir = "DoorOpen_01", SonidoCerrar = "DoorClose01", NombreEs = "la puerta", NombreEn = "the door"; public Func<string> Bloqueo; float giro, empuja; public Action AlAbrir;
        public Puerta(Transform padre, Vector3 bisagra, float cerrada, float abierta, Vector3 centro) { Eje = new GameObject("puerta"); Eje.transform.SetParent(padre, false); Eje.transform.position = bisagra; Cerrada = giro = cerrada; Abierta = abierta; Centro = centro; Eje.transform.rotation = Quaternion.Euler(0, cerrada, 0); }
        // hoja armada con la bisagra en el origen y el ancho hacia +x. metal: con barra antipánico; chapa o madera: con travesaños
        public void Hoja(string mod, string mat, float ancho, float y0, float y1)
        {
            var h = new Obra(mod, "hoja") { Bloque = 1000 }; h.Tonos["metal"] = (new Color(1.15f, 1.45f, 1.5f), 0.25f, 0f, 1.6f); h.Tonos["chapa"] = (new Color(0.85f, 0.8f, 0.75f), 0.22f, 0.1f, 1.2f); h.Tonos["metal#barra"] = (new Color(2.2f, 0.5f, 0.4f), 0.4f, 0f, 1f); h.Tonos["metal#pomo"] = (new Color(1.4f, 1.3f, 1.1f), 0.5f, 0.2f, 1f); h.Tonos["madera"] = (Color.white, 0.08f, 0, 0.9f);
            h.Caja(mat, 0, y0, -0.025f, ancho, y1, 0.025f); float m = y0 + 1.02f;
            if (mat == "metal") foreach (float s in new[] { -1f, 1f }) { h.Caja("metal#barra", 0.12f, m - 0.03f, s * 0.07f - 0.015f, ancho - 0.1f, m + 0.03f, s * 0.07f + 0.015f, false); foreach (float x in new[] { 0.14f, ancho - 0.14f }) h.Caja("metal#barra", x - 0.025f, m - 0.05f, Mathf.Min(0, s * 0.08f), x + 0.025f, m + 0.05f, Mathf.Max(0, s * 0.08f), false); }
            else if (mat == "chapa") { h.Caja("madera", 0, y0 + 0.15f, 0.025f, ancho, y0 + 0.27f, 0.05f, false); h.Caja("madera", 0, y1 - 0.27f, 0.025f, ancho, y1 - 0.15f, 0.05f, false); }
            else foreach (float s in new[] { -1f, 1f }) h.Caja("metal#pomo", ancho - 0.14f, m - 0.035f, s * 0.06f - 0.035f, ancho - 0.07f, m + 0.035f, s * 0.06f + 0.035f, false);
            h.Cerrar(); h.Raiz.transform.SetParent(Eje.transform, false);
        }
        public void Mover(bool abrir, bool sonar = true) { if (EstaAbierta == abrir) return; EstaAbierta = abrir; if (sonar) DelJuego.Sonar(abrir ? SonidoAbrir : SonidoCerrar, Centro, 0.8f); if (abrir) AlAbrir?.Invoke(); }
        public bool Actualizar(Camera cam, Il2Cpp.YandereController ella)
        {
            giro = Mathf.MoveTowards(giro, EstaAbierta ? Abierta : Cerrada, Time.deltaTime * 190f); Eje.transform.rotation = Quaternion.Euler(0, giro, 0);
            if (!ConLlave && !EstaAbierta && ella != null && ella.enabled && ella.gameObject.activeInHierarchy && (ella.transform.position - Centro).magnitude < 2.4f && Time.time > empuja) { empuja = Time.time + 1.5f; Mover(true); }
            if (cam == null) return false; var d = Centro + Vector3.up * 0.1f - cam.transform.position; if (d.magnitude > 2.3f || Vector3.Angle(cam.transform.forward, d) > 38f) return false; var b = Bloqueo?.Invoke(); if (b != null) { Aviso.Poner(b, 0.1f, true); return false; }
            Aviso.Poner($"[{Teclas.Nombre(KeyCode.E)}] " + (EstaAbierta ? Textos.T("Cerrar ", "Close ") : Textos.T("Abrir ", "Open ")) + Textos.T(NombreEs, NombreEn), 0.1f, true); if (!Input.GetKeyDown(KeyCode.E)) return false; Mover(!EstaAbierta); return true;
        }
    }
}
