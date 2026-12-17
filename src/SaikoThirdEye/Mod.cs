// Saiko no sutoka - Third Eye: un ojo arriba al centro que se abre cuando Saiko te mira y tú no la ves.
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SaikoThirdEye.Mod), "Saiko Third Eye", "1.0.0", "Angel")]
[assembly: MelonGame("Habupain", "Saiko no sutoka")]

namespace SaikoThirdEye
{
    public class Mod : MelonMod
    {
        Il2Cpp.PlayerController jugador; float proxima;
        public override void OnInitializeMelon()
        {
            var c = MelonPreferences.CreateCategory("SaikoThirdEye");
            TercerOjo.Iniciar(c);
            SaikoComun.Registro.SiNo("Third Eye", "Third Eye (ojo que avisa)", TercerOjo.Activado);
        }
        public override void OnSceneWasLoaded(int i, string n) { jugador = null; TercerOjo.NuevaEscena(); }
        public override void OnUpdate()
        {
            if (jugador == null && Time.time >= proxima) { proxima = Time.time + 1f; jugador = Object.FindObjectOfType<Il2Cpp.PlayerController>(); }
            if (jugador != null) TercerOjo.Actualizar();
            TercerOjo.Mostrar(jugador != null && jugador.gameObject.activeInHierarchy);
        }
    }
}
