// Pestaña JUGABILIDAD: ratón invertido, punto de la mira, vida y stamina, autoguardado y contador de FPS.
using System;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace SaikoNewMenu
{
    internal static class Jugabilidad
    {
        internal static MelonPreferences_Entry<bool> Invertir, VerFps;
        internal static MelonPreferences_Entry<int> Mira, Vida, Stamina, Autoguardado;   // autoguardado en segundos (0 = apagado)
        internal static readonly int[] Tiempos = { 0, 120, 300, 600 };

        internal static void Iniciar(MelonPreferences_Category cat)
        {
            Invertir = cat.CreateEntry("InvertirRaton", false); VerFps = cat.CreateEntry("ContadorFPS", false);
            Mira = cat.CreateEntry("PuntoMira", 0); Vida = cat.CreateEntry("MostrarVida", 0); Stamina = cat.CreateEntry("MostrarStamina", 0);
            Autoguardado = cat.CreateEntry("AutoguardadoSegundos", 0);
            if (Array.IndexOf(Tiempos, Autoguardado.Value) < 0 && System.IO.Directory.GetFiles(MelonLoader.Utils.MelonEnvironment.ModsDirectory, "SaikoMods_prueba*.txt").Length == 0) Autoguardado.Value = 0;   // un valor que no está en la lista se ve como APAGADO: que lo sea
        }
        internal static void Restaurar()
        {
            Invertir.Value = false; VerFps.Value = false; Mira.Value = 0; Vida.Value = 0; Stamina.Value = 0; Autoguardado.Value = 0;
            PlayerPrefs.SetFloat("mouseSensitive", 2f); PlayerPrefs.Save(); if (Pausa.Sensibilidad != null) Pausa.Sensibilidad.value = 2f;
        }

        static HFPS_GameManager gestor; static InteractManager interaccion; static MouseLook raton; static CanvasGroup gVida, gStamina;
        static float buscar, vidaAntes, staminaAntes, vidaHasta, staminaHasta, alfaVida = 1f, alfaStamina = 1f;
        static float jugado, avisoHasta;
        internal static void NuevaEscena() { gestor = null; interaccion = null; raton = null; gVida = gStamina = null; jugado = 0; buscar = 0; avisoHasta = 0; }

        static CanvasGroup Grupo(GameObject g) { var c = g.GetComponent<CanvasGroup>(); return c != null ? c : g.AddComponent<CanvasGroup>(); }

        internal static void CadaCuadro(PlayerController j)
        {
            MedirFps();
            if (j == null || !j.gameObject.activeInHierarchy) return;
            float ahora = Time.realtimeSinceStartup;
            if (gestor == null || raton == null || interaccion == null)
            {
                if (ahora < buscar) return; buscar = ahora + 1f;
                gestor = UnityEngine.Object.FindObjectOfType<HFPS_GameManager>(); raton = UnityEngine.Object.FindObjectOfType<MouseLook>(); interaccion = UnityEngine.Object.FindObjectOfType<InteractManager>();
                if (gestor == null) return;
                if (gestor.HealthText != null) gVida = Grupo(gestor.HealthText.transform.parent.gameObject);
                if (gestor.staminaBar != null) gStamina = Grupo(gestor.staminaBar);
            }
            if (raton != null && raton.isInvertMouseY != Invertir.Value) raton.isInvertMouseY = Invertir.Value;

            // mira: con OCULTA sigue apareciendo el ícono cuando hay algo que se puede usar
            if (gestor.Crosshair != null)
            {
                bool usable = interaccion != null && gestor.Crosshair.sprite != interaccion.defaultCrosshair;
                float e = Mira.Value == 1 ? 0.6f : Mira.Value == 2 ? 1.7f : Mira.Value == 3 ? (usable ? 1f : 0f) : 1f;
                var t = gestor.Crosshair.transform; if (!Mathf.Approximately(t.localScale.x, e)) t.localScale = new Vector3(e, e, 1);
            }

            var hm = gestor.healthManager; float vida = hm != null ? hm.Health : 100f, st = j.staminaMeter;
            if (Mathf.Abs(vida - vidaAntes) > 0.5f) { vidaAntes = vida; vidaHasta = ahora + 4f; }
            if (Mathf.Abs(st - staminaAntes) > 0.01f) { staminaAntes = st; staminaHasta = ahora + 2f; }
            Mostrar(gVida, ref alfaVida, Vida.Value, ahora < vidaHasta || vida <= 30f);   // con poca vida no se esconde
            Mostrar(gStamina, ref alfaStamina, Stamina.Value, ahora < staminaHasta);

            Guardar(j, hm);
        }
        static void Mostrar(CanvasGroup g, ref float alfa, int modo, bool cambio)
        {
            if (g == null) return;
            float meta = modo == 0 || (modo == 1 && cambio) ? 1f : 0f;
            alfa = Mathf.MoveTowards(alfa, meta, Time.unscaledDeltaTime * 3f); if (!Mathf.Approximately(g.alpha, alfa)) g.alpha = alfa;
        }

        // ---------- autoguardado: cuenta solo tiempo jugado y espera un momento seguro ----------
        static void Guardar(PlayerController j, HealthManager hm)
        {
            if (Autoguardado.Value <= 0 || SaikoComun.Guardado.GuardarAhora == null) { jugado = 0; return; }
            if (Time.timeScale <= 0f || SaikoComun.Guardado.Cargando) return;
            jugado += Time.deltaTime; if (jugado < Autoguardado.Value) return;
            jugado = Autoguardado.Value - 5f;   // si ahora no se puede, se intenta en 5 s más
            try
            {
                if (!Seguro(j, hm)) return;
                SaikoComun.Guardado.GuardarAhora(); jugado = 0; avisoHasta = Time.realtimeSinceStartup + 2.5f; MelonLogger.Msg("Autoguardado: listo");
            }
            catch (Exception e) { jugado = 0; MelonLogger.Warning("Autoguardado: " + e.Message); }
        }
        // no guardar a punto de morir: al cargar se quedaría atrapado muriendo
        static bool Seguro(PlayerController j, HealthManager hm)
        {
            if (hm != null && (hm.isDead || hm.Health <= 0)) return false;
            if (j.isStunned || j.isDragged || j.beingHoldDown || j.beingRide || j.boundedInChair || j.isInLocker) return false;
            foreach (var ia in UnityEngine.Object.FindObjectsOfType<YandereAI>())
            {
                if (Vector3.Distance(ia.transform.position, j.transform.position) < 7f) return false;
                switch (ia.currentState)
                {
                    case AIState.Chasing: case AIState.FoundYou: case AIState.Attacking: case AIState.RoomChase: case AIState.Kill: case AIState.KillFromFront:
                    case AIState.Harrass: case AIState.PushPlayerDown: case AIState.ScarePlayer: case AIState.Ambushing: return false;
                }
            }
            return true;
        }

        // ---------- FPS y aviso ----------
        static int cuadros; static float desde; static int fpsActual;
        static void MedirFps()
        {
            cuadros++; float a = Time.realtimeSinceStartup; if (a - desde < 0.5f) return;
            fpsActual = Mathf.RoundToInt(cuadros / (a - desde)); cuadros = 0; desde = a;
        }
        static GUIStyle estilo;
        internal static void Dibujar()
        {
            bool aviso = Time.realtimeSinceStartup < avisoHasta; if (!VerFps.Value && !aviso) return;
            if (estilo == null) { estilo = new GUIStyle(); estilo.fontStyle = FontStyle.Bold; }
            estilo.fontSize = Mathf.Max(12, Screen.height / 50); float w = Screen.width, h = estilo.fontSize * 1.5f;
            if (VerFps.Value && !SaikoComun.Cine.Activo) Letra(new Rect(0, h * 0.4f, w - h * 0.6f, h), fpsActual + " FPS", TextAnchor.UpperRight, new Color(0.9f, 0.2f, 0.2f));
            if (aviso) Letra(new Rect(0, Screen.height - h * 1.6f, w - h * 0.6f, h), SaikoComun.Textos.De("PARTIDA GUARDADA"), TextAnchor.UpperRight, new Color(0.85f, 0.85f, 0.85f));
        }
        static void Letra(Rect r, string s, TextAnchor a, Color c)
        {
            estilo.alignment = a; estilo.normal.textColor = Color.black; GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), s, estilo);
            estilo.normal.textColor = c; GUI.Label(r, s, estilo);
        }
    }
}
