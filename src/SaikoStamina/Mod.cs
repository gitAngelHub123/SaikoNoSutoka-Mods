// Saiko no sutoka - Stamina x8: la stamina se gasta 8 veces más lento (la recuperación no cambia).
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SaikoStamina.Mod), "Saiko Stamina x8", "1.0.0", "Angel")]
[assembly: MelonGame("Habupain", "Saiko no sutoka")]

namespace SaikoStamina
{
    public class Mod : MelonMod
    {
        MelonPreferences_Entry<bool> activa; const float Divisor = 8f;
        Il2Cpp.PlayerController jugador; float anterior = -1f, proxima;

        public override void OnInitializeMelon()
        {
            var c = MelonPreferences.CreateCategory("SaikoStamina");
            activa = c.CreateEntry("Activa", true, "La stamina se gasta más lento");
            SaikoComun.Registro.SiNo("Stamina", "Stamina más lenta", activa);
        }
        public override void OnSceneWasLoaded(int i, string n) { jugador = null; anterior = -1f; }
        public override void OnUpdate()
        {
            if (jugador == null) { if (Time.time < proxima) return; proxima = Time.time + 1f; jugador = Object.FindObjectOfType<Il2Cpp.PlayerController>(); return; }
            float st = jugador.staminaMeter;
            if (activa.Value && anterior >= 0 && st < anterior) { st += (anterior - st) * (1f - 1f / Divisor); jugador.staminaMeter = st; }
            anterior = st;
        }
    }
}
