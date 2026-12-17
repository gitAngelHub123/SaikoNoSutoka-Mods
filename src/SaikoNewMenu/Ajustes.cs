// Pantalla de Ajustes rehecha (reemplaza a la del juego): pestañas Gráficos, Audio, Controles y Mods.
// Cada opción es "◀ valor ▶"; se aplica al instante y se guarda en UserData/MelonPreferences.cfg (sección SaikoAjustes).
using System;
using System.Collections.Generic;
using System.Linq;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;
using PP = UnityEngine.PostProcessing;

namespace SaikoNewMenu
{
    internal static class Ajustes
    {
        class Opcion { public string Nombre; public Func<string[]> Valores; public Func<int> Leer; public Action<int> Escribir; public Func<KeyCode> Tecla; public Action<KeyCode> PonerTecla; public Action Accion; public bool Confirmar; }

        static MelonPreferences_Category cat;
        static MelonPreferences_Entry<int> resol, modo, vsync, fps, calidad, msaa, volumen;
        static MelonPreferences_Entry<int> preajuste, fov, sombras, distSombras, sombrasSuaves, cascadas, texturas, aniso, lod, luces, suavizado,
                                          brillo, contraste, saturacion, niebla, intBloom, intGrano, intVineta;
        static MelonPreferences_Entry<bool> adaptacion;
        internal static readonly Dictionary<string, MelonPreferences_Entry<bool>> Efectos = new();
        static readonly string[] NombresEfectos = { "Bloom", "MotionBlur", "AmbientOcclusion", "Grain", "Vignette", "ChromaticAberration", "Reflections", "DepthOfField" };
        static readonly string[] EtiquetasEfectos = { "Bloom (resplandor)", "Desenfoque de movimiento", "Oclusión ambiental", "Grano de película", "Viñeta", "Aberración cromática", "Reflejos", "Profundidad de campo" };
        static readonly int[] Fps = { 30, 60, 120, 144, 165, 240, -1 };

        static int calidadInicial;
        internal static void Iniciar()
        {
            calidadInicial = QualitySettings.GetQualityLevel();
            cat = MelonPreferences.CreateCategory("SaikoAjustes");
            resol = cat.CreateEntry("Resolucion", -1); modo = cat.CreateEntry("ModoPantalla", 0); vsync = cat.CreateEntry("VSync", 1);
            fps = cat.CreateEntry("LimiteFPS", 6); calidad = cat.CreateEntry("Calidad", -1); msaa = cat.CreateEntry("Antialiasing", 0); volumen = cat.CreateEntry("Volumen", 100);
            preajuste = cat.CreateEntry("Preajuste", 4); fov = cat.CreateEntry("CampoVision", 0); sombras = cat.CreateEntry("CalidadSombras", 2);
            distSombras = cat.CreateEntry("DistanciaSombras", 2); sombrasSuaves = cat.CreateEntry("SombrasSuaves", 1); cascadas = cat.CreateEntry("Cascadas", 2);
            texturas = cat.CreateEntry("CalidadTexturas", 0); aniso = cat.CreateEntry("Anisotropico", 1); lod = cat.CreateEntry("DetalleLOD", 2); luces = cat.CreateEntry("LucesPorPixel", 2);
            suavizado = cat.CreateEntry("SuavizadoPost", 0); brillo = cat.CreateEntry("Brillo", 5); contraste = cat.CreateEntry("Contraste", 5); saturacion = cat.CreateEntry("Saturacion", 5);
            niebla = cat.CreateEntry("Niebla", 0); intBloom = cat.CreateEntry("IntensidadBloom", 5); intGrano = cat.CreateEntry("IntensidadGrano", 5); intVineta = cat.CreateEntry("IntensidadVineta", 5);
            adaptacion = cat.CreateEntry("AdaptacionOcular", false); Vidrios.Transparentes = cat.CreateEntry("VentanasInterioresTransparentes", true);
            bool[] porDefecto = { true, false, true, false, true, false, false, false };
            for (int i = 0; i < NombresEfectos.Length; i++) Efectos[NombresEfectos[i]] = cat.CreateEntry("Efecto" + NombresEfectos[i], porDefecto[i]);
        }

        // ---------- aplicar ----------
        // resoluciones del monitor + las comunes hasta 2K (2560x1440), ordenadas de menor a mayor
        static List<Resolution> Resoluciones()
        {
            var l = Screen.resolutions.ToList();
            foreach (var (w, h) in new[] { (1280, 720), (1366, 768), (1600, 900), (1920, 1080), (2048, 1152), (2560, 1440) }) { var r = new Resolution(); r.width = w; r.height = h; l.Add(r); }
            return l.Where(r => r.width >= 800).GroupBy(r => r.width * 10000 + r.height).Select(g => g.First()).OrderBy(r => r.width * 10000 + r.height).ToList();
        }
        // vuelve la pestaña Gráficos a como viene (el volumen, que está en la misma categoría, no se toca)
        internal static void RestaurarGraficos()
        {
            foreach (var e in cat.Entries) if (e.Identifier != "Volumen") e.ResetToDefault();
            Escala.Porcentaje.ResetToDefault(); foreach (var r in SaikoComun.Registro.Opciones) if (r.Grafica) r.Escribir(0);
            QualitySettings.SetQualityLevel(calidadInicial, true);
            Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            AplicarTodo(); MelonLogger.Msg($"Ajustes: gráficos restaurados ({Display.main.systemWidth}x{Display.main.systemHeight})");
        }
        internal static void AplicarTodo()
        {
            try
            {
                QualitySettings.vSyncCount = vsync.Value;
                Application.targetFrameRate = Fps[Mathf.Clamp(fps.Value, 0, Fps.Length - 1)];
                if (calidad.Value >= 0) QualitySettings.SetQualityLevel(calidad.Value, true);
                QualitySettings.antiAliasing = new[] { 0, 2, 4, 8 }[Mathf.Clamp(msaa.Value, 0, 3)];
                AudioListener.volume = volumen.Value / 100f;
                QualitySettings.shadowResolution = (ShadowResolution)Mathf.Clamp(sombras.Value, 0, 3);
                QualitySettings.shadows = sombras.Value < 0 ? ShadowQuality.Disable : (sombrasSuaves.Value == 1 ? ShadowQuality.All : ShadowQuality.HardOnly);
                QualitySettings.shadowDistance = new[] { 20f, 40f, 70f, 110f, 160f }[Mathf.Clamp(distSombras.Value, 0, 4)];
                QualitySettings.shadowCascades = new[] { 1, 2, 4 }[Mathf.Clamp(cascadas.Value, 0, 2)];
                QualitySettings.masterTextureLimit = Mathf.Clamp(texturas.Value, 0, 2);
                QualitySettings.anisotropicFiltering = (AnisotropicFiltering)Mathf.Clamp(aniso.Value, 0, 2);
                QualitySettings.lodBias = new[] { 0.5f, 1f, 1.5f, 2.5f }[Mathf.Clamp(lod.Value, 0, 3)];
                QualitySettings.pixelLightCount = new[] { 1, 2, 4, 8 }[Mathf.Clamp(luces.Value, 0, 3)];
                AplicarEfectos();
            }
            catch (Exception e) { MelonLogger.Warning("Ajustes: " + e.Message); }
        }
        static void AplicarPantalla()
        {
            var lista = Resoluciones(); var m = new[] { FullScreenMode.FullScreenWindow, FullScreenMode.ExclusiveFullScreen, FullScreenMode.Windowed }[Mathf.Clamp(modo.Value, 0, 2)];
            if (resol.Value >= 0 && resol.Value < lista.Count) Screen.SetResolution(lista[resol.Value].width, lista[resol.Value].height, m);
            else Screen.fullScreenMode = m;
        }
        class Orig { public bool color, ojo, aa, colorIniciado, ojoIniciado, aaIniciado; }
        static readonly Dictionary<int, Orig> originales = new();
        static Orig Originales(PP.PostProcessingProfile p)
        {
            int id = p.GetInstanceID();
            if (!originales.TryGetValue(id, out var o))
            {
                o = new Orig { color = p.colorGrading != null && p.colorGrading.enabled, ojo = p.eyeAdaptation != null && p.eyeAdaptation.enabled, aa = p.antialiasing != null && p.antialiasing.enabled };
                originales[id] = o;
                MelonLogger.Msg($"Ajustes: perfil '{p.name}' original: color={o.color} adaptación={o.ojo} suavizado={o.aa}");
            }
            return o;
        }
        static readonly Dictionary<int, float> bloomOriginal = new();
        static float BaseBloom(PP.PostProcessingProfile p)
        {
            int id = p.GetInstanceID();
            if (!bloomOriginal.TryGetValue(id, out var v)) { v = Mathf.Max(0.05f, p.bloom.settings.bloom.intensity); bloomOriginal[id] = v; }
            return v;
        }

        // cada cuadro: campo de visión (si el juego lo cambia, por ejemplo con zoom, se respeta) y niebla
        static float fovJuego = -1f, fovPuesto = -1f; static Camera camFov; static int escenaNiebla = -1; static bool nieblaJuego; static float densidadJuego;
        internal static void CadaCuadro()
        {
            var c = Camera.main;
            if (c != null && fov.Value > 0)
            {
                if (c != camFov) { camFov = c; fovJuego = c.fieldOfView; fovPuesto = -1f; }
                if (fovPuesto > 0 && !Mathf.Approximately(c.fieldOfView, fovPuesto)) return;   // zoom del juego
                float objetivo = 50f + fov.Value * 5f;
                c.fieldOfView = objetivo; fovPuesto = objetivo;
            }
            else if (c != null && c == camFov && fovPuesto > 0) { c.fieldOfView = fovJuego; fovPuesto = -1f; camFov = null; }   // volver al del juego
            int escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            if (niebla.Value > 0 && escena != escenaNiebla) { escenaNiebla = escena; nieblaJuego = RenderSettings.fog; densidadJuego = RenderSettings.fogDensity; MelonLogger.Msg($"Ajustes: niebla del juego={nieblaJuego} densidad={densidadJuego}"); }
            if (niebla.Value == 0 && escena == escenaNiebla) { escenaNiebla = -1; RenderSettings.fog = nieblaJuego; RenderSettings.fogDensity = densidadJuego; }
            if (niebla.Value > 0) { RenderSettings.fog = niebla.Value < 4; if (niebla.Value < 4) RenderSettings.fogDensity = new[] { 0f, 0.01f, 0.025f, 0.05f }[niebla.Value]; }
        }

        // preajustes: 0 bajo, 1 medio, 2 alto, 3 muy alto, 4 personalizado
        static void Preajuste(int v)
        {
            preajuste.Value = v; if (v == 4) return;
            sombras.Value = v; distSombras.Value = v + 1; sombrasSuaves.Value = v >= 1 ? 1 : 0; cascadas.Value = Mathf.Min(2, v);
            texturas.Value = v == 0 ? 1 : 0; aniso.Value = v == 0 ? 0 : (v == 3 ? 2 : 1); lod.Value = v; luces.Value = v; 
            msaa.Value = v == 3 ? 2 : 0;
            Efectos["Bloom"].Value = v >= 1; Efectos["AmbientOcclusion"].Value = v >= 2; Efectos["Reflections"].Value = v == 3; Efectos["MotionBlur"].Value = false;
            if (QualitySettings.names.Length > 0) calidad.Value = Mathf.Clamp(Mathf.RoundToInt(v * (QualitySettings.names.Length - 1) / 3f), 0, QualitySettings.names.Length - 1);
            AplicarTodo();
        }

        internal static void AplicarEfectos()
        {
            foreach (var b in UnityEngine.Object.FindObjectsOfType<PP.PostProcessingBehaviour>())
            {
                var p = b.profile; if (p == null) continue;
                if (p.bloom != null) p.bloom.enabled = Efectos["Bloom"].Value;
                if (p.motionBlur != null) p.motionBlur.enabled = Efectos["MotionBlur"].Value;
                if (p.ambientOcclusion != null) p.ambientOcclusion.enabled = Efectos["AmbientOcclusion"].Value;
                if (p.grain != null) p.grain.enabled = Efectos["Grain"].Value;
                if (p.vignette != null) p.vignette.enabled = Efectos["Vignette"].Value;
                if (p.chromaticAberration != null) p.chromaticAberration.enabled = Efectos["ChromaticAberration"].Value;
                if (p.screenSpaceReflection != null) p.screenSpaceReflection.enabled = Efectos["Reflections"].Value;
                if (p.depthOfField != null) p.depthOfField.enabled = Efectos["DepthOfField"].Value;
                try
                {
                    if (p.bloom != null) { var st = p.bloom.settings; var bs = st.bloom; bs.intensity = intBloom.Value * 0.2f * BaseBloom(p); st.bloom = bs; p.bloom.settings = st; }
                    if (p.grain != null) { var st = p.grain.settings; st.intensity = intGrano.Value * 0.1f; p.grain.settings = st; }
                    if (p.vignette != null) { var st = p.vignette.settings; st.intensity = intVineta.Value * 0.09f; p.vignette.settings = st; }
                    var orig = Originales(p);
                    bool tocarColor = brillo.Value != 5 || contraste.Value != 5 || saturacion.Value != 5;
                    if (p.colorGrading != null && (orig.color || tocarColor))
                    {
                        // si el juego lo tenía apagado, sus valores están en cero (imagen negra): partir de los valores por defecto
                        if (!orig.color && !orig.colorIniciado) { p.colorGrading.settings = PP.ColorGradingModel.Settings.defaultSettings; orig.colorIniciado = true; }
                        p.colorGrading.enabled = true;
                        var st = p.colorGrading.settings; var bc = st.basic;
                        bc.postExposure = (brillo.Value - 5) * 0.3f; bc.contrast = 0.5f + contraste.Value * 0.1f; bc.saturation = saturacion.Value * 0.2f;
                        st.basic = bc; p.colorGrading.settings = st;
                    }
                    else if (p.colorGrading != null && orig.colorIniciado) p.colorGrading.enabled = false;   // volvió a lo normal: apagado como en el juego
                    if (p.eyeAdaptation != null)
                    {
                        if (adaptacion.Value && !orig.ojo && !orig.ojoIniciado) { p.eyeAdaptation.settings = PP.EyeAdaptationModel.Settings.defaultSettings; orig.ojoIniciado = true; }
                        p.eyeAdaptation.enabled = adaptacion.Value || (orig.ojo && false);
                    }
                }
                catch (Exception e) { MelonLogger.Warning("Ajustes: efecto con intensidad: " + e.Message); }
            }
        }

        // ---------- opciones por pestaña ----------
        static Opcion Si(string nombre, MelonPreferences_Entry<bool> e, Action despues = null) => new Opcion { Nombre = nombre, Valores = () => new[] { "NO", "SÍ" }, Leer = () => e.Value ? 1 : 0, Escribir = v => { e.Value = v == 1; despues?.Invoke(); } };
        static List<Opcion> Pestana(int t)
        {
            var l = new List<Opcion>();
            if (t == 0)
            {
                Func<int, Action<int>, Action<int>> P = (dummy, f) => v => { f(v); preajuste.Value = 4; AplicarTodo(); };   // cambiar algo = personalizado
                Func<string[]> diez = () => Enumerable.Range(0, 11).Select(x => (x * 10) + " %").ToArray();
                string[] nivel4 = { "BAJA", "MEDIA", "ALTA", "MUY ALTA" };
                l.Add(new Opcion { Nombre = "Preajuste de gráficos", Valores = () => new[] { "BAJO", "MEDIO", "ALTO", "MUY ALTO", "PERSONALIZADO" }, Leer = () => preajuste.Value, Escribir = v => { Preajuste(v); MostrarPestana(0); } });
                // pantalla
                l.Add(new Opcion { Nombre = "Resolución", Valores = () => Resoluciones().Select(r => $"{r.width} x {r.height}").ToArray(), Leer = () => resol.Value >= 0 ? resol.Value : Math.Max(0, Resoluciones().FindIndex(r => r.width == Screen.width && r.height == Screen.height)), Escribir = v => { resol.Value = v; AplicarPantalla(); } });
                var pcts = Enumerable.Range(0, 11).Select(x => 50 + x * 10).ToArray();
                l.Add(new Opcion { Nombre = "Resolución por %", Valores = () => pcts.Select(x => x + " %").ToArray(), Leer = () => Math.Max(0, Array.IndexOf(pcts, Escala.Porcentaje.Value)), Escribir = v => Escala.Porcentaje.Value = pcts[v] });
                l.Add(new Opcion { Nombre = "Pantalla", Valores = () => new[] { "COMPLETA (SIN BORDES)", "COMPLETA EXCLUSIVA", "VENTANA" }, Leer = () => modo.Value, Escribir = v => { modo.Value = v; AplicarPantalla(); } });
                l.Add(new Opcion { Nombre = "Sincronización vertical", Valores = () => new[] { "NO", "SÍ" }, Leer = () => Mathf.Clamp(vsync.Value, 0, 1), Escribir = v => { vsync.Value = v; AplicarTodo(); } });
                l.Add(new Opcion { Nombre = "Límite de FPS", Valores = () => new[] { "30", "60", "120", "144", "165", "240", "SIN LÍMITE" }, Leer = () => fps.Value, Escribir = v => { fps.Value = v; AplicarTodo(); } });
                l.Add(new Opcion { Nombre = "Campo de visión", Valores = () => new[] { "DEL JUEGO" }.Concat(Enumerable.Range(1, 10).Select(x => (50 + x * 5) + "°")).ToArray(), Leer = () => fov.Value, Escribir = v => fov.Value = v });
                foreach (var r in SaikoComun.Registro.Opciones) if (r.Grafica) { var x = r; l.Add(new Opcion { Nombre = x.Nombre, Valores = x.Valores, Leer = x.Leer, Escribir = x.Escribir }); }
                l.Add(new Opcion { Nombre = "Calidad general", Valores = () => QualitySettings.names.Select(Traducir).ToArray(), Leer = () => QualitySettings.GetQualityLevel(), Escribir = P(0, v => calidad.Value = v) });
                // sombras
                l.Add(new Opcion { Nombre = "Calidad de sombras", Valores = () => nivel4, Leer = () => sombras.Value, Escribir = P(0, v => sombras.Value = v) });
                l.Add(new Opcion { Nombre = "Distancia de sombras", Valores = () => new[] { "MUY CORTA", "CORTA", "MEDIA", "LARGA", "MUY LARGA" }, Leer = () => distSombras.Value, Escribir = P(0, v => distSombras.Value = v) });
                l.Add(new Opcion { Nombre = "Sombras suaves", Valores = () => new[] { "NO", "SÍ" }, Leer = () => sombrasSuaves.Value, Escribir = P(0, v => sombrasSuaves.Value = v) });
                l.Add(new Opcion { Nombre = "Cascadas de sombras", Valores = () => new[] { "1", "2", "4" }, Leer = () => cascadas.Value, Escribir = P(0, v => cascadas.Value = v) });
                // texturas y detalle
                l.Add(new Opcion { Nombre = "Calidad de texturas", Valores = () => new[] { "COMPLETA", "MEDIA", "BAJA" }, Leer = () => texturas.Value, Escribir = P(0, v => texturas.Value = v) });
                l.Add(new Opcion { Nombre = "Filtrado anisotrópico", Valores = () => new[] { "NO", "SÍ", "FORZADO" }, Leer = () => aniso.Value, Escribir = P(0, v => aniso.Value = v) });
                l.Add(new Opcion { Nombre = "Detalle a distancia (LOD)", Valores = () => nivel4, Leer = () => lod.Value, Escribir = P(0, v => lod.Value = v) });
                l.Add(new Opcion { Nombre = "Luces por píxel", Valores = () => new[] { "1", "2", "4", "8" }, Leer = () => luces.Value, Escribir = P(0, v => luces.Value = v) });
                // suavizado
                l.Add(new Opcion { Nombre = "Antialiasing (MSAA)", Valores = () => new[] { "NO", "2X", "4X", "8X" }, Leer = () => msaa.Value, Escribir = P(0, v => msaa.Value = v) });
                // iluminación y color
                l.Add(new Opcion { Nombre = "Brillo", Valores = diez, Leer = () => brillo.Value, Escribir = v => { brillo.Value = v; AplicarEfectos(); } });
                l.Add(new Opcion { Nombre = "Contraste", Valores = diez, Leer = () => contraste.Value, Escribir = v => { contraste.Value = v; AplicarEfectos(); } });
                l.Add(new Opcion { Nombre = "Saturación", Valores = diez, Leer = () => saturacion.Value, Escribir = v => { saturacion.Value = v; AplicarEfectos(); } });
                l.Add(Si("Adaptación ocular", adaptacion, AplicarEfectos));
                l.Add(new Opcion { Nombre = "Niebla", Valores = () => new[] { "DEL JUEGO", "LIGERA", "MEDIA", "DENSA", "SIN NIEBLA" }, Leer = () => niebla.Value, Escribir = v => niebla.Value = v });
                l.Add(Si("Ventanas interiores transparentes", Vidrios.Transparentes));
                // efectos
                for (int i = 0; i < NombresEfectos.Length; i++)
                {
                    int k = i; l.Add(Si(EtiquetasEfectos[i], Efectos[NombresEfectos[i]], () => { preajuste.Value = 4; AplicarEfectos(); }));
                    if (NombresEfectos[k] == "Bloom") l.Add(new Opcion { Nombre = "Intensidad del bloom", Valores = diez, Leer = () => intBloom.Value, Escribir = v => { intBloom.Value = v; AplicarEfectos(); } });
                    if (NombresEfectos[k] == "Grain") l.Add(new Opcion { Nombre = "Intensidad del grano", Valores = diez, Leer = () => intGrano.Value, Escribir = v => { intGrano.Value = v; AplicarEfectos(); } });
                    if (NombresEfectos[k] == "Vignette") l.Add(new Opcion { Nombre = "Intensidad de la viñeta", Valores = diez, Leer = () => intVineta.Value, Escribir = v => { intVineta.Value = v; AplicarEfectos(); } });
                }
                l.Add(new Opcion { Nombre = "Restaurar gráficos", Confirmar = true, Accion = () => { RestaurarGraficos(); MostrarPestana(0); } });
            }
            else if (t == 1)
            {
                Func<string[]> pct = () => Enumerable.Range(0, 11).Select(x => (x * 10) + " %").ToArray();
                l.Add(new Opcion { Nombre = "Volumen general", Valores = pct, Leer = () => volumen.Value / 10, Escribir = v => { volumen.Value = v * 10; AplicarTodo(); } });
                l.Add(new Opcion { Nombre = "Volumen de objetos", Valores = pct, Leer = () => Sonido.Objetos.Value / 10, Escribir = v => Sonido.Objetos.Value = v * 10 });
                l.Add(new Opcion { Nombre = "Música del juego", Valores = pct, Leer = () => Sonido.Musica.Value / 10, Escribir = v => Sonido.Musica.Value = v * 10 });
                l.Add(new Opcion { Nombre = "Voces", Valores = pct, Leer = () => Sonido.Voces.Value / 10, Escribir = v => Sonido.Voces.Value = v * 10 });
            }
            else if (t == 4)
            {
                var sens = Enumerable.Range(1, 20).Select(x => x * 0.5f).ToArray();
                l.Add(new Opcion { Nombre = "Sensibilidad del ratón", Valores = () => sens.Select(x => x.ToString("0.0")).ToArray(),
                    Leer = () => { float v = PlayerPrefs.GetFloat("mouseSensitive", 2f); int k = 0; for (int i = 0; i < sens.Length; i++) if (Mathf.Abs(sens[i] - v) < Mathf.Abs(sens[k] - v)) k = i; return k; },
                    Escribir = v => { PlayerPrefs.SetFloat("mouseSensitive", sens[v]); PlayerPrefs.Save(); if (Pausa.Sensibilidad != null) Pausa.Sensibilidad.value = sens[v]; } });
                l.Add(Si("Invertir ratón (arriba y abajo)", Jugabilidad.Invertir));
                l.Add(new Opcion { Nombre = "Punto de la mira", Valores = () => new[] { "NORMAL", "PEQUEÑO", "GRANDE", "OCULTO" }, Leer = () => Jugabilidad.Mira.Value, Escribir = v => Jugabilidad.Mira.Value = v });
                string[] ver = { "SIEMPRE", "SOLO AL CAMBIAR", "NUNCA" };
                l.Add(new Opcion { Nombre = "Mostrar vida", Valores = () => ver, Leer = () => Jugabilidad.Vida.Value, Escribir = v => Jugabilidad.Vida.Value = v });
                l.Add(new Opcion { Nombre = "Mostrar stamina", Valores = () => ver, Leer = () => Jugabilidad.Stamina.Value, Escribir = v => Jugabilidad.Stamina.Value = v });
                if (SaikoComun.Guardado.GuardarAhora != null)   // solo si está Save Files
                    l.Add(new Opcion { Nombre = "Autoguardado", Valores = () => new[] { "APAGADO", "CADA 2 MINUTOS", "CADA 5 MINUTOS", "CADA 10 MINUTOS" }, Leer = () => Math.Max(0, Array.IndexOf(Jugabilidad.Tiempos, Jugabilidad.Autoguardado.Value)), Escribir = v => Jugabilidad.Autoguardado.Value = Jugabilidad.Tiempos[v] });
                l.Add(Si("Contador de FPS", Jugabilidad.VerFps));
                l.Add(new Opcion { Nombre = "Restaurar jugabilidad", Accion = () => { Jugabilidad.Restaurar(); MostrarPestana(4); } });
            }
            else if (t == 2)
            {
                foreach (var r in SaikoComun.Registro.Teclas) { var x = r; l.Add(new Opcion { Nombre = x.Nombre, Tecla = x.Tecla, PonerTecla = x.PonerTecla }); }
                foreach (var ac in Controles.Lista) { var x = ac; if (Controles.Actual(x) == KeyCode.None && x.Pref.Value == KeyCode.None) continue; l.Add(new Opcion { Nombre = x.Nombre, Tecla = () => Controles.Actual(x), PonerTecla = k => { x.Pref.Value = k; Controles.Aplicar(true); } }); }
                l.Add(new Opcion { Nombre = "Restaurar controles del juego", Accion = () => { Controles.Restaurar(); MostrarPestana(2); } });
            }
            else
            {
                l.Add(Si("Saltar pantalla de idioma", Mod.SaltarIdioma));
                foreach (var r in SaikoComun.Registro.Opciones) if (!r.Grafica) { var x = r; l.Add(new Opcion { Nombre = x.Nombre, Valores = x.Valores, Leer = x.Leer, Escribir = x.Escribir }); }
            }
            return l;
        }

        static string Traducir(string n)
        {
            switch (n.ToLower().Replace(" ", "")) { case "verylow": return "MUY BAJA"; case "low": return "BAJA"; case "medium": return "MEDIA"; case "high": return "ALTA"; case "veryhigh": return "MUY ALTA"; case "ultra": return "ULTRA"; default: return n.ToUpper(); }
        }

        // ---------- interfaz ----------
        static GameObject pagina; static RectTransform filas; static Font fuente; static Transform panelMenu; static int pestana;
        static readonly string[] Pestanas = { "GRÁFICOS", "AUDIO", "CONTROLES", "JUGABILIDAD" };
        static bool idiomaPagina; static string D(string s) => SaikoComun.Textos.De(s);
        static Text titulo; static bool soloMods; static ScrollRect scroll; static GameObject barraScroll;

        // modoMods = true: pantalla "MODS" sola (botón propio del menú principal), sin pestañas
        static bool soloPausa;
        // soloPausa = desde el menú de pausa: solo Gráficos y Audio
        internal static void Abrir(Transform canvas, Transform panel, Font f, bool modoMods = false, bool desdePausa = false)
        {
            panelMenu = panel; fuente = FuenteNitida(f); soloMods = modoMods; soloPausa = desdePausa;
            if (pagina != null && idiomaPagina != SaikoComun.Textos.EnEspanol) { UnityEngine.Object.Destroy(pagina); pagina = null; }   // cambió el idioma: se rehace
            if (pagina == null) { idiomaPagina = SaikoComun.Textos.EnEspanol; Construir(canvas); }
            titulo.text = D(modoMods ? "MODS" : "AJUSTES");
            foreach (var b in pagina.GetComponentsInChildren<Button>(true))
            {
                if (!b.name.StartsWith("boton_")) continue;
                int idx = System.Array.IndexOf(Pestanas, b.name.Substring(6)); if (idx < 0) continue;
                b.gameObject.SetActive(!modoMods && (!desdePausa || idx <= 1));
            }
            if (desdePausa) titulo.text = D("OPCIONES");
            panel.gameObject.SetActive(false); pagina.SetActive(true);
            MostrarPestana(modoMods ? 3 : (desdePausa && pestana > 1 ? 0 : pestana));
        }
        // las fuentes de tamaño fijo se ven borrosas al agrandarlas: usar una dinámica (del juego o la de Unity)
        static Font FuenteNitida(Font f)
        {
            if (f != null && f.dynamic) return f;
            Font mejor = null;
            foreach (var x in Resources.FindObjectsOfTypeAll<Font>())
            {
                MelonLogger.Msg($"Ajustes: fuente '{x.name}' dinámica={x.dynamic} tamaño={x.fontSize}");
                if (x.dynamic && mejor == null) mejor = x;
            }
            if (mejor == null) { try { mejor = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
            MelonLogger.Msg($"Ajustes: fuente del juego '{(f != null ? f.name : "-")}' dinámica={(f != null && f.dynamic)}; uso '{(mejor != null ? mejor.name : "la misma")}'");
            return mejor ?? f;
        }

        static void Cerrar() { cat.SaveToFile(false); MelonPreferences.Save(); pagina.SetActive(false); if (panelMenu != null) panelMenu.gameObject.SetActive(true); }

        static RectTransform Nuevo(string n, Transform p) { var g = new GameObject(n); g.transform.SetParent(p, false); return g.AddComponent<RectTransform>(); }
        static Text Texto(Transform p, string s, int tam, TextAnchor a, Color c)
        {
            var rt = Nuevo("texto", p); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var t = rt.gameObject.AddComponent<Text>(); t.font = fuente; t.text = s; t.fontSize = tam; t.alignment = a; t.color = c; t.raycastTarget = false; return t;
        }
        static Button Boton(Transform p, string s, Vector2 pos, Vector2 tam, Action alClic, bool sangre = true)
        {
            var rt = Nuevo("boton_" + s, p); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = tam;
            var hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            Graphic objetivo = hit;
            if (sangre) { var r = Nuevo("sangre", rt); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(0, -tam.y * 0.25f); r.offsetMax = new Vector2(0, tam.y * 0.1f); var raw = r.gameObject.AddComponent<RawImage>(); raw.texture = Sangre.Boton(); raw.raycastTarget = false; objetivo = raw; }
            var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = objetivo;
            var cb = b.colors; cb.normalColor = new Color(0.9f, 0.9f, 0.9f); cb.highlightedColor = new Color(1.3f, 1.1f, 1.1f); cb.pressedColor = new Color(0.55f, 0.45f, 0.45f); cb.fadeDuration = 0.1f; b.colors = cb;
            Texto(rt, D(s), (int)(tam.y * 0.42f), TextAnchor.MiddleCenter, sangre ? new Color(0.06f, 0.02f, 0.02f) : new Color(0.9f, 0.15f, 0.15f));
            b.onClick.AddListener(alClic);
            return b;
        }

        static void Construir(Transform canvas)
        {
            // lienzo propio a 1920x1080 que se escala con la pantalla (el del juego agrandaba todo)
            var cv = new GameObject("SaikoMods_Ajustes");
            UnityEngine.Object.DontDestroyOnLoad(cv);
            var c = cv.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 500;
            var sc = cv.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f; sc.dynamicPixelsPerUnit = 2f;
            cv.AddComponent<GraphicRaycaster>();
            pagina = cv;
            var raiz = Nuevo("fondo", cv.transform); raiz.anchorMin = Vector2.zero; raiz.anchorMax = Vector2.one; raiz.offsetMin = raiz.offsetMax = Vector2.zero;
            var fondo = raiz.gameObject.AddComponent<Image>(); fondo.color = new Color(0.03f, 0, 0, 0.94f);
            var tit = Nuevo("titulo", raiz); tit.anchorMin = tit.anchorMax = new Vector2(0.5f, 0.5f); tit.sizeDelta = new Vector2(900, 110); tit.anchoredPosition = new Vector2(0, 465);
            titulo = Texto(tit, D("AJUSTES"), 78, TextAnchor.MiddleCenter, new Color(0.78f, 0.05f, 0.05f));
            for (int i = 0; i < Pestanas.Length; i++) { int k = i == 3 ? 4 : i; Boton(raiz, Pestanas[i], new Vector2(-495 + i * 330, 365), new Vector2(300, 72), () => MostrarPestana(k)); }
            var vista = Nuevo("vista", raiz); vista.anchorMin = vista.anchorMax = new Vector2(0.5f, 0.5f); vista.sizeDelta = new Vector2(1300, 660); vista.anchoredPosition = new Vector2(0, -55);
            vista.gameObject.AddComponent<RectMask2D>();
            var fondoVista = vista.gameObject.AddComponent<Image>(); fondoVista.color = new Color(0, 0, 0, 0.01f);   // para recibir la rueda del mouse
            var f = Nuevo("filas", vista); f.anchorMin = new Vector2(0, 1); f.anchorMax = new Vector2(1, 1); f.pivot = new Vector2(0.5f, 1); f.offsetMin = f.offsetMax = Vector2.zero; filas = f;
            scroll = vista.gameObject.AddComponent<ScrollRect>(); scroll.content = f; scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 40f; scroll.viewport = vista;
            // barra de desplazamiento a la derecha
            var barra = Nuevo("barra", raiz); barra.anchorMin = barra.anchorMax = new Vector2(0.5f, 0.5f); barra.sizeDelta = new Vector2(18, 660); barra.anchoredPosition = new Vector2(675, -55);
            barra.gameObject.AddComponent<Image>().color = new Color(0.2f, 0.02f, 0.02f, 0.8f);
            var zona = Nuevo("zona", barra); zona.anchorMin = Vector2.zero; zona.anchorMax = Vector2.one; zona.offsetMin = zona.offsetMax = Vector2.zero;
            var asa = Nuevo("asa", zona); asa.anchorMin = Vector2.zero; asa.anchorMax = Vector2.one; asa.offsetMin = asa.offsetMax = Vector2.zero;
            var imgAsa = asa.gameObject.AddComponent<Image>(); imgAsa.color = new Color(0.8f, 0.08f, 0.08f);
            var sb = barra.gameObject.AddComponent<Scrollbar>(); sb.handleRect = asa; sb.targetGraphic = imgAsa; sb.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = sb; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide; barraScroll = barra.gameObject;
            Boton(raiz, "VOLVER", new Vector2(0, -470), new Vector2(320, 72), Cerrar);
        }

        static void ResaltarPestana()
        {
            if (pagina == null) return;
            foreach (var b in pagina.GetComponentsInChildren<Button>(true))
                for (int i = 0; i < Pestanas.Length; i++)
                    if (b.name == "boton_" + Pestanas[i]) b.transform.localScale = (i == 3 ? 4 : i) == pestana ? new Vector3(1.08f, 1.08f, 1) : Vector3.one * 0.94f;
        }

        // con Confirmar, el primer clic pregunta y el segundo (antes de 4 s) lo hace
        static Action Confirmable(Transform fila, Opcion o)
        {
            float hasta = 0;
            return () =>
            {
                if (!o.Confirmar || Time.realtimeSinceStartup < hasta) { o.Accion(); return; }
                hasta = Time.realtimeSinceStartup + 4f;
                var t = fila.Find("boton_RESTAURAR/texto")?.GetComponent<Text>(); if (t == null) return;
                t.text = D("¿SEGURO? OTRO CLIC"); MelonCoroutines.Start(VolverTexto(t));
            };
        }
        static System.Collections.IEnumerator VolverTexto(Text t)
        {
            float fin = Time.realtimeSinceStartup + 4f; while (Time.realtimeSinceStartup < fin) yield return null;
            if (t != null) t.text = D("RESTAURAR");
        }

        internal static void Desplazar(float y) { if (scroll != null) scroll.verticalNormalizedPosition = y; }

        internal static void MostrarPestana(int t)
        {
            if (t != 3) pestana = t; ResaltarPestana();
            for (int i = filas.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(filas.GetChild(i).gameObject);
            var ops = Pestana(t);
            int cols = 1, porCol = ops.Count;
            float alto = 58f, anchoFila = 1300f;
            filas.sizeDelta = new Vector2(0, alto * ops.Count);
            filas.anchoredPosition = Vector2.zero;
            if (barraScroll != null) barraScroll.SetActive(alto * ops.Count > 660f);
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;   // al cambiar de pestaña, volver arriba
            for (int i = 0; i < ops.Count; i++)
            {
                var o = ops[i]; int col = i / porCol, fi = i % porCol;
                var fila = Nuevo("fila", filas); fila.anchorMin = fila.anchorMax = new Vector2(0.5f, 1f); fila.sizeDelta = new Vector2(anchoFila, alto);
                fila.anchoredPosition = new Vector2(0, -alto * (fi + 0.5f));
                var izq = Nuevo("nombre", fila); izq.anchorMin = Vector2.zero; izq.anchorMax = new Vector2(0.52f, 1); izq.offsetMin = new Vector2(20, 0); izq.offsetMax = Vector2.zero;
                var tn = Texto(izq, D(o.Nombre).ToUpper(), (int)(alto * 0.52f), TextAnchor.MiddleLeft, new Color(0.88f, 0.12f, 0.12f)); tn.resizeTextForBestFit = true; tn.resizeTextMinSize = 12; tn.resizeTextMaxSize = (int)(alto * 0.52f);
                if (fi % 2 == 0) { var banda = fila.gameObject.AddComponent<Image>(); banda.color = new Color(0.25f, 0.02f, 0.02f, 0.25f); banda.raycastTarget = false; }
                var valor = Nuevo("valor", fila); valor.anchorMin = new Vector2(0.58f, 0); valor.anchorMax = new Vector2(0.95f, 1); valor.offsetMin = valor.offsetMax = Vector2.zero;
                var tv = Texto(valor, "", (int)(alto * 0.5f), TextAnchor.MiddleCenter, Color.white); tv.resizeTextForBestFit = true; tv.resizeTextMinSize = 12; tv.resizeTextMaxSize = (int)(alto * 0.5f);
                if (o.Accion != null) { tv.text = ""; Boton(fila, "RESTAURAR", new Vector2(anchoFila * 0.265f, 0), new Vector2(anchoFila * 0.34f, alto * 0.95f), () => { }).onClick.AddListener((Action)Confirmable(fila, o)); continue; }
                if (o.Tecla != null)
                {
                    Action refrescarT = () => { var k = o.Tecla(); tv.text = k == KeyCode.None ? "—" : SaikoComun.Teclas.Nombre(k); tv.color = Color.white; };
                    var bt = Boton(fila, "", new Vector2(anchoFila * 0.265f, 0), new Vector2(anchoFila * 0.37f, alto * 0.95f), () => { }, false);
                    bt.onClick.AddListener((Action)(() => { if (!Controles.PuedeAbrir) return; tv.text = D("PULSA UNA TECLA…  (ESC CANCELA)"); tv.color = new Color(1f, 0.8f, 0.3f); Controles.Capturar(k => { if (k != KeyCode.None) o.PonerTecla(k); refrescarT(); }); }));
                    refrescarT(); continue;
                }
                Action refrescar = () => { var vs = o.Valores(); int v = Mathf.Clamp(o.Leer(), 0, Math.Max(0, vs.Length - 1)); tv.text = vs.Length > 0 ? D(vs[v]) : "-"; };
                Action<int> mover = d => { var vs = o.Valores(); if (vs.Length == 0) return; int v = (o.Leer() + d + vs.Length) % vs.Length; o.Escribir(v); refrescar(); };
                Boton(fila, "◀", new Vector2(anchoFila * 0.09f, 0), new Vector2(alto, alto), () => mover(-1), false);
                Boton(fila, "▶", new Vector2(anchoFila * 0.45f, 0), new Vector2(alto, alto), () => mover(1), false);
                refrescar();
            }
        }
    }
}
