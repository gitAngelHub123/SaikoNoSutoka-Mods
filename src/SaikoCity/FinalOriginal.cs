// Final original del juego (video "saikoending"): cuando el senpai huye, detrás solo hay neblina. Aquí se dibuja la ciudad ENCIMA del video, cuadro a cuadro.
// El video del creador no se toca ni se copia: el archivo solo trae las capas de la ciudad, ya recortadas por el techo, los árboles, la mano y el senpai.
using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using MelonLoader;
using UnityEngine;
using UnityEngine.Video;

namespace SaikoCity
{
    internal static class FinalOriginal
    {
        static VideoPlayer video; static float proxima; static bool activo, fallo, enganchado; static Task<byte[]> leyendo; static byte[] datos; static int pos, inicio, cuantos, X, Y, W, H, subidas, puesta = -2; static string clip; static Texture2D[] capas; static Texture2D vista, vacia; static GameObject imagen; static Camera.CameraCallback gancho;
        internal static int Puesta => puesta;
        internal static void Olvidar() { Soltar(); video = null; fallo = false; }

        internal static void Actualizar(bool activada)
        {
            if (fallo) return;
            try
            {
                if (video == null) { if (Time.unscaledTime < proxima) return; proxima = Time.unscaledTime + 1f; foreach (var v in UnityEngine.Object.FindObjectsOfType<VideoPlayer>()) if (v.renderMode == VideoRenderMode.RenderTexture) video = v; if (video == null) return; }
                bool toca = activada && video.isPlaying && video.clip != null && video.clip.name == "saikoending"; if (!toca) { if (activo && !video.isPlaying || activo && !activada) Soltar(); return; }
                if (!activo) { activo = true; string r = SaikoComun.Recursos.Ruta("SaikoCity", "final_original.scf"); leyendo = Task.Run(() => { using var g = new GZipStream(File.OpenRead(r), CompressionMode.Decompress); using var m = new MemoryStream(160 << 20); g.CopyTo(m); return m.ToArray(); }); return; }
                if (datos == null) { if (!leyendo.IsCompleted) return; datos = leyendo.Result; leyendo = null; Cabecera(); return; }
                if (subidas < cuantos) { capas[subidas] = Textura(datos, pos + subidas * W * H); if (++subidas == cuantos) { datos = Array.Empty<byte>(); Montar(); } }   // una por cuadro: no se nota
            }
            catch (Exception e) { fallo = true; Soltar(); MelonLogger.Error("Ciudad en el final original: " + e); }
        }
        static void Cabecera()
        {
            if (datos.Length < 40 || datos[0] != 'S' || datos[1] != 'C' || datos[2] != 'F' || datos[3] != '1') throw new Exception("archivo ilegible"); int n = BitConverter.ToInt32(datos, 4); clip = System.Text.Encoding.ASCII.GetString(datos, 8, n); pos = 8 + n; int E() { pos += 4; return BitConverter.ToInt32(datos, pos - 4); }
            inicio = E(); cuantos = E(); X = E(); Y = E(); W = E(); H = E(); capas = new Texture2D[cuantos]; subidas = 0;
        }
        static Texture2D Textura(byte[] b, int desde)
        {
            var t = new Texture2D(W, H, TextureFormat.BC7, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; var p = GCHandle.Alloc(b, GCHandleType.Pinned);
            try { t.LoadRawTextureData(p.AddrOfPinnedObject() + desde, W * H); } finally { p.Free(); } t.Apply(false, false); return t;
        }
        // una imagen más, justo encima del video y debajo de los subtítulos y del botón SALTAR
        static void Montar()
        {
            vacia = Textura(new byte[W * H], 0); vista = Textura(new byte[W * H], 0); UnityEngine.UI.RawImage v = null; foreach (var r in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.RawImage>()) if (r.texture != null && video.targetTexture != null && r.texture.Pointer == video.targetTexture.Pointer) v = r; if (v == null) throw new Exception("no encontré la imagen del video");
            imagen = new GameObject("SaikoMods_CiudadFinal"); imagen.transform.SetParent(v.transform.parent, false); imagen.transform.SetSiblingIndex(v.transform.GetSiblingIndex() + 1); var ri = imagen.AddComponent<UnityEngine.UI.RawImage>(); ri.texture = vista; ri.raycastTarget = false;
            var a = v.rectTransform; var q = ri.rectTransform; q.anchorMin = a.anchorMin; q.anchorMax = a.anchorMax; q.pivot = new Vector2(0, 1); q.localScale = a.localScale; var m = a.rect; float ex = m.width / 1920f, ey = m.height / 1080f; q.anchorMin = q.anchorMax = new Vector2(0.5f, 0.5f); q.sizeDelta = new Vector2(W * ex, H * ey); q.localPosition = a.localPosition + Vector3.Scale(new Vector3(m.xMin + X * ex, m.yMax - Y * ey, 0), a.localScale);
            puesta = -1; if (!enganchado) { enganchado = true; gancho = (Action<Camera>)AntesDeDibujar; Camera.onPreRender = Camera.onPreRender == null ? gancho : Il2CppSystem.Delegate.Combine(Camera.onPreRender, gancho).Cast<Camera.CameraCallback>(); } MelonLogger.Msg($"Final original: ciudad lista en el cuadro {video.frame} ({cuantos} capas desde el {inicio})");
        }
        // se elige la capa después de que el juego actualizó el video y antes de dibujar: así nunca va un cuadro atrasada
        static void AntesDeDibujar(Camera c) { if (imagen == null || video == null) return; int k = (int)video.frame - inicio; if (k < 0 || k >= cuantos) k = -1; if (k == puesta) return; puesta = k; Graphics.CopyTexture(k < 0 ? vacia : capas[k], vista); }
        static void Soltar()
        {
            activo = false; datos = null; leyendo = null; if (imagen != null) UnityEngine.Object.Destroy(imagen); imagen = null; if (capas != null) foreach (var t in capas) if (t != null) UnityEngine.Object.Destroy(t); capas = null; if (vista != null) UnityEngine.Object.Destroy(vista); if (vacia != null) UnityEngine.Object.Destroy(vacia); vista = vacia = null; puesta = -2; subidas = 0;
        }
    }
}
