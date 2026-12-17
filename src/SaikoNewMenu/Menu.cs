// Menú principal rehecho: Jugar, Cargar partida, Historia, Ajustes, Idioma, Créditos y Salir,
// todos del mismo tamaño, con botones de sangre generada por código. Los botones originales conservan su función.
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

namespace SaikoNewMenu
{
    internal static class Menu
    {
        internal static MelonPreferences_Entry<bool> Activado;
        static bool hecho, desdeIdioma; static Transform canvasMenu, panelMenu; static float proximaRevision;
        // textos por idioma (índice = PlayerPrefs "Language")
        static readonly string[] Cargar = { "LOAD GAME", "读取游戏", "ЗАГРУЗИТЬ", "MUAT", "ロード", "CARGAR PARTIDA", "YÜKLE", "LADEN", "불러오기", "CARREGAR", "WCZYTAJ", "CARICA", "CHARGER" };
        static readonly string[] Idioma = { "LANGUAGE", "语言", "ЯЗЫК", "BAHASA", "言語", "IDIOMA", "DİL", "SPRACHE", "언어", "IDIOMA", "JĘZYK", "LINGUA", "LANGUE" };

        internal static void Iniciar(MelonPreferences_Category cat) => Activado = cat.CreateEntry("MenuNuevo", true, "Menú principal rehecho");
        internal static void NuevaEscena() => hecho = false;

        internal static void Actualizar()
        {
            if (!Activado.Value) return;
            if (hecho) { RevisarVuelta(); Mayusculas(); return; }
            Transform canvas = null;
            foreach (var c in Object.FindObjectsOfType<Canvas>()) if (c.transform.Find("Panel/Start") != null) { canvas = c.transform; break; }
            if (canvas == null || !canvas.Find("Panel").gameObject.activeInHierarchy) return;
            hecho = true;
            try { Rehacer(canvas); } catch (System.Exception e) { MelonLogger.Error("Menú: " + e); }
        }

        static void Rehacer(Transform canvas)
        {
            var panel = canvas.Find("Panel");
            var jugar = panel.Find("Start").GetComponent<RectTransform>();
            int idx = Mathf.Clamp(PlayerPrefs.GetInt("Language", 0), 0, Cargar.Length - 1);

            var cargar = Clonar(jugar, "SaikoMods_Cargar", Cargar[idx]);
            var bCargar = cargar.GetComponent<Button>();
            bCargar.interactable = SaikoComun.Guardado.HayPartida != null && SaikoComun.Guardado.HayPartida();
            var bJugar = jugar.GetComponent<Button>();
            bCargar.onClick.AddListener((System.Action)(() => { SaikoComun.Guardado.CargarPartida?.Invoke(); bJugar.onClick.Invoke(); MelonCoroutines.Start(ApretarPlay(canvas)); }));
            var idioma = Clonar(jugar, "SaikoMods_Idioma", Idioma[idx]);
            var elegir = canvas.Find("ChooseLanguage");
            idioma.GetComponent<Button>().onClick.AddListener((System.Action)(() => { if (elegir != null) { elegir.gameObject.SetActive(true); panel.gameObject.SetActive(false); } }));

            var ajustes = panel.Find("Settings");
            if (ajustes != null)
            {
                var bA = ajustes.GetComponent<Button>();
                for (int i = 0; i < bA.onClick.GetPersistentEventCount(); i++) bA.onClick.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
                var fuente = jugar.GetComponentInChildren<Text>(true).font;
                bA.onClick.AddListener((System.Action)(() => Ajustes.Abrir(canvas, panel, fuente)));
            }
            idioma.GetComponent<Button>().onClick.AddListener((System.Action)(() => desdeIdioma = true));
            // cada botón de idioma: después de la función del juego, volver al menú en el mismo cuadro
            if (elegir != null)
                foreach (var bl in elegir.GetComponentsInChildren<Button>(true))
                    if (bl.name.StartsWith("Exit (")) bl.onClick.AddListener((System.Action)(() => { if (desdeIdioma) { proximaRevision = 0; RevisarVuelta(true); } }));
            canvasMenu = canvas; panelMenu = panel;

            var mods = Clonar(jugar, "SaikoMods_Mods", "MODS");
            var fuenteM = jugar.GetComponentInChildren<Text>(true).font;
            mods.GetComponent<Button>().onClick.AddListener((System.Action)(() => Ajustes.Abrir(canvas, panel, fuenteM, true)));
            if (SaikoComun.Guardado.CargarPartida == null) cargar.gameObject.SetActive(false);   // sin Save Files, no aparece
            var orden = new List<RectTransform> { jugar, SaikoComun.Guardado.CargarPartida != null ? cargar : null, R(panel, "Ending"), R(panel, "Settings"), mods, idioma, R(panel, "Credits"), R(panel, "Exit") };
            // mismo ancla y tamaño que "Jugar"; columna con separación pareja
            float alto = jugar.sizeDelta.y * 0.47f, ancho = jugar.sizeDelta.x * 1.02f, sep = alto * 1.1f;   // 8 botones con margen abajo
            float y0 = jugar.anchoredPosition.y + alto * 0.75f;
            var spr = Sangre.Boton();
            orden.RemoveAll(x => x == null);
            for (int i = 0; i < orden.Count; i++)
            {
                var rt = orden[i];
                rt.anchorMin = jugar.anchorMin; rt.anchorMax = jugar.anchorMax; rt.pivot = jugar.pivot;
                rt.sizeDelta = new Vector2(ancho, alto);
                rt.anchoredPosition = new Vector2(jugar.anchoredPosition.x, y0 - i * sep);
                // la imagen original queda invisible (pero sigue recibiendo el clic) y encima va la sangre generada
                var img = rt.GetComponent<Image>();
                if (img != null) img.color = new Color(1, 1, 1, 0);
                var capa = rt.Find("SaikoMods_Sangre");
                RawImage raw;
                if (capa == null)
                {
                    var go = new GameObject("SaikoMods_Sangre"); go.transform.SetParent(rt, false); go.transform.SetAsFirstSibling();
                    raw = go.AddComponent<RawImage>(); raw.raycastTarget = false;
                    var grt = go.GetComponent<RectTransform>(); grt.anchorMin = Vector2.zero; grt.anchorMax = Vector2.one;
                    grt.offsetMin = new Vector2(0, -alto * 0.28f); grt.offsetMax = new Vector2(0, alto * 0.12f);   // espacio para las gotas que escurren
                }
                else raw = capa.GetComponent<RawImage>();
                raw.texture = spr; raw.color = Color.white;
                var b = rt.GetComponent<Button>();
                if (b != null)
                {
                    var cb = b.colors;
                    cb.normalColor = new Color(0.92f, 0.92f, 0.92f); cb.highlightedColor = new Color(1.25f, 1.05f, 1.05f); cb.pressedColor = new Color(0.6f, 0.5f, 0.5f);
                    cb.disabledColor = new Color(0.45f, 0.42f, 0.42f, 0.8f); cb.fadeDuration = 0.12f; b.colors = cb;
                    b.transition = Selectable.Transition.ColorTint; b.targetGraphic = raw;
                }
                foreach (var t in rt.GetComponentsInChildren<Text>(true))
                {
                    t.color = new Color(0.06f, 0.02f, 0.02f); t.alignment = TextAnchor.MiddleCenter;
                    t.resizeTextForBestFit = true; t.resizeTextMinSize = 10; t.resizeTextMaxSize = 34;   // mismo tamaño en todos
                    if (!t.gameObject.name.StartsWith("SaikoMods")) t.text = t.text.ToUpper();                  // todos en mayúsculas
                    var trt = t.rectTransform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(12, 8); trt.offsetMax = new Vector2(-12, -8);
                }
            }
            MelonLogger.Msg($"Menú: rehecho con {orden.Count} botones (idioma {idx})");
        }

        // tras elegir idioma desde el botón "Idioma": volver a mostrar el menú con los textos nuevos
        static void RevisarVuelta(bool forzar = false)
        {
            if (!desdeIdioma || canvasMenu == null) return;
            var elegir = canvasMenu.Find("ChooseLanguage");
            if (forzar) { if (elegir != null) MelonCoroutines.Start(CerrarIdiomaDespues(elegir)); }   // invisible ya; se cierra cuando el juego terminó de traducir
            else if (elegir != null && elegir.gameObject.activeSelf && elegir.localScale != Vector3.zero) return;
            desdeIdioma = false;
            panelMenu.gameObject.SetActive(true);
            int idx = Mathf.Clamp(PlayerPrefs.GetInt("Language", 0), 0, Cargar.Length - 1);
            var c = panelMenu.Find("SaikoMods_Cargar"); if (c != null) foreach (var t in c.GetComponentsInChildren<Text>(true)) t.text = Cargar[idx];
            var i = panelMenu.Find("SaikoMods_Idioma"); if (i != null) foreach (var t in i.GetComponentsInChildren<Text>(true)) t.text = Idioma[idx];
            if (idx == 0) RestaurarIngles();
            mayusculasHasta = Time.realtimeSinceStartup + 3f;
            MelonLogger.Msg($"Menú: idioma cambiado a {idx}, menú visible otra vez");
        }
        static float mayusculasHasta;
        // el juego tiene sus textos en inglés y al elegir inglés no los restaura: se guardan al arrancar
        static readonly System.Collections.Generic.Dictionary<int, string> ingles = new();
        internal static void GuardarIngles(Transform canvas)
        {
            ingles.Clear();
            var p = canvas.Find("Panel"); if (p == null) return;
            foreach (var t in p.GetComponentsInChildren<Text>(true)) ingles[t.GetInstanceID()] = t.text;
            MelonLogger.Msg($"Menú: {ingles.Count} textos originales en inglés guardados");
        }
        static void RestaurarIngles()
        {
            foreach (var t in panelMenu.GetComponentsInChildren<Text>(true)) if (ingles.TryGetValue(t.GetInstanceID(), out var x) && !t.transform.parent.name.StartsWith("SaikoMods")) t.text = x;
        }
        static System.Collections.IEnumerator CerrarIdiomaDespues(Transform elegir)
        {
            var escala = elegir.localScale; elegir.localScale = Vector3.zero;
            float fin = Time.realtimeSinceStartup + 0.6f; while (Time.realtimeSinceStartup < fin) yield return null;
            if (elegir != null) { elegir.gameObject.SetActive(false); elegir.localScale = escala; }
        }
        // solo pasa a mayúsculas lo que el juego haya puesto (nunca reescribe con un texto viejo)
        static void Mayusculas()
        {
            if (panelMenu == null || Time.realtimeSinceStartup > mayusculasHasta) return;
            foreach (var t in panelMenu.GetComponentsInChildren<Text>(true)) { var u = t.text.ToUpper(); if (u != t.text) t.text = u; }
        }

        // al cargar: elegir la dificultad con el botón PLAY (la última elegida) sin que el jugador tenga que hacerlo
        static System.Collections.IEnumerator ApretarPlay(Transform canvas)
        {
            float fin = Time.realtimeSinceStartup + 0.6f; while (Time.realtimeSinceStartup < fin) yield return null;
            var p = canvas.Find("ChooseDifficulty/Practice (1)");
            if (p != null && p.gameObject.activeInHierarchy) p.GetComponent<Button>().onClick.Invoke();
        }

        static RectTransform R(Transform p, string n) { var t = p.Find(n); return t != null ? t.GetComponent<RectTransform>() : null; }

        static RectTransform Clonar(RectTransform origen, string nombre, string texto)
        {
            var go = Object.Instantiate(origen.gameObject, origen.parent);
            go.name = nombre;
            var b = go.GetComponent<Button>(); b.onClick = new Button.ButtonClickedEvent();
            // quitar scripts del juego en el clon (traducciones automáticas, etc.) que pisarían el texto
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                var n = mb.GetIl2CppType().Name;
                if (n != "Text" && n != "Image" && n != "Button" && n != "Outline" && n != "Shadow") Object.Destroy(mb);
            }
            foreach (var t in go.GetComponentsInChildren<Text>(true)) t.text = texto;
            return go.GetComponent<RectTransform>();
        }
    }
}
