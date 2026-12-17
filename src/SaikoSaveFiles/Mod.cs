// Saiko no sutoka - Save Files: guarda y carga la partida (botones en el menú de pausa y en el menú principal de New Menu).
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SaikoSaveFiles.Mod), "Saiko Save Files", "1.0.0", "Angel")]
[assembly: MelonGame("Habupain", "Saiko no sutoka")]

namespace SaikoSaveFiles
{
    public class Mod : MelonMod
    {
        Il2Cpp.PlayerController jugador; float proxima;
        public override void OnInitializeMelon()
        {
            SaikoComun.Guardado.GuardarAhora = () => Guardado.Guardar(Object.FindObjectOfType<Il2Cpp.PlayerController>());
            SaikoComun.Guardado.CargarPartida = () => Guardado.PrepararCarga();
            SaikoComun.Guardado.HayPartida = () => Guardado.Existe;
        }
        public override void OnSceneWasLoaded(int i, string n) { jugador = null; Guardado.NuevaEscena(); Guardado.PonerDificultad(); }
        public override void OnUpdate()
        {
            if (jugador == null && Time.time >= proxima) { proxima = Time.time + 0.5f; jugador = Object.FindObjectOfType<Il2Cpp.PlayerController>(); }
            if (jugador != null) Guardado.AplicarSiHayCarga(jugador);
        }
    }
}

// al cargar se juega en la dificultad de la partida guardada, no en la última elegida en el menú
[HarmonyLib.HarmonyPatch(typeof(Il2Cpp.MainMenuManager), nameof(Il2Cpp.MainMenuManager.PlayGame))]
static class ParcheJugar { static void Prefix() => SaikoSaveFiles.Guardado.PonerDificultad(); }
