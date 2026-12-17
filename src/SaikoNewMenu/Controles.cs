// Controles reasignables: teclas del juego (guardadas como campos de sus scripts) y del mod.
// Valor None = se deja la tecla original del juego. Se aplican cada segundo a los objetos que existan en la escena.
using System;
using System.Collections.Generic;
using System.Reflection;
using MelonLoader;
using UnityEngine;

namespace SaikoNewMenu
{
    internal static class Controles
    {
        internal class Accion { public string Nombre, Grupo; public Type Tipo; public string Campo; public KeyCode Original; public MelonPreferences_Entry<KeyCode> Pref, Visto; }
        internal static readonly List<Accion> Lista = new();
        static float proxima; static MelonPreferences_Category cv;

        // teclas originales conocidas (pantalla de controles del juego); las demás se leen del juego en partida
        static readonly Dictionary<string, KeyCode> Originales = new() {
            { "ForwardKey", KeyCode.W }, { "BackwardKey", KeyCode.S }, { "LeftKey", KeyCode.A }, { "RightKey", KeyCode.D },
            { "JumpKey", KeyCode.Space }, { "RunKey", KeyCode.LeftShift }, { "CrouchKey", KeyCode.LeftControl }, { "UseKey", KeyCode.E },
            { "PickupKey", KeyCode.Q }, { "BatteryReloadKey", KeyCode.R }, { "FireKey", KeyCode.Mouse0 } };   // leídas del menú de opciones del juego
        static void A(MelonPreferences_Category c, string grupo, string nombre, Type t, string campo)
            => Lista.Add(new Accion { Grupo = grupo, Nombre = nombre, Tipo = t, Campo = campo, Original = Originales.TryGetValue(campo, out var k) ? k : KeyCode.None, Pref = c.CreateEntry(t.Name + "_" + campo, KeyCode.None), Visto = cv.CreateEntry(t.Name + "_" + campo, KeyCode.None) });

        internal static void Iniciar()
        {
            var c = MelonPreferences.CreateCategory("SaikoControles");
            cv = MelonPreferences.CreateCategory("SaikoControlesDelJuego");   // teclas reales del juego, leídas en partida
            var pc = typeof(Il2Cpp.PlayerController);
            A(c, "MOVIMIENTO", "Adelante", pc, "ForwardKey"); A(c, "MOVIMIENTO", "Atrás", pc, "BackwardKey");
            A(c, "MOVIMIENTO", "Izquierda", pc, "LeftKey"); A(c, "MOVIMIENTO", "Derecha", pc, "RightKey");
            A(c, "MOVIMIENTO", "Saltar", pc, "JumpKey"); A(c, "MOVIMIENTO", "Correr", pc, "RunKey"); A(c, "MOVIMIENTO", "Agacharse", pc, "CrouchKey");
            A(c, "MOVIMIENTO", "Zoom", pc, "ZoomKey");
            A(c, "INTERACCIÓN", "Usar", typeof(Il2Cpp.InteractManager), "UseKey"); A(c, "INTERACCIÓN", "Recoger", typeof(Il2Cpp.InteractManager), "PickupKey");
            var gm = typeof(Il2Cpp.HFPS_GameManager);
            A(c, "INTERACCIÓN", "Agarrar objeto", gm, "GrabKey"); A(c, "INTERACCIÓN", "Lanzar objeto", gm, "ThrowKey"); A(c, "INTERACCIÓN", "Rotar objeto", gm, "RotateKey");
            A(c, "INTERACCIÓN", "Inventario del juego", gm, "InventoryKey"); A(c, "INTERACCIÓN", "Menú de pausa", gm, "ShowPauseMenuKey");
            A(c, "OBJETOS", "Linterna", typeof(Il2Cpp.FlashlightScript), "UseItemKey"); A(c, "OBJETOS", "Farol", typeof(Il2Cpp.LanternItem), "UseItemKey");
            A(c, "OBJETOS", "Recargar batería", typeof(Il2Cpp.BatteryUI), "BatteryReloadKey"); A(c, "OBJETOS", "Apagar vela", typeof(Il2Cpp.CandleItem), "BlowOutKey");
            var ex = typeof(Il2Cpp.ExamineManager);
            A(c, "EXAMINAR", "Examinar", ex, "useKey"); A(c, "EXAMINAR", "Leer", ex, "readKey"); A(c, "EXAMINAR", "Rotar al examinar", ex, "rotateKey");
        }

        static PropertyInfo Prop(Accion a) => a.Tipo.GetProperty(a.Campo, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        // lee la tecla actual del juego (de un objeto vivo) para mostrarla
        internal static KeyCode Actual(Accion a)
        {
            if (a.Pref.Value != KeyCode.None) return a.Pref.Value;
            try
            {
                var p = Prop(a); if (p == null) return KeyCode.None;
                var objs = UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.From(a.Tipo));
                foreach (var o in objs) { var inst = Activator.CreateInstance(a.Tipo, o.Pointer); return (KeyCode)p.GetValue(inst); }
            }
            catch { }
            return a.Visto.Value != KeyCode.None ? a.Visto.Value : a.Original;
        }

        internal static void Aplicar(bool ya = false)
        {
            if (!ya && Time.realtimeSinceStartup < proxima) return;
            proxima = Time.realtimeSinceStartup + 1f;
            bool nuevas = false;
            foreach (var a in Lista)
            {
                if (a.Visto.Value == KeyCode.None && a.Pref.Value == KeyCode.None)
                {
                    try
                    {
                        var pv = Prop(a);
                        foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.From(a.Tipo)))
                        { var k = (KeyCode)pv.GetValue(Activator.CreateInstance(a.Tipo, o.Pointer)); if (k != KeyCode.None) { a.Visto.Value = k; nuevas = true; MelonLogger.Msg($"Controles: {a.Nombre} = {k}"); } break; }
                    }
                    catch { }
                }
                if (a.Pref.Value == KeyCode.None) continue;
                try
                {
                    var p = Prop(a); if (p == null) continue;
                    foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppInterop.Runtime.Il2CppType.From(a.Tipo)))
                    {
                        var inst = Activator.CreateInstance(a.Tipo, o.Pointer);
                        if ((KeyCode)p.GetValue(inst) != a.Pref.Value) p.SetValue(inst, a.Pref.Value);
                    }
                }
                catch (Exception e) { MelonLogger.Warning($"Controles: {a.Nombre}: {e.Message}"); a.Pref.Value = KeyCode.None; }
            }
            if (nuevas) cv.SaveToFile(false);
        }

        internal static void Restaurar() { foreach (var a in Lista) a.Pref.Value = KeyCode.None; MelonLogger.Msg("Controles: restaurados (se aplican al cargar la próxima escena)"); }

        // ---------- captura de tecla ----------
        static Action<KeyCode> esperando; static float desde; static float terminado = -10f;
        // el clic que asigna (por ejemplo, clic izquierdo) no debe volver a abrir la captura al soltarse sobre el botón
        internal static bool PuedeAbrir => esperando == null && Time.realtimeSinceStartup - terminado > 0.4f;
        internal static bool Capturando => esperando != null;
        internal static void Capturar(Action<KeyCode> alTerminar) { esperando = alTerminar; desde = Time.realtimeSinceStartup; }
        internal static void Actualizar()
        {
            if (esperando == null || Time.realtimeSinceStartup - desde < 0.2f) return;   // ignorar el clic que abrió la captura
            if (Input.GetKeyDown(KeyCode.Escape)) { var e0 = esperando; esperando = null; terminado = Time.realtimeSinceStartup; e0(KeyCode.None); return; }
            foreach (KeyCode k in Enum.GetValues(typeof(KeyCode)))
            {
                if (k == KeyCode.None || k == KeyCode.Escape || (int)k >= (int)KeyCode.JoystickButton0) continue;
                if (Input.GetKeyDown(k)) { var e = esperando; esperando = null; terminado = Time.realtimeSinceStartup; e(k); return; }
            }
        }
    }
}
