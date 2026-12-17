// Mod Third Eye: un ojo arriba al centro que se abre (con animación de párpados) cuando Saiko te mira y tú no la ves. Diseño propio en pixel art rojo (arte/ojo_clasico.py).
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SaikoThirdEye
{
    internal static class TercerOjo
    {
        internal static MelonPreferences_Entry<bool> Activado;
        static float apertura, objetivo; static float proxima; static bool detectado;

        internal static void Iniciar(MelonPreferences_Category cat) { Activado = cat.CreateEntry("TercerOjo", true, "Third Eye: ojo que avisa si Saiko te mira y no la ves"); }
        internal static void NuevaEscena() { apertura = 0; detectado = false; }

        // se abre cuando Saiko te está mirando y tú no la ves: está a tu espalda, fuera de la pantalla, o tan lejos que no se distingue
        static readonly HashSet<string> NoMira = new() { "KnockedOut", "GetsPushedDown", "GetStunned", "FallFaceDown", "Intro" };
        internal static float Cono = 55f, LejosMax = 70f, SeDistingue = 18f; internal static string Detalle = "";
        static Il2Cpp.YandereController[] ellas = System.Array.Empty<Il2Cpp.YandereController>(); static float buscar;

        internal static void Actualizar()
        {
            if (!Activado.Value) return;
            if (Time.realtimeSinceStartup >= proxima)
            {
                proxima = Time.realtimeSinceStartup + 0.1f; bool antes = detectado; detectado = false; var cam = Camera.main;
                if (Time.realtimeSinceStartup >= buscar) { buscar = Time.realtimeSinceStartup + 1.5f; ellas = Object.FindObjectsOfType<Il2Cpp.YandereController>(); }
                if (cam != null && !SaikoComun.Cine.Activo) foreach (var y in ellas) if (y != null && y.gameObject.activeInHierarchy && Vigila(y, cam)) { detectado = true; break; }
                if (detectado != antes) MelonLogger.Msg($"Third Eye: {(detectado ? "se abre" : "se cierra")}: {Detalle}");
            }
            objetivo = detectado ? 1f : 0f;
            // se abre rápido (susto) y se cierra lento
            apertura = Mathf.MoveTowards(apertura, objetivo, Time.unscaledDeltaTime * (detectado ? 5f : 1.6f));
        }
        static bool Vigila(Il2Cpp.YandereController y, Camera cam)
        {
            if (!y.enabled || y.anim == null || !y.anim.enabled) { Detalle = "apagada"; return false; } var ia = y.GetComponent<Il2Cpp.YandereAI>(); if (ia != null && (!ia.enabled || NoMira.Contains(ia.currentState.ToString()))) { Detalle = "no mira"; return false; }
            var h = y.anim.GetBoneTransform(HumanBodyBones.Head); var oi = y.anim.GetBoneTransform(HumanBodyBones.LeftEye); var od = y.anim.GetBoneTransform(HumanBodyBones.RightEye); if (h == null) return false;
            var ojos = oi != null && od != null ? (oi.position + od.position) / 2 : h.position + Vector3.up * 0.08f; var cara = oi != null && od != null ? Vector3.Cross(od.position - oi.position, Vector3.up).normalized : y.transform.forward; if (Vector3.Dot(cara, y.transform.forward) < -0.5f) cara = -cara;
            var yo = cam.transform.position; var d = yo - ojos; float lejos = d.magnitude, ang = Vector3.Angle(cara, d); if (lejos > LejosMax || ang > Cono || !Despejado(ojos, yo, y)) { Detalle = $"no te mira ({lejos:0.0} m, {ang:0}°)"; return false; }
            // ¿la ves? basta con que una parte del cuerpo esté en pantalla, sin nada delante y a una distancia en que se distinga
            if (lejos <= SeDistingue) foreach (var b in new[] { HumanBodyBones.Head, HumanBodyBones.Chest, HumanBodyBones.Hips, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            { var t = y.anim.GetBoneTransform(b); if (t == null) continue; var v = cam.WorldToViewportPoint(t.position); if (v.z > 0 && v.x > 0.01f && v.x < 0.99f && v.y > 0.01f && v.y < 0.99f && Despejado(yo, t.position, y)) { Detalle = $"te mira, pero la ves ({lejos:0.0} m)"; return false; } }
            Detalle = $"te mira y no la ves ({lejos:0.0} m, {ang:0}°)"; return true;
        }
        // línea libre entre dos puntos. Las ventanas del juego chocan como si fueran pared entera: se mira si el rayo pasa a la altura del vidrio
        static bool Despejado(Vector3 a, Vector3 b, Il2Cpp.YandereController y)
        {
            var o = a; for (int k = 0; k < 14; k++)
            {
                var d = b - o; float l = d.magnitude; if (l < 0.05f || !Physics.Raycast(o, d / l, out var h, l, ~0, QueryTriggerInteraction.Ignore)) return true; var c = h.collider; bool pasa = c.GetComponentInParent<Il2Cpp.PlayerController>() != null || c.transform.IsChildOf(y.transform) || c.name.StartsWith("SaikoMods_");
                if (!pasa) { float alto = Mathf.Repeat(h.point.y - 0.09f, 4f); var t = c.transform; for (int n = 0; n < 2 && t != null && !pasa; n++, t = t.parent) pasa = t.name.Contains("lass") || (t.name.Contains("indow") && !t.name.StartsWith("HallWay") && alto > 1.25f && alto < 3.35f); }
                if (!pasa) return false; o = h.point + d / l * 0.04f;
            }
            return false;
        }

        // ---------- dibujo: ojo "Clásico" (recursos/ojo.png, 14 cuadros de 80x52), sin suavizar ----------
        const int Cuadros = 14; static GameObject lienzo; static UnityEngine.UI.RawImage imagen; static float proximoIntento, abiertoDesde, parpadeo = -9, proximoParpadeo; static int puesto = -1; static Il2Cpp.HealthManager salud; static float buscarSalud;
        static int Cuadro()
        {
            float t = Time.unscaledTime; if (apertura < 0.99f) { abiertoDesde = t; proximoParpadeo = t + 2.2f; return Mathf.Clamp(Mathf.RoundToInt(apertura * 10), 0, 10); }
            if (t > proximoParpadeo) { parpadeo = t; proximoParpadeo = t + Random.Range(2.2f, 4.5f); }
            float p = (t - parpadeo) / 0.28f; if (p < 1) return Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(p * 2 - 1) * 10), 0, 10);   // parpadeo
            float a = t - abiertoDesde; if (a < 0.7f) return 13;                                                                        // recién te vio: pupila chica
            float m = a % 3.4f; return m < 1.5f ? 10 : m < 2.2f ? 11 : m < 2.7f ? 10 : 12;                                              // mira a los lados
        }
        internal static void Mostrar(bool enPartida)
        {
            try
            {
                if (salud == null && enPartida && Time.realtimeSinceStartup > buscarSalud) { buscarSalud = Time.realtimeSinceStartup + 1f; salud = Object.FindObjectOfType<Il2Cpp.HealthManager>(); }
                bool ver = enPartida && Activado.Value && !SaikoComun.Bolsa.Abierta && !(salud != null && salud.isDead);
                if (lienzo == null || imagen == null)
                {
                    if (!ver || Time.realtimeSinceStartup < proximoIntento) return; proximoIntento = Time.realtimeSinceStartup + 2f; puesto = -1;
                    lienzo = SaikoComun.Lienzo.Crear("SaikoMods_TercerOjo", 90); imagen = SaikoComun.Lienzo.Imagen(lienzo.transform, "ojo", SaikoComun.Recursos.Imagen("SaikoThirdEye", "ojo.png", true), 0, 456, 240, 156);   // 80x52 a 3x exacto
                }
                if (lienzo.activeSelf != ver) lienzo.SetActive(ver); if (!ver) return;
                int k = Cuadro(); if (k != puesto) { puesto = k; imagen.uvRect = new Rect(k / (float)Cuadros, 0, 1f / Cuadros, 1); }
                imagen.color = apertura < 0.05f ? new Color(1, 1, 1, 0.75f) : Color.white; imagen.rectTransform.anchoredPosition = new Vector2(0, 456) + (apertura > 0.99f && Time.unscaledTime - abiertoDesde < 0.35f ? Random.insideUnitCircle * 6f : Vector2.zero);   // sobresalto al abrirse
            }
            catch (System.Exception e) { MelonLogger.Warning("Third Eye: se rehace el ojo: " + e.Message); try { if (lienzo != null) Object.Destroy(lienzo); } catch { } lienzo = null; imagen = null; }
        }
    }
}
