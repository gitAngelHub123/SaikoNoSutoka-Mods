// Aspecto de los videos originales: azul saturado, fondo desenfocado, cámara inclinada, líneas de velocidad, estática, cámara lenta, planos de detalle y luces que solo tocan a los personajes.
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using PP = UnityEngine.PostProcessing;

namespace SaikoComun
{
    public static partial class Cine
    {
        public const int CapaPersonajes = 16;   // la de Saiko en el juego
        static PP.PostProcessingProfile perfil; static PP.ColorGradingModel.Settings colorAntes; static PP.DepthOfFieldModel.Settings dofAntes; static PP.VignetteModel.Settings vinAntes; static bool colorOn, dofOn, vinOn, aspectoPuesto; static PP.MotionBlurModel mbl; static bool mbOn;
        static readonly List<(GameObject g, int capa)> capas = new();
        static Actor focoEn; static HumanBodyBones focoHueso; static float focoAp, focoFijo, focoAhora;
        static float rollo, rolloDe, rolloA, rolloT0, rolloDur;
        static RawImage lineasUI, ruidoUI, destelloUI; static readonly Texture2D[] lineasTx = new Texture2D[4]; static Texture2D ruidoTx; static float lineasA, lineasMeta, ruidoHasta, golpeT0 = -9, golpeDur; static Color golpeC;
        static Actor camH; static HumanBodyBones camHueso; static Vector3 camHDe, camHMira; static bool camHMundo;
        static float tiempoMeta = 1;

        // la escena se ve igual en cualquier computador: las luces por píxel y las sombras con que se armó (de fábrica el juego usa 30 luces y los ojos se queman)
        static int lucesAntes = -1; static ShadowQuality sombrasAntes; static bool aoAntes;
        static void FijarCalidad() { if (lucesAntes >= 0) return; lucesAntes = QualitySettings.pixelLightCount; sombrasAntes = QualitySettings.shadows; QualitySettings.pixelLightCount = 8; QualitySettings.shadows = ShadowQuality.All; }
        static void DevolverCalidad() { if (lucesAntes < 0) return; QualitySettings.pixelLightCount = lucesAntes; QualitySettings.shadows = sombrasAntes; lucesAntes = -1; }
        static void QuitarAspecto()
        {
            DevolverCalidad();
            if (fpsAntes != int.MinValue) { Application.targetFrameRate = fpsAntes; QualitySettings.vSyncCount = vsAntes; fpsAntes = int.MinValue; }
            if (perfil != null && aspectoPuesto) { try { perfil.colorGrading.settings = colorAntes; perfil.colorGrading.enabled = colorOn; perfil.depthOfField.settings = dofAntes; perfil.depthOfField.enabled = dofOn; perfil.vignette.settings = vinAntes; perfil.vignette.enabled = vinOn; perfil.ambientOcclusion.enabled = aoAntes; if (mbl != null) mbl.enabled = mbOn; } catch (Exception e) { MelonLogger.Warning("Cine: aspecto: " + e.Message); } }
            QuitarPelicula(); perfil = null; aspectoPuesto = false; foreach (var (g, c) in capas) if (g != null) g.layer = c; capas.Clear(); focoEn = null; camH = null; rollo = rolloDe = rolloA = 0; lineasA = lineasMeta = 0; ruidoHasta = 0; golpeT0 = -9; if (tiempoMeta != 1) { tiempoMeta = 1; Time.timeScale = 1; }
        }
        static void PonerAspecto(float sat, float con, float exp, float temp, float tono)
        {
            if (!aspectoPuesto)
            {
                var b = Camera.main.GetComponent<PP.PostProcessingBehaviour>(); if (b == null || b.profile == null) { MelonLogger.Warning("Cine: la cámara no tiene perfil de imagen"); return; }
                perfil = b.profile; colorAntes = perfil.colorGrading.settings; colorOn = perfil.colorGrading.enabled; dofAntes = perfil.depthOfField.settings; dofOn = perfil.depthOfField.enabled; vinAntes = perfil.vignette.settings; vinOn = perfil.vignette.enabled; aoAntes = perfil.ambientOcclusion.enabled; perfil.ambientOcclusion.enabled = true; mbl = perfil.motionBlur; mbOn = mbl != null && mbl.enabled; aspectoPuesto = true;
            }
            if (!colorOn) perfil.colorGrading.settings = PP.ColorGradingModel.Settings.defaultSettings; perfil.colorGrading.enabled = true; var s = perfil.colorGrading.settings; var k = s.basic; k.saturation = sat; k.contrast = con; k.postExposure = exp; k.temperature = temp; k.hueShift = tono; k.tint = 0; s.basic = k; perfil.colorGrading.settings = s; if (mbl != null) mbl.enabled = false;
            foreach (var a in actores.Values) EnCapa(a);
        }
        // todos los personajes en la misma capa, para iluminarlos aparte del colegio
        static void EnCapa(Actor a) { if (!aspectoPuesto || a.G == null) return; foreach (var r in a.G.GetComponentsInChildren<Renderer>(true)) if (r.gameObject.layer != CapaPersonajes && r.gameObject.layer != 16) { capas.Add((r.gameObject, r.gameObject.layer)); r.gameObject.layer = CapaPersonajes; } }
        static void Enfocar()
        {
            if (!aspectoPuesto || perfil == null) return; bool on = focoEn != null || focoFijo > 0; if (perfil.depthOfField.enabled != on) perfil.depthOfField.enabled = on; if (!on) return;
            float d = focoFijo; if (focoEn != null && focoEn.G != null) { var h = focoEn.A != null ? HuesoDe(focoEn, focoHueso) : focoEn.G.transform; if (h != null) d = Vector3.Dot(h.position - Camera.main.transform.position, Camera.main.transform.forward) - (focoHueso == HumanBodyBones.Head && focoEn.A != null ? 0.12f : 0); } d = Mathf.Max(0.12f, d); if (Reloj - focoViajeT0 < focoViajeDur) d = Mathf.Lerp(focoDe, d, Mathf.SmoothStep(0, 1, (Reloj - focoViajeT0) / focoViajeDur)); focoAhora = d;
            var s = perfil.depthOfField.settings; s.focusDistance = d; s.aperture = focoAp; s.useCameraFov = false; s.focalLength = 60f; s.kernelSize = PP.DepthOfFieldModel.KernelSize.Large; perfil.depthOfField.settings = s;
        }
        // después de colocar la cámara: plano de detalle pegado a un hueso, e inclinación
        static void CamaraFina(Camera cam)
        {
            if (camH != null && camH.G != null)
            {
                var h = HuesoDe(camH, camHueso); if (h != null) { var q = camH.G.transform.rotation; var m = h.position + q * camHMira; var p = m + q * camHDe; if (temblor > 0) p += UnityEngine.Random.insideUnitSphere * temblor; cam.transform.position = p; cam.transform.rotation = Quaternion.LookRotation(m - p); }
            }
            rollo = rolloDur <= 0 ? rolloA : Mathf.Lerp(rolloDe, rolloA, Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - rolloT0) / rolloDur))); if (rollo != 0) cam.transform.rotation *= Quaternion.Euler(0, 0, rollo);
        }
        // ---------- dibujos sobre la pantalla ----------
        static void CrearCapasUI()
        {
            if (lineasUI != null || lienzo == null) return; for (int k = 0; k < lineasTx.Length; k++) if (lineasTx[k] == null) lineasTx[k] = Lineas(k + 11); if (ruidoTx == null) { const int L = 256; ruidoTx = new Texture2D(L, L, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat }; var az = new System.Random(3); var px = new Color32[L * L]; for (int y = 0; y < L; y++) { float f = (float)az.NextDouble(); for (int x = 0; x < L; x++) { byte v = (byte)(az.NextDouble() * 255 * (0.4f + 0.6f * f)); px[y * L + x] = new Color32(v, v, v, (byte)(f > 0.55f ? 235 : 90)); } } ruidoTx.SetPixels32(px); ruidoTx.Apply(); }
            lineasUI = Lienzo.Imagen(lienzo.transform, "lineas", lineasTx[0], 0, 0, 2100, 1190); ruidoUI = Lienzo.Imagen(lienzo.transform, "ruido", ruidoTx, 0, 0, 1920, 1080); destelloUI = Lienzo.Imagen(lienzo.transform, "golpe", Blanco(), 0, 0, 4000, 2400); lineasUI.color = ruidoUI.color = destelloUI.color = new Color(1, 1, 1, 0); foreach (var r in new[] { destelloUI, ruidoUI, lineasUI }) r.transform.SetAsFirstSibling();
        }
        static Texture2D Lineas(int semilla)
        {
            const int W = 640, H = 360; var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; var az = new System.Random(semilla); const int N = 150; const int B = 4096; var desde = new float[B]; var borde = new float[B]; var ancho = new float[B]; for (int i = 0; i < B; i++) desde[i] = 9;
            for (int i = 0; i < N; i++) { int c = az.Next(B); float an = (0.004f + 0.016f * (float)Math.Pow(az.NextDouble(), 2.5)) * B / (2 * Mathf.PI), ini = 0.62f + 0.5f * (float)az.NextDouble(); for (int k = -(int)an; k <= (int)an; k++) { int b = (c + k + B) % B; if (ini < desde[b]) { desde[b] = ini; borde[b] = Mathf.Abs(k); ancho[b] = an; } } }
            var px = new Color32[W * H]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float u = (x - W / 2f) / (W / 2f), v = (y - H / 2f) / (H / 2f), r = Mathf.Sqrt(u * u + v * v); int b = (int)((Mathf.Atan2(v * 0.5625f, u) / (2 * Mathf.PI) + 1) * B) % B; float a = r < desde[b] ? 0 : Mathf.Clamp01((ancho[b] * Mathf.Clamp01((r - desde[b]) * 2.2f) - borde[b]) / 2.5f); px[y * W + x] = new Color(1, 1, 1, a * 0.85f);
            }
            t.SetPixels32(px); t.Apply(); return t;
        }
        static void PantallaFina(float dt)
        {
            if (lineasUI == null) return; lineasA = Mathf.MoveTowards(lineasA, lineasMeta, Time.unscaledDeltaTime * 9); lineasUI.color = new Color(0.86f, 0.92f, 1, lineasA); if (lineasA > 0) { int k = (int)(RelojReal * 15); lineasUI.texture = lineasTx[k % 4]; float e = 1 + 0.05f * Mathf.Sin(k * 2.1f); lineasUI.rectTransform.localScale = new Vector3((k / 4) % 2 == 0 ? e : -e, (k / 8) % 2 == 0 ? e : -e, 1); }
            bool ru = Reloj < ruidoHasta; ruidoUI.color = new Color(1, 1, 1, ru ? 0.55f + 0.4f * UnityEngine.Random.value : 0); if (ru) ruidoUI.uvRect = new Rect(UnityEngine.Random.value, UnityEngine.Random.value, 1.4f, 0.5f + UnityEngine.Random.value);
            float g = golpeDur <= 0 ? 1 : (RelojReal - golpeT0) / golpeDur; destelloUI.color = new Color(golpeC.r, golpeC.g, golpeC.b, g >= 1 ? 0 : (1 - g) * golpeC.a);
        }

        static bool OrdenAspecto(string[] p, Func<int, string> R, Func<int, float, float> O)
        {
            switch (p[0])
            {
                case "aspecto": PonerAspecto(O(1, 1.15f), O(2, 1.08f), O(3, 0), O(4, 0), O(5, 0)); return true;   // aspecto saturación contraste exposición temperatura tono
                // enfoca personaje Hueso apertura  |  enfoca distancia apertura  |  enfoca no
                case "enfoca_suave": { focoDe = focoAhora; focoViajeT0 = Reloj; focoViajeDur = N(p[4]); focoEn = Act(p[1]); focoHueso = Hueso(p[2]); focoFijo = 0; focoAp = N(p[3]); return true; }   // enfoca_suave personaje hueso apertura segundos: el foco viaja
                case "enfoca": if (p[1] == "no") { focoEn = null; focoFijo = 0; } else if (float.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d)) { focoEn = null; focoFijo = d; focoAp = O(2, 2.8f); } else { focoEn = Act(p[1]); focoHueso = p.Length > 2 ? Hueso(p[2]) : HumanBodyBones.Head; focoAp = O(3, 2.8f); focoFijo = 0; } return true;
                case "giro_cam": rolloDe = rollo; rolloA = N(p[1]); rolloT0 = Reloj; rolloDur = O(2, 0); return true;   // cámara inclinada, en grados
                case "rapidas": CrearCapasUI(); lineasMeta = N(p[1]); return true;   // líneas de velocidad 0 a 1
                case "estatica": CrearCapasUI(); ruidoHasta = Reloj + N(p[1]); return true;
                case "golpe": CrearCapasUI(); golpeT0 = RelojReal; golpeDur = N(p[1]); golpeC = p.Length > 5 ? new Color(N(p[2]), N(p[3]), N(p[4]), N(p[5])) : new Color(1, 1, 1, 0.9f); return true;   // destello de pantalla
                case "tiempo": tiempoMeta = N(p[1]); Time.timeScale = tiempoMeta; return true;   // cámara lenta
                case "franjas_no": sinFranjas = true; return true;
                case "cuadros": if (fpsAntes == int.MinValue) { fpsAntes = Application.targetFrameRate; vsAntes = QualitySettings.vSyncCount; } QualitySettings.vSyncCount = 0; Application.targetFrameRate = (int)N(p[1]); return true;   // los videos originales van a 30
                // plano de detalle: camh personaje Hueso dx dy dz fov [mirax miray miraz]   (en los ejes del personaje, desde el hueso)
                case "camh": { camH = Act(p[1]); camHueso = Hueso(p[2]); camHDe = new Vector3(N(p[3]), N(p[4]), N(p[5])); camHMira = new Vector3(O(7, 0), O(8, 0), O(9, 0)); var t = Camera.main.transform; Camara(t.position, t.position + t.forward, O(6, 35), 0); camH = Act(p[1]); return true; }
                // luz que solo toca a los personajes: luzp nombre x y z r g b fuerza alcance  |  luzp nombre (quitar)
                case "luzp": { var q = new string[p.Length]; Array.Copy(p, q, p.Length); Luz(q); if (p.Length > 2) { luces[p[1]].cullingMask = 1 << CapaPersonajes; luces[p[1]].shadows = O(10, 0) > 0 ? LightShadows.Hard : LightShadows.None; } return true; }
                // luz para personajes que sigue a un hueso: luzh nombre personaje Hueso dx dy dz r g b fuerza alcance
                case "luzh": { if (luces.TryGetValue(p[1], out var v) && v != null) Object.Destroy(v.gameObject); var a = Act(p[2]); var h = HuesoDe(a, Hueso(p[3])); var l = new GameObject("SaikoMods_luz_" + p[1]).AddComponent<Light>(); l.type = LightType.Point; l.renderMode = LightRenderMode.ForcePixel; l.shadows = LightShadows.None; l.cullingMask = 1 << CapaPersonajes; l.color = new Color(N(p[7]), N(p[8]), N(p[9])); l.intensity = N(p[10]); l.range = N(p[11]); l.transform.position = h.position + a.G.transform.rotation * new Vector3(N(p[4]), N(p[5]), N(p[6])); l.transform.SetParent(a.G.transform, true); luces[p[1]] = l; return true; }
                // luz del cielo durante la escena: cielo_luz r g b fuerza   y   ambiente normal con "ambiente"
                case "cielo_luz": { GuardarHora(); foreach (var (l, _, _, _, _) in soles) if (l != null) { l.color = new Color(N(p[1]), N(p[2]), N(p[3])); l.intensity = N(p[4]); } return true; }
                case "capa": EnCapa(Act(p[1])); return true;
                case "animador_de": { var a = Act(p[1]); if (a.Nombre == "ella" && animadorElla == null) animadorElla = a.A.runtimeAnimatorController; a.A.runtimeAnimatorController = p[2] == "suyo" ? animadorElla : Act(p[2]).A.runtimeAnimatorController; a.A.Rebind(); return true; }
            }
            return false;
        }
        static RuntimeAnimatorController animadorElla; static bool sinFranjas; static int fpsAntes = int.MinValue, vsAntes;
    }
}
