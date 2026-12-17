// Saiko no sutoka - Skip Intro: salta la pantalla de controles y la intro al empezar una partida nueva,
// y en su lugar muestra una ventana de ayuda pequeña (F1 para volver a verla).
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SaikoSkipIntro.Mod), "Saiko Skip Intro", "1.0.0", "Angel")]
[assembly: MelonGame("Habupain", "Saiko no sutoka")]

namespace SaikoSkipIntro
{
    public class Mod : MelonMod
    {
        MelonPreferences_Entry<bool> saltar;
        Il2Cpp.PlayerController jugador; float proxima, vistaDesde = -1f, proximoIntento; int intentos;
        public override void OnInitializeMelon()
        {
            var c = MelonPreferences.CreateCategory("SaikoSkipIntro");
            saltar = c.CreateEntry("SaltarIntro", true, "Saltar intro al empezar partida nueva");
            Ayuda.Iniciar(c);
            SaikoComun.Registro.SiNo("Skip Intro", "Saltar intro", saltar);
            SaikoComun.Registro.SiNo("Skip Intro", "Ayuda al empezar la partida", Ayuda.AlEmpezar);
            SaikoComun.Registro.Tecla("Skip Intro", "Mostrar ayuda", Ayuda.Tecla);
        }
        public override void OnSceneWasLoaded(int i, string n) { inicioPartida = -1f; terminoInicio = false; escondidos.Clear(); jugador = null; vistaDesde = -1f; intentos = 0; ayudaPedida = false; panelControles = null; Ayuda.NuevaEscena(); }
        public override void OnUpdate()
        {
            Saltar();
            if (jugador == null && Time.time >= proxima) { proxima = Time.time + 1f; jugador = Object.FindObjectOfType<Il2Cpp.PlayerController>(); }
            if (jugador != null) { try { Ayuda.Actualizar(jugador); } catch (System.Exception e) { LoggerInstance.Error("Ayuda.Actualizar: " + e); } }
            if (Ayuda.Abierta) Ayuda.Teclado();
        }
        float inicioPartida = -1f; bool terminoInicio; readonly System.Collections.Generic.List<Renderer> escondidos = new();
        void EsconderAparicion()
        {
            if (terminoInicio) return;
            bool listo = jugador != null && jugador.gameObject.activeInHierarchy;   // se esconde desde antes: el juego la muestra apenas carga
            // se cuenta en tiempo de juego y desde que se cierra la ayuda: con la ayuda abierta el juego está congelado
            // y antes los 6 s se gastaban ahí, así que Saiko se veía al cerrarla
            if (inicioPartida < 0 || !listo || ((Ayuda.Abierta || Ayuda.PorAbrir || vistaDesde >= 0))) inicioPartida = Time.time;
            if (Time.time - inicioPartida < 6f)
            {
                foreach (var y in Object.FindObjectsOfType<Il2Cpp.YandereController>())
                    foreach (var r in y.GetComponentsInChildren<Renderer>(false))
                        if (r.enabled) { r.enabled = false; escondidos.Add(r); }
            }
            else if (!terminoInicio)
            {
                terminoInicio = true;
                foreach (var r in escondidos) if (r != null) r.enabled = true;
                escondidos.Clear(); LoggerInstance.Msg("Saltar intro: Saiko visible otra vez (terminó su aparición del inicio)");
            }
        }

        // después de Update: el juego puede volver a encenderla en el mismo cuadro
        public override void OnLateUpdate() { if (saltar.Value) EsconderAparicion(); }
        public override void OnGUI() { if (Ayuda.Abierta || (jugador != null && jugador.gameObject.activeInHierarchy)) Ayuda.Dibujar(); }

        // pantalla CONTROLES del juego: se mantiene escondida en cada cuadro, se muestra la ayuda nueva
        // y al cerrarla se aprieta el botón INICIAR real (Tutorial.StartGame) hasta que la partida empiece.
        Transform panelControles; bool ayudaAbierta, ayudaPedida; float proximoRegistro;
        void Saltar()
        {
            if (!saltar.Value) return;
            var t = Object.FindObjectOfType<Il2Cpp.Tutorial>();
            if (t == null) { vistaDesde = -1f; return; }   // el juego apagó la pantalla de controles: partida empezada
            UnityEngine.UI.Button iniciar = null;
            // hay un botón StartGame por cada modo: usar el que está ACTIVO
            foreach (var b in t.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                bool esIniciar = false;
                for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++) if (b.onClick.GetPersistentMethodName(i) == "StartGame") esIniciar = true;
                if (esIniciar && b.gameObject.activeInHierarchy) { iniciar = b; break; }
                if (esIniciar && iniciar == null) iniciar = b;
            }
            bool visible = iniciar != null && iniciar.gameObject.activeInHierarchy;
            float ahora = Time.realtimeSinceStartup;
            if (ahora >= proximoRegistro) { proximoRegistro = ahora + 2f; LoggerInstance.Msg($"Saltar intro: iniciar={(iniciar != null ? iniciar.name : "null")} visible={visible} ayuda={Ayuda.Abierta} intentos={intentos}"); }
            if (!visible) { if (vistaDesde >= 0) { LoggerInstance.Msg("Saltar intro: la pantalla de controles se cerró (partida empezada)"); vistaDesde = -1f; intentos = 0; ayudaPedida = false; } return; }

            // esconder la pantalla completa en cada cuadro (el juego puede volver a mostrarla)
            if (panelControles == null)
            {
                panelControles = iniciar.transform.parent;
                for (int n = 0; n < 6 && panelControles.parent != null && panelControles.parent.name != "UI" && panelControles.parent.GetComponent<Canvas>() == null; n++) panelControles = panelControles.parent;
                LoggerInstance.Msg("Saltar intro: escondo " + panelControles.name);
            }
            if (panelControles.localScale != Vector3.zero) panelControles.localScale = Vector3.zero;

            if (vistaDesde < 0)
            {
                vistaDesde = ahora; proximoIntento = ahora + 1.5f;
                Ayuda.TomarSangreDelJuego(iniciar);   // la pincelada de sangre de los botones del juego, para el fondo de la ayuda
                return;
            }
            if (Ayuda.Abierta || ahora < proximoIntento || intentos >= 8) return;
            intentos++; proximoIntento = ahora + 1.5f;
            if (Time.timeScale == 0f) Time.timeScale = 1f;
            LoggerInstance.Msg($"Saltar intro: aprieto INICIAR, intento {intentos}");
            iniciar.onClick.Invoke();
        }

    }
}
