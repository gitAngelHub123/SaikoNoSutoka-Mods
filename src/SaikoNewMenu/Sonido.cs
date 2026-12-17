// Volúmenes separados: objetos (efectos), música y voces. Cada fuente de audio se clasifica una vez
// y su volumen = volumen original × el del grupo. Si el juego cambia el volumen (fundidos), se toma como nuevo original.
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SaikoNewMenu
{
    internal static class Sonido
    {
        internal static MelonPreferences_Entry<int> Objetos, Musica, Voces;
        class Info { public int grupo; public float original, aplicado; }
        static readonly Dictionary<int, Info> fuentes = new();
        static float proxima;

        internal static void Iniciar(MelonPreferences_Category cat)
        {
            Objetos = cat.CreateEntry("VolumenObjetos", 100); Musica = cat.CreateEntry("VolumenMusica", 100); Voces = cat.CreateEntry("VolumenVoces", 100);
        }
        internal static void NuevaEscena() => fuentes.Clear();

        static int Clasificar(AudioSource a)
        {
            for (var t = a.transform; t != null; t = t.parent)
            {
                var n = t.name.ToLower();
                foreach (var mb in t.GetComponents<MonoBehaviour>()) { var tn = mb.GetIl2CppType().Name; if (tn.Contains("Voice") || tn.Contains("LipSync") || tn == "YandereSounds") return 2; }
                if (n.Contains("music") || n.Contains("musica") || n.Contains("bgm") || n.Contains("ambien") || n.Contains("soundtrack")) return 1;
                if (n.Contains("voice") || n.Contains("voz") || n.Contains("dialog") || n.Contains("lipsync")) return 2;
            }
            if (a.loop && a.clip != null && a.clip.length > 40f && a.spatialBlend < 0.2f) return 1;   // pistas largas en 2D = música
            return 0;
        }

        internal static void Actualizar()
        {
            if (Time.realtimeSinceStartup < proxima) return;
            proxima = Time.realtimeSinceStartup + 0.5f;
            float[] m = { Objetos.Value / 100f, Musica.Value / 100f, Voces.Value / 100f };
            foreach (var a in Object.FindObjectsOfType<AudioSource>())
            {
                int id = a.GetInstanceID();
                if (!fuentes.TryGetValue(id, out var i)) { i = new Info { grupo = Clasificar(a), original = a.volume }; i.aplicado = i.original; fuentes[id] = i; }
                if (!Mathf.Approximately(a.volume, i.aplicado)) i.original = a.volume;   // el juego lo cambió
                i.aplicado = i.original * m[i.grupo];
                if (!Mathf.Approximately(a.volume, i.aplicado)) a.volume = i.aplicado;
            }
        }
    }
}
