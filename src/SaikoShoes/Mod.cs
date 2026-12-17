// Saiko no sutoka - Running Shoes: las zapatillas del juego (un solo par, protegen del vidrio) ahora también te hacen correr 1,3 veces más rápido.
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SaikoShoes.Mod), "Saiko Running Shoes", "1.0.0", "Angel")]
[assembly: MelonGame("Habupain", "Saiko no sutoka")]

namespace SaikoShoes
{
    public class Mod : MelonMod
    {
        MelonPreferences_Entry<bool> activado; MelonPreferences_Entry<float> veces; Il2Cpp.PlayerController j; float proxima, original, puesta = -1, avisoHasta; bool tenia, cargar;
        public override void OnInitializeMelon()
        {
            var c = MelonPreferences.CreateCategory("SaikoShoes"); activado = c.CreateEntry("Activado", true, "Zapatillas veloces"); veces = c.CreateEntry("VecesMasRapido", 1.3f, "Velocidad al correr con las zapatillas");
            SaikoComun.Registro.SiNo("Running Shoes", "Zapatillas veloces", activado);
            SaikoComun.Guardado.Registrar("zapatillas", () => new[] { "puestas=" + (j != null && j.hasShoes ? 1 : 0) }, d => cargar = d.TryGetValue("puestas", out var v) && v == "1");
        }
        public override void OnSceneWasLoaded(int i, string n) { j = null; puesta = -1; tenia = false; cargar = false; }
        public override void OnUpdate()
        {
            if (j == null) { if (Time.time < proxima) return; proxima = Time.time + 1f; j = Object.FindObjectOfType<Il2Cpp.PlayerController>(); if (j == null) return; }
            if (!j.gameObject.activeInHierarchy) return;
            if (cargar) { cargar = false; j.hasShoes = true; tenia = true; var z = Il2Cpp.DoorAndKeyManager.instance != null ? Il2Cpp.DoorAndKeyManager.instance.shoes : null; if (z != null && z.scene.IsValid()) z.SetActive(false); }
            if (activado.Value && j.hasShoes)
            {
                if (!tenia) avisoHasta = Time.time + 3.5f;
                // el juego cambia la velocidad por su cuenta (poca vida, por ejemplo): se parte siempre de la que él ponga
                if (!Mathf.Approximately(j.runSpeed, puesta)) { original = j.runSpeed; puesta = original * veces.Value; j.runSpeed = puesta; LoggerInstance.Msg($"Zapatillas: correr {original} -> {puesta}"); }
            }
            else if (puesta > 0) { if (Mathf.Approximately(j.runSpeed, puesta)) j.runSpeed = original; puesta = -1; }
            tenia = j.hasShoes;
        }
        public override void OnGUI()
        {
            if (Time.time >= avisoHasta || SaikoComun.Bolsa.Abierta || Time.timeScale <= 0) return; var e = new GUIStyle(); e.fontSize = Screen.height / 36; e.fontStyle = FontStyle.Bold; e.alignment = TextAnchor.MiddleCenter; e.normal.textColor = Color.white;
            GUI.Label(new Rect(0, Screen.height * 0.62f, Screen.width, 60), SaikoComun.Textos.T("Zapatillas puestas: corres más rápido y el vidrio no te corta", "Shoes on: you run faster and glass won't cut you"), e);
        }
    }
}
