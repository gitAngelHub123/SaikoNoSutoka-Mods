// Inventario "caja de bento" (estilo 13): caja de laca roja con compartimentos de madera. Se maneja con el ratón.
using System;
using System.Collections.Generic;
using System.Linq;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

namespace SaikoTaserInventory
{
    internal static class Bento
    {
        const string M = "SaikoTaserInventory"; static string D(string s) => SaikoComun.Textos.De(s); static string T(string es, string en) => SaikoComun.Textos.T(es, en); static bool idioma;
        class Casilla { public string Id; public Rect R; public RawImage Icono, Marca; public Text Texto, Tecla; }
        // lo que hay en los 6 espacios generales: cada objeto con los espacios que ocupa
        class Puesto { public string Que; public int Desde; public bool Parado; public Rect R; }
        class BotonB { public Rect R; public RawImage Fondo; public Text Texto; public Action<Camera> Accion; public bool Activo; }
        static GameObject lienzo; static RectTransform caja; static readonly List<Casilla> casillas = new(); static readonly BotonB[] botones = { new(), new() };
        static Text titulo, detalle, espacios; static Texture2D bNormal, bSobre, bNo; static int elegida = 1; static float abiertoDesde;
        static Rect Zona(float x, float y, float w, float h) => new(x - 677, 310 - y - h, w, h);
        static Rect Espacio(int k) => Zona(430 + k % 3 * 164, 50 + k / 3 * 240, 148, 200);
        static readonly List<Puesto> puestos = new(); static readonly Casilla[] generales = new Casilla[6]; static readonly RawImage[] unidos = new RawImage[3]; static Texture2D tH, tV, mB, mH, mV, iB, iC, iV; const int Fijas = 2;

        // objetos que traen su propio dibujo (celular, cargador, vela): se lee del disco una sola vez
        static readonly Dictionary<string, Texture2D> dibujos = new(); static Texture2D Dibujo(string id) { if (!dibujos.TryGetValue(id, out var t) || t == null) dibujos[id] = t = SaikoComun.Bolsa.Buscar(id).Icono(); return t; }
        static IEnumerable<SaikoComun.ObjetoBolsa> Propios() => SaikoComun.Bolsa.Objetos.Where(o => o.Icono != null);
        // reparte solo: botiquines primero (dos espacios juntos), después lo de otros mods, vendas y baterías
        static void Acomodar()
        {
            puestos.Clear(); int C(string id) => SaikoComun.Bolsa.Buscar(id)?.Cantidad() ?? 0; int bot = Mathf.Min(3, C("botiquin")), ven = C("venda"), bat = Taser.baterias; var libre = new[] { true, true, true, true, true, true };
            for (int b = 0; b < bot; b++)
            {
                bool parado = bot == 3; int k = parado ? b : b * 3; libre[k] = libre[parado ? k + 3 : k + 1] = false; var a = Espacio(k); var z = Espacio(parado ? k + 3 : k + 1); puestos.Add(new Puesto { Que = "botiquin", Desde = k, Parado = parado, R = Rect.MinMaxRect(a.xMin, Mathf.Min(a.yMin, z.yMin), z.xMax, a.yMax) });
            }
            foreach (var (que, n) in Propios().Select(o => (o.Id, o.Cantidad())).Concat(new[] { ("venda", ven), ("bateria", bat) })) for (int q = 0; q < n; q++) { int k = Array.IndexOf(libre, true); if (k < 0) return; libre[k] = false; puestos.Add(new Puesto { Que = que, Desde = k, R = Espacio(k) }); }
        }

        static void Construir()
        {
            if (lienzo != null) UnityEngine.Object.Destroy(lienzo); casillas.Clear();
            lienzo = SaikoComun.Lienzo.Crear("SaikoMods_Bento", 400);
            var velo = SaikoComun.Lienzo.Imagen(lienzo.transform, "velo", Texture2D.whiteTexture, 0, 0, 4000, 1200); velo.color = new Color(0.02f, 0, 0.02f, 0.62f);
            caja = SaikoComun.Lienzo.Caja(lienzo.transform, "caja", 0, 0, 1354, 620);
            SaikoComun.Lienzo.Imagen(caja, "bento", SaikoComun.Recursos.Imagen(M, "bento.png"), 0, 0, 1354, 620);
            var crema = new Color(0.98f, 0.92f, 0.82f);
            Casilla Nueva(string id, Rect r, Texture2D icono, float lado, Texture2D marca)
            {
                var m = r.center; var c = new Casilla { Id = id, R = r }; c.Icono = SaikoComun.Lienzo.Imagen(caja, "icono", icono, m.x, m.y + 16, lado, lado); c.Marca = SaikoComun.Lienzo.Imagen(caja, "marca", marca, m.x, m.y, r.width + 40, r.height + 40);
                c.Texto = SaikoComun.Lienzo.Texto(caja, "texto", "", 22, crema, TextAnchor.LowerCenter, m.x, m.y + 6, r.width - 8, r.height - 12); c.Tecla = SaikoComun.Lienzo.Texto(caja, "tecla", "", 22, new Color(1f, 0.76f, 0.36f), TextAnchor.UpperLeft, m.x + 8, m.y - 8, r.width - 12, r.height - 6); return c;
            }
            Texture2D I(string n) => SaikoComun.Recursos.Imagen(M, n + ".png"); var mA = I("elegido_ancho"); mB = I("elegido_bat"); mH = I("elegido_doble_h"); mV = I("elegido_doble_v"); tH = I("doble_h"); tV = I("doble_v"); iB = I("icono_bateria"); iC = I("icono_botiquin"); iV = I("icono_venda");
            casillas.Add(Nueva("llave", Zona(54, 50, 360, 200), I("icono_llave"), 168, mA)); casillas.Add(Nueva("taser", Zona(54, 290, 360, 200), I("icono_taser"), 205, mA));
            for (int k = 0; k < 3; k++) unidos[k] = SaikoComun.Lienzo.Imagen(caja, "unido", tH, 0, 0, 316, 204);
            for (int k = 0; k < 6; k++) generales[k] = Nueva("general", Espacio(k), iB, 118, mB);
            var i = Zona(922, 50, 378, 440).center;
            titulo = SaikoComun.Lienzo.Texto(caja, "titulo", "", 34, new Color(1f, 0.80f, 0.45f), TextAnchor.UpperLeft, i.x, i.y - 6, 334, 400); detalle = SaikoComun.Lienzo.Texto(caja, "detalle", "", 24, crema, TextAnchor.UpperLeft, i.x, i.y - 60, 334, 400);
            espacios = SaikoComun.Lienzo.Texto(caja, "espacios", "", 22, new Color(0.85f, 0.72f, 0.55f), TextAnchor.LowerLeft, i.x, i.y + 4, 334, 410);
            bNormal = SaikoComun.Recursos.Imagen(M, "boton.png"); bSobre = SaikoComun.Recursos.Imagen(M, "boton_sobre.png"); bNo = SaikoComun.Recursos.Imagen(M, "boton_no.png");
            // las tres texturas quedan colgadas de imágenes apagadas para que el juego no las borre
            foreach (var t in new[] { bNormal, bSobre, bNo, mB, mH, mV, tH, tV, iB, iC, iV }.Concat(Propios().Select(o => Dibujo(o.Id)))) SaikoComun.Lienzo.Imagen(caja, "guardada", t, 0, 0, 1, 1).enabled = false;
            foreach (var b in botones) { b.Fondo = SaikoComun.Lienzo.Imagen(caja, "boton", bNormal, 0, 0, 250, 58); b.Texto = SaikoComun.Lienzo.Texto(b.Fondo.transform, "t", "", 22, Color.white, TextAnchor.MiddleCenter, 0, 0, 240, 54); }
            SaikoComun.Lienzo.Texto(lienzo.transform, "pie", T("CLIC  elegir     CLIC DERECHO  tirar     ", "CLICK  select     RIGHT CLICK  drop     ") + Taser.Nombre(Taser.TeclaInventario.Value) + T(" / ESC  cerrar", " / ESC  close"), 20, new Color(0.85f, 0.8f, 0.75f, 0.8f), TextAnchor.MiddleCenter, 0, -345, 900, 30);
        }

        internal static void Abrir(int cual) { try { if (lienzo == null || caja == null || idioma != SaikoComun.Textos.EnEspanol) { idioma = SaikoComun.Textos.EnEspanol; Construir(); } lienzo.SetActive(true); elegida = cual; abiertoDesde = Time.realtimeSinceStartup; Pintar(); } catch (Exception e) { Fallo(e); } }
        internal static void Cerrar() { try { if (lienzo != null) lienzo.SetActive(false); } catch { lienzo = null; } }
        internal static void Elegir(int i) => elegida = i;
        static float proximoFallo;
        static void Fallo(Exception e) { if (Time.realtimeSinceStartup > proximoFallo) { proximoFallo = Time.realtimeSinceStartup + 2; MelonLogger.Warning("Inventario: se rehace la caja: " + e.Message); } try { if (lienzo != null) UnityEngine.Object.Destroy(lienzo); } catch { } lienzo = null; caja = null; }

        internal static Action<Camera> Actualizar()
        {
            try
            {
                if (lienzo == null || caja == null) { Construir(); lienzo.SetActive(true); }
                float ab = Mathf.Clamp01((Time.realtimeSinceStartup - abiertoDesde) / 0.16f); ab = 1 - (1 - ab) * (1 - ab); caja.localScale = Vector3.one * (0.9f + 0.1f * ab);
                var p = SaikoComun.Lienzo.Raton(); bool clic = Input.GetMouseButtonDown(0), der = Input.GetMouseButtonDown(1); Action<Camera> hacer = null;
                if (clic || der)
                {
                    for (int i = 0; i < Fijas; i++) if (casillas[i].R.Contains(p)) elegida = i;
                    Acomodar(); bool dio = false; foreach (var q in puestos) if (q.R.Contains(p)) { elegida = Fijas + q.Desde; dio = true; if (der) hacer = Tirar(q.Que); } if (!dio) for (int k = 0; k < 6; k++) if (Espacio(k).Contains(p)) elegida = Fijas + k;
                }
                Pintar();
                foreach (var b in botones)
                {
                    if (!b.Fondo.gameObject.activeSelf) continue; bool sobre = b.Activo && b.R.Contains(p); var t = !b.Activo ? bNo : sobre ? bSobre : bNormal; if (b.Fondo.texture != t) b.Fondo.texture = t;
                    b.Texto.color = b.Activo ? Color.white : new Color(0.7f, 0.6f, 0.58f); if (sobre && clic) hacer = b.Accion;
                }
                return hacer;
            }
            catch (Exception e) { Fallo(e); return null; }
        }

        static Action<Camera> Tirar(string que) => que == "bateria" ? Taser.TirarBateria : c => SaikoComun.Bolsa.Buscar(que)?.Tirar();
        static void Pon(Text t, string s) { if (t.text != s) t.text = s; }
        static void Pintar()
        {
            string llaves = Taser.LlavesDelJuego(out int nll); var lista = new List<(string, Action<Camera>, bool)>(); string tit, det; var crema = new Color(0.98f, 0.92f, 0.82f); Acomodar();
            for (int i = 0; i < Fijas; i++)
            {
                var c = casillas[i]; bool hay = i == 0 ? nll > 0 : Taser.Tiene; Pon(c.Texto, i == 0 && hay ? llaves : D(i == 0 ? "VACÍO" : !hay ? "NO LA TIENES" : Taser.cargaTaser > 0 ? "CARGADA" : "SIN CARGA")); Pon(c.Tecla, Taser.Nombre(i == 0 ? Taser.TeclaEspacio1.Value : Taser.TeclaEspacio2.Value));
                c.Icono.color = hay ? Color.white : new Color(0.25f, 0.2f, 0.2f, 0.35f); c.Texto.color = i == 1 && hay ? (Taser.cargaTaser > 0 ? new Color(0.5f, 1f, 0.55f) : new Color(1f, 0.5f, 0.42f)) : hay ? crema : new Color(0.62f, 0.52f, 0.46f); c.Marca.enabled = i == elegida;
            }
            // espacios generales: los libres no muestran nada
            foreach (var g in generales) { g.Icono.enabled = false; g.Marca.enabled = false; Pon(g.Texto, ""); Pon(g.Tecla, ""); g.Marca.rectTransform.anchoredPosition = g.R.center; g.Marca.rectTransform.sizeDelta = new Vector2(188, 240); g.Marca.texture = mB; } foreach (var u in unidos) u.enabled = false;
            Puesto sel = null; int nu = 0;
            foreach (var q in puestos)
            {
                var g = generales[q.Desde]; var m = q.R.center; bool doble = q.Que == "botiquin"; if (Fijas + q.Desde == elegida || (doble && elegida == Fijas + q.Desde + (q.Parado ? 3 : 1))) { sel = q; elegida = Fijas + q.Desde; }
                if (doble) { var u = unidos[nu++]; u.enabled = true; u.texture = q.Parado ? tV : tH; u.rectTransform.anchoredPosition = m; u.rectTransform.sizeDelta = new Vector2(q.R.width + 4, q.R.height + 4); g.Marca.texture = q.Parado ? mV : mH; }
                g.Marca.rectTransform.anchoredPosition = m; g.Marca.rectTransform.sizeDelta = new Vector2(q.R.width + 40, q.R.height + 40); g.Icono.enabled = true; g.Icono.texture = doble ? iC : q.Que == "venda" ? iV : q.Que == "bateria" ? iB : Dibujo(q.Que); float l = doble ? (q.Parado ? 136 : 166) : 116; g.Icono.rectTransform.sizeDelta = new Vector2(l, l); g.Icono.rectTransform.anchoredPosition = m + new Vector2(0, 14);
                g.Texto.rectTransform.anchoredPosition = m + new Vector2(0, 6); g.Texto.rectTransform.sizeDelta = new Vector2(q.R.width - 8, q.R.height - 12); g.Texto.color = crema; Pon(g.Texto, D(doble ? "BOTIQUÍN" : q.Que == "venda" ? "VENDA" : q.Que == "bateria" ? "BATERÍA" : SaikoComun.Bolsa.Buscar(q.Que).Nombre)); g.Tecla.rectTransform.anchoredPosition = m + new Vector2(8, -8); g.Tecla.rectTransform.sizeDelta = new Vector2(q.R.width - 12, q.R.height - 6); var o = SaikoComun.Bolsa.Buscar(q.Que); Pon(g.Tecla, o != null && o.Tecla() != KeyCode.None ? Taser.Nombre(o.Tecla()) : "");
            }
            if (elegida >= Fijas) generales[elegida - Fijas].Marca.enabled = true;
            if (elegida == 0) { tit = nll > 0 ? (nll > 1 ? "LLAVES" : "LLAVE") : "SIN LLAVE"; det = nll > 0 ? "Abre la sala que dice su nombre. Se usa sola al abrir la puerta." : "Busca las llaves repartidas por el colegio."; lista.Add((Taser.espacio == 1 ? "EN LA MANO" : "EQUIPAR", c => Taser.Elegir(c, 1), Taser.espacio != 1)); }
            else if (elegida == 1)
            {
                tit = "TASER"; det = Taser.Tiene ? T($"Deja a Saiko en el suelo {Taser.Segundos.Value:0} segundos.\n\nDispara con ", $"Knocks Saiko down for {Taser.Segundos.Value:0} seconds.\n\nShoot with ") + Taser.Nombre(Taser.TeclaDisparar.Value).TrimEnd((char)46) + "." : (SaikoComun.Botin.TaserEnCaja != null && SaikoComun.Botin.TaserEnCaja() ? "Está en la caja fuerte negra de la oficina.\n\nEl código está pintado en tres paredes del colegio." : "Hay una sola en todo el colegio. Encuéntrala.");
                if (Taser.Tiene) { lista.Add((Taser.espacio == 2 ? "GUARDAR" : "EQUIPAR", c => Taser.Elegir(c, Taser.espacio == 2 ? 1 : 2), true)); lista.Add((Taser.cargaTaser > 0 ? "YA CARGADA" : Taser.baterias > 0 ? "RECARGAR" : "SIN BATERÍAS", Taser.Recargar, Taser.cargaTaser == 0 && Taser.baterias > 0)); }
            }
            else if (sel == null) { tit = "ESPACIO LIBRE"; det = "Aquí cabe una batería o una venda.\n\nUn botiquín ocupa 2 espacios."; }
            else if (sel.Que == "bateria") { tit = "BATERÍA"; det = "Una carga para la taser.\n\nOcupa 1 espacio."; if (Taser.Tiene) lista.Add((Taser.cargaTaser > 0 ? "TASER CARGADA" : "CARGAR TASER", Taser.Recargar, Taser.cargaTaser == 0)); lista.Add(("TIRAR", Taser.TirarBateria, true)); }
            else { var o = SaikoComun.Bolsa.Buscar(sel.Que); string no = o.NoSePuede(); tit = o.Nombre; det = (o.Detalle != null ? o.Detalle() : D(o.Descripcion)) + T($"\n\nOcupa {o.Ocupa} espacio{(o.Ocupa > 1 ? "s" : "")}.", $"\n\nTakes {o.Ocupa} slot{(o.Ocupa > 1 ? "s" : "")}."); lista.Add((no ?? o.Boton, c => { Taser.AbrirCerrar(false); o.Usar(); }, no == null)); lista.Add(("TIRAR", Tirar(sel.Que), true)); }
            Pon(espacios, T("ESPACIOS  ", "SLOTS  ") + $"{Mathf.Min(6, SaikoComun.Bolsa.Usados())} / 6");
            tit = D(tit); det = D(det); if (titulo.text != tit) titulo.text = tit; if (detalle.text != det) detalle.text = det;
            for (int i = 0; i < 2; i++)
            {
                var b = botones[i]; bool hay = i < lista.Count; if (b.Fondo.gameObject.activeSelf != hay) b.Fondo.gameObject.SetActive(hay); if (!hay) continue;
                float x = lista.Count == 1 ? 0 : i == 0 ? -140 : 140; b.R = new Rect(x - 125, -225 - 29, 250, 58); b.Fondo.rectTransform.anchoredPosition = new Vector2(x, -225); b.Texto.text = D(lista[i].Item1); b.Accion = lista[i].Item2; b.Activo = lista[i].Item3;
            }
        }
    }
}
