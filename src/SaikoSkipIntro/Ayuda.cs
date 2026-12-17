// Ventana de ayuda al empezar la partida (reemplaza la pantalla de controles del juego): teclas reales,
// inventario, taser y el aviso de que Saiko escucha cuando corres. F1 la vuelve a mostrar.
using MelonLoader;
using UnityEngine;

namespace SaikoSkipIntro
{
    internal static class Ayuda
    {
        internal static MelonPreferences_Entry<bool> AlEmpezar; internal static MelonPreferences_Entry<KeyCode> Tecla;
        static float hasta; static bool mostrada; static Texture imagenSaiko; static bool buscada;

        internal static void Iniciar(MelonPreferences_Category cat)
        {
            AlEmpezar = cat.CreateEntry("AyudaAlEmpezar", true, "Mostrar la ventana de ayuda al empezar");
            Tecla = cat.CreateEntry("TeclaAyuda", KeyCode.F1, "Mostrar la ayuda");
        }
        internal static void NuevaEscena() { mostrada = false; abrirEn = -1f; hasta = 0; if (pagina >= 0) { pagina = -1; Time.timeScale = escalaAntes; } }

        internal static void Actualizar(Il2Cpp.PlayerController j)
        {
            if (j == null || !j.gameObject.activeInHierarchy) return;
            if (!mostrada)
            {
                if (abrirEn < 0) { abrirEn = Time.realtimeSinceStartup + 3f; MelonLogger.Msg("Ayuda: jugador activo, abro en 3 s"); }
                else if (Time.realtimeSinceStartup >= abrirEn) { mostrada = true; abrirEn = -1f; MelonLogger.Msg($"Ayuda: abrir? alEmpezar={AlEmpezar.Value} cargando={SaikoComun.Guardado.Cargando}"); if (AlEmpezar.Value && !SaikoComun.Guardado.Cargando) Abrir(); }
            }
            if (!Abierta && Input.GetKeyDown(Tecla.Value)) Abrir();
            if (!buscada) { buscada = true; imagenSaiko = IconoRuido(); }
        }

        // ícono propio: ondas de sonido (correr = ruido)
        static Texture2D IconoRuido()
        {
            const int N = 128; var t = new Texture2D(N, N, TextureFormat.RGBA32, false); var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float dx = x - N * 0.3f, dy = y - N * 0.5f, r = Mathf.Sqrt(dx * dx + dy * dy), ang = Mathf.Abs(Mathf.Atan2(dy, dx));
                bool punto = r < N * 0.09f;
                bool onda = dx > 0 && ang < 0.75f && (Mathf.Abs(r - N * 0.22f) < 3.5f || Mathf.Abs(r - N * 0.36f) < 3.5f || Mathf.Abs(r - N * 0.5f) < 3.5f);
                px[y * N + x] = punto || onda ? new Color32(220, 40, 30, 255) : new Color32(0, 0, 0, 0);
            }
            t.SetPixels32(px); t.Apply(); t.hideFlags = HideFlags.HideAndDontSave; return t;
        }

        static string T(string es, string en) => SaikoComun.Textos.T(es, en);
        static string K(KeyCode k) => SaikoComun.Teclas.Nombre(k);
        // tecla real del jugador (campo privado de PlayerController) o la original si no se puede leer
        static Il2Cpp.PlayerController pc;
        static KeyCode Juego(string campo, KeyCode def)
        {
            try
            {
                if (pc == null) pc = Object.FindObjectOfType<Il2Cpp.PlayerController>();
                var p = typeof(Il2Cpp.PlayerController).GetProperty(campo); if (pc != null && p != null) { var k = (KeyCode)p.GetValue(pc); if (k != KeyCode.None) return k; }
            }
            catch { }
            if (campo == "UseKey") foreach (var o in SaikoComun.Registro.Teclas) if (o.Nombre == "Taser: recoger") return o.Tecla();
            return def;
        }
        static string ModTecla(string nombre) { foreach (var o in SaikoComun.Registro.Teclas) if (o.Nombre == nombre) return K(o.Tecla()); return null; }

        // ---------- ventana por páginas (estilo sangre): el juego se congela y cada clic o tecla pasa a la siguiente ----------
        static int pagina = -1; static float inicioPagina, escalaAntes = 1f;
        static System.Collections.Generic.List<string[]> paginas;   // [título, texto]
        static Texture2D imagen; static Texture sangreJuego; static Rect uvSangre = new Rect(0, 0, 1, 1);
        internal static void TomarSangreDelJuego(UnityEngine.UI.Button b)
        {
            if (sangreJuego != null || b == null) return;
            var img = b.GetComponent<UnityEngine.UI.Image>(); if (img == null || img.sprite == null) return;
            var sp = img.sprite; sangreJuego = sp.texture; var r = sp.textureRect;
            uvSangre = new Rect(r.x / sangreJuego.width, r.y / sangreJuego.height, r.width / sangreJuego.width, r.height / sangreJuego.height);
            sangreJuego.hideFlags = HideFlags.HideAndDontSave;
            MelonLogger.Msg($"Ayuda: sangre del juego tomada de '{sp.name}'");
        }
        static bool sangreRota;
        static void Sangre(Rect r)
        {
            if (sangreJuego != null && !sangreRota)
            {
                try { GUI.DrawTextureWithTexCoords(r, sangreJuego, uvSangre); return; }
                catch (System.Exception e) { sangreRota = true; MelonLogger.Warning("Ayuda: la sangre del juego ya no existe, uso la propia: " + e.Message); }
            }
            GUI.DrawTexture(r, SaikoComun.Estilo.Pincel());
        }

        static void Armar()
        {
            paginas = new System.Collections.Generic.List<string[]>();
            string mover = $"{K(Juego("ForwardKey", KeyCode.W))} {K(Juego("LeftKey", KeyCode.A))} {K(Juego("BackwardKey", KeyCode.S))} {K(Juego("RightKey", KeyCode.D))}";
            string corre = K(Juego("RunKey", KeyCode.LeftShift)), agacha = K(Juego("CrouchKey", KeyCode.LeftControl)); paginas.Add(new[] { T("MOVERSE", "MOVE"), T($"{mover}  caminar\n{corre}  correr\n{agacha}  agacharte", $"{mover}  walk\n{corre}  run\n{agacha}  crouch") });
            var inv = ModTecla("Abrir inventario");
            string usa = K(Juego("UseKey", KeyCode.E)), interactuar = T($"{usa}  usar, abrir y recoger objetos\nQ  cerrar puertas", $"{usa}  use, open and pick up things\nQ  close doors"); if (inv != null) interactuar += $"\n{inv}  " + T("inventario", "inventory");
            paginas.Add(new[] { T("OBJETOS", "ITEMS"), interactuar });
            if (inv != null) paginas.Add(new[] { "TASER", ModTecla("Taser: disparar") + T("  dispara: deja aturdida a Saiko por un tiempo\nse recarga con baterías\nel disparo consume toda la batería", "  shoot: it knocks Saiko down for a while\nreload it with batteries\none shot uses the whole battery") });
            paginas.Add(new[] { T("ELLA", "HER"), T("Si corres harás ruido y ella te detectará.\n¡Ve con cuidado para que no te detecte!", "If you run, you make noise and she will find you.\nBe careful and stay out of her sight!") });
        }

        // imagen de Saiko (Mods/SaikoSkipIntro/saiko_aviso.png); si falta, la silueta propia
        static Texture2D Imagen()
        {
            if (imagen != null) return imagen;
            try
            {
                var ruta = System.IO.Path.Combine(MelonLoader.Utils.MelonEnvironment.ModsDirectory, "SaikoSkipIntro", "saiko_aviso.png");
                if (System.IO.File.Exists(ruta))
                {
                    var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (ImageConversion.LoadImage(t, System.IO.File.ReadAllBytes(ruta))) { t.hideFlags = HideFlags.HideAndDontSave; return imagen = t; }
                }
            }
            catch (System.Exception e) { MelonLogger.Warning("Ayuda: no pude cargar la imagen: " + e.Message); }
            return imagen = SaikoComun.Silueta.Textura();
        }


        internal static void Abrir()
        {
            Armar(); pagina = 0; inicioPagina = Time.realtimeSinceStartup;
            Fondo.Capturar(); Video.Preparar();
            escalaAntes = Time.timeScale > 0 ? Time.timeScale : 1f; Time.timeScale = 0f;
        }
        internal static bool Abierta => pagina >= 0;
        internal static bool PorAbrir => !mostrada;   // todavía no llega el momento de la ayuda inicial
        static float abrirEn = -1f;
        internal static void YaMostrada() => mostrada = true;
        internal static void Teclado()
        {
            if (pagina < 0 || Time.realtimeSinceStartup - inicioPagina < 0.6f) return;
            if (pagina == paginas.Count - 1 && Time.realtimeSinceStartup - inicioPagina < Video.Duracion) return;   // deja terminar el video; luego queda el último cuadro hasta el clic
            bool prueba = System.IO.Directory.GetFiles(MelonLoader.Utils.MelonEnvironment.ModsDirectory, "SaikoMods_prueba*.txt").Length > 0 && Time.realtimeSinceStartup - inicioPagina > 2.5f;
            if (Input.anyKeyDown || prueba) { pagina++; inicioPagina = Time.realtimeSinceStartup; if (pagina >= paginas.Count) { pagina = -1; Time.timeScale = escalaAntes; } }
        }

        static GUIStyle E(float tam, Color c, TextAnchor a = TextAnchor.UpperLeft, bool negrita = true)
        { var g = new GUIStyle(); g.fontSize = (int)tam; g.normal.textColor = c; g.alignment = a; g.wordWrap = true; g.richText = true; if (negrita) g.fontStyle = FontStyle.Bold; return g; }

        internal static void Dibujar()
        {
            if (pagina < 0) return;
            float W = Screen.width, H = Screen.height;
            var p = paginas[pagina]; bool ella = pagina == paginas.Count - 1;
            if (Fondo.Textura != null) GUI.DrawTexture(new Rect(0, 0, W, H), Fondo.Textura, ScaleMode.StretchToFill, false);   // la sala, borrosa
            GUI.color = new Color(0, 0, 0, 0.65f); GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); GUI.color = Color.white;   // se ve la sala detrás
            float x0 = ella ? W * 0.47f : W * 0.22f, ancho = ella ? W * 0.46f : W * 0.74f;
            if (ella)
            {
                var img = Video.Cuadro(Time.realtimeSinceStartup - inicioPagina) ?? Imagen(); float ih = H * 0.6f, iw = ih * img.width / img.height;
                GUI.DrawTexture(new Rect(W * 0.44f - iw, H * 0.2f, iw, ih), img, ScaleMode.ScaleToFit);
            }
            // texto rojo sobre negro (sin pinceladas ni animaciones)
            var tit = E(H * 0.085f, new Color(0.62f, 0f, 0f));
            GUI.Label(new Rect(x0 + 3, H * 0.22f + 3, ancho, H * 0.12f), p[0], E(tit.fontSize, new Color(0.15f, 0, 0)));
            GUI.Label(new Rect(x0, H * 0.22f, ancho, H * 0.12f), p[0], tit);
            GUI.Label(new Rect(x0, H * 0.4f, ancho, H * 0.45f), p[1], E(H * 0.04f, new Color(0.78f, 0.06f, 0.06f)));
            GUI.Label(new Rect(0, H * 0.92f, W, H * 0.04f), $"{pagina + 1}/{paginas.Count}   ·   " + T("clic o cualquier tecla para continuar", "click or press any key to continue"), E(H * 0.016f, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter, false));
        }

    }
}
