// SaikoComun: piezas compartidas por los mods de Saiko no sutoka (va en UserLibs, viene en el zip de cada mod).
// - Registro de opciones y teclas: cada mod anota las suyas; New Menu (si está instalado) las muestra.
// - Ganchos de guardado: cada mod aporta su estado; Save Files lo junta en un archivo.
using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SaikoComun
{
    public class OpcionMod
    {
        public string Mod, Nombre; public bool Grafica;   // Grafica = New Menu la muestra en la pestaña Gráficos
        public Func<string[]> Valores; public Func<int> Leer; public Action<int> Escribir;   // lista ◀ valor ▶
        public Func<KeyCode> Tecla; public Action<KeyCode> PonerTecla;                      // tecla asignable
    }

    public static class Registro
    {
        public static readonly List<OpcionMod> Opciones = new();
        public static readonly List<OpcionMod> Teclas = new();

        public static void SiNo(string mod, string nombre, MelonPreferences_Entry<bool> e)
        {
            if (Opciones.Exists(o => o.Mod == mod && o.Nombre == nombre)) return;
            Opciones.Add(new OpcionMod { Mod = mod, Nombre = nombre, Valores = () => new[] { "NO", "SÍ" }, Leer = () => e.Value ? 1 : 0, Escribir = v => e.Value = v == 1 });
        }
        public static void Lista(string mod, string nombre, Func<string[]> valores, Func<int> leer, Action<int> escribir)
        {
            if (Opciones.Exists(o => o.Mod == mod && o.Nombre == nombre)) return;
            Opciones.Add(new OpcionMod { Mod = mod, Nombre = nombre, Valores = valores, Leer = leer, Escribir = escribir });
        }
        public static void Tecla(string mod, string nombre, MelonPreferences_Entry<KeyCode> e)
        {
            if (Teclas.Exists(o => o.Mod == mod && o.Nombre == nombre)) return;
            Teclas.Add(new OpcionMod { Mod = mod, Nombre = nombre, Tecla = () => e.Value, PonerTecla = k => e.Value = k });
        }
    }

    // Guardado: cada mod registra cómo escribir y leer su parte (líneas clave=valor con un prefijo propio)
    public static class Guardado
    {
        public class Parte { public string Prefijo; public Func<IEnumerable<string>> Guardar; public Action<Dictionary<string, string>> Cargar; }
        public static readonly List<Parte> Partes = new();
        public static void Registrar(string prefijo, Func<IEnumerable<string>> guardar, Action<Dictionary<string, string>> cargar)
        { Partes.RemoveAll(p => p.Prefijo == prefijo); Partes.Add(new Parte { Prefijo = prefijo, Guardar = guardar, Cargar = cargar }); }

        // Save Files rellena estas acciones; New Menu las usa en sus botones (si son null, los botones no aparecen o quedan apagados)
        public static Action GuardarAhora; public static Action CargarPartida; public static Func<bool> HayPartida;
        public static readonly HashSet<int> LlavesPropias = new();   // llaves que agregó un mod: las guarda ese mod, no Save Files
        public static bool Cargando;   // true mientras se carga una partida guardada (Skip Intro no muestra la ayuda)
    }

    // Qué tiene el jugador en la mano (para que el celular y la taser no se usen a la vez)
    public static class Mano
    {
        public static string Actual;   // "taser", "celular" o null (lo del juego)
    }

    // Silueta propia (figura de pelo largo con cuchillo y ojos rojos) para avisos de los mods
    public static class Silueta
    {
        static Texture2D tex;
        public static Texture2D Textura()
        {
            if (tex != null) return tex;
            const int W = 192, H = 256; tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float u = x / (float)W, v = 1 - y / (float)H; Color32 c = new Color32(0, 0, 0, 0);
                float cab = (u - 0.5f) * (u - 0.5f) / 0.03f + (v - 0.27f) * (v - 0.27f) / 0.035f;
                bool pelo = Mathf.Abs(u - 0.5f) < 0.24f - Mathf.Max(0, 0.6f - v) * 0.15f && v > 0.12f && v < 0.68f;
                bool cuerpo = v > 0.45f && Mathf.Abs(u - 0.5f) < 0.12f + (v - 0.45f) * 0.55f;
                bool hoja = u > 0.78f && u < 0.86f && v > 0.5f && v < 0.72f && (u - 0.78f) < (0.72f - v) * 0.5f + 0.02f;
                if (cab < 1 || pelo || cuerpo) c = new Color32(6, 6, 7, 255);
                if (hoja) c = new Color32(200, 204, 210, 255);
                float o1 = (u - 0.44f) * (u - 0.44f) + (v - 0.29f) * (v - 0.29f), o2 = (u - 0.56f) * (u - 0.56f) + (v - 0.29f) * (v - 0.29f);
                if (o1 < 0.00018f || o2 < 0.00018f) c = new Color32(255, 26, 26, 255);
                px[y * W + x] = c;
            }
            tex.SetPixels32(px); tex.Apply(); tex.hideFlags = HideFlags.HideAndDontSave; return tex;
        }
    }

    public static class Teclas
    {
        public static string Nombre(KeyCode k) => Textos.De(NombreEs(k));
        static string NombreEs(KeyCode k)
        {
            if (k == KeyCode.None) return "—";
            var n = k.ToString();
            if (n.StartsWith("Alpha")) return n.Substring(5);
            switch (n)
            {
                case "Mouse0": return "CLIC IZQ."; case "Mouse1": return "CLIC DER."; case "Mouse2": return "CLIC CENTRAL";
                case "Mouse3": return "BOTÓN LATERAL 1"; case "Mouse4": return "BOTÓN LATERAL 2";
                case "Space": return "ESPACIO"; case "LeftShift": return "SHIFT IZQ."; case "RightShift": return "SHIFT DER.";
                case "LeftControl": return "CTRL IZQ."; case "RightControl": return "CTRL DER."; case "LeftAlt": return "ALT IZQ."; case "RightAlt": return "ALT GR";
                case "Return": return "ENTER"; case "Tab": return "TAB"; case "Backspace": return "RETROCESO"; case "CapsLock": return "BLOQ MAYÚS"; case "Escape": return "ESC";
                case "UpArrow": return "FLECHA ARRIBA"; case "DownArrow": return "FLECHA ABAJO"; case "LeftArrow": return "FLECHA IZQ."; case "RightArrow": return "FLECHA DER.";
            }
            if (n.StartsWith("Keypad")) return "NUM " + n.Substring(6).ToUpper();
            return n.ToUpper();
        }
    }
}
