// Guardado de partida: posición y vista del jugador + mundo (Mundo.cs) + inventario del mod + objetos del mod ya recogidos.
// Archivo: UserData/SaikoMods_partida.txt (formato clave=valor). Cargar = empezar partida (sin intro) y aplicar al aparecer el jugador.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using MelonLoader;
using UnityEngine;

namespace SaikoSaveFiles
{
    internal static class Guardado
    {
        static string Ruta => Path.Combine(MelonLoader.Utils.MelonEnvironment.UserDataDirectory, "SaikoMods_partida.txt");
        internal static bool Existe => File.Exists(Ruta);
        static Dictionary<string, string> pendiente;   // datos a aplicar al cargar
        static readonly CultureInfo ci = CultureInfo.InvariantCulture;

        internal static void Guardar(Il2Cpp.PlayerController j)
        {
            if (j == null) { MelonLogger.Warning("Guardado: no hay jugador"); return; }
            var cam = Camera.main; var p = j.transform.position; var r = j.transform.eulerAngles;
            var l = new List<string>
            {
                "version=2", "fecha=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm", ci),
                $"pos={p.x.ToString(ci)};{p.y.ToString(ci)};{p.z.ToString(ci)}", $"rot={r.y.ToString(ci)}",
                $"camara={(cam != null ? cam.transform.localEulerAngles.x : 0).ToString(ci)}",
                $"vida={(UnityEngine.Object.FindObjectOfType<Il2Cpp.HealthManager>() is var hm && hm != null ? hm.Health : -1f).ToString(ci)}",
            };
            foreach (var parte in SaikoComun.Guardado.Partes) try { foreach (var x in parte.Guardar()) l.Add(parte.Prefijo + "." + x); } catch (Exception e) { MelonLogger.Warning("Guardado: " + parte.Prefijo + ": " + e.Message); }
            l.AddRange(Mundo.Guardar());
            File.WriteAllLines(Ruta + ".tmp", l); File.Move(Ruta + ".tmp", Ruta, true);   // si algo falla a medias, no se pierde la partida anterior
            MelonLogger.Msg("Guardado: partida guardada en " + Ruta);
        }

        internal static string Fecha()
        {
            try { foreach (var x in File.ReadAllLines(Ruta)) if (x.StartsWith("fecha=")) return x.Substring(6); } catch { }
            return "";
        }

        // al apretar "Cargar partida": se recuerdan los datos y se inicia una partida normal
        internal static void PrepararCarga()
        {
            pendiente = new Dictionary<string, string>();
            foreach (var x in File.ReadAllLines(Ruta)) { int i = x.IndexOf('='); if (i > 0) pendiente[x.Substring(0, i)] = x.Substring(i + 1); }
            SaikoComun.Guardado.Cargando = true; faseSaiko = null; Mundo.PonerDificultad(pendiente);
            MelonLogger.Msg("Guardado: cargando partida del " + (pendiente.TryGetValue("fecha", out var f) ? f : "?"));
        }

        // se llama cada cuadro con el jugador ya en la escena y la partida empezada
        internal static void AplicarSiHayCarga(Il2Cpp.PlayerController j)
        {
            if (faseSaiko != null && (mundoListo || Time.time > inicioCarga + 3.2f) && Mundo.Repartido()) Mundo.Aquietar();
            if (faseSaiko != null && Time.time >= cuandoSaiko)
            {
                if (!mundoListo)
                {
                    // el juego cierra puertas y reparte las llaves recién al empezar la partida: esperar a que termine
                    if (!Mundo.Repartido() && Time.time < limite) { cuandoSaiko = Time.time + 1f; return; }
                    mundoListo = true; cuandoSaiko = Time.time + 1.5f; Mundo.Cargar(faseSaiko); return;
                }
                var f = faseSaiko; faseSaiko = null; SaikoComun.Guardado.Cargando = false; Mundo.Soltar(); Mundo.RevisarPuertas(f); Mundo.CargarSaiko(f);
            }
            if (pendiente == null || j == null || !j.gameObject.activeInHierarchy) return;
            var d = pendiente; pendiente = null;
            try
            {
                var p = d["pos"].Split(';');
                var pos = new Vector3(float.Parse(p[0], ci), float.Parse(p[1], ci), float.Parse(p[2], ci));
                var cc = j.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
                j.transform.position = pos; j.transform.rotation = Quaternion.Euler(0, float.Parse(d["rot"], ci), 0);
                if (cc != null) cc.enabled = true;
                // vida guardada (el juego empieza con la vida llena)
                if (d.TryGetValue("vida", out var v) && float.TryParse(v, System.Globalization.NumberStyles.Float, ci, out var vida) && vida > 0)
                {
                    var hm = UnityEngine.Object.FindObjectOfType<Il2Cpp.HealthManager>();
                    if (hm != null) { hm.Health = Mathf.Min(vida, hm.maximumHealth > 0 ? hm.maximumHealth : vida); MelonLogger.Msg($"Guardado: vida restaurada a {hm.Health}"); }
                }
                foreach (var parte in SaikoComun.Guardado.Partes)
                {
                    var sub = new Dictionary<string, string>(); string pre = parte.Prefijo + ".";
                    foreach (var kv in d) if (kv.Key.StartsWith(pre)) sub[kv.Key.Substring(pre.Length)] = kv.Value;
                    try { parte.Cargar(sub); } catch (Exception e) { MelonLogger.Warning("Guardado: " + parte.Prefijo + ": " + e.Message); }
                }
                faseSaiko = d; mundoListo = false; inicioCarga = Time.time; cuandoSaiko = Time.time + 5f; limite = Time.time + 180f;   // "Cargando" sigue hasta entonces: así no se abre la ayuda
                MelonLogger.Msg("Guardado: jugador restaurado; faltan el mundo y Saiko");
            }
            catch (Exception e) { SaikoComun.Guardado.Cargando = false; MelonLogger.Error("Guardado: no se pudo cargar: " + e.Message); }
        }
        static Dictionary<string, string> faseSaiko; static float inicioCarga, cuandoSaiko, limite; static bool mundoListo;
        internal static void NuevaEscena() { if (faseSaiko != null) { faseSaiko = null; SaikoComun.Guardado.Cargando = false; } }
        internal static void PonerDificultad() => Mundo.PonerDificultad(pendiente);
    }
}
