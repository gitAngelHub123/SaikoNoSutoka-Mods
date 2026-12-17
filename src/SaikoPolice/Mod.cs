// Saiko no sutoka - Police Ending: hay un celular sin batería y una misión para poder usarlo (Mision.cs). Si llamas a la policía
// desde la azotea, Saiko queda violenta, al minuto oye la sirena a lo lejos, y hay que sobrevivir dos minutos hasta que lleguen. Final: se la llevan presa.
using System;
using System.Collections.Generic;
using System.Linq;
using MelonLoader;
using UnityEngine;
using SaikoComun;

[assembly: MelonInfo(typeof(SaikoPolice.Mod), "Saiko Police Ending", "1.0.0", "Angel")]
[assembly: MelonGame("Habupain", "Saiko no sutoka")]

namespace SaikoPolice
{
    [HarmonyLib.HarmonyPatch(typeof(Il2Cpp.MouseLook), "Update")]
    static class ParcheCamara { static bool Prefix() => !Cine.Activo; }

    public class Mod : MelonMod
    {
        Il2Cpp.PlayerController j; float proxima;
        public override void OnInitializeMelon()
        {
            var c = MelonPreferences.CreateCategory("SaikoPolice"); Policia.Iniciar(c); Guardado.Registrar("policia", () => Policia.Estado(), d => Policia.Restaurar(d));
            Registro.SiNo("Police Ending", "Final del celular y la policía", Policia.Activado); Registro.Tecla("Police Ending", "Llamar a la policía", Policia.TeclaLlamar);
        }
        public override void OnSceneWasLoaded(int i, string n) { j = null; Policia.Fallo = false; Policia.NuevaEscena(); if (Cine.De == "SaikoPolice") Cine.NuevaEscena(); }
        public override void OnUpdate()
        {
            if (Cine.Activo) { if (Cine.De == "SaikoPolice") Cine.Actualizar(); return; }
            if (j == null && Time.time >= proxima) { proxima = Time.time + 1f; j = UnityEngine.Object.FindObjectOfType<Il2Cpp.PlayerController>(); }
            if (j != null && j.gameObject.activeInHierarchy && Policia.Activado.Value && !Policia.Fallo) try { Policia.Actualizar(j); } catch (Exception e) { LoggerInstance.Error("Policía: " + e); Policia.Fallo = true; }
        }
        public override void OnLateUpdate() { if (Cine.Activo && Cine.De == "SaikoPolice") Cine.Tarde(); else Policia.EnMano(); }
        public override void OnGUI() { if (j != null && j.gameObject.activeInHierarchy) Aviso.Dibujar(); }
    }

    internal static class Policia
    {
        const string M = "SaikoPolice"; internal static MelonPreferences_Entry<bool> Activado; internal static MelonPreferences_Entry<KeyCode> TeclaLlamar; const float Espera = 120f, Escucha = 60f, Luces = 20f;   // segundos hasta que llegan; cuándo se oye la sirena (y Saiko entiende); cuánto antes empiezan las luces
        enum Fase { Buscar, Llamando, Aguantar, Fin } static Fase fase; static float desde, alertar, vidaAntes, sinSenal; static int frase; internal static bool Apretar;   // para pruebas: hace de tecla de llamar por un cuadro
        static Telefono mano; static bool mirando; static float manoDesde; static GameObject lienzo; static UnityEngine.UI.Text reloj; static UnityEngine.UI.RawImage marcoR, marcoA; static AudioSource sirena, lejana; internal static bool Fallo; static Il2Cpp.HealthManager salud;

        internal static void Iniciar(MelonPreferences_Category c)
        {
            Activado = c.CreateEntry("Activado", true, "Cellphone and police ending"); TeclaLlamar = c.CreateEntry("TeclaLlamar", KeyCode.Alpha5, "Call the police"); Mision.Iniciar(c);
        }
        internal static void NuevaEscena() { Furia.Olvidar(); Mision.NuevaEscena(); fase = Fase.Buscar; salud = null; Guardar(false); if (lienzo != null) UnityEngine.Object.Destroy(lienzo); lienzo = null; Callar(); }
        static void Callar() { if (sirena != null) UnityEngine.Object.Destroy(sirena.gameObject); if (lejana != null) UnityEngine.Object.Destroy(lejana.gameObject); sirena = lejana = null; }
        internal static IEnumerable<string> Estado() => Mision.Estado();
        internal static void Restaurar(Dictionary<string, string> d) { if (!d.ContainsKey("fase")) return; Furia.Terminar(); Callar(); Guardar(false); Pantalla(false); fase = Fase.Buscar; Mision.Restaurar(d); }

        // duración de cada voz de la llamada: operadora, senpai susurrando, operadora
        const float Contesta = 5.3f, Voz1 = 2.94f, Voz2 = 5.57f, Voz3 = 3.51f;
        internal static void Actualizar(Il2Cpp.PlayerController j)
        {
            if (Time.timeScale <= 0) { foreach (var x in new[] { sirena, lejana }) if (x != null && x.isPlaying) x.Pause(); return; } foreach (var x in new[] { sirena, lejana }) if (x != null && !x.isPlaying) x.UnPause();
            Mision.Actualizar(); Mision.Iconos(fase == Fase.Buscar && !Cine.Activo);
            if (salud == null) salud = UnityEngine.Object.FindObjectOfType<Il2Cpp.HealthManager>(); if (salud != null && salud.isDead) { if (fase != Fase.Buscar) { fase = Fase.Buscar; Furia.Terminar(); Guardar(false); Callar(); Pantalla(false); } return; }
            float golpe = salud != null ? vidaAntes - salud.Health : 0; if (salud != null) vidaAntes = salud.Health;
            if (mirando && Time.time > manoDesde + 2.5f) Guardar(false);
            var cam = Camera.main; if (cam == null || Bolsa.Abierta || Bolsa.Ocupado) return; float t = Time.time - desde;
            if (fase == Fase.Buscar)
            {
                Mision.Usar(cam); bool llama = Input.GetKeyDown(TeclaLlamar.Value) || Apretar; Apretar = false; if (!llama || Bolsa.Curando || mano != null && !mirando) return;
                if (Mision.Tengo && Mision.Cargado && Mision.Senal) { Guardar(false); fase = Fase.Llamando; desde = Time.time; frase = 0; sinSenal = 0; Sacar(Telefono.ConSenal, false); Aviso.Poner("", 0); Recursos.Sonar(M, "llamando.wav", 0.8f); }
                else { int p = Mision.PorQueNo(); if (p >= 0) { Guardar(false); Sacar(p, true); } }
            }
            else if (fase == Fase.Llamando)
            {
                // se corta si Saiko te golpea (el sangrado baja de a poco y no cuenta) o si sales de la azotea
                sinSenal = Mision.EnAzotea ? 0 : sinSenal + Time.deltaTime; if (golpe > 2.5f) { Cortar("¡Saiko cortó la llamada!", "Saiko cut off the call!"); return; } if (sinSenal > 0.5f) { Cortar("Se perdió la señal", "The signal was lost"); return; }
                mano?.Ver(t < 0.75f ? Telefono.ConSenal : t < 1.10f ? Telefono.Marca1 : t < 1.45f ? Telefono.Marca1 + 1 : t < 1.95f ? Telefono.Marca1 + 2 : t < Contesta ? Telefono.Llamando : Telefono.Hablando);
                void Di(int n, float cuando, string voz, string es, string en, float dura) { if (frase != n || t < cuando) return; frase++; Recursos.Sonar(M, voz, 1f); Aviso.Poner(Textos.T(es, en), dura); }
                float a = Contesta + Voz1 + 0.25f, b = a + Voz2 + 0.3f, fin = b + Voz3 + 0.25f;
                Di(0, Contesta, "operadora1.wav", "— Policía, 110. ¿Es un delito o un accidente?", "— Police, 110. Is it a crime or an accident?", Voz1 + 0.2f); Di(1, a, "senpai_llama.wav", "— (susurrando) ¡Ayúdeme, por favor! Estoy en la azotea del colegio... ¡Una chica me quiere matar!", "— (whispering) Please help me! I'm on the school rooftop... A girl is trying to kill me!", Voz2 + 0.25f);
                Di(2, b, "operadora2.wav", "— ¡Vamos para allá! ¡Escóndase y aguante dos minutos!", "— We're on our way! Hide and hold on for two minutes!", Voz3 + 0.2f); if (frase == 3 && t > fin) { frase++; mano?.Ver(Telefono.Cortada); Recursos.Sonar(M, "colgar.wav", 0.6f); }
                if (t > fin + 0.45f) { fase = Fase.Aguantar; desde = Time.time; alertar = Time.time + Escucha + 1.5f; Guardar(false); sirena = Recursos.SonidoEn(M, "sirena.wav", cam.transform, 0); lejana = Recursos.SonidoEn(M, "sirena_lejos.wav", cam.transform, 0); if (sirena != null) sirena.spatialBlend = 0; if (lejana != null) lejana.spatialBlend = 0; foreach (var x in new[] { sirena, lejana }) if (x != null) x.volume = 0; Furia.Empezar(); }
            }
            else if (fase == Fase.Aguantar)
            {
                Furia.Mantener(); float queda = Espera - t, k = Mathf.Clamp01((t - Escucha) / (Espera - Escucha)); if (sirena != null) sirena.volume = Mathf.Clamp01((k - 0.45f) / 0.55f) * 0.36f; if (lejana != null) lejana.volume = t < Escucha ? 0 : Mathf.Clamp01((t - Escucha) / 1.5f) * Mathf.Lerp(0.22f, 1, k * 2) * (1 - 0.6f * k) * 0.5f;   // a lo lejos desde el minuto, y cada vez más cerca
                if (Time.time >= alertar) { alertar = Time.time + 14f; Avisarle(); } if (queda <= 0) { fase = Fase.Fin; Furia.Terminar(); Callar(); Pantalla(false); Terminar(j); return; }
                // las luces aparecen recién en los últimos segundos, de menos a más
                Pantalla(true); reloj.text = Textos.T("LA POLICÍA LLEGA EN  ", "POLICE ARRIVING IN  ") + $"{Mathf.CeilToInt(queda) / 60}:{Mathf.CeilToInt(queda) % 60:00}"; float q = Mathf.Repeat(Time.time * 1.6f, 1), fu = queda > Luces ? 0 : Mathf.Lerp(0.05f, 0.65f, 1 - queda / Luces); marcoR.color = new Color(1, 0.05f, 0.1f, q < 0.5f ? fu : 0); marcoA.color = new Color(0.1f, 0.3f, 1, q >= 0.5f ? fu : 0);
            }
            Pantalla(fase == Fase.Aguantar);
        }
        static void Cortar(string es, string en)
        {
            foreach (var v in new[] { "llamando.wav", "operadora1.wav", "senpai_llama.wav", "operadora2.wav" }) Recursos.Callar(M, v); fase = Fase.Buscar; Recursos.Sonar(M, "cortada.wav", 0.7f); Guardar(false); Sacar(Telefono.Cortada, true); manoDesde = Time.time - 0.5f; Aviso.Poner(Textos.T(es + "\nHay que volver a llamar", en + "\nYou have to call again"), 4f); MelonLogger.Msg("Policía: llamada cortada: " + es);
        }
        // al oír la sirena entiende que la llamaste y va a buscarte; cada tanto vuelve a orientarse, pero puedes esconderte
        static void Avisarle() { try { var y = UnityEngine.Object.FindObjectOfType<Il2Cpp.YandereController>(); if (y != null && y.enabled && y.gameObject.activeInHierarchy) y.AlertToPlayerPosition(true, true); } catch (Exception e) { MelonLogger.Warning("Policía: no pude alertarla: " + e.Message); } }
        internal static void Terminar(Il2Cpp.PlayerController j)
        {
            var y = UnityEngine.Object.FindObjectOfType<Il2Cpp.YandereController>(); if (y == null) foreach (var o in Resources.FindObjectsOfTypeAll<Il2Cpp.YandereController>()) if (o.gameObject.scene.IsValid() && o.name == "yandere 2") { o.gameObject.SetActive(true); y = o; }
            if (!Cine.Empezar(M, "final.txt", y, j)) MelonLogger.Error("Policía: la escena no pudo empezar");
        }
        static void Guardar(bool sacar) { if (sacar) return; mano?.Quitar(); mano = null; mirando = false; if (Mano.Actual == "celular") Mano.Actual = null; }
        // solo mirar = lo levanta, lo mira y lo baja; si no, se queda en la mano y termina en la oreja (llamada)
        static void Sacar(int pantalla, bool soloMirar)
        {
            var cam = Camera.main; if (cam == null || mano != null) return; mano = new Telefono("SaikoMods_celular_mano", pantalla); mano.G.transform.SetParent(cam.transform, false); mano.G.transform.localScale = Vector3.one * 1.05f; mano.G.transform.localPosition = new Vector3(0.07f, -0.52f, 0.36f); Mano.Actual = "celular"; mirando = soloMirar; manoDesde = Time.time;
            var l = new GameObject("luz").AddComponent<Light>(); l.transform.SetParent(mano.G.transform, false); l.transform.localPosition = new Vector3(0, 0.08f, -0.12f); l.range = 0.7f; l.intensity = pantalla == Telefono.Muerto ? 0.25f : 0.9f; l.color = pantalla == Telefono.Muerto ? new Color(1f, 0.5f, 0.45f) : new Color(0.6f, 0.8f, 1f);
        }
        internal static void EnMano()
        {
            if (mano == null || mano.G == null) return; float t = Time.time - manoDesde, sube = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 0.45f)) * (mirando ? 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 2.05f) / 0.4f)) : 1), oreja = mirando ? 0 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 2.5f) / 0.6f)), m = Mathf.Sin(Time.time * 1.7f) * 0.004f; var g = mano.G.transform;
            g.localPosition = Vector3.Lerp(new Vector3(0.185f, -0.52f, 0.36f), Vector3.Lerp(new Vector3(0.185f, -0.135f + m, 0.36f), new Vector3(0.235f, -0.10f + m, 0.235f), oreja), sube); g.localRotation = Quaternion.Slerp(Quaternion.Euler(-9, 22, 3), Quaternion.Euler(-8, 62, -14), oreja);
        }
        internal static bool EnLlamada => fase == Fase.Llamando; internal static void Bajar() => Guardar(false);
        internal static void Probar(int n) { if (n == 1) vidaAntes += 10; if (n == 2) MelonLogger.Msg($"LLAMADA fase={fase} frase={frase} t={Time.time - desde:0.0} mano={(mano != null)}/{mirando}"); }   // 1 golpe de Saiko, 2 estado
        static void Pantalla(bool ver)
        {
            try
            {
                if (lienzo == null) { if (!ver) return; lienzo = Lienzo.Crear("SaikoMods_Policia", 85); var p = lienzo.transform; var g = Degradado(); marcoR = Lienzo.Imagen(p, "rojo", g, -960, 0, 700, 1080); marcoA = Lienzo.Imagen(p, "azul", g, 960, 0, 700, 1080); marcoA.rectTransform.localScale = new Vector3(-1, 1, 1); reloj = Lienzo.Texto(p, "reloj", "", 40, new Color(1f, 0.95f, 0.95f), TextAnchor.MiddleCenter, 0, 345, 900, 60); }
                if (lienzo.activeSelf != ver) lienzo.SetActive(ver);
            }
            catch (Exception e) { MelonLogger.Warning("Policía: pantalla: " + e.Message); lienzo = null; }
        }
        static Texture2D Degradado() { var t = new Texture2D(64, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; var px = new Color32[64]; for (int i = 0; i < 64; i++) { float a = Mathf.Pow(1 - Mathf.Abs(i - 31.5f) / 32f, 2); px[i] = new Color(1, 1, 1, a); } t.SetPixels32(px); t.Apply(); return t; }
    }
}
