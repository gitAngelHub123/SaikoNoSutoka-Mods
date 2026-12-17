// Saiko no sutoka - Medkits & Bandages: botiquines (50 % de vida) y vendas (25 % y cortan el sangrado) en la enfermería, los baños y la azotea.
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SaikoMedkits.Mod), "Saiko Medkits & Bandages", "1.0.0", "Angel")]
[assembly: MelonGame("Habupain", "Saiko no sutoka")]

namespace SaikoMedkits
{
    public class Mod : MelonMod
    {
        Il2Cpp.PlayerController jugador; float proxima;
        public override void OnInitializeMelon()
        {
            var c = MelonPreferences.CreateCategory("SaikoMedkits"); Curas.Iniciar(c);
            SaikoComun.Registro.SiNo("Medkits", "Botiquines y vendas", Curas.Activado);
            SaikoComun.Registro.Tecla("Medkits", "Usar botiquín", Curas.TeclaBotiquin);
            SaikoComun.Registro.Tecla("Medkits", "Usar venda", Curas.TeclaVenda);
            SaikoComun.Botin.Soltar["botiquin"] = p => Curas.Soltar(true, p); SaikoComun.Botin.Soltar["venda"] = p => Curas.Soltar(false, p);
            SaikoComun.Guardado.Registrar("curas", () => Curas.Estado(), d => Curas.Restaurar(d));
        }
        public override void OnSceneWasLoaded(int i, string n) { jugador = null; Curas.NuevaEscena(); }
        public override void OnUpdate()
        {
            if (jugador == null && Time.time >= proxima) { proxima = Time.time + 1f; jugador = Object.FindObjectOfType<Il2Cpp.PlayerController>(); }
            if (jugador != null && jugador.gameObject.activeInHierarchy) Curas.Actualizar(jugador);
        }
        public override void OnGUI() { if (jugador != null && jugador.gameObject.activeInHierarchy) Curas.Dibujar(); }
    }
}
