// Fondo borroso de la ayuda: una foto de la sala (el juego está congelado) que se achica y se agranda por pasos.
using MelonLoader;
using UnityEngine;

namespace SaikoSkipIntro
{
    internal static class Fondo
    {
        static RenderTexture final;
        internal static Texture Textura => final != null && final.IsCreated() ? final : null;

        static RenderTexture Nueva(int w, int h, int prof = 0)
            => new RenderTexture(Mathf.Max(4, w), Mathf.Max(4, h), prof, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        static void Soltar(RenderTexture r) { if (r != null) { r.Release(); Object.Destroy(r); } }

        internal static void Capturar()
        {
            Soltar(final); final = null;
            var cam = Camera.main; if (cam == null) return;
            var antes = cam.targetTexture; int w = Screen.width, h = Screen.height; RenderTexture a = null;
            try
            {
                a = Nueva(w, h, 24); cam.targetTexture = a; cam.Render(); cam.targetTexture = antes;
                // 1/2, 1/4, 1/8, 1/16 y de vuelta: cada paso promedia píxeles vecinos
                foreach (int div in new[] { 2, 4, 8, 16, 32, 16, 8, 4, 2 })
                {
                    var b = Nueva(w / div, h / div); Graphics.Blit(a, b); Soltar(a); a = b;
                }
                final = a; a = null; MelonLogger.Msg("Ayuda: fondo borroso listo");
            }
            catch (System.Exception e) { MelonLogger.Warning("Ayuda: sin fondo borroso: " + e.Message); }
            finally { if (cam != null) cam.targetTexture = antes; Soltar(a); }
        }
    }
}
