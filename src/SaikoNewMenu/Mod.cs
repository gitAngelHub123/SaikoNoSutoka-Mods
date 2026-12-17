// Saiko no sutoka - New Menu: menú principal rehecho, Ajustes completos (Gráficos, Audio, Controles, Jugabilidad),
// pantalla Mods con las opciones de los demás mods instalados, salto de la pantalla de idioma y Guardar en la pausa.
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SaikoNewMenu.Mod), "Saiko New Menu", "1.0.0", "Angel")]
[assembly: MelonGame("Habupain", "Saiko no sutoka")]

namespace SaikoNewMenu
{
    public class Mod : MelonMod
    {
        internal static MelonPreferences_Entry<bool> SaltarIdioma;
        Il2Cpp.PlayerController jugador; float proxima;

        public override void OnInitializeMelon()
        {
            var cat = MelonPreferences.CreateCategory("SaikoNewMenu");
            SaltarIdioma = cat.CreateEntry("SaltarIdioma", true, "Saltar la pantalla de idioma al abrir el juego");
            Menu.Iniciar(cat); Sonido.Iniciar(cat); Escala.Iniciar(cat); Jugabilidad.Iniciar(cat);
            Ajustes.Iniciar(); Controles.Iniciar(); Ajustes.AplicarTodo();
        }
        public override void OnSceneWasInitialized(int i, string n) => Ajustes.AplicarEfectos();
        public override void OnSceneWasLoaded(int i, string n) { jugador = null; idiomaRevisado = false; Menu.NuevaEscena(); Pausa.NuevaEscena(); Sonido.NuevaEscena(); Jugabilidad.NuevaEscena(); Vidrios.NuevaEscena(); }
        public override void OnGUI() => Jugabilidad.Dibujar();


        // Saltar la pantalla de idioma al abrir el juego si ya hay un idioma guardado (PlayerPrefs "Language").
        bool idiomaRevisado;
        void SaltarPantallaIdioma()
        {
            if (idiomaRevisado) return;
            var menu = Object.FindObjectOfType<Il2Cpp.MainMenuManager>(); if (menu == null) return;
            idiomaRevisado = true;
            Transform canvas = null;
            foreach (var c in Object.FindObjectsOfType<Canvas>()) if (c.transform.Find("ChooseLanguage") != null) { canvas = c.transform; break; }
            if (canvas == null) { LoggerInstance.Msg("Idioma: no encontré ChooseLanguage"); return; }
            var elegir = canvas.Find("ChooseLanguage").gameObject; var panel = canvas.Find("Panel");
            foreach (var bb in elegir.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                string m = ""; for (int i = 0; i < bb.onClick.GetPersistentEventCount(); i++) m += bb.onClick.GetPersistentTarget(i)?.name + "." + bb.onClick.GetPersistentMethodName(i) + "; ";
                var tx = bb.GetComponentInChildren<UnityEngine.UI.Text>(true);
                LoggerInstance.Msg($"  IDIOMA {bb.name} '{(tx != null ? tx.text : "")}' -> {m}");
            }
            bool guardado = PlayerPrefs.HasKey("Language");
            LoggerInstance.Msg($"Idioma: pantalla activa={elegir.activeSelf}, idioma guardado={guardado} ({(guardado ? PlayerPrefs.GetInt("Language") : -1)})");
            if (!SaltarIdioma.Value || !guardado || !elegir.activeSelf) return;
            // apretar el botón del idioma guardado: así el juego traduce los textos y pasa al menú
            // (botón "Exit (n)" con n = índice + 1, según el registro: Exit (6) = Español = 5)
            Menu.GuardarIngles(canvas);   // antes de traducir: los textos del juego todavía están en inglés
            int idx = PlayerPrefs.GetInt("Language");
            var bt = elegir.transform.Find($"Exit ({idx + 1})");
            var boton = bt != null ? bt.GetComponent<UnityEngine.UI.Button>() : null;
            if (boton != null) { boton.onClick.Invoke(); LoggerInstance.Msg($"Idioma: aplicado el idioma guardado ({idx}) con su botón; directo al menú"); }
            else { elegir.SetActive(false); if (panel != null) panel.gameObject.SetActive(true); LoggerInstance.Msg("Idioma: botón no encontrado; pantalla ocultada"); }
        }

        public override void OnUpdate()
        {
            SaltarPantallaIdioma();
            Menu.Actualizar();
            Controles.Actualizar(); Controles.Aplicar();
            Sonido.Actualizar(); Escala.Actualizar(); Ajustes.CadaCuadro();
            if (jugador == null && Time.time >= proxima) { proxima = Time.time + 1f; jugador = Object.FindObjectOfType<Il2Cpp.PlayerController>(); }
            if (jugador != null) Pausa.Actualizar(jugador);
            Jugabilidad.CadaCuadro(jugador); Vidrios.CadaCuadro(jugador);
        }
    }
}
