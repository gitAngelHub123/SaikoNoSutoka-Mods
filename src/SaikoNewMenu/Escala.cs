// Resolución por %: la cámara principal dibuja en una textura al X % de la pantalla, que luego se muestra a pantalla completa
// detrás de la interfaz del juego (los menús y textos quedan siempre a la resolución real).
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

namespace SaikoNewMenu
{
    internal static class Escala
    {
        internal static MelonPreferences_Entry<int> Porcentaje;
        static RenderTexture rt; static Camera cam; static GameObject lienzo; static RawImage imagen;

        internal static void Iniciar(MelonPreferences_Category cat) => Porcentaje = cat.CreateEntry("ResolucionPorcentaje", 100);

        internal static void Actualizar()
        {
            int pct = Mathf.Clamp(Porcentaje.Value, 50, 150);
            var c = Camera.main;
            // solo dentro de la partida: en los menús hay cámaras que no borran el cuadro anterior y dejan estelas
            bool enPartida = Object.FindObjectOfType<Il2Cpp.PlayerController>() is var j && j != null && j.gameObject.activeInHierarchy;
            if (pct == 100 || c == null || !enPartida) { Quitar(); return; }
            int w = Mathf.Max(64, Screen.width * pct / 100), h = Mathf.Max(64, Screen.height * pct / 100);
            if (rt == null || rt.width != w || rt.height != h)
            {
                if (rt != null) { if (cam != null) cam.targetTexture = null; rt.Release(); Object.Destroy(rt); }
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR) { filterMode = FilterMode.Bilinear, antiAliasing = 1 };
                rt.hideFlags = HideFlags.HideAndDontSave;
            }
            if (cam != c) { if (cam != null) cam.targetTexture = null; cam = c; }
            if (cam.targetTexture != rt) cam.targetTexture = rt;
            if (cam.clearFlags != CameraClearFlags.Skybox && cam.clearFlags != CameraClearFlags.SolidColor)
            { var prev = RenderTexture.active; RenderTexture.active = rt; GL.Clear(true, true, Color.black); RenderTexture.active = prev; }
            if (lienzo == null)
            {
                lienzo = new GameObject("SaikoMods_Escala"); Object.DontDestroyOnLoad(lienzo);
                var cv = lienzo.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = -1000;   // detrás de todo
                var go = new GameObject("imagen"); go.transform.SetParent(lienzo.transform, false);
                var r = go.AddComponent<RectTransform>(); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
                imagen = go.AddComponent<RawImage>(); imagen.raycastTarget = false;
            }
            imagen.texture = rt;
            if (!lienzo.activeSelf) lienzo.SetActive(true);
        }

        static void Quitar()
        {
            if (cam != null) { cam.targetTexture = null; cam = null; }
            if (lienzo != null && lienzo.activeSelf) lienzo.SetActive(false);
        }
    }
}
