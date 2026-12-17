// La llave del escritorio es una llave más del juego: ocupa el espacio de la llave, se ve en la mano con su nombre, al tomar otra se
// cambia (queda en el piso), se cae si Saiko te bota y Saiko la puede robar. El juego trae las llaves 0 a 21; esta es la 22.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MelonLoader;
using UnityEngine;
using SaikoComun;

namespace SaikoPolice
{
    internal static class Llave
    {
        internal const int Id = 22; static string Nombre => Textos.T("ESCRITORIO", "DESK"); static readonly CultureInfo ci = CultureInfo.InvariantCulture;
        static GameObject molde, clavo; static Il2Cpp.Inventory inv; static Il2Cpp.PlayerController pc; static bool puesta, darla; static float perdida = -1, proxima, colocarEn = -1; static string pendiente;
        // dónde se cuelga, en la sala de electricidad: cuatro lugares revisados uno por uno (a la vista, fuera de los muebles y lejos del tablero)
        static readonly (Vector3 p, float giro)[] Clavos = { (new Vector3(-5.9f, 1.68f, 47.7f), 270), (new Vector3(-6.1f, 1.70f, 39.0f), 270), (new Vector3(-13.4f, 1.62f, 40.1f), 90), (new Vector3(-13.5f, 1.62f, 44.3f), 90) };

        internal static void Iniciar() => Guardado.LlavesPropias.Add(Id);
        internal static void NuevaEscena() { molde = clavo = null; inv = null; pc = null; puesta = darla = false; perdida = colocarEn = -1; pendiente = null; }
        internal static bool Tengo => inv != null && molde != null && inv.CheckItemIDInventory(Id);

        // la agrega a la lista de objetos del juego, copiada de otra llave
        static bool Registrar()
        {
            if (molde != null) return true; inv = UnityEngine.Object.FindObjectOfType<Il2Cpp.Inventory>(); pc = UnityEngine.Object.FindObjectOfType<Il2Cpp.PlayerController>(); if (inv == null || pc == null || inv.ItemsData == null || inv.ItemsData.Count < 22) return false;
            Il2Cpp.InventoryScriptable.ItemMapper base_ = null; foreach (var m in inv.inventoryDatabase.ItemDatabase) if (m != null && m.ID == 7) base_ = m; GameObject original = null; foreach (var k in Resources.FindObjectsOfTypeAll<Il2Cpp.KeyNameTag>()) if (k.name == "C3_Key" && k.gameObject.scene.IsValid()) original = k.gameObject; if (base_ == null || original == null) return false;
            // el juego copia el molde al soltar la llave: tiene que estar encendido, dentro de un padre apagado (así están los suyos)
            var caja = new GameObject("SaikoMods_moldes"); caja.SetActive(false); caja.transform.position = new Vector3(131.6f, 6.3f, 148.3f); molde = UnityEngine.Object.Instantiate(original, caja.transform); molde.name = "Escritorio_Key"; molde.SetActive(true); Rotular(molde);
            var it = new Il2Cpp.Item(Id, base_); it.ID = Id; it.Title = Nombre + "-Key"; it.Description = "Key for the office desk"; it.dropObject = molde; inv.ItemsData.Add(it); MelonLogger.Msg($"Policía: llave del escritorio registrada ({inv.ItemsData.Count} objetos)"); return true;
        }
        static void Rotular(GameObject g)
        {
            var k = g.GetComponentInChildren<Il2Cpp.KeyNameTag>(true); k.keyId = Id; k.roomName = Nombre; k.pickedUp = false; if (k.textMesh != null) { k.textMesh.text = Nombre; k.textMesh.enableAutoSizing = false; k.textMesh.fontSize = Letra; } var i = g.GetComponentInChildren<Il2Cpp.InventoryItem>(true); i.InventoryID = Id; i.message = Textos.T("¡ENCONTRASTE UNA LLAVE! ", "YOU FOUND A KEY! ") + Nombre;
        }
        static GameObject Crear(Vector3 p, Quaternion r, bool quieta)
        {
            var g = UnityEngine.Object.Instantiate(molde); g.name = "SaikoMods_LlaveEscritorio"; Rotular(g); g.transform.position = p; g.transform.rotation = r; var b = g.GetComponent<Rigidbody>(); if (b != null) { b.isKinematic = quieta; b.useGravity = !quieta; } g.SetActive(true); puesta = true; return g;
        }
        // la que está en el mapa a la vista (la recogida sigue existiendo, pero invisible)
        static Il2Cpp.KeyNameTag EnMapa() { foreach (var k in UnityEngine.Object.FindObjectsOfType<Il2Cpp.KeyNameTag>()) { if (k.keyId != Id) continue; var r = k.GetComponent<MeshRenderer>(); if (r != null && r.enabled) return k; } return null; }

        internal static bool Colgar(int n)
        {
            var (q, giro) = Clavos[n]; var haciaPared = Quaternion.Euler(0, giro + 180, 0) * Vector3.forward; if (!Physics.Raycast(q - haciaPared * 0.2f, haciaPared, out var h, 1.4f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(h.normal.y) > 0.1f) return false;
            foreach (var k in UnityEngine.Object.FindObjectsOfType<Il2Cpp.KeyNameTag>()) if ((k.transform.position - h.point).magnitude < 0.45f) return false;   // ahí ya colgó una el juego
            var g = Crear(h.point + h.normal * Separada, Quaternion.AngleAxis(Giro, h.normal) * Quaternion.LookRotation(-h.normal) * Quaternion.Euler(Cara, 0, 0), true);   // la etiqueta arriba, en el clavo, y la llave hacia abajo
            if (clavo != null) UnityEngine.Object.Destroy(clavo); clavo = Recursos.Modelo("SaikoPolice", "clavo.smd1"); clavo.name = "SaikoMods_clavo"; clavo.transform.position = h.point + Vector3.up * AltoClavo; clavo.transform.rotation = Quaternion.LookRotation(h.normal); clavo.transform.localScale = Vector3.one * 1.6f;
            MelonLogger.Msg($"Policía: llave del escritorio colgada en {g.transform.position.ToString()} mira {Quaternion.LookRotation(h.normal).eulerAngles.y:0}"); return true;
        }
        internal static float Separada = 0.02f, AltoClavo = 0.135f, Giro = 82.5f, Cara = 270f, Letra = 0.1f;
        static void ColgarCualquiera()
        {
            var az = new System.Random(Guid.NewGuid().GetHashCode()); foreach (int n in Enumerable.Range(0, Clavos.Length).OrderBy(_ => az.Next())) if (Colgar(n)) return; puesta = true; MelonLogger.Warning("Policía: no pude colgar la llave del escritorio");
        }

        internal static void Actualizar(bool cajonAbierto)
        {
            if (!Registrar()) return; if (darla) { darla = false; if (!inv.CheckItemIDInventory(Id)) { inv.AddItem(Id, 1); pc.HoldKey(Id, Nombre); } }
            if (pendiente != null) { var x = pendiente.Split(':').Select(v => float.TryParse(v, NumberStyles.Float, ci, out var f) ? f : 0).ToArray(); pendiente = null; if (x.Length == 8) { Crear(new Vector3(x[0], x[1], x[2]), new Quaternion(x[3], x[4], x[5], x[6]), x[7] > 0.5f); } }
            if (cajonAbierto || Guardado.Cargando) return; if (!puesta) { if (colocarEn < 0) colocarEn = Time.time + 2.5f; else if (Time.time >= colocarEn) ColgarCualquiera(); return; }
            // si se pierde de verdad (ni en el mapa, ni encima, ni la tiene Saiko) vuelve a su clavo
            if (Time.time < proxima) return; proxima = Time.time + 2f; var y = UnityEngine.Object.FindObjectOfType<Il2Cpp.YandereController>(); if (Tengo || EnMapa() != null || y != null && y.stolenKey != null && y.stolenKeyId == Id) perdida = -1; else if (perdida < 0) perdida = Time.time; else if (Time.time > perdida + 20f) { perdida = -1; ColgarCualquiera(); }
        }
        // abrir el cajón: igual que una puerta del juego, la llave se gasta
        internal static void Usar() { inv.RemoveItem(Id); if (pc.hasKeyInHand) pc.RemoveKeyFromHand(); }

        internal static string Estado() { if (!puesta) return ""; if (Tengo) return "mano"; var k = EnMapa(); if (k == null || k.GetComponentInParent<Il2Cpp.YandereController>() != null) return ""; var p = k.transform.position; var q = k.transform.rotation; var b = k.GetComponent<Rigidbody>(); return string.Join(":", new[] { p.x, p.y, p.z, q.x, q.y, q.z, q.w, b != null && b.isKinematic ? 1f : 0f }.Select(v => v.ToString("0.####", ci))); }
        internal static void Restaurar(string s)
        {
            foreach (var k in UnityEngine.Object.FindObjectsOfType<Il2Cpp.KeyNameTag>()) if (k.keyId == Id) UnityEngine.Object.Destroy(k.gameObject); puesta = !string.IsNullOrEmpty(s); colocarEn = -1; darla = s == "mano"; pendiente = puesta && !darla ? s : null;
        }
    }
}
