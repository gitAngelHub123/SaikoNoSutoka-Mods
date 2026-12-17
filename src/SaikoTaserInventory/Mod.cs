// Saiko no sutoka - Taser + Inventory: una taser recargable con baterías e inventario de 5 espacios (TAB).
using System.Linq;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SaikoTaserInventory.Mod), "Saiko Taser + Inventory", "1.0.0", "Angel")]
[assembly: MelonGame("Habupain", "Saiko no sutoka")]

namespace SaikoTaserInventory
{
    // con el inventario abierto la cámara no sigue al ratón (el juego vuelve a encender MouseLook, así que se frena aquí)
    [HarmonyLib.HarmonyPatch(typeof(Il2Cpp.MouseLook), "Update")]
    static class ParcheCamara { static bool Prefix() => !SaikoComun.Bolsa.Abierta; }

    public class Mod : MelonMod
    {
        Il2Cpp.PlayerController jugador; float proxima;
        public override void OnInitializeMelon()
        {
            var c = MelonPreferences.CreateCategory("SaikoTaser");
            Taser.Iniciar(c);
            var R = typeof(SaikoComun.Registro);
            SaikoComun.Registro.SiNo("Taser", "Taser", Taser.Activada); SaikoComun.Bolsa.HayPantalla = true;
            SaikoComun.Registro.Lista("Taser", "Baterías en el mapa", () => System.Linq.Enumerable.Range(0, 25).Select(x => x.ToString()).ToArray(), () => Mathf.Clamp(Taser.Baterias.Value, 0, 24), v => Taser.Baterias.Value = v);
            SaikoComun.Registro.Tecla("Taser", "Inventario: llave", Taser.TeclaEspacio1);
            SaikoComun.Registro.Tecla("Taser", "Inventario: taser", Taser.TeclaEspacio2);
            SaikoComun.Registro.Tecla("Taser", "Abrir inventario", Taser.TeclaInventario);
            SaikoComun.Registro.Tecla("Taser", "Taser: recoger", Taser.TeclaRecoger);
            SaikoComun.Registro.Tecla("Taser", "Taser: disparar", Taser.TeclaDisparar);
            SaikoComun.Registro.Tecla("Taser", "Taser: recargar", Taser.TeclaRecargar);
            SaikoComun.Bolsa.Ocupan["baterias"] = () => Taser.baterias;
            SaikoComun.Botin.Soltar["taser"] = p => Taser.SoltarTaser(p);
            SaikoComun.Botin.Soltar["bateria"] = p => Taser.Soltar(p);
            SaikoComun.Guardado.Registrar("taser", () => Taser.Estado(), d => Taser.Restaurar(d));
        }
        public override void OnSceneWasLoaded(int i, string n) { jugador = null; Taser.NuevaEscena(); }
        public override void OnUpdate()
        {
            if (jugador == null && Time.time >= proxima) { proxima = Time.time + 1f; jugador = Object.FindObjectOfType<Il2Cpp.PlayerController>(); }
            SaikoComun.Bolsa.HayPantalla = Taser.Activada.Value;   // con la taser apagada no hay inventario que abrir
            if (jugador != null) Taser.Actualizar(jugador);
        }
        public override void OnLateUpdate() { if (jugador != null && jugador.gameObject.activeInHierarchy) Taser.DespuesDeLaCamara(); }
        public override void OnGUI() { if (jugador != null && jugador.gameObject.activeInHierarchy) Taser.Dibujar(); }
    }
}
