// Menú de pausa: quita el control de sensibilidad (pasa a Ajustes > Otros) y agrega "GUARDAR PARTIDA" en su lugar.
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

namespace SaikoNewMenu
{
    internal static class Pausa
    {
        internal static Slider Sensibilidad;   // el control original del juego (oculto); se usa para aplicar el valor
        static Button guardar; static float proxima; static bool registrado;

        internal static void NuevaEscena() { Sensibilidad = null; guardar = null; registrado = false; }

        internal static void Actualizar(Il2Cpp.PlayerController j)
        {
            if (Time.realtimeSinceStartup < proxima) return;
            proxima = Time.realtimeSinceStartup + 0.3f;
            if (j == null) return;
            if (Sensibilidad == null)
                foreach (var s in Resources.FindObjectsOfTypeAll<Slider>())
                {
                    if (!s.gameObject.scene.IsValid() || s.transform.parent == null) continue;
                    foreach (var t in s.transform.parent.GetComponentsInChildren<Text>(true))
                    {
                        var tx = t.text.ToLower();
                        if (tx.Contains("sensib") || tx.Contains("sensitiv") || tx.Contains("чувств") || tx.Contains("感度") || tx.Contains("灵敏"))
                        { Sensibilidad = s; Ocultar(s, t); break; }
                    }
                    if (Sensibilidad != null) break;
                }
            if (guardar == null && SaikoComun.Guardado.GuardarAhora != null) CrearBoton();
            if (!registrado && Sensibilidad == null) { registrado = true; Registrar(); }
        }

        static void Ocultar(Slider s, Text etiqueta)
        {
            s.gameObject.transform.localScale = Vector3.zero;          // sigue existiendo (el juego lo usa), pero no se ve
            etiqueta.gameObject.transform.localScale = Vector3.zero;
            MelonLogger.Msg("Pausa: sensibilidad quitada del menú de pausa");
        }

        static void CrearBoton()
        {
            Transform panel = null;
            foreach (var b0 in Resources.FindObjectsOfTypeAll<Button>())
                if (b0.gameObject.scene.IsValid() && b0.name == "BTN_Resume" && b0.transform.parent != null && b0.transform.parent.name == "PausePanel") { panel = b0.transform.parent; break; }
            if (panel == null && Sensibilidad != null) panel = Sensibilidad.transform.parent;
            if (panel == null) return;   // todavía no existe el menú de pausa en esta escena
            Button modelo = null; float yMin = float.MaxValue;
            foreach (var b in panel.GetComponentsInChildren<Button>(true))
            {
                var rt = b.GetComponent<RectTransform>();
                if (b.name.StartsWith("SaikoMods") || !b.gameObject.activeSelf || rt.anchoredPosition.y >= yMin) continue;
                yMin = rt.anchoredPosition.y; modelo = b;   // el botón más bajo (Menú Principal)
            }
            if (modelo == null) { MelonLogger.Warning("Pausa: no encontré los botones del menú de pausa"); return; }
            var go = Object.Instantiate(modelo.gameObject, modelo.transform.parent);
            go.name = "SaikoMods_Guardar";
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) { var n = mb.GetIl2CppType().Name; if (n != "Text" && n != "Image" && n != "Button" && n != "Outline" && n != "Shadow") Object.Destroy(mb); }
            foreach (var t in go.GetComponentsInChildren<Text>(true)) t.text = SaikoComun.Textos.De("Guardar Partida");
            var rtM = modelo.GetComponent<RectTransform>(); var rtG = go.GetComponent<RectTransform>();
            // quitar "Reintentar" y poner "Guardar Partida" en su lugar: Reanudar, Guardar Partida, Menú Principal
            var reintentar = panel.Find("BTN_Retry (1)") ?? panel.Find("BTN_Retry");
            var reanudar = panel.Find("BTN_Resume");
            if (reintentar != null && reanudar != null)
            {
                // orden: Reanudar, Opciones, Guardar Partida, Menú Principal
                reintentar.gameObject.SetActive(false);
                var p0 = reanudar.GetComponent<RectTransform>().anchoredPosition; var p1 = reintentar.GetComponent<RectTransform>().anchoredPosition; var d = p1 - p0;
                var opc = Object.Instantiate(go, go.transform.parent); opc.name = "SaikoMods_Opciones";
                foreach (var t in opc.GetComponentsInChildren<Text>(true)) t.text = SaikoComun.Textos.De("Opciones");
                var bo = opc.GetComponent<Button>(); bo.onClick = new Button.ButtonClickedEvent();
                var fuente = opc.GetComponentInChildren<Text>(true).font; var canvasPausa = panel.root;
                bo.onClick.AddListener((System.Action)(() => Ajustes.Abrir(canvasPausa, panel, fuente, false, true)));
                opc.GetComponent<RectTransform>().anchoredPosition = p1;
                rtG.anchoredPosition = p1 + d;
                rtM.anchoredPosition = p1 + d * 2;
                MelonLogger.Msg("Pausa: Reintentar quitado; Opciones y Guardar Partida agregados");
            }
            if (reintentar == null) rtG.anchoredPosition = new Vector2(rtM.anchoredPosition.x, rtM.anchoredPosition.y - (rtM.sizeDelta.y * 1.45f));
            guardar = go.GetComponent<Button>(); guardar.onClick = new Button.ButtonClickedEvent();
            guardar.onClick.AddListener((System.Action)(() =>
            {
                SaikoComun.Guardado.GuardarAhora?.Invoke();
                foreach (var t in go.GetComponentsInChildren<Text>(true)) t.text = SaikoComun.Textos.De("¡Guardado!");
                MelonCoroutines.Start(VolverTexto(go));
            }));
            MelonLogger.Msg("Pausa: botón Guardar Partida agregado");
        }
        static System.Collections.IEnumerator VolverTexto(GameObject go)
        {
            float fin = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < fin) yield return null;
            if (go != null) foreach (var t in go.GetComponentsInChildren<Text>(true)) t.text = SaikoComun.Textos.De("Guardar Partida");
        }

        static void Registrar()
        {
            foreach (var s in Resources.FindObjectsOfTypeAll<Slider>())
                if (s.gameObject.scene.IsValid()) { string r = s.name; var t = s.transform; while (t.parent != null) { t = t.parent; r = t.name + "/" + r; } MelonLogger.Msg("Pausa: slider " + r); }
        }
    }
}
