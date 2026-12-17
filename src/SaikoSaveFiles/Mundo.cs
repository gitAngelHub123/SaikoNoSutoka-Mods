// Guardado v2: puertas, salas, llaves (en el suelo y en el inventario del juego), dificultad y Saiko.
// Las llaves se reparten al azar en cada partida: al cargar se quitan las nuevas y se ponen las guardadas.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace SaikoSaveFiles
{
    internal static class Mundo
    {
        static readonly CultureInfo ci = CultureInfo.InvariantCulture;
        static string N(float f) => f.ToString(ci);
        static float F(string s) => float.Parse(s, ci);
        static string B(bool b) => b ? "1" : "0";
        static string V(Vector3 v) => $"{N(v.x)};{N(v.y)};{N(v.z)}";
        static Vector3 V(string s) { var p = s.Split(';'); return new Vector3(F(p[0]), F(p[1]), F(p[2])); }
        static string Ruta(Transform t)
        {
            string r = t.name + "#" + t.GetSiblingIndex();
            while (t.parent != null) { t = t.parent; r = t.name + "#" + t.GetSiblingIndex() + "/" + r; }
            return r;
        }
        static void Intentar(string que, Action a) { try { a(); } catch (Exception e) { MelonLogger.Warning($"Guardado: {que}: {e.Message}"); } }

        static IEnumerable<DynamicObject> Puertas() => Resources.FindObjectsOfTypeAll<DynamicObject>()
            .Where(d => d.gameObject.scene.IsValid() && (d.dynamicType == Type_Dynamic.Door || d.dynamicType == Type_Dynamic.Drawer));
        static IEnumerable<KeyNameTag> Llaves() => Resources.FindObjectsOfTypeAll<KeyNameTag>()
            .Where(k => k.gameObject.scene.IsValid() && !SaikoComun.Guardado.LlavesPropias.Contains(k.keyId) && k.GetComponentInChildren<InventoryItem>(true) != null);
        static bool EsCopia(KeyNameTag k) => k.name.Contains("(Clone)");
        internal static bool Repartido() => Llaves().Any(k => EsCopia(k) && k.gameObject.activeInHierarchy);
        // una llave recogida sigue "activa" para el juego, pero sin dibujo ni choque: no hay que guardarla en el suelo, o al cargar aparecía repetida
        static bool Recogida(KeyNameTag k) { var r = k.GetComponent<MeshRenderer>(); var c = k.GetComponentInChildren<Collider>(true); return r != null && !r.enabled && (c == null || !c.enabled); }
        static bool DeSaiko(KeyNameTag k) => k.GetComponentInParent<YandereController>() != null;   // llave del bolsillo o la mano: va con ella
        static YandereController Saiko() => UnityEngine.Object.FindObjectOfType<YandereController>();   // solo la activa

        static string Rutas(Il2CppSystem.Collections.Generic.List<AIRoom> salas)
        { var r = new List<string>(); if (salas != null) foreach (var s in salas) if (s != null) r.Add(Ruta(s.transform)); return string.Join("|", r); }
        static void Rellenar(Il2CppSystem.Collections.Generic.List<AIRoom> destino, string rutas)
        {
            if (destino == null) return;
            var mapa = new Dictionary<string, AIRoom>(); foreach (var s in AIRoomManager.instance.rooms) if (s != null) mapa[Ruta(s.transform)] = s;
            destino.Clear(); foreach (var r in rutas.Split('|')) if (mapa.TryGetValue(r, out var s)) destino.Add(s);
        }

        // ---------- guardar ----------
        internal static List<string> Guardar()
        {
            var l = new List<string>(); int n = 0;
            if (GameData.instance != null) l.Add("dificultad=" + (int)GameData.instance.difficultyChosen);
            Intentar("puertas", () =>
            {
                foreach (var d in Puertas()) l.Add($"puerta.{n++}={Ruta(d.transform)}|{(int)d.useType}|{B(d.isLocked)}|{B(d.hasKey)}|{B(d.isOpened)}|{B(d.isBroken)}|{d.keyID}|{B(d.FoundLocked)}");
            });
            int p = n; n = 0;
            Intentar("salas", () =>
            {
                foreach (var s in AIRoomManager.instance.rooms)
                {
                    if (s == null) continue; var ids = new List<string>();
                    if (s.keyObjects != null) foreach (var i in s.keyObjects) ids.Add(i.ToString());
                    l.Add($"sala.{n++}={Ruta(s.transform)}|{B(s.isLockedRoom)}|{B(s.isVisitedRoom)}|{string.Join(",", ids)}");
                }
            });
            Intentar("salas con llave", () =>
            {
                var m = DoorAndKeyManager.instance;
                l.Add("elegidas=" + Rutas(m.roomsSelected)); l.Add("conllave=" + Rutas(m.roomsWithKeys));
            });
            n = 0;
            Intentar("llaves", () =>
            {
                // una llave que Saiko lleve en la mano queda guardada en el suelo donde ella esté, para que nunca se pierda
                foreach (var k in Llaves()) if (k.gameObject.activeInHierarchy && !Recogida(k)) l.Add($"llave.{n++}={(EsCopia(k) ? "*" : k.name)}|{k.keyId}|{k.roomName}|{V(k.transform.position)}|{V(k.transform.eulerAngles)}");
            });
            int ll = n; n = 0;
            Intentar("inventario", () =>
            {
                var inv = UnityEngine.Object.FindObjectOfType<Inventory>(); if (inv == null || inv.ItemsCache == null) return;
                var vistos = new HashSet<int>();
                foreach (var i in inv.ItemsCache) if (i != null && i.ID >= 0 && !SaikoComun.Guardado.LlavesPropias.Contains(i.ID) && !string.IsNullOrEmpty(i.Title) && vistos.Add(i.ID)) l.Add($"objeto.{n++}={i.ID}|{Math.Max(1, inv.GetItemAmount(i.ID))}");
            });
            Intentar("Saiko", () =>
            {
                var y = Saiko(); if (y == null) return;
                l.Add($"saiko={y.name}|{V(y.transform.position)}|{N(y.transform.eulerAngles.y)}|" + (y.mood != null ? $"{y.mood.angerLevel}|{(int)y.mood.mood}|{(int)y.mood.saikoState}|{y.mood.numberOfKeysUnlocked}" : ""));
            });
            MelonLogger.Msg($"Guardado: {p} puertas y cajones, {ll} llaves en el mapa, {n} objetos en el inventario");
            return l;
        }

        // ---------- cargar ----------
        static IEnumerable<string[]> Lista(Dictionary<string, string> d, string pre) => d.Where(x => x.Key.StartsWith(pre + ".")).Select(x => x.Value.Split('|'));

        internal static void PonerDificultad(Dictionary<string, string> d)
        {
            if (d != null && GameData.instance != null && d.TryGetValue("dificultad", out var v) && int.TryParse(v, out var i)) GameData.instance.difficultyChosen = (DifficultyChosen)i;
        }

        internal static void Cargar(Dictionary<string, string> d)
        {
            if (!d.Keys.Any(k => k.StartsWith("puerta."))) { MelonLogger.Msg("Guardado: partida de una versión anterior, sin puertas ni llaves"); return; }
            int np = 0, sinPuerta = 0, nl = 0, no = 0;
            Intentar("puertas", () =>
            {
                var mapa = new Dictionary<string, DynamicObject>(); foreach (var o in Puertas()) mapa[Ruta(o.transform)] = o;
                foreach (var x in Lista(d, "puerta"))
                {
                    if (!mapa.TryGetValue(x[0], out var o)) { sinPuerta++; continue; }
                    Intentar("puerta " + x[0], () =>
                    {
                        bool abierta = x[4] == "1", rota = x[5] == "1";
                        o.keyID = int.Parse(x[6]); o.FoundLocked = x[7] == "1";
                        if (o.isOpened != abierta && o.gameObject.activeInHierarchy && !rota)
                        {
                            o.useType = Type_Use.Normal; o.isLocked = false;   // para que la animación no la frene el seguro
                            o.UseObject();
                        }
                        o.useType = (Type_Use)int.Parse(x[1]); o.isLocked = x[2] == "1"; o.hasKey = x[3] == "1";
                        if (o.isBroken && !rota) MelonLogger.Msg($"Guardado: {x[0]} quedó rota al cerrarla/abrirla (estaba abierta={x[4]})");
                        if (rota && !o.isBroken && o.gameObject.activeInHierarchy) o.BrokenDoor();
                        np++;
                    });
                }
            });
            Intentar("salas", () =>
            {
                var mapa = new Dictionary<string, AIRoom>(); foreach (var s in AIRoomManager.instance.rooms) if (s != null) mapa[Ruta(s.transform)] = s;
                foreach (var x in Lista(d, "sala"))
                {
                    if (!mapa.TryGetValue(x[0], out var s)) continue;
                    s.isLockedRoom = x[1] == "1"; s.isVisitedRoom = x[2] == "1";
                    if (s.keyObjects != null) { s.keyObjects.Clear(); foreach (var i in x[3].Split(',')) if (i != "") s.keyObjects.Add(int.Parse(i)); }
                }
            });
            Intentar("salas con llave", () =>
            {
                var m = DoorAndKeyManager.instance;
                if (d.TryGetValue("elegidas", out var e)) Rellenar(m.roomsSelected, e);
                if (d.TryGetValue("conllave", out var c)) Rellenar(m.roomsWithKeys, c);
            });
            Intentar("llaves", () =>
            {
                var guardadas = Lista(d, "llave").ToList(); var todas = Llaves().ToList();
                var prefab = DoorAndKeyManager.instance.keyPrefab;
                // llaves fijas del mapa: se mueven o se esconden según lo guardado
                foreach (var k in todas)
                {
                    if (EsCopia(k)) continue;
                    bool suya = DeSaiko(k);
                    var x = guardadas.FirstOrDefault(g => g[0] == k.name && int.Parse(g[1]) == k.keyId);
                    if (x == null) { if (k.gameObject.activeInHierarchy) k.gameObject.SetActive(false); continue; }
                    if (suya) { if (k.gameObject.activeInHierarchy) { guardadas.Remove(x); nl++; } continue; }
                    guardadas.Remove(x); k.gameObject.SetActive(true);
                    k.transform.position = V(x[3]); k.transform.eulerAngles = V(x[4]); nl++;
                }
                // llaves repartidas al azar: las nuevas se van y se ponen las de la partida guardada
                foreach (var x in guardadas)
                {
                    int id = int.Parse(x[1]);
                    var antes = new HashSet<int>(Llaves().Select(k => k.GetInstanceID()));
                    DoorAndKeyManager.instance.SpawnKey(id, x[2], V(x[3]));
                    var nueva = Llaves().FirstOrDefault(k => !antes.Contains(k.GetInstanceID()));
                    if (nueva == null) { MelonLogger.Warning("Guardado: no apareció la llave " + id); continue; }
                    nueva.transform.position = V(x[3]); nueva.transform.eulerAngles = V(x[4]); nl++;
                }
                foreach (var k in todas) if (EsCopia(k)) { k.gameObject.SetActive(false); UnityEngine.Object.Destroy(k.gameObject); }
            });
            Intentar("inventario", () =>
            {
                var inv = UnityEngine.Object.FindObjectOfType<Inventory>();
                foreach (var x in Lista(d, "objeto")) { int id = int.Parse(x[0]); if (!inv.CheckItemIDInventory(id)) inv.AddItem(id, int.Parse(x[1])); no++; if (!SaikoComun.Guardado.LlavesPropias.Contains(id) && id != 12) { var pc = UnityEngine.Object.FindObjectOfType<PlayerController>(); if (pc != null && !pc.hasKeyInHand) pc.HoldKey(id, DoorAndKeyManager.instance.GetKeyNameFromId(id)); } }   // también a la mano: si no, se podían juntar dos
            });
            MelonLogger.Msg($"Guardado: restauradas {np} puertas y cajones ({sinPuerta} no encontradas), {nl} llaves y {no} objetos");
        }

        // mientras se restaura, Saiko no abre ni rompe puertas (lo hacía justo en esos segundos)
        static YandereController quieta; static YandereAI quietaIA;
        internal static void Aquietar()
        {
            if (quieta == null) { quieta = Saiko(); quietaIA = UnityEngine.Object.FindObjectOfType<YandereAI>(); } if (quieta == null) return;
            quieta.enabled = false; if (quietaIA != null) quietaIA.enabled = false; var a = quieta.playerAgent; if (a != null && a.isOnNavMesh) a.isStopped = true;
        }
        internal static void Soltar()
        {
            if (quieta != null) { quieta.enabled = true; if (quietaIA != null) quietaIA.enabled = true; var a = quieta.playerAgent; if (a != null && a.isOnNavMesh) a.isStopped = false; } quieta = null; quietaIA = null;
        }
        // segunda pasada: una puerta que estaba a media animación puede haber quedado al revés
        internal static void RevisarPuertas(Dictionary<string, string> d)
        {
            Intentar("revisar puertas", () =>
            {
                var mapa = new Dictionary<string, DynamicObject>(); foreach (var o in Puertas()) mapa[Ruta(o.transform)] = o;
                foreach (var x in Lista(d, "puerta"))
                {
                    if (!mapa.TryGetValue(x[0], out var o) || !o.gameObject.activeInHierarchy) continue; if (o.isBroken && x[5] != "1") MelonLogger.Msg($"Guardado: {x[0]} aparece rota en la revisión (guardada abierta={x[4]} rota={x[5]})"); if (o.isBroken && x[5] != "1") { try { o.UnBrokenDoor(); o.isBroken = false; } catch (Exception e) { MelonLogger.Warning("Guardado: no pude reparar la puerta: " + e.Message); } } if (o.isBroken || o.isOpened == (x[4] == "1")) continue;
                    var tipo = o.useType; bool seguro = o.isLocked;
                    o.useType = Type_Use.Normal; o.isLocked = false; o.UseObject(); o.useType = tipo; o.isLocked = seguro;
                    MelonLogger.Msg($"Guardado: puerta corregida {x[0]} → abierta={o.isOpened} (debía {x[4]})");
                }
            });
        }

        // va aparte y más tarde: al empezar, el juego mueve a Saiko para su aparición
        internal static void CargarSaiko(Dictionary<string, string> d)
        {
            if (!d.TryGetValue("saiko", out var v)) return;
            Intentar("Saiko", () =>
            {
                var x = v.Split('|'); var y = Saiko(); if (y == null || y.name != x[0]) { MelonLogger.Warning("Guardado: Saiko no está o es otra versión de ella"); return; }
                var pos = V(x[1]); bool ok = y.playerAgent != null && y.playerAgent.enabled && y.playerAgent.Warp(pos);
                if (!ok) y.transform.position = pos;
                y.transform.rotation = Quaternion.Euler(0, F(x[2]), 0);
                if (y.mood != null && x.Length >= 7)
                {
                    y.mood.angerLevel = int.Parse(x[3]); y.mood.mood = (YandereMood)int.Parse(x[4]); y.mood.numberOfKeysUnlocked = int.Parse(x[6]);
                    if ((int)y.mood.saikoState != int.Parse(x[5])) y.SwitchSaikoState();
                }
                MelonLogger.Msg($"Guardado: Saiko en {y.transform.position.ToString()}");
            });
        }
    }
}
