// Colocar, recoger y usar botiquines y vendas.
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MelonLoader;
using UnityEngine;

namespace SaikoMedkits
{
    public static class Curas
    {
        const string M = "SaikoMedkits";
        internal static MelonPreferences_Entry<bool> Activado; internal static MelonPreferences_Entry<KeyCode> TeclaBotiquin, TeclaVenda, TeclaRecoger;
        class Tipo { public string Id, Nombre; public int Max, Ocupa, Tengo; public float Cura, Dura, Escala; }
        static readonly Tipo Botiquin = new() { Id = "botiquin", Nombre = "BOTIQUÍN", Max = 3, Ocupa = 2, Cura = 0.5f, Dura = 3f, Escala = 1f }, Venda = new() { Id = "venda", Nombre = "VENDA", Max = 6, Ocupa = 1, Cura = 0.25f, Dura = 1.7f, Escala = 1.5f };
        static readonly List<(GameObject go, Tipo t)> enMapa = new(); static bool colocado; static float esperar = -1;
        static Tipo usando; static float empezo, terminaEn; static GameObject enMano; static string aviso = ""; static float finAviso;
        static Il2Cpp.HealthManager salud; static Il2Cpp.PlayerController pc;

        internal static void Iniciar(MelonPreferences_Category c)
        {
            Activado = c.CreateEntry("Activado", true, "Botiquines y vendas"); TeclaRecoger = c.CreateEntry("TeclaRecoger", KeyCode.E);
            TeclaBotiquin = c.CreateEntry("TeclaBotiquin", KeyCode.Alpha3, "Usar botiquín"); TeclaVenda = c.CreateEntry("TeclaVenda", KeyCode.Alpha4, "Usar venda");
            SaikoComun.Bolsa.Ocupan["curas"] = () => Activado.Value ? Botiquin.Tengo * Botiquin.Ocupa + Venda.Tengo * Venda.Ocupa : 0;
            foreach (var t in new[] { Botiquin, Venda })
                SaikoComun.Bolsa.Registrar(new SaikoComun.ObjetoBolsa
                {
                    Id = t.Id, Nombre = t.Nombre, Maximo = t.Max, Boton = "USAR", Cantidad = () => Activado.Value ? t.Tengo : 0, Tecla = () => t == Botiquin ? TeclaBotiquin.Value : TeclaVenda.Value, NoSePuede = () => NoSePuede(t), Usar = () => Usar(t), Tirar = () => Tirar(t), Ocupa = t.Ocupa,
                    Descripcion = t == Botiquin ? "Devuelve la mitad de la vida y corta el sangrado. Tarda 3 segundos." : "Devuelve un cuarto de la vida y corta el sangrado. Tarda menos de 2 segundos."
                });
        }
        internal static void NuevaEscena() { enMapa.Clear(); colocado = false; esperar = -1; Botiquin.Tengo = Venda.Tengo = 0; usando = null; SaikoComun.Bolsa.Curando = false; enMano = null; salud = null; pc = null; }

        // ---------- colocar ----------
        static readonly CultureInfo ci = CultureInfo.InvariantCulture;
        static void Poner(Tipo t, Vector3 p, float giro)
        {
            var g = new GameObject("SaikoMods_" + t.Id); g.transform.position = p; g.transform.rotation = Quaternion.Euler(0, giro, 0);
            var m = SaikoComun.Recursos.Modelo(M, t.Id + ".smd1"); m.transform.SetParent(g.transform, false); m.transform.localScale = Vector3.one * t.Escala;
            var l = new GameObject("brillo").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = Vector3.up * 0.35f; l.type = LightType.Point; l.range = 0.9f; l.intensity = 0.55f; l.color = new Color(1f, 0.82f, 0.78f);
            enMapa.Add((g, t));
        }
        static void Repartir(string nombre, Bounds z, int botiquines, int vendas, bool muebles)
        {
            var p = SaikoComun.Sitios.EnZona(z, botiquines + vendas, muebles); int b = 0, v = 0;
            foreach (var q in p) { var t = b < botiquines ? Botiquin : Venda; if (t == Botiquin) b++; else v++; SaikoComun.Sitios.Usar(q); Poner(t, q, Random.Range(0f, 360f)); }
            MelonLogger.Msg($"Curas: {nombre}: {b} botiquines y {v} vendas (pedidos {botiquines} y {vendas}) en {z.center.ToString()} {z.size.ToString()}");
        }
        static void Colocar()
        {
            foreach (var (nombre, zona, b, v, muebles) in Lugares.Buscar()) Repartir(nombre, zona, b, v, muebles);
            MelonLogger.Msg($"Curas: en total {enMapa.Count(x => x.t == Botiquin)} botiquines y {enMapa.Count(x => x.t == Venda)} vendas");
        }

        // ---------- cada cuadro ----------
        const float Max = 100f;   // el juego permite hasta 200 con sus frascos especiales, pero la vida normal es 100
        static string NoSePuede(Tipo t)
        {
            if (usando != null) return "ESPERA"; if (salud == null || salud.isDead) return "NO SE PUEDE";
            return salud.Health >= Max - 0.5f && !(pc != null && pc.isBleeding) ? "VIDA LLENA" : null;
        }
        static void Usar(Tipo t)
        {
            if (t.Tengo <= 0) { Avisar(t == Botiquin ? T("No tienes botiquines", "You have no medkits") : T("No tienes vendas", "You have no bandages"), 1.5f); return; }
            var no = NoSePuede(t); if (no != null) { Avisar(no == "VIDA LLENA" ? T("Ya tienes la vida llena", "Your health is already full") : T("Ahora no se puede", "Not now"), 1.5f); return; }
            usando = t; SaikoComun.Bolsa.Curando = true; empezo = Time.time; terminaEn = Time.time + t.Dura; SaikoComun.Recursos.Sonar(M, t.Id + ".wav", 0.8f);
            var cam = Camera.main; if (cam == null) return;
            enMano = SaikoComun.Recursos.Modelo(M, t.Id + ".smd1"); enMano.name = "SaikoMods_curando"; enMano.transform.SetParent(cam.transform, false); enMano.transform.localScale = Vector3.one * (t == Botiquin ? 0.62f : 1.15f);
            var l = new GameObject("luz").AddComponent<Light>(); l.transform.SetParent(enMano.transform, false); l.transform.localPosition = new Vector3(0, 0.35f, -0.2f); l.range = 0.8f; l.intensity = 0.9f; l.color = new Color(1f, 0.95f, 0.9f);
        }
        internal static void Actualizar(Il2Cpp.PlayerController j)
        {
            if (!Activado.Value) return; pc = j; if (salud == null) salud = Object.FindObjectOfType<Il2Cpp.HealthManager>();
            if (!colocado) { if (esperar < 0) esperar = Time.time + 2f; else if (Time.time >= esperar) { colocado = true; if (enMapa.Count == 0) { try { Colocar(); } catch (System.Exception e) { MelonLogger.Error("Curas: " + e); } } } }
            var cam = Camera.main; if (cam == null) return;
            if (usando != null) Curar(cam);
            if (Time.timeScale <= 0 || SaikoComun.Bolsa.Abierta || SaikoComun.Bolsa.Ocupado) return;
            GameObject cerca = null; Tipo tc = null; float mejor = 2.2f;
            foreach (var (g, t) in enMapa) { if (g == null || !g.activeSelf) continue; var d = g.transform.position + Vector3.up * 0.06f - cam.transform.position; if (d.magnitude < mejor && Vector3.Angle(cam.transform.forward, d) < 22f) { cerca = g; tc = t; mejor = d.magnitude; } }
            if (cerca != null && SaikoComun.Apunta.Es("curas", Vector3.Angle(cam.transform.forward, cerca.transform.position + Vector3.up * 0.06f - cam.transform.position)))
            {
                bool lleno = !SaikoComun.Bolsa.Cabe(tc.Ocupa); string n = tc == Botiquin ? T("botiquín", "medkit") : T("venda", "bandage");
                if (Time.time > finAviso) Avisar(lleno ? (tc == Botiquin ? T("No cabe: el botiquín ocupa 2 espacios", "No room: a medkit takes 2 slots") : T("Inventario lleno: usa o tira algo", "Inventory full: use or drop something")) : $"[{SaikoComun.Teclas.Nombre(TeclaRecoger.Value)}] " + T("Recoger ", "Pick up ") + n, 0.1f);
                if (!lleno && Input.GetKeyDown(TeclaRecoger.Value)) { cerca.SetActive(false); tc.Tengo++; Avisar((tc == Botiquin ? T("Botiquín guardado", "Medkit stored") : T("Venda guardada", "Bandage stored")) + $" ({SaikoComun.Bolsa.Usados()}/{SaikoComun.Bolsa.Espacios} " + T("espacios", "slots") + $")  [{SaikoComun.Teclas.Nombre(tc == Botiquin ? TeclaBotiquin.Value : TeclaVenda.Value)}] " + T("usar", "use"), 2.5f); }
            }
            if (Input.GetKeyDown(TeclaBotiquin.Value)) Usar(Botiquin); else if (Input.GetKeyDown(TeclaVenda.Value)) Usar(Venda);
        }
        static void Curar(Camera cam)
        {
            if (salud == null || salud.isDead) { Soltar(); return; }
            float k = Mathf.Clamp01((Time.time - empezo) / usando.Dura), e = Mathf.Clamp01(k * 6) * Mathf.Clamp01((1 - k) * 8); e = e * e * (3 - 2 * e);
            if (enMano != null)
            {
                float m = Time.time * (usando == Venda ? 9f : 5f);
                enMano.transform.localPosition = new Vector3(-0.02f + Mathf.Sin(m) * 0.018f, -0.48f + 0.27f * e + Mathf.Cos(m * 1.3f) * 0.008f, 0.5f);
                enMano.transform.localEulerAngles = usando == Venda ? new Vector3(-12 + Mathf.Sin(m) * 6, 25 + Time.time * 260f % 360f, 8) : new Vector3(-24 + Mathf.Sin(m * 0.7f) * 2.5f, Mathf.Sin(m * 0.5f) * 5f, 0);
            }
            if (Time.time < terminaEn) return;
            if (salud.Health < Max) salud.Health = Mathf.Min(Max, salud.Health + Max * usando.Cura);
            if (pc != null) { pc.isBleeding = false; pc.bleedingStack = 0; pc.bleedingTimer = 0; }
            usando.Tengo--; Avisar(T("Vida: ", "Health: ") + Mathf.RoundToInt(salud.Health), 1.6f); MelonLogger.Msg($"Curas: {usando.Id} usado, vida {salud.Health}"); Soltar();
        }
        static void Tirar(Tipo t)
        {
            var cam = Camera.main; if (t.Tengo <= 0 || usando == t || cam == null) return; var f = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized; var lado = Vector3.Cross(Vector3.up, f) * Random.Range(-0.35f, 0.35f); float d = 0.95f;
            if (Physics.Raycast(cam.transform.position, f, out var pared, 1.15f, ~0, QueryTriggerInteraction.Ignore)) d = Mathf.Max(0.2f, pared.distance - 0.3f);
            var p = cam.transform.position + f * d + lado; SaikoComun.Recursos.Suelo(p, out var s); t.Tengo--; Poner(t, s, Random.Range(0f, 360f)); Avisar(t == Botiquin ? T("Botiquín tirado", "Medkit dropped") : T("Venda tirada", "Bandage dropped"), 1.5f);
        }
        internal static void Soltar(bool botiquin, Vector3 p) => Poner(botiquin ? Botiquin : Venda, p, 90f);
        static void Soltar() { usando = null; SaikoComun.Bolsa.Curando = false; if (enMano != null) Object.Destroy(enMano); enMano = null; }
        static string T(string es, string en) => SaikoComun.Textos.T(es, en);
        static void Avisar(string t, float s) { aviso = t; finAviso = Time.time + s; }
        internal static void Dibujar()
        {
            if (!Activado.Value || SaikoComun.Bolsa.Abierta || Time.timeScale <= 0) return;
            if (Time.time < finAviso) { var e = new GUIStyle(); e.fontSize = Screen.height / 36; e.fontStyle = FontStyle.Bold; e.alignment = TextAnchor.MiddleCenter; e.normal.textColor = Color.white; GUI.Label(new Rect(0, Screen.height * 0.67f, Screen.width, 60), aviso, e); }
            if (usando == null) return;
            float w = Screen.width * 0.16f, h = Screen.height * 0.009f, x = (Screen.width - w) / 2, y = Screen.height * 0.80f; var b = Texture2D.whiteTexture;   // barra de avance
            GUI.color = new Color(0, 0, 0, 0.7f); GUI.DrawTexture(new Rect(x - 3, y - 3, w + 6, h + 6), b); GUI.color = new Color(0.85f, 0.12f, 0.12f); GUI.DrawTexture(new Rect(x, y, w * Mathf.Clamp01((Time.time - empezo) / usando.Dura), h), b); GUI.color = Color.white;
        }

        // ---------- guardado ----------
        internal static IEnumerable<string> Estado()
        {
            var l = new List<string> { $"botiquin={Botiquin.Tengo}", $"venda={Venda.Tengo}" };
            l.Add("mapa=" + string.Join("|", enMapa.Where(x => x.go != null && x.go.activeSelf).Select(x => { var p = x.go.transform.position; return $"{x.t.Id}:{p.x.ToString(ci)}:{p.y.ToString(ci)}:{p.z.ToString(ci)}:{x.go.transform.eulerAngles.y.ToString(ci)}"; })));
            return l;
        }
        internal static void Restaurar(Dictionary<string, string> d)
        {
            if (!d.TryGetValue("mapa", out var m)) return;   // partida guardada sin este mod: quedan los repartidos al azar
            foreach (var (g, _) in enMapa) if (g != null) Object.Destroy(g); enMapa.Clear(); colocado = true;
            foreach (var e in m.Split('|')) { var x = e.Split(':'); if (x.Length == 5) Poner(x[0] == "venda" ? Venda : Botiquin, new Vector3(float.Parse(x[1], ci), float.Parse(x[2], ci), float.Parse(x[3], ci)), float.Parse(x[4], ci)); }
            if (d.TryGetValue("botiquin", out var b)) Botiquin.Tengo = int.Parse(b); if (d.TryGetValue("venda", out var v)) Venda.Tengo = int.Parse(v);
        }
    }
}
