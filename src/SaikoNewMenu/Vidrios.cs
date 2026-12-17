// Las ventanas usan un material claro y casi opaco que brilla como un foco. Las que dan afuera se quedan así;
// las interiores (con techo a los dos lados) pasan a vidrio transparente para ver venir a Saiko.
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SaikoNewMenu
{
    internal static class Vidrios
    {
        internal static MelonPreferences_Entry<bool> Transparentes;
        static readonly List<(Renderer r, Material original)> interiores = new(); static Material claro; static float revisarEn = -1; static bool listo, puesto;
        internal static void NuevaEscena() { interiores.Clear(); revisarEn = -1; listo = puesto = false; }

        // piso caminable del mismo nivel a ese lado (el patio está más abajo, a -1 m, y afuera del segundo piso no hay nada)
        static bool Piso(Vector3 c, Vector3 lado)
        {
            float nivel = c.y < 3.95f ? 0f : c.y < 7.95f ? 4f : 8f;
            foreach (float d in new[] { 0.9f, 1.5f, 2.2f })
            {
                var p = new Vector3(c.x, nivel + 0.1f, c.z) + lado * d;
                if (UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 0.9f, -1) && Mathf.Abs(h.position.y - nivel) < 0.35f && Vector3.Dot(h.position - new Vector3(c.x, h.position.y, c.z), lado) > 0.25f) return true;
            }
            return false;
        }
        static bool Interior(Renderer r)
        {
            var b = r.bounds; var n = b.size.x < b.size.z ? Vector3.right : Vector3.forward; if (b.center.y > 7.95f) return false;
            return Piso(b.center, n) && Piso(b.center, -n);
        }
        internal static void CadaCuadro(Il2Cpp.PlayerController j)
        {
            if (j == null || !j.gameObject.activeInHierarchy) return;
            if (!listo)
            {
                if (revisarEn < 0) { revisarEn = Time.time + 0.5f; return; } if (Time.time < revisarEn) return; listo = true; int fuera = 0; var planos = new SortedDictionary<string, int>();
                var todos = new List<(Renderer r, Material m, Vector3 c, bool enX, bool dentro)>();
                foreach (var r in Resources.FindObjectsOfTypeAll<MeshRenderer>())
                {
                    if (!r.gameObject.scene.IsValid()) continue; var m = r.sharedMaterial; if (m == null) continue;
                    if (!m.name.StartsWith("SHW_Glass_01") && !m.name.StartsWith("KR_Glass_01Door") && !(m.name.StartsWith("Robot_Color") && (r.name.StartsWith("glass") || r.name.StartsWith("Window")))) continue;
                    var b = r.bounds; todos.Add((r, m, b.center, b.size.x < b.size.z, Interior(r)));
                }
                foreach (var v in todos)
                {
                    bool dentro = v.dentro;   // un mueble puede tapar el piso junto a una hoja: si su vecina del mismo muro es interior, esta también
                    if (!dentro) foreach (var o in todos) if (o.dentro && o.enX == v.enX && Mathf.Abs(o.c.y - v.c.y) < 2.2f && Mathf.Abs(v.enX ? o.c.x - v.c.x : o.c.z - v.c.z) < 0.25f && Mathf.Abs(v.enX ? o.c.z - v.c.z : o.c.x - v.c.x) < 3.2f) { dentro = true; break; }
                    string pl = (dentro ? "dentro " : "fuera ") + (v.enX ? "x=" + Mathf.RoundToInt(v.c.x) : "z=" + Mathf.RoundToInt(v.c.z)); planos.TryGetValue(pl, out var cu); planos[pl] = cu + 1;
                    if (!dentro) { fuera++; continue; } interiores.Add((v.r, v.m));
                    if (claro == null && v.m.name.StartsWith("SHW_Glass_01Night")) claro = new Material(v.m) { name = "SaikoMods_vidrio", color = new Color(0.55f, 0.65f, 0.9f, 0.06f), hideFlags = HideFlags.HideAndDontSave };
                }
                MelonLogger.Msg($"Vidrios: {interiores.Count} interiores y {fuera} que dan afuera");
                if (System.IO.Directory.GetFiles(MelonLoader.Utils.MelonEnvironment.ModsDirectory, "SaikoMods_prueba*.txt").Length > 0) foreach (var kv in planos) MelonLogger.Msg($"Vidrios: {kv.Key}: {kv.Value}");
            }
            if (puesto == Transparentes.Value || claro == null) return; puesto = Transparentes.Value;
            foreach (var (r, o) in interiores) if (r != null) r.sharedMaterial = puesto ? claro : o;
        }
    }
}
