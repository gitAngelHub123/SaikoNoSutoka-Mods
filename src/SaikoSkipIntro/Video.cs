// Video corto de Saiko en la página ELLA: cuadros JPG de Mods/SaikoSkipIntro/saiko_video a 60 por segundo.
// Se reproduce una vez y se queda en el último cuadro. Una sola textura: se decodifica el cuadro que toca mostrar.
using System.IO;
using MelonLoader;
using UnityEngine;

namespace SaikoSkipIntro
{
    internal static class Video
    {
        const float PorSegundo = 60f;
        static byte[][] cuadros; static Texture2D tex; static int puesto = -1;
        internal static float Duracion => cuadros == null ? 0f : cuadros.Length / PorSegundo;

        internal static void Preparar()
        {
            puesto = -1;
            if (cuadros != null) return;
            try
            {
                var dir = Path.Combine(MelonLoader.Utils.MelonEnvironment.ModsDirectory, "SaikoSkipIntro", "saiko_video");
                if (!Directory.Exists(dir)) return;
                var archivos = Directory.GetFiles(dir, "*.jpg"); if (archivos.Length == 0) return;
                System.Array.Sort(archivos, System.StringComparer.Ordinal);
                var c = new byte[archivos.Length][]; for (int i = 0; i < c.Length; i++) c[i] = File.ReadAllBytes(archivos[i]);
                cuadros = c; MelonLogger.Msg($"Ayuda: video de {c.Length} cuadros listo");
            }
            catch (System.Exception e) { MelonLogger.Warning("Ayuda: sin video, uso la imagen: " + e.Message); }
        }

        internal static Texture2D Cuadro(float segundos)
        {
            if (cuadros == null) return null;
            int i = Mathf.Clamp((int)(segundos * PorSegundo), 0, cuadros.Length - 1);
            if (tex != null && puesto == i) return tex;
            try
            {
                if (tex == null) tex = new Texture2D(2, 2, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                if (!ImageConversion.LoadImage(tex, cuadros[i])) throw new System.Exception("cuadro ilegible");
                if (i == cuadros.Length - 1) MelonLogger.Msg("Ayuda: video terminado, último cuadro fijo");
                puesto = i; return tex;
            }
            catch (System.Exception e) { cuadros = null; MelonLogger.Warning("Ayuda: falló el video, uso la imagen: " + e.Message); return null; }
        }
    }
}
