// Saiko no sutoka - Black Safe: una caja fuerte negra y pequeña en la oficina. Su código cambia en cada partida
// y está pintado en tres paredes: el 1.º (I) en la oficina donde empieza la partida, el 2.º (II) en la azotea y el 3.º (III) en cualquier otra parte
// (pasillos, salas abiertas o baños). El número romano chico dice la casilla y el teclado muestra los mismos tres.
using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SaikoSafe.Mod), "Saiko Black Safe", "1.0.0", "Angel")]
[assembly: MelonGame("Habupain", "Saiko no sutoka")]

namespace SaikoSafe
{
    [HarmonyLib.HarmonyPatch(typeof(Il2Cpp.MouseLook), "Update")]
    static class ParcheCamara { static bool Prefix() => Caja.Pantalla == 0; }

    public class Mod : MelonMod
    {
        Il2Cpp.PlayerController j; float proxima;
        public override void OnInitializeMelon()
        {
            var c = MelonPreferences.CreateCategory("SaikoSafe"); Caja.Activada = c.CreateEntry("Activada", true, "Caja fuerte negra"); Caja.Tecla = c.CreateEntry("TeclaUsar", KeyCode.E); Caja.Ultimo = c.CreateEntry("UltimoCodigo", "", "Para no repetir el código de la partida anterior");
            SaikoComun.Botin.TaserEnCaja = () => Caja.Activada.Value; SaikoComun.Botin.CajaAbierta = () => Caja.Abierta;
            SaikoComun.Registro.SiNo("Black Safe", "Caja fuerte negra en la oficina", Caja.Activada); SaikoComun.Guardado.Registrar("caja", () => Caja.Estado(), d => Caja.Restaurar(d));
        }
        public override void OnSceneWasLoaded(int i, string n) { j = null; Caja.NuevaEscena(); }
        public override void OnUpdate()
        {
            if (j == null && Time.time >= proxima) { proxima = Time.time + 1f; j = UnityEngine.Object.FindObjectOfType<Il2Cpp.PlayerController>(); }
            if (j != null && j.gameObject.activeInHierarchy && Caja.Activada.Value) try { Caja.Inicio ??= (j.transform.position, Vector3.ProjectOnPlane(j.transform.forward, Vector3.up).normalized); Caja.Actualizar(); } catch (Exception e) { LoggerInstance.Error("Caja: " + e); Caja.Cerrar(); Caja.Activada.Value = false; }
        }
        public override void OnGUI() { if (j != null && j.gameObject.activeInHierarchy) Caja.Dibujar(); }
    }

    internal static class Caja
    {
        const string M = "SaikoSafe"; internal static MelonPreferences_Entry<bool> Activada; internal static MelonPreferences_Entry<KeyCode> Tecla; const float Opacidad = 0.08f; internal static MelonPreferences_Entry<string> Ultimo; static float pintarEn = -1; static bool pintado;
        internal static int Pantalla;   // 0 nada, 1 teclado
        static GameObject caja, lienzo; static readonly List<GameObject> grafitis = new(); static string sitios = ""; static Material pintura; static Transform puerta; static Light luz; static Renderer rojo, verde; static string codigo = "", escrito = ""; static bool abierta, entregado, guardada; static float giro, desde, avisoHasta, abiertaEn, parpadeo, vidaAntes; static string aviso = "";
        static UnityEngine.UI.Text visor; static readonly UnityEngine.UI.Text[] casillas = new UnityEngine.UI.Text[3]; internal static (Vector3 p, Vector3 mira)? Inicio; static KeyCode teclaPausa = KeyCode.None; static Il2Cpp.HealthManager salud; static int cerroEn;
        internal static string Codigo => codigo; internal static bool Abierta => abierta && entregado;   // ya soltó lo que tenía adentro

        internal static void NuevaEscena() { if (Pantalla != 0) { Pantalla = 0; SaikoComun.Bolsa.Ocupado = false; } caja = null; Inicio = null; grafitis.Clear(); sitios = ""; pintura = null; pintado = false; pintarEn = -1; puerta = null; codigo = ""; escrito = ""; abierta = entregado = guardada = false; giro = 0; desde = -1; salud = null; if (lienzo != null) UnityEngine.Object.Destroy(lienzo); lienzo = null; }
        internal static IEnumerable<string> Estado() => new[] { "codigo=" + codigo, "sitios=" + sitios, "abierta=" + (abierta ? 1 : 0) };
        internal static void Restaurar(Dictionary<string, string> d)
        {
            if (!d.TryGetValue("codigo", out var c) || c.Length != 3) return; codigo = c; d.TryGetValue("sitios", out sitios); sitios ??= ""; abierta = entregado = d.TryGetValue("abierta", out var a) && a == "1"; giro = abierta ? 1 : 0;
            pintado = false; pintarEn = -1; if (caja != null) Luces();
        }

        // ---------- colocar ----------
        static void Construir()
        {
            if (codigo == "")   // partida nueva: código nuevo, siempre distinto del anterior
            { var az = new System.Random(Guid.NewGuid().GetHashCode()); do codigo = az.Next(0, 1000).ToString("000"); while (codigo == Ultimo.Value || codigo.Distinct().Count() == 1); Ultimo.Value = codigo; MelonPreferences.Save(); }
            // rincón de la oficina, entre el pilar y el casillero: se mide el hueco y se apoya en la pared y el piso
            var p = new Vector3(9.9f, 4.45f, 18.95f); float pared = 8.95f, z0 = 18.35f, z1 = 19.5f, piso = 4.1f; int c = ~0;
            if (Physics.Raycast(p, Vector3.left, out var h, 2f, c, QueryTriggerInteraction.Ignore)) pared = h.point.x; var q = new Vector3(pared + 0.25f, 4.4f, 18.95f);
            if (Physics.Raycast(q, Vector3.back, out h, 1.2f, c, QueryTriggerInteraction.Ignore)) z0 = h.point.z; if (Physics.Raycast(q, Vector3.forward, out h, 1.2f, c, QueryTriggerInteraction.Ignore)) z1 = h.point.z; if (Physics.Raycast(q, Vector3.down, out h, 1f, c, QueryTriggerInteraction.Ignore)) piso = h.point.y;
            caja = SaikoComun.Recursos.Modelo(M, "caja.smd1"); caja.name = "SaikoMods_CajaFuerte"; caja.transform.position = new Vector3(pared + 0.225f, piso, (z0 + z1) / 2); caja.transform.rotation = Quaternion.Euler(0, 270, 0);
            puerta = caja.transform.Find("puerta"); puerta.localPosition = new Vector3(-0.23f, 0, -0.21f); foreach (var n in new[] { "led_rojo", "led_verde" }) { var t = caja.transform.Find(n); t.SetParent(puerta, false); t.localPosition = Vector3.zero; if (n == "led_rojo") rojo = t.GetComponent<Renderer>(); else verde = t.GetComponent<Renderer>(); }
            var b = caja.AddComponent<BoxCollider>(); b.center = new Vector3(0, 0.26f, 0); b.size = new Vector3(0.46f, 0.51f, 0.42f);
            MelonLogger.Msg($"Caja fuerte en {caja.transform.position.ToString()} (hueco z {z0:0.00} a {z1:0.00}, pared x {pared:0.00}, piso {piso:0.00})"); Luces();
        }
        static bool EsVidrio(Collider c) { var t = c.transform; for (int i = 0; i < 2 && t != null; i++, t = t.parent) if (t.name.Contains("indow") && !t.name.StartsWith("HallWay")) return true;   // el choque de una ventana tapa todo el hueco, pero la luz pasa igual
             var r = c.GetComponent<Renderer>(); if (r == null) return false; var m = r.sharedMaterial; return m != null && (m.name.Contains("lass") || m.name.StartsWith("SaikoMods_vidrio") || m.name.StartsWith("Robot_Color")); }
        // ¿le llega la luz directa de la luna? también a través de las ventanas
        static bool ConLuna(Vector3 p, Vector3 normal, Vector3 haciaLuna)
        {
            if (Vector3.Dot(normal, haciaLuna) < 0.02f) return false; var o = p + normal * 0.05f; for (int k = 0; k < 8; k++) { if (!Physics.Raycast(o, haciaLuna, out var h, 120f, ~0, QueryTriggerInteraction.Ignore)) return true; if (!EsVidrio(h.collider)) return false; o = h.point + haciaLuna * 0.03f; } return false;
        }
        // salas del colegio (x0, x1, z0, z1, nivel): si su puerta está con llave no se pinta adentro
        static readonly Dictionary<string, float[]> Planta = new() { ["RegistryRoom"] = new[] { 8.6f, 21.4f, 17.8f, 30.1f, 4 }, ["Library"] = new[] { 21f, 45.2f, 38f, 50.2f, 4 }, ["Meeting"] = new[] { -14.8f, -4.9f, 38f, 50.2f, 4 }, ["Infirmary"] = new[] { -5.1f, 8.3f, 38f, 50.2f, 4 }, ["ComputerRoom"] = new[] { -5.1f, 8.3f, 38f, 50.2f, 0 }, ["Cafeteria"] = new[] { 29f, 45.2f, 38f, 50.2f, 0 }, ["Storage"] = new[] { -14.8f, -4.9f, 38f, 50.2f, 0 }, ["Cooking"] = new[] { 21f, 29.4f, 38f, 50.2f, 0 } };
        static List<float[]> Cerradas()
        {
            var l = new List<float[]>(); var m = Il2Cpp.AIRoomManager.instance; if (m == null) return l;
            foreach (var r in m.rooms)
            {
                if (r == null) continue; bool llave = r.isLockedRoom; if (r.door != null) foreach (var d in r.door) if (d != null && d.dynamicObj != null && d.dynamicObj.isLocked) llave = true; if (!llave) continue;
                var c = r.transform.position; if (Planta.TryGetValue(r.roomName, out var z)) l.Add(z); else if (r.roomType == Il2Cpp.RoomType.ClassRoom) l.Add(new[] { c.x - 10f, c.x + 10f, c.z - 10f, c.z + 6f, c.y });
            }
            return l;
        }
        // tres tramos de pared lisos, a la altura de los ojos, frente a un lugar por donde se camina y sin luz directa:
        // [0] a la vista desde donde empieza la partida, [1] en la azotea, [2] en cualquier otra parte de los dos pisos
        static List<(Vector3 p, float giro)> Buscar()
        {
            var crono = System.Diagnostics.Stopwatch.StartNew(); luna = Vector3.up; foreach (var f in UnityEngine.Object.FindObjectsOfType<Light>()) if (f.type == LightType.Directional && f.enabled && f.intensity > 0.1f) luna = -f.transform.forward; var cerradas = Cerradas();
            cosas.Clear(); // también lo apagado: el juego esconde los muebles de las salas donde no estás
            foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>()) { if (!r.gameObject.scene.IsValid() || !r.enabled || r.name.StartsWith("SaikoMods") || r.GetComponentInParent<Il2Cpp.YandereController>() != null || r.GetComponentInParent<Il2Cpp.PlayerController>() != null) continue; var b = r.bounds; if (b.size.magnitude < 0.04f || b.size.magnitude > 60f || SoloPared(r) && !r.name.Contains("illar")) continue;   // los pilares tienen el mismo material que la pared y a veces no chocan
                var (bc, be) = (b.center, b.extents); cosas.Add((bc.x - be.x, bc.x + be.x, bc.y - be.y, bc.y + be.y, bc.z - be.z, bc.z + be.z)); }
            var az = new System.Random(Guid.NewGuid().GetHashCode()); float R(float a, float b) => a + (float)az.NextDouble() * (b - a); var l = new List<(Vector3 p, float giro)>(); var (ini, mira) = Inicio ?? (new Vector3(14f, 5.17f, 24f), Vector3.back);
            l.Add(DelInicio(az, ini, mira) ?? (new Vector3(9.14f, 5.7f, 27.9f), 270f));
            (Vector3 p, float giro)? azotea = null; int k = 0; for (; k < 6000 && azotea == null; k++) if (Piso(new Vector3(R(-27.5f, 58.5f), 8, R(31f, 49f)), 8, out var q)) azotea = Muro(q, 8, az.Next(4) * 90, R(1.45f, 1.75f), false);
            l.Add(azotea ?? (new Vector3(-14f, 9.5f, 30.02f), 180f)); (Vector3 p, float giro)? otro = null; int m = 0;
            for (; m < 6000 && otro == null; m++)
            {
                float nivel = az.Next(2) * 4; if (!Piso(new Vector3(R(-27.5f, 58.5f), nivel, R(-23f, 57f)), nivel, out var q)) continue; if (nivel == 0 && q.y < -0.3f) continue; if (cerradas.Any(z => Mathf.Abs(z[4] - nivel) < 1 && q.x > z[0] && q.x < z[1] && q.z > z[2] && q.z < z[3])) continue;
                if (!Physics.Raycast(q + Vector3.up * 1.2f, Vector3.up, 4.5f, ~0, QueryTriggerInteraction.Ignore) && !BajoTecho(q)) continue;   // patio o calle: afuera no
                if ((q - ini).magnitude < 16f) continue; if (m < 4000 && !SaikoComun.Navega.Llega(ini, q)) continue;   // que de verdad se pueda llegar caminando
                otro = Muro(q, nivel, az.Next(4) * 90, R(1.45f, 1.75f), false);
            }
            l.Add(otro ?? (new Vector3(-12.3f, 9.5f, 30.02f), 180f)); MelonLogger.Msg($"Caja: azotea en {k} intentos{(azotea == null ? " (respaldo)" : "")}, el tercero en {m}{(otro == null ? " (respaldo)" : "")}, {cerradas.Count} salas con llave evitadas, {crono.ElapsedMilliseconds} ms"); return l;
        }
        internal static void Repintar() { sitios = ""; Pintar(); }   // para pruebas
        static Vector3 luna; static readonly List<(float x0, float x1, float y0, float y1, float z0, float z1)> cosas = new();
        static bool Piso(Vector3 q, float nivel, out Vector3 p) { p = q; if (!UnityEngine.AI.NavMesh.SamplePosition(q + Vector3.up * 0.1f, out var n, 0.6f, -1) || Mathf.Abs(n.position.y - nivel) > 0.35f) return false; p = n.position; return true; }
        // la pared de la oficina que se ve al empezar: se prefiere la que queda más al frente, con algo de azar
        static (Vector3 p, float giro)? DelInicio(System.Random az, Vector3 ini, Vector3 mira)
        {
            float nivel = Mathf.Round((ini.y - 1.17f) / 4f) * 4f; var ojo = new Vector3(ini.x, nivel + 1.7f, ini.z); float R(float a, float b) => a + (float)az.NextDouble() * (b - a);
            var buenas = new List<(float nota, Vector3 p, float giro)>();
            for (int k = 0; k < 1500 && buenas.Count < 25; k++)   // se mira alrededor desde los ojos del jugador: lo que se encuentra así siempre está a la vista
            {
                var r = Quaternion.Euler(0, R(0, 360f), 0) * Vector3.forward; if (!Physics.Raycast(ojo, r, out var h, 11f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(h.normal.y) > 0.02f || !Piso(new Vector3(h.point.x, nivel, h.point.z) + h.normal * 1.3f, nivel, out _)) continue;
                var v = Muro(h.point + h.normal * 1.3f, nivel, Quaternion.LookRotation(-h.normal).eulerAngles.y, R(1.5f, 1.75f), true); if (v != null) buenas.Add((Vector3.Angle(mira, Vector3.ProjectOnPlane(v.Value.p - ojo, Vector3.up)) + R(0, 60f), v.Value.p, v.Value.giro));
            }
            if (buenas.Count > 0) { var e = buenas.OrderBy(b => b.nota).First(); MelonLogger.Msg($"Caja: inicio en {ini}; {buenas.Count} lugares a la vista"); return (e.p, e.giro); }
            MelonLogger.Warning("Caja: ninguna pared libre a la vista desde el inicio"); return Physics.Raycast(new Vector3(10.6f, nivel + 1.6f, 27.9f), Vector3.left, out var w, 2.5f, ~0, QueryTriggerInteraction.Ignore) ? (w.point + w.normal * 0.014f, 270f) : null;   // respaldo: la pared junto al librero
        }
        // mirando desde q hacia el giro dado: ¿hay una pared lisa, libre y sin luz directa donde quepan el número y su marca de orden?
        static (Vector3 p, float giro)? Muro(Vector3 q, float nivel, float giro, float alto, bool ocupada)
        {
            var d = Quaternion.Euler(0, giro, 0) * Vector3.forward; var ojo = new Vector3(q.x, nivel + alto, q.z); if (!Physics.Raycast(ojo, d, out var h, 4.5f, ~0, QueryTriggerInteraction.Ignore) || h.distance < 1.1f || Mathf.Abs(h.normal.y) > 0.02f || Vector3.Dot(h.normal, -d) < 0.99f) return null;
            var lado = Vector3.Cross(Vector3.up, h.normal); float bajo = ocupada ? -0.6f : -0.75f;
            foreach (var (a, b) in new[] { (0f, 0f), (0.42f, 0.5f), (-0.42f, 0.5f), (0.42f, bajo), (-0.42f, bajo), (0.42f, 0f), (-0.42f, 0f), (0f, -0.4f) })
                if (!Physics.Raycast(ojo + lado * a + Vector3.up * b, d, out var g, 5f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(g.distance - h.distance) > 0.015f || !EsPared(g.collider) || ConLuna(g.point, h.normal, luna)) return null;
            // muebles, cortinas, ventanas y carteles no siempre tienen colisión: se revisa todo lo que se dibuja ahí
            float y0 = ocupada ? h.point.y - 0.72f : nivel + 0.475f, y1 = nivel + 2.225f; bool enX = Mathf.Abs(h.normal.x) > 0.5f; float cx = h.point.x + h.normal.x * 0.25f, cz = h.point.z + h.normal.z * 0.25f, mx = enX ? 0.425f : 0.5f, mz = enX ? 0.5f : 0.425f; foreach (var b in cosas) if (b.x0 < cx + mx && b.x1 > cx - mx && b.z0 < cz + mz && b.z1 > cz - mz && b.y0 < y1 && b.y1 > y0) return null;
            return (h.point + h.normal * 0.014f, Quaternion.LookRotation(-h.normal).eulerAngles.y);
        }
        static bool BajoTecho(Vector3 q) => q.x > -29.5f && q.x < 60f && (q.z > 29.5f || q.x < -4.6f || q.x > 34.6f || (q.x < 0.6f && q.x > -5.5f) || (q.x > 29.4f && q.x < 35.5f));
        static bool SoloPared(Renderer r) { bool pared = false; foreach (var m in r.sharedMaterials) { if (m == null) continue; var n = m.name.ToLower(); if (n.Contains("glass") || n.Contains("window") || n.Contains("door")) return false; if (n.Contains("wall")) pared = true; } return pared; }
        static bool EsPared(Collider c)
        {
            if (c.GetComponentInParent<Il2Cpp.DynamicObject>() != null || c.attachedRigidbody != null) return false; var r = c.GetComponent<Renderer>(); if (r == null) r = c.GetComponentInChildren<Renderer>(); if (r == null || !r.enabled) return false;
            return SoloPared(r);
        }
        static void Pintar()
        {
            foreach (var g in grafitis) if (g != null) UnityEngine.Object.Destroy(g); grafitis.Clear(); var ci = System.Globalization.CultureInfo.InvariantCulture; var l = new List<(Vector3 p, float giro)>();
            foreach (var e in sitios.Split('|')) { var x = e.Split(':'); if (x.Length == 4) l.Add((new Vector3(float.Parse(x[0], ci), float.Parse(x[1], ci), float.Parse(x[2], ci)), float.Parse(x[3], ci))); }
            if (l.Count != 3)
            {
                l = Buscar();
                sitios = string.Join("|", l.Select(v => $"{v.p.x.ToString(ci)}:{v.p.y.ToString(ci)}:{v.p.z.ToString(ci)}:{v.giro.ToString(ci)}"));
            }
            if (pintura == null) pintura = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave, mainTexture = SaikoComun.Recursos.Imagen(M, "grafiti.png"), renderQueue = 2900 };
            for (int i = 0; i < 3; i++)
            {
                var g = new GameObject("SaikoMods_Grafiti" + (i + 1)); g.transform.position = l[i].p; g.transform.rotation = Quaternion.Euler(0, l[i].giro, (i * 7 % 5 - 2) * 2f); int n = codigo[i] - '0'; Cuadro(g.transform, pintura, 0, 0, 0, 0.78f, 1.22f, n / 13f, (n + 1) / 13f); Cuadro(g.transform, pintura, 0, -0.56f, 0, 0.38f, 0.59f, (10 + i) / 13f, (11 + i) / 13f); grafitis.Add(g);
            }
            MelonLogger.Msg("Caja: código pintado en " + string.Join("  ", l.Select(v => v.p.ToString() + " mira " + v.giro.ToString("0"))));
        }
        static void Cuadro(Transform p, Material m, float x, float y, float z, float w, float h, float u0, float u1)
        {
            var g = new GameObject("papel"); g.transform.SetParent(p, false); g.transform.localPosition = new Vector3(x, y, z); var v = new Il2CppStructArray<Vector3>(4); var n = new Il2CppStructArray<Vector3>(4); var u = new Il2CppStructArray<Vector2>(4);
            for (int i = 0; i < 4; i++) { float a = i == 1 || i == 2 ? 1 : 0, b = i >= 2 ? 1 : 0; v[i] = new Vector3((a - 0.5f) * w, (b - 0.5f) * h, 0); n[i] = Vector3.back; u[i] = new Vector2(Mathf.Lerp(u0, u1, a), b); } var cs = new Il2CppStructArray<Color32>(4); for (int i = 0; i < 4; i++) cs[i] = new Color32(255, 255, 255, 255); var t = new Il2CppStructArray<int>(6); t[0] = 0; t[1] = 2; t[2] = 1; t[3] = 0; t[4] = 3; t[5] = 2;
            var me = new Mesh { hideFlags = HideFlags.HideAndDontSave }; me.vertices = v; me.normals = n; me.uv = u; me.colors32 = cs; me.SetTriangles(t, 0); me.RecalculateBounds(); g.AddComponent<MeshFilter>().sharedMesh = me; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        static void Luces() { if (rojo != null) rojo.enabled = !abierta; if (verde != null) verde.enabled = abierta; }

        // ---------- cada cuadro ----------
        internal static void Actualizar()
        {
            if (caja == null) { if (desde < 0) desde = Time.time + 1.5f; if (Time.time < desde) return; Construir(); }
            if (!pintado)   // hay que esperar a que el juego cierre salas y reparta llaves, para no pintar dentro de una sala cerrada
            {
                if (pintarEn < 0) pintarEn = Time.time + 1f; float t = Time.time - pintarEn;
                if (t > 9f || (t > 0 && UnityEngine.Object.FindObjectsOfType<Il2Cpp.KeyNameTag>().Any(k => k.name.Contains("(Clone)")))) { pintado = true; Pintar(); }
            }
            if (abierta && giro < 1) { giro = Mathf.Min(1, giro + Time.deltaTime / 1.1f); }
            puerta.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(0, 1, giro) * 108f, 0);
            if (luz == null && giro > 0) { luz = new GameObject("luz").AddComponent<Light>(); luz.transform.SetParent(caja.transform, false); luz.transform.localPosition = new Vector3(0, 0.44f, -0.17f); luz.type = LightType.Point; luz.range = 0.75f; luz.color = new Color(1f, 0.9f, 0.72f); luz.intensity = 1.5f; }
            if (abierta && !entregado && giro > 0.55f) { entregado = true; Entregar(); }
            var cam = Camera.main; if (cam == null) return;
            if (pintura != null) { var op = new Color(1f, 0.10f, 0.10f, Opacidad); if (pintura.color != op) pintura.color = op; }
            if (Pantalla == 1) { Teclado(cam); return; }
            if (Time.timeScale <= 0 || SaikoComun.Bolsa.Abierta || SaikoComun.Bolsa.Curando || cerroEn == Time.frameCount) return;
            if (!abierta && Mira(cam, caja.transform.position + Vector3.up * 0.3f, 2.2f, 17f)) { Avisar($"[{SaikoComun.Teclas.Nombre(Tecla.Value)}] " + SaikoComun.Textos.T("Marcar el código de la caja fuerte", "Enter the code of the safe"), 0.1f); if (Input.GetKeyDown(Tecla.Value)) Abrir(1); }
        }
        static bool Mira(Camera c, Vector3 p, float dist, float ang) { var d = p - c.transform.position; return d.magnitude < dist && Vector3.Angle(c.transform.forward, d) < ang; }
        static void Entregar()
        {
            var t = caja.transform; Vector3 P(float x, float y, float z) => t.TransformPoint(new Vector3(x, y, z)); int n = 0;
if (SaikoComun.Botin.Poner("taser", P(-0.05f, 0.295f, -0.02f))) n++; if (SaikoComun.Botin.Poner("bateria", P(0.145f, 0.295f, -0.075f))) n++; if (SaikoComun.Botin.Poner("bateria", P(0.145f, 0.295f, 0.045f))) n++; if (SaikoComun.Botin.Poner("botiquin", P(0, 0.046f, 0))) n++; if (SaikoComun.Botin.Poner("celular", P(0.10f, 0.2945f, 0.118f))) n++; MelonLogger.Msg($"Caja abierta: {n} objetos adentro");
        }

        // ---------- pantallas ----------
        const float EscT = 0.95f;
        internal static void Abrir(int que)
        {
            Pantalla = que; SaikoComun.Bolsa.Ocupado = true; abiertaEn = Time.realtimeSinceStartup; escrito = ""; if (salud == null) salud = UnityEngine.Object.FindObjectOfType<Il2Cpp.HealthManager>(); vidaAntes = salud != null ? salud.Health : 0;
            var gm = UnityEngine.Object.FindObjectOfType<Il2Cpp.HFPS_GameManager>(); if (gm != null) { try { gm.LockStates(true, false, false, que == 1, 0); } catch { } teclaPausa = gm.ShowPauseMenuKey; gm.ShowPauseMenuKey = KeyCode.None; }
            if (lienzo != null) UnityEngine.Object.Destroy(lienzo); lienzo = SaikoComun.Lienzo.Crear("SaikoMods_Caja", 410); var velo = SaikoComun.Lienzo.Imagen(lienzo.transform, "velo", Texture2D.whiteTexture, 0, 0, 4000, 1200); velo.color = new Color(0, 0, 0, 0.55f);
            {
                SaikoComun.Lienzo.Imagen(lienzo.transform, "teclado", SaikoComun.Recursos.Imagen(M, "teclado.png"), 0, 0, 520 * EscT, 760 * EscT); visor = SaikoComun.Lienzo.Texto(lienzo.transform, "visor", "", 58, new Color(0.35f, 1f, 0.5f), TextAnchor.MiddleCenter, 0, (380 - 126) * EscT, 400, 90, false); for (int i = 0; i < 3; i++) casillas[i] = SaikoComun.Lienzo.Texto(lienzo.transform, "casilla" + i, "", 62, new Color(0.35f, 1f, 0.5f), TextAnchor.MiddleCenter, (i - 1) * 122 * EscT, (380 - 126) * EscT, 110, 90, false);
                SaikoComun.Lienzo.Texto(lienzo.transform, "pie", SaikoComun.Textos.T("CLIC o números  marcar     ENTER  aceptar     ESC  salir", "CLICK or numbers  type     ENTER  accept     ESC  exit"), 22, new Color(0.85f, 0.85f, 0.9f, 0.85f), TextAnchor.MiddleCenter, 0, -410, 1000, 32);
            }
        }
        internal static void Cerrar()
        {
            if (Pantalla == 0) return; Pantalla = 0; cerroEn = Time.frameCount; SaikoComun.Bolsa.Ocupado = false; if (lienzo != null) UnityEngine.Object.Destroy(lienzo); lienzo = null; visor = null;
            var gm = UnityEngine.Object.FindObjectOfType<Il2Cpp.HFPS_GameManager>(); if (gm != null) { try { gm.LockStates(false, true, true, false, 0); } catch { } if (teclaPausa != KeyCode.None) gm.ShowPauseMenuKey = teclaPausa; } Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }
        static void Golpe() { if (salud != null && salud.Health < vidaAntes - 0.5f) Cerrar(); }   // Saiko te alcanzó: suelta el teclado
        static void Teclado(Camera cam)
        {
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true; Golpe(); if (Pantalla == 0) return; if (Input.GetKeyDown(KeyCode.Escape)) { Cerrar(); return; }
            string t = null; for (int i = 0; i < 10; i++) if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i)) t = i.ToString(); if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete)) t = "C"; if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) t = "OK";
            if (Input.GetMouseButtonDown(0)) { var m = SaikoComun.Lienzo.Raton() / EscT; float x = m.x + 260 - 52, y = 380 - m.y - 214; int c = Mathf.FloorToInt(x / 143f), f = Mathf.FloorToInt(y / 126f); if (x >= 0 && y >= 0 && c < 3 && f < 4 && x - c * 143 < 130 && y - f * 126 < 104) t = new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "OK" }[f * 3 + c]; }
            if (t != null && Time.realtimeSinceStartup > parpadeo) Pulsar(t); if (visor == null) return;
            bool error = Time.realtimeSinceStartup < parpadeo && !abierta; visor.text = SaikoComun.Textos.De(abierta ? "ABIERTA" : error ? "ERROR" : ""); for (int i = 0; i < 3; i++) if (casillas[i] != null) casillas[i].text = !abierta && !error && i < escrito.Length ? escrito[i].ToString() : ""; visor.color = error ? new Color(1f, 0.25f, 0.2f) : new Color(0.35f, 1f, 0.5f);
            if (abierta && Time.realtimeSinceStartup > parpadeo) Cerrar();
        }
        internal static void Pulsar(string t)
        {
            var p = caja.transform.position + Vector3.up * 0.3f; if (t == "C") { escrito = ""; SaikoComun.DelJuego.Sonar("EnterCode", p, 0.7f); return; } if (t != "OK") { if (escrito.Length < 3) { escrito += t; SaikoComun.DelJuego.Sonar("EnterCode", p, 0.8f); } return; }
            if (escrito.Length < 3) return;
            if (escrito == codigo) { abierta = true; Luces(); parpadeo = Time.realtimeSinceStartup + 0.9f; SaikoComun.DelJuego.Sonar("CodeGranted", p); SaikoComun.DelJuego.Sonar("DoorUnlock02", p); MelonLogger.Msg("Caja: código correcto"); }
            else { escrito = ""; parpadeo = Time.realtimeSinceStartup + 0.9f; SaikoComun.DelJuego.Sonar("DOOR_Locked_Metal_Door_Locked_Try_Open_stereo", p, 0.7f); }
        }
        static void Avisar(string t, float s) { aviso = t; avisoHasta = Time.time + s; }
        internal static void Dibujar()
        {
            if (Time.time >= avisoHasta || Pantalla != 0 || SaikoComun.Bolsa.Abierta || Time.timeScale <= 0) return; var e = new GUIStyle(); e.fontSize = Screen.height / 36; e.fontStyle = FontStyle.Bold; e.alignment = TextAnchor.MiddleCenter; e.normal.textColor = Color.white; GUI.Label(new Rect(0, Screen.height * 0.62f, Screen.width, 60), aviso, e);
        }
    }
}
