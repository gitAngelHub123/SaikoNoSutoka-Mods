// Objetos que los mods esconden por el colegio y se recogen con E: dónde ponerlos, mostrarlos, recogerlos y guardarlos.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MelonLoader;
using UnityEngine;

namespace SaikoComun
{
    public static class Sitios
    {
        static readonly Dictionary<int, string> ocupados = new(); static int escena = -1;   // lugares ya usados por cualquier mod en esta partida
        static readonly List<Vector3> usados = new();
        public static readonly Dictionary<string, Vector3> Especiales = new();   // lugares que un mod le ofrece a otro ("porton": donde va la llave del portón)
        public static void Ofrecer(string n, Vector3 p) { Revisar(); Especiales[n] = p; }
        static void Revisar() { int e = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle; if (e != escena) { escena = e; usados.Clear(); Especiales.Clear(); } }
        // los mismos lugares donde el juego esconde las llaves, solo en salas abiertas y uno por sala mientras se pueda
        public static List<Vector3> Escondites(int n, float separados = 6f)
        {
            Revisar(); var m = Il2Cpp.AIRoomManager.instance; var r = new List<Vector3>(); if (m == null) return r; var az = new System.Random(Guid.NewGuid().GetHashCode()); var llaves = new List<Vector3>(); foreach (var k in UnityEngine.Object.FindObjectsOfType<Il2Cpp.KeyNameTag>()) llaves.Add(k.transform.position);
            var salas = new List<List<Vector3>>(); int cerradas = 0;
            foreach (var s in m.rooms)
            {
                if (s == null) continue; bool llave = s.isLockedRoom; if (s.door != null) foreach (var d in s.door) if (d != null && d.dynamicObj != null && d.dynamicObj.isLocked) llave = true; if (llave) { cerradas++; continue; }
                var l = new List<Vector3>(); void Junta(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Transform> a) { if (a == null) return; foreach (var t in a) if (t != null && !llaves.Any(k => (k - t.position).sqrMagnitude < 0.16f) && !usados.Any(k => (k - t.position).sqrMagnitude < 0.25f)) l.Add(t.position); }
                Junta(s.keySpawnPoints); if (s.keypointSpawns != null) Junta(s.keypointSpawns.keySpawnPoints); if (l.Count > 0) salas.Add(l);
            }
            salas = salas.OrderBy(_ => az.Next()).ToList(); for (int vuelta = 0; vuelta < 6 && r.Count < n; vuelta++) foreach (var l in salas) { if (r.Count >= n) break; var p = l.OrderBy(_ => az.Next()).FirstOrDefault(q => !r.Any(k => (k - q).magnitude < (vuelta == 0 ? separados : 0.6f))); if (p != default) { r.Add(p); usados.Add(p); } }
            MelonLogger.Msg($"Sitios: {r.Count} de {n} escondites en {salas.Count} salas abiertas ({cerradas} con llave)"); return r;
        }
        // salas que se pueden abrir sin llave en esta partida, con su centro
        public static List<(string nombre, Vector3 centro)> Abiertas()
        {
            var r = new List<(string, Vector3)>(); var m = Il2Cpp.AIRoomManager.instance; if (m == null) return r;
            foreach (var s in m.rooms) { if (s == null) continue; bool llave = s.isLockedRoom; if (s.door != null) foreach (var d in s.door) if (d != null && d.dynamicObj != null && d.dynamicObj.isLocked) llave = true; if (!llave) r.Add((s.roomName, s.transform.position)); } return r;
        }
        // un punto sobre un mueble de la zona, a la vista y lejos de llaves y de objetos de otros mods; si se da "ojos", se prefiere uno que se vea desde ahí
        public static Vector3? Mueble(Bounds z, Vector3? ojos = null)
        {
            var ya = new List<Vector3>(); foreach (var k in UnityEngine.Object.FindObjectsOfType<Il2Cpp.KeyNameTag>()) ya.Add(k.transform.position); foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>()) if (l.name == "brillo") ya.Add(l.transform.position);
            float Nota(Vector3 p) => (p.y - z.min.y > 0.55f ? 0 : p.y - z.min.y > 0.25f ? 2 : 4) + (ojos != null && Physics.Linecast(ojos.Value, p + Vector3.up * 0.15f, ~0, QueryTriggerInteraction.Ignore) ? 1 : 0) + UnityEngine.Random.value * 0.5f;
            var l2 = EnZona(z, 5, true).Where(p => !ya.Any(k => (k - p).sqrMagnitude < 0.36f)).OrderBy(Nota).ToList(); if (l2.Count == 0) return null; Usar(l2[0]); return l2[0];
        }
        public static void Usar(Vector3 p) { Revisar(); usados.Add(p); }
        public static bool Libre(Vector3 p, float lejos) { Revisar(); return !usados.Any(k => (k - p).sqrMagnitude < lejos * lejos); }
        // puntos libres sobre muebles o en el suelo dentro de una zona, al alcance de quien camina por ahí
        public static List<Vector3> EnZona(Bounds z, int n, bool muebles)
        {
            var sobre = new List<Vector3>(); var piso = new List<Vector3>(); float suelo = z.min.y; float R(float a, float b) => UnityEngine.Random.Range(a, b);
            for (int i = 0; i < 1500 && (sobre.Count < n * 3 || piso.Count < n * 3); i++)
            {
                var o = new Vector3(R(z.min.x, z.max.x), suelo + 2.1f, R(z.min.z, z.max.z));
                if (!Physics.Raycast(o, Vector3.down, out var h, 2.4f, ~0, QueryTriggerInteraction.Ignore) || h.normal.y < 0.96f) continue;
                float alto = h.point.y - suelo; if (alto < -0.15f || alto > 1.25f) continue;
                if (Physics.CheckSphere(h.point + Vector3.up * 0.17f, 0.13f, ~0, QueryTriggerInteraction.Ignore)) continue;
                var pie = new Vector3(h.point.x, suelo + 0.1f, h.point.z); if (!UnityEngine.AI.NavMesh.SamplePosition(pie, out var nav, 1.1f, -1)) continue;
                if (Mathf.Abs(nav.position.y - suelo) > 0.4f || !z.Contains(new Vector3(nav.position.x, z.center.y, nav.position.z))) continue;
                if (Physics.Linecast(nav.position + Vector3.up * 1.5f, h.point + Vector3.up * 0.12f, ~0, QueryTriggerInteraction.Ignore)) continue;   // algo lo tapa
                var l = alto > 0.25f ? sobre : piso; if (l.Any(x => Vector3.Distance(x, h.point) < 0.42f) || !Libre(h.point, 0.5f)) continue; l.Add(h.point);
            }
            var r = new List<Vector3>(); foreach (var l in muebles ? new[] { sobre, piso } : new[] { piso, sobre }) foreach (var p in l) if (r.Count < n && !r.Any(x => Vector3.Distance(x, p) < 0.42f)) r.Add(p);
            return r;
        }
        // por si faltan escondites: puntos del piso por donde se camina, bajo techo
        public static List<Vector3> Piso(int n, float nivelMax = 5f)
        {
            Revisar(); var r = new List<Vector3>(); var az = new System.Random(Guid.NewGuid().GetHashCode()); float F(float a, float b) => a + (float)az.NextDouble() * (b - a);
            for (int k = 0; k < 4000 && r.Count < n; k++) { float y = az.Next(2) * 4; if (y > nivelMax) continue; var q = new Vector3(F(-27, 58), y + 0.1f, F(30, 46)); if (!UnityEngine.AI.NavMesh.SamplePosition(q, out var h, 0.6f, -1) || Mathf.Abs(h.position.y - y) > 0.35f || !Physics.Raycast(h.position + Vector3.up * 1.2f, Vector3.up, 4f, ~0, QueryTriggerInteraction.Ignore)) continue; if (r.Any(v => (v - h.position).magnitude < 8) || usados.Any(v => (v - h.position).magnitude < 1)) continue; r.Add(h.position); usados.Add(h.position); } return r;
        }
    }

    // conjunto de objetos iguales repartidos por el mapa
    public class Hallazgo
    {
        public string Mod, Archivo, NombreEs, NombreEn; public float Escala = 1f, Alto = 0.02f; public Color Brillo = new(1f, 0.85f, 0.6f); public Vector3 Acostado; public Func<bool> Puede = () => true; public string NoPuedeEs = "", NoPuedeEn = "";
        public Action AlRecoger; public readonly List<GameObject> EnMapa = new(); public KeyCode Tecla = KeyCode.E; static readonly CultureInfo ci = CultureInfo.InvariantCulture;
        public void Limpiar() { foreach (var g in EnMapa) if (g != null) UnityEngine.Object.Destroy(g); EnMapa.Clear(); }
        public void Olvidar() => EnMapa.Clear();
        public GameObject Poner(Vector3 p, float giro)
        {
            if (Physics.Raycast(p + Vector3.up * 0.25f, Vector3.down, out var h, 1.6f, ~0, QueryTriggerInteraction.Ignore) && h.normal.y > 0.7f) p = h.point;
            var g = new GameObject("SaikoMods_" + Archivo); g.transform.position = p + Vector3.up * Alto; g.transform.rotation = Quaternion.Euler(0, giro, 0); var m = Recursos.Modelo(Mod, Archivo + ".smd1"); m.transform.SetParent(g.transform, false); m.transform.localScale = Vector3.one * Escala; m.transform.localRotation = Quaternion.Euler(Acostado);
            var l = new GameObject("brillo").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = Vector3.up * 0.3f; l.type = LightType.Point; l.range = 1f; l.intensity = 0.6f; l.color = Brillo; EnMapa.Add(g); return g;
        }
        // mira los que están cerca y al frente; devuelve true si recogió uno
        public bool Mirar(Camera cam, bool apretar = false)
        {
            GameObject cerca = null; float mejor = 2.3f; foreach (var g in EnMapa) { if (g == null || !g.activeSelf) continue; var d = g.transform.position + Vector3.up * 0.06f - cam.transform.position; if (d.magnitude < mejor && Vector3.Angle(cam.transform.forward, d) < 22f) { cerca = g; mejor = d.magnitude; } }
            if (cerca == null || !Apunta.Es("hallazgo_" + Archivo, Vector3.Angle(cam.transform.forward, cerca.transform.position + Vector3.up * 0.06f - cam.transform.position))) return false; if (!Puede()) { Aviso.Poner(Textos.T(NoPuedeEs, NoPuedeEn), 0.1f, true); return false; }
            Aviso.Poner($"[{Teclas.Nombre(Tecla)}] " + Textos.T("Recoger " + NombreEs, "Pick up the " + NombreEn), 0.1f, true); if (!Input.GetKeyDown(Tecla) && !apretar) return false; cerca.SetActive(false); AlRecoger?.Invoke(); return true;
        }
        public string Guardar() => string.Join("|", EnMapa.Where(g => g != null && g.activeSelf).Select(g => { var p = g.transform.position; return string.Join(":", p.x.ToString(ci), p.y.ToString(ci), p.z.ToString(ci), g.transform.eulerAngles.y.ToString(ci)); }));
        public void Cargar(string s) { Limpiar(); foreach (var e in (s ?? "").Split('|')) { var x = e.Split(':'); if (x.Length == 4) Poner(new Vector3(float.Parse(x[0], ci), float.Parse(x[1], ci), float.Parse(x[2], ci)), float.Parse(x[3], ci)); } }
    }

    // mensaje corto bajo la mira, compartido: lo dibuja el primer mod que lo pida en cada cuadro
    public static class Aviso
    {
        static string texto = ""; static float hasta; static int cuadro = -1; static bool suave;
        public static void Poner(string t, float seg, bool deMira = false) { if (deMira && Time.time < hasta && !suave) return; texto = t; hasta = Time.time + seg; suave = deMira; }
        public static void Dibujar()
        {
            if (Event.current == null || Event.current.type != EventType.Repaint || cuadro == Time.frameCount) return; cuadro = Time.frameCount; if (Time.time >= hasta || Bolsa.Abierta || Cine.Activo || Time.timeScale <= 0) return;
            var e = new GUIStyle(); e.fontSize = Screen.height / 36; e.fontStyle = FontStyle.Bold; e.alignment = TextAnchor.MiddleCenter; e.wordWrap = true; var r = new Rect(Screen.width * 0.15f, Screen.height * 0.66f, Screen.width * 0.7f, Screen.height * 0.09f); e.normal.textColor = new Color(0, 0, 0, 0.85f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), texto, e); e.normal.textColor = Color.white; GUI.Label(r, texto, e);
        }
    }
}
