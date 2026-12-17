// Saiko no sutoka - Exorcist Ending: cinco velas encendidas en cinco lugares fijos (el punto exacto cambia). Hay que llevar las cinco
// a la vez: al llegar con ellas a la azotea aparece un pentagrama de sangre;
// se ponen en las puntas, se encienden con clic y hay que atraer a Saiko al centro. Final: el demonio sale de ella.
using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;
using SaikoComun;

[assembly: MelonInfo(typeof(SaikoExorcist.Mod), "Saiko Exorcist Ending", "1.0.0", "Angel")]
[assembly: MelonGame("Habupain", "Saiko no sutoka")]

namespace SaikoExorcist
{
    [HarmonyLib.HarmonyPatch(typeof(Il2Cpp.MouseLook), "Update")]
    static class ParcheCamara { static bool Prefix() => !Cine.Activo; }

    public class Mod : MelonMod
    {
        Il2Cpp.PlayerController j; float proxima; bool fallo;
        public override void OnInitializeMelon()
        {
            var c = MelonPreferences.CreateCategory("SaikoExorcist"); Ritual.Iniciar(c); Guardado.Registrar("exorcismo", () => Ritual.Estado(), d => Ritual.Restaurar(d));
            Registro.SiNo("Exorcist Ending", "Final del exorcismo", Ritual.Activado);
        }
        public override void OnSceneWasLoaded(int i, string n) { j = null; fallo = false; Ritual.NuevaEscena(); if (Cine.De == "SaikoExorcist") Cine.NuevaEscena(); }
        public override void OnUpdate()
        {
            if (Cine.Activo) { if (Cine.De == "SaikoExorcist") { Cine.Actualizar(); Ritual.Llamas(); } return; }
            if (j == null && Time.time >= proxima) { proxima = Time.time + 1f; j = UnityEngine.Object.FindObjectOfType<Il2Cpp.PlayerController>(); }
            if (j != null && j.gameObject.activeInHierarchy && Ritual.Activado.Value && !fallo) try { Ritual.Actualizar(j); } catch (Exception e) { LoggerInstance.Error("Ritual: " + e); fallo = true; }
        }
        public override void OnLateUpdate() { if (Cine.Activo && Cine.De == "SaikoExorcist") Cine.Tarde(); }
        public override void OnGUI() { if (j != null && j.gameObject.activeInHierarchy) Aviso.Dibujar(); }
    }

    internal static class Ritual
    {
        const string M = "SaikoExorcist"; const float Tam = 4.2f, Radio = 0.39f * Tam; static readonly Vector3 Centro = new(10f, 8.0f, 41.5f); internal static MelonPreferences_Entry<bool> Activado;
        static int enMano; static readonly bool[] puesta = new bool[5], encendida = new bool[5]; static bool colocado, aparecio; static float colocarEn = -1, aparecioEn, revisar; static Vector3 centro; static bool medido;
        static readonly Hallazgo velas = new() { Mod = M, Archivo = "vela", NombreEs = "la vela", NombreEn = "candle", Escala = 1.25f, Brillo = new Color(1f, 0.45f, 0.3f) };
        class Vela { public GameObject G, Llama; public MeshFilter Malla; public Light Luz; public float Fase; } static readonly Vela[] enRitual = new Vela[5]; static Mesh[] cuadros; static GameObject dibujo, brillo, lienzo; static UnityEngine.UI.Text cuenta; static AudioSource zumbido; static readonly List<Vela> sueltas = new(); static Texture2D icono;
        static bool EnAzotea { get { var c = Camera.main; return c != null && c.transform.position.y > 8.6f; } }

        internal static void Iniciar(MelonPreferences_Category c)
        {
            Activado = c.CreateEntry("Activado", true, "Candles and exorcist ending");
            velas.AlRecoger = () => { enMano++; Recursos.Sonar(M, "soplo.wav", 0.5f); if (aparecio) return; Aviso.Poner(enMano < 5 ? Textos.T($"Vela {enMano} de 5", $"Candle {enMano} of 5") : Textos.T("Tienes las 5 velas.\nLlévalas a la azotea", "You have all 5 candles.\nTake them to the rooftop"), enMano < 5 ? 2.5f : 5f); };
            velas.Puede = () => Bolsa.Cabe(1); velas.NoPuedeEs = "Inventario lleno: usa o tira algo"; velas.NoPuedeEn = "Inventory full: use or drop something";
            // cada vela ocupa un espacio: para hacer el ritual hay que llevar las cinco encima
            Bolsa.Ocupan["velas"] = () => Activado.Value ? enMano : 0;
            Bolsa.Registrar(new ObjetoBolsa { Id = "vela", Nombre = "VELA", Maximo = 5, Boton = "USAR", Cantidad = () => Activado.Value ? enMano : 0, Tecla = () => KeyCode.None, NoSePuede = () => "EN LA AZOTEA", Usar = () => { }, Tirar = Tirar, Icono = () => icono != null ? icono : icono = Recursos.Imagen(M, "icono_vela.png"), Detalle = () => Textos.T("Sirve para un ritual.\n\nLleva las 5 a la vez a la azotea.", "Used in a ritual.\n\nTake all 5 at once to the rooftop.") });
        }
        internal static void NuevaEscena()
        {
            velas.Olvidar(); sueltas.Clear(); enMano = 0; for (int i = 0; i < 5; i++) { puesta[i] = encendida[i] = false; enRitual[i] = null; } colocado = aparecio = medido = false; colocarEn = -1; dibujo = brillo = null; cuadros = null; if (lienzo != null) UnityEngine.Object.Destroy(lienzo); lienzo = null; if (zumbido != null) UnityEngine.Object.Destroy(zumbido.gameObject); zumbido = null;
        }
        internal static IEnumerable<string> Estado() => new[] { "total=" + (enMano + puesta.Count(b => b)), "aparecio=" + (aparecio ? 1 : 0), "mano=" + enMano, "puestas=" + string.Concat(puesta.Select(b => b ? '1' : '0')), "encendidas=" + string.Concat(encendida.Select(b => b ? '1' : '0')), "mapa=" + velas.Guardar() };
        internal static void Restaurar(Dictionary<string, string> d)
        {
            if (!d.TryGetValue("total", out var t)) return; velas.Limpiar(); sueltas.Clear(); foreach (var v in enRitual) if (v?.G != null) UnityEngine.Object.Destroy(v.G); if (dibujo != null) UnityEngine.Object.Destroy(dibujo); if (brillo != null) UnityEngine.Object.Destroy(brillo); for (int i = 0; i < 5; i++) enRitual[i] = null; aparecio = false; colocado = true; enMano = int.Parse(d["mano"]); bool ya = d.TryGetValue("aparecio", out var ap) ? ap == "1" : int.Parse(t) >= 5; velas.Cargar(d.TryGetValue("mapa", out var m) ? m : "");
            for (int i = 0; i < 5; i++) { puesta[i] = d["puestas"][i] == '1'; encendida[i] = d["encendidas"][i] == '1'; } if (ya) { Aparecer(false); for (int i = 0; i < 5; i++) { if (puesta[i]) Poner(i); if (encendida[i]) Encender(i); } }
        }

        static Vector3 Punta(int k) { float a = 2 * Mathf.PI * k / 5; return centro + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * Radio; }
        static void Medir() { if (medido) return; medido = true; centro = Centro; if (Physics.Raycast(Centro + Vector3.up * 1.5f, Vector3.down, out var h, 4f, ~0, QueryTriggerInteraction.Ignore)) centro = h.point; }
        static void Aparecer(bool sonar)
        {
            if (aparecio) return; aparecio = true; Medir(); aparecioEn = Time.time; dibujo = Cine.EnSuelo(M, "pentagrama.png", centro, Tam, Color.white); brillo = Cine.EnSuelo(M, "brillo.png", centro + Vector3.up * 0.005f, Tam, new Color(1, 1, 1, 0)); if (sonar) Recursos.Sonar(M, "estallido.wav", 0.35f); MelonLogger.Msg("Ritual: pentagrama en " + centro.ToString());
        }
        static void Poner(int k) { puesta[k] = true; var g = Recursos.Modelo(M, "vela.smd1"); g.name = "SaikoMods_vela_ritual"; g.transform.position = Punta(k) + Vector3.up * 0.01f; g.transform.localScale = Vector3.one * 1.6f; g.transform.rotation = Quaternion.Euler(0, k * 67, 0); enRitual[k] = new Vela { G = g, Fase = k * 1.7f }; }
        static void Encender(int k)
        {
            encendida[k] = true; var v = enRitual[k]; if (v != null) Llama(v, v.G.transform, new Color(1f, 0.55f, 0.22f), 3.2f, 1.2f);
        }
        static void Llama(Vela v, Transform en, Color color, float alcance, float fuerza)
        {
            if (cuadros == null) { cuadros = new Mesh[6]; for (int f = 0; f < 6; f++) { var m = new Mesh { hideFlags = HideFlags.HideAndDontSave }; var p = new Il2CppStructArray<Vector3>(4); p[0] = new Vector3(-0.5f, 0, 0); p[1] = new Vector3(-0.5f, 1, 0); p[2] = new Vector3(0.5f, 1, 0); p[3] = new Vector3(0.5f, 0, 0); var u = new Il2CppStructArray<Vector2>(4); u[0] = new Vector2(f / 6f, 0); u[1] = new Vector2(f / 6f, 1); u[2] = new Vector2((f + 1) / 6f, 1); u[3] = new Vector2((f + 1) / 6f, 0); var c = new Il2CppStructArray<Color32>(4); for (int i = 0; i < 4; i++) c[i] = new Color32(255, 255, 255, 255); var t = new Il2CppStructArray<int>(6); int n = 0; foreach (var i in new[] { 0, 1, 2, 0, 2, 3 }) t[n++] = i; m.vertices = p; m.uv = u; m.colors32 = c; m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.up * 0.5f, Vector3.one * 2); cuadros[f] = m; } }
            var g = new GameObject("llama"); g.transform.SetParent(en, false); g.transform.localPosition = Vector3.up * 0.128f; v.Malla = g.AddComponent<MeshFilter>(); v.Malla.sharedMesh = cuadros[0]; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = Recursos.Imagen(M, "llama.png"), hideFlags = HideFlags.HideAndDontSave, renderQueue = 3020 }; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.transform.localScale = new Vector3(0.055f, 0.11f, 1); v.Llama = g;
            v.Luz = new GameObject("luz").AddComponent<Light>(); v.Luz.transform.SetParent(en, false); v.Luz.transform.localPosition = Vector3.up * 0.22f; v.Luz.type = LightType.Point; v.Luz.color = color; v.Luz.range = alcance; v.Luz.intensity = fuerza;
        }
        internal static void Llamas()
        {
            var cam = Camera.main; if (cam == null) return; int n = encendida.Count(b => b); int cuenta5 = 0; foreach (var v in enRitual) { int num = cuenta5++; if (v?.Llama == null) continue; float f = Mathf.PerlinNoise(Time.time * 6 + v.Fase, v.Fase); v.Malla.sharedMesh = cuadros[(int)(Time.time * 11 + v.Fase * 3) % 6]; var d = Vector3.ProjectOnPlane(v.Llama.transform.position - cam.transform.position, Vector3.up); if (d.sqrMagnitude > 0.001f) v.Llama.transform.rotation = Quaternion.LookRotation(d); bool arde = !Cine.Activo || Cine.DeNoche && num < Cine.VelasVivas; if (Cine.Activo) { v.Llama.transform.localScale = new Vector3(0.055f * (0.6f + 0.4f * Cine.VelasAlto), 0.11f * Cine.VelasAlto * (0.85f + 0.3f * f), 1); v.Llama.GetComponent<MeshRenderer>().sharedMaterial.color = Cine.VelasColor; v.Luz.color = new Color(1f, 0.55f, 0.22f) * Cine.VelasColor; } if (v.Llama.activeSelf != arde) v.Llama.SetActive(arde); if (v.Luz.enabled != arde) v.Luz.enabled = arde; v.Luz.intensity = (n == 5 ? 1.6f : 1.1f) * (0.75f + 0.5f * f); }
            // las del mapa arden con luz rojiza: se notan desde la puerta de la sala
            if (!Cine.Activo)
            {
                if (velas.EnMapa.Count != sueltas.Count) { for (int i = sueltas.Count; i < velas.EnMapa.Count; i++) { var g = velas.EnMapa[i]; var v = new Vela { G = g, Fase = i * 2.3f }; if (g != null) { var b = g.transform.Find("brillo"); if (b != null) b.gameObject.SetActive(false); Llama(v, g.transform.GetChild(0), new Color(1f, 0.27f, 0.12f), 5f, 1.7f); } sueltas.Add(v); } }
                foreach (var v in sueltas) { if (v.G == null || !v.G.activeSelf || v.Llama == null) continue; float f = Mathf.PerlinNoise(Time.time * 6 + v.Fase, v.Fase); v.Malla.sharedMesh = cuadros[(int)(Time.time * 11 + v.Fase * 3) % 6]; var d = Vector3.ProjectOnPlane(v.Llama.transform.position - cam.transform.position, Vector3.up); if (d.sqrMagnitude > 0.001f) v.Llama.transform.rotation = Quaternion.LookRotation(d); v.Luz.intensity = 1.7f * (0.75f + 0.5f * f); }
            }
            if (brillo != null && Cine.Activo && !Cine.DeNoche && brillo.activeSelf) brillo.SetActive(false); if (brillo != null && !Cine.Activo) brillo.GetComponent<MeshRenderer>().sharedMaterial.color = new Color(1, 1, 1, n == 5 ? 0.62f + 0.25f * Mathf.Sin(Time.time * 2.1f) : n * 0.05f);
        }
        static void Colocar()
        {
            // oficina donde se empieza (a la vista), biblioteca, cocina, uno de los cuatro baños y una sala de clases abierta; siempre sobre un mueble
            var p = new List<Vector3>(); var ojos = Camera.main != null ? Camera.main.transform.position : new Vector3(14f, 5.6f, 24f); var abiertas = Sitios.Abiertas(); int azar = UnityEngine.Random.Range(0, 4);
            void Va(string n, float x0, float y, float z0, float x1, float z1, bool ver = false) { var z = new Bounds(); z.SetMinMax(new Vector3(x0, y, z0), new Vector3(x1, y + 2.6f, z1)); var q = Sitios.Mueble(z, ver ? ojos : null); if (q == null) MelonLogger.Warning("Ritual: sin lugar en " + n); else p.Add(q.Value); }
            Va("la oficina", 8.6f, 4.1f, 17.8f, 21.4f, 30f, true); if (abiertas.Any(a => a.nombre == "Library")) Va("la biblioteca", 21f, 4.1f, 38.1f, 45.2f, 50.2f); if (abiertas.Any(a => a.nombre == "Cooking")) Va("la cocina", 21f, 0.1f, 38.1f, 29.4f, 50.2f);
            if (azar == 0) Va("el baño", -27.8f, 0.1f, 37.6f, -21.9f, 44.9f); else if (azar == 1) Va("el baño", -27.6f, 0.1f, 50f, -21.8f, 57.3f); else if (azar == 2) Va("el baño", 52.6f, 0.1f, 37.6f, 58.4f, 44.9f); else Va("el baño", 52.7f, 0.1f, 50f, 58.6f, 57.3f);
            var clases = abiertas.Where(a => a.nombre.Length == 2 && a.nombre[0] >= 'A' && a.nombre[0] <= 'D').ToList(); if (clases.Count > 0) { var (n, c) = clases[UnityEngine.Random.Range(0, clases.Count)]; Va("la sala " + n, c.x - 9.5f, c.y + 0.1f, c.z - 6f, c.x + 9.5f, c.z + 9f); MelonLogger.Msg("Ritual: sala de clases " + n); }
            if (p.Count < 5) p.AddRange(Sitios.Escondites(5 - p.Count, 9f)); if (p.Count < 5) p.AddRange(Sitios.Piso(5 - p.Count)); foreach (var q in p) velas.Poner(q, UnityEngine.Random.Range(0f, 360f)); MelonLogger.Msg("Ritual: velas en " + string.Join(" ", velas.EnMapa.Select(g => g.transform.position.ToString())));
        }
        internal static void Actualizar(Il2Cpp.PlayerController j)
        {
            if (Time.timeScale <= 0) return; if (!colocado && !Guardado.Cargando) { if (colocarEn < 0) colocarEn = Time.time + 3f; else if (Time.time >= colocarEn) { colocado = true; if (velas.EnMapa.Count == 0) Colocar(); } }
            Llamas(); var cam = Camera.main; Contador(); if (cam == null || Bolsa.Abierta || Bolsa.Ocupado || Bolsa.Curando) return; if (velas.Mirar(cam)) return;
            if (!aparecio) { if (enMano < 5 || !EnAzotea) return; Aparecer(true); Aviso.Poner(Textos.T("Algo apareció en la azotea...", "Something appeared on the rooftop..."), 4f); }
            // poner y encender: se mira una punta de cerca
            int cual = -1; float mejor = 2.6f; for (int k = 0; k < 5; k++) { if (encendida[k]) continue; var d = Punta(k) + Vector3.up * 0.15f - cam.transform.position; if (d.magnitude < mejor && Vector3.Angle(cam.transform.forward, d) < 20f) { mejor = d.magnitude; cual = k; } }
            if (cual >= 0)
            {
                Bolsa.ClicPedido = Time.frameCount; bool clic = Input.GetMouseButtonDown(0); int faltan = encendida.Count(b => !b);
                if (!puesta[cual]) { if (enMano > 0) Aviso.Poner(Textos.T("[CLIC] Poner la vela", "[CLICK] Place the candle"), 0.1f, true); if (clic && enMano > 0) { enMano--; Poner(cual); DelJuego.Sonar("IMPACT_Brick_vs_Hard_Ground_RR8_mono", Punta(cual), 0.3f); } }
                else { Aviso.Poner(Textos.T("[CLIC] Encender la vela", "[CLICK] Light the candle"), 0.1f, true); if (clic) { Encender(cual); Recursos.Sonar(M, "encender.wav", 0.8f); if (faltan == 1) { Aviso.Poner(Textos.T("El ritual está listo. ¡Atrae a Saiko al centro del pentagrama!", "The ritual is ready. Lure Saiko to the center of the pentagram!"), 6f); Recursos.Sonar(M, "estallido.wav", 0.5f); } else Aviso.Poner(Textos.T($"Faltan {faltan - 1}", $"{faltan - 1} left"), 1.5f); } }
            }
            if (encendida.All(b => b)) { if (zumbido == null && dibujo != null) { zumbido = Recursos.SonidoEn(M, "retumbo.wav", dibujo.transform, 0.5f); } if (Time.time >= revisar) { revisar = Time.time + 0.1f; Atrapar(j); } }
        }
        static void Atrapar(Il2Cpp.PlayerController j)
        {
            var y = UnityEngine.Object.FindObjectOfType<Il2Cpp.YandereController>(); if (y == null || !y.gameObject.activeInHierarchy || Cine.Activo) return; var d = y.transform.position - centro; if (Mathf.Abs(d.y) > 1.6f || new Vector2(d.x, d.z).magnitude > 1.15f) return; Empezar(y, j);
        }
        internal static void Empezar(Il2Cpp.YandereController y, Il2Cpp.PlayerController j) { if (lienzo != null) lienzo.SetActive(false); if (zumbido != null) UnityEngine.Object.Destroy(zumbido.gameObject); zumbido = null; MelonLogger.Msg("Ritual: Saiko quedó atrapada"); if (!Cine.Empezar(M, "final.txt", y, j)) MelonLogger.Error("Ritual: la escena no pudo empezar"); }
        // para pruebas y para la escena: todo puesto y encendido
        internal static void Preparar() { enMano = 0; colocado = true; velas.Limpiar(); Aparecer(false); for (int k = 0; k < 5; k++) { if (!puesta[k]) Poner(k); if (!encendida[k]) Encender(k); } }
        internal static void Repartir() { velas.Limpiar(); sueltas.Clear(); Colocar(); }
        internal static void Recoger(int n) { for (int i = 0; i < velas.EnMapa.Count && n > 0; i++) { var g = velas.EnMapa[i]; if (g != null && g.activeSelf && velas.Puede()) { g.SetActive(false); velas.AlRecoger(); n--; } } }
        // la deja en el suelo, encendida, frente al jugador
        internal static void Tirar()
        {
            var cam = Camera.main; if (cam == null || enMano <= 0) return; var f = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized; float d = 0.95f; if (Physics.Raycast(cam.transform.position, f, out var pared, 1.15f, ~0, QueryTriggerInteraction.Ignore)) d = Mathf.Max(0.2f, pared.distance - 0.3f);
            Recursos.Suelo(cam.transform.position + f * d + Vector3.Cross(Vector3.up, f) * UnityEngine.Random.Range(-0.35f, 0.35f), out var s); enMano--; velas.Poner(s, UnityEngine.Random.Range(0f, 360f)); Recursos.Sonar(M, "encender.wav", 0.25f); Aviso.Poner(Textos.T("Vela tirada", "Candle dropped"), 1.5f);
        }
        static void Contador()
        {
            bool ver = (aparecio ? !encendida.All(b => b) : enMano > 0) && !Bolsa.Abierta; try { if (lienzo == null) { if (!ver) return; lienzo = Lienzo.Crear("SaikoMods_Velas", 84); Lienzo.Imagen(lienzo.transform, "icono", Recursos.Imagen(M, "icono_vela.png"), 806, -468, 64, 64); cuenta = Lienzo.Texto(lienzo.transform, "cuenta", "", 34, new Color(1f, 0.86f, 0.72f), TextAnchor.MiddleLeft, 900, -470, 120, 50); } if (lienzo.activeSelf != ver) lienzo.SetActive(ver); if (!ver) return; var s = $"{(aparecio ? encendida.Count(b => b) : enMano)} / 5"; if (cuenta.text != s) cuenta.text = s; }
            catch (Exception e) { MelonLogger.Warning("Ritual: contador: " + e.Message); lienzo = null; }
        }
    }
}
