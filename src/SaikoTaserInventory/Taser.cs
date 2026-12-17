// Mod Taser: una taser recargable que aparece una vez por partida + baterías repartidas por el mapa.
// Cada disparo gasta una carga y deja a Saiko aturdida 30 segundos. Modelos hechos con piezas simples (diseño original).
using System.Collections.Generic;
using MelonLoader;
using System.Linq;
using UnityEngine;

namespace SaikoTaserInventory
{
    public static class Taser
    {
        internal static MelonPreferences_Entry<bool> Activada;
        internal static MelonPreferences_Entry<int> Baterias;
        internal static MelonPreferences_Entry<float> Segundos, Alcance;
        internal static MelonPreferences_Entry<KeyCode> TeclaRecoger, TeclaDisparar, TeclaEspacio1, TeclaEspacio2, TeclaInventario, TeclaRecargar;
        internal static int baterias, cargaTaser; static bool inventarioAbierto;
        internal static int espacio = 1;   // 1 = llave / objeto del juego, 2 = taser

        static bool tiene; static int cargas;
        static readonly List<GameObject> recogibles = new();
        static GameObject enMano;
        static Il2Cpp.YandereController aturdida; static float finAturdimiento, proximoRegistro, congelarEn; static bool congelada;
        static string aviso = ""; static float finAviso;
        static bool preparada;
        static readonly List<Renderer> ocultosJuego = new();

        internal static void Iniciar(MelonPreferences_Category cat)
        {
            Activada = cat.CreateEntry("Taser", true, "Taser activada");
            Baterias = cat.CreateEntry("TaserBaterias", 4, "Baterías en el mapa");
            Segundos = cat.CreateEntry("TaserSegundos", 30f, "Segundos de aturdimiento");
            Alcance = cat.CreateEntry("TaserAlcance", 4f, "Alcance en metros");
            TeclaRecoger = cat.CreateEntry("TeclaRecoger", KeyCode.E, "Tecla para recoger");
            TeclaDisparar = cat.CreateEntry("TeclaDisparo", KeyCode.Mouse0, "Tecla para disparar la taser");
            TeclaEspacio1 = cat.CreateEntry("TeclaEspacio1", KeyCode.Alpha1, "Inventario: espacio de la llave");
            TeclaEspacio2 = cat.CreateEntry("TeclaEspacio2", KeyCode.Alpha2, "Inventario: espacio de la taser");
            TeclaInventario = cat.CreateEntry("TeclaInventario", KeyCode.Tab, "Abrir o cerrar el inventario");
            TeclaRecargar = cat.CreateEntry("TeclaRecargar", KeyCode.R, "Recargar la taser con una batería");
        }

        internal static void NuevaEscena() { if (inventarioAbierto) AbrirCerrar(false); seleccion = -1; baterias = 0; cargaTaser = 0; inventarioAbierto = false; espacio = 1; ocultosJuego.Clear(); tiene = false; cargas = 0; recogibles.Clear(); enMano = null; aturdida = null; preparada = false; Vista.NuevaEscena(); Electrocutada.NuevaEscena(); Electricidad.Terminar(); }

        // Se llama cuando ya existe el jugador en la escena
        internal static void Preparar()
        {
            if (preparada || !Activada.Value) return;
            var rs = Object.FindObjectOfType<Il2Cpp.RandomSpawner>();
            var puntos = new List<Vector3>();
            if (rs != null)
            {
                if (rs.randomPositions != null) foreach (var t in rs.randomPositions) if (t != null) puntos.Add(t.position);
                if (rs.hideAndSeekPos != null) foreach (var t in rs.hideAndSeekPos) if (t != null) puntos.Add(t.position);
            }
            preparada = true;
            if (puntos.Count == 0) { MelonLogger.Warning("Taser: no encontré puntos de aparición (RandomSpawner)"); return; }
            for (int i = 0; i < puntos.Count; i++) { int j = Random.Range(i, puntos.Count); (puntos[i], puntos[j]) = (puntos[j], puntos[i]); }
            bool enCaja = SaikoComun.Botin.TaserEnCaja != null && SaikoComun.Botin.TaserEnCaja(); if (!enCaja) Colocar(CrearTaser(), puntos[0], "taser");
            for (int b = 1; b <= Baterias.Value && b < puntos.Count; b++) Colocar(CrearBateria(), puntos[b], "bateria");
            MelonLogger.Msg($"Taser: {puntos.Count} puntos posibles; taser en {(enCaja ? "la caja fuerte negra" : puntos[0].ToString())}, {Mathf.Min(Baterias.Value, puntos.Count - 1)} baterías");
        }

        internal static void SoltarTaser(Vector3 p)
        {
            if (tiene) return; foreach (var g in recogibles) if (g != null && g.name.EndsWith("taser")) return;   // solo hay una (partidas guardadas de antes)
            Colocar(CrearTaser(), p, "taser", false); var nueva = recogibles[^1].transform; nueva.rotation = Quaternion.Euler(0, 0, -90); nueva.position = p + Vector3.up * 0.068f;   // parada sobre la empuñadura, de perfil
        }
        internal static void Soltar(Vector3 p) => Colocar(CrearBateria(), p, "bateria", false);
        static void Colocar(GameObject go, Vector3 p, string tipo, bool buscarSuelo = true)
        {
            if (buscarSuelo && SaikoComun.Recursos.Suelo(p + Vector3.up * 1.2f, out var hit)) p = hit;
            go.transform.position = p + Vector3.up * 0.005f;
            go.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            go.name = "SaikoMods_" + tipo;
            var luz = new GameObject("brillo").AddComponent<Light>();   // brillo tenue para que se vea en la oscuridad
            luz.transform.SetParent(go.transform, false); luz.transform.localPosition = Vector3.up * 0.25f;
            luz.type = LightType.Point; luz.range = 1.2f; luz.intensity = 0.6f; luz.color = tipo == "taser" ? new Color(1f, 0.85f, 0.2f) : new Color(0.3f, 1f, 0.4f);
            recogibles.Add(go);
        }

        // ---------- modelos (piezas simples, diseño propio) ----------
        internal static GameObject CrearTaser() => Suelto("taser.smd1", 1.15f, new Vector3(0, 0.018f, 0), new Vector3(0, 0, 90));   // acostada de lado
        internal static GameObject CrearBateria() => Suelto("bateria.smd1", 1.25f, Vector3.zero, Vector3.zero);
        static GameObject Suelto(string archivo, float escala, Vector3 pos, Vector3 rot)
        {
            var g = new GameObject(archivo); var m = SaikoComun.Recursos.Modelo("SaikoTaserInventory", archivo);
            m.transform.SetParent(g.transform, false); m.transform.localPosition = pos; m.transform.localEulerAngles = rot; m.transform.localScale = Vector3.one * escala; return g;
        }

        // ---------- cada cuadro ----------
        internal static void Actualizar(Il2Cpp.PlayerController jugador)
        {
            if (!Activada.Value || jugador == null) return;
            var cam = Camera.main; if (cam == null) return;
            Preparar();

            // recoger lo que esté cerca y al frente
            GameObject cerca = null; float mejor = 30f;
            foreach (var g in recogibles)
            {
                if (g == null || !g.activeSelf) continue;
                var d = g.transform.position - cam.transform.position;
                float a = Vector3.Angle(cam.transform.forward, d); if (d.magnitude < 2.2f && a < mejor) { cerca = g; mejor = a; }
            }
            if (cerca != null && SaikoComun.Apunta.Es("taser", mejor))
            {
                bool esTaser = cerca.name.EndsWith("taser");
                Avisar($"[{Nombre(TeclaRecoger.Value)}] " + (esTaser ? T("Recoger la taser", "Pick up the taser") : T("Recoger batería", "Pick up battery")), 0.1f);
                if (!SaikoComun.Bolsa.Ocupado && Input.GetKeyDown(TeclaRecoger.Value))
                {
                    if (!esTaser && !SaikoComun.Bolsa.Cabe(1)) { Avisar(T("Inventario lleno: usa o tira algo", "Inventory full: use or drop something"), 2f); return; }
                    cerca.SetActive(false); if (esTaser) SaikoComun.Recursos.Sonar("SaikoTaserInventory", "recoger.wav", 0.6f);
                    if (esTaser) { tiene = true; cargaTaser = 1; cargas = cargaTaser + baterias; PonerEnMano(cam); Elegir(cam, 2); Avisar(T($"Taser recogida. [{Nombre(TeclaEspacio2.Value)}] sacarla · [{Nombre(TeclaDisparar.Value)}] disparar", $"You got the taser. [{Nombre(TeclaEspacio2.Value)}] take it out · [{Nombre(TeclaDisparar.Value)}] shoot"), 3.5f); }
                    else { baterias++; cargas = cargaTaser + baterias; Avisar(T($"Batería guardada ({SaikoComun.Bolsa.Usados()}/{SaikoComun.Bolsa.Espacios} espacios)  [{Nombre(TeclaInventario.Value)}] inventario", $"Battery stored ({SaikoComun.Bolsa.Usados()}/{SaikoComun.Bolsa.Espacios} slots)  [{Nombre(TeclaInventario.Value)}] inventory"), 2.5f); }
                }
            }

            if (!SaikoComun.Bolsa.Ocupado && Input.GetKeyDown(TeclaInventario.Value)) AbrirCerrar(!inventarioAbierto);
            else if (inventarioAbierto && Input.GetKeyDown(KeyCode.Escape)) AbrirCerrar(false);
            if (inventarioAbierto) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; if (raton != null && raton.enabled) raton.enabled = false; accionPendiente = Bento.Actualizar(); }
            if (accionPendiente != null) { var a = accionPendiente; accionPendiente = null; a(cam); }
            RevisarLlave(cam); SacarSobrante(cam);
            if (SaikoComun.Bolsa.Ocupado) { }
            else if (Input.GetKeyDown(TeclaEspacio1.Value)) Elegir(cam, 1);
            else if (Input.GetKeyDown(TeclaEspacio2.Value)) { if (tiene) Elegir(cam, 2); else Avisar(T("Todavía no tienes la taser", "You don't have the taser yet"), 1.5f); }
            if (espacio == 2 && SaikoComun.Mano.Actual != "taser") Elegir(cam, 1);   // sacaste otra cosa (el celular)
            if (tiene && espacio == 2 && !inventarioAbierto && !SaikoComun.Bolsa.Curando && !SaikoComun.Bolsa.Ocupado && cerroEn != Time.frameCount && Time.timeScale > 0 && !Vista.Ocupada && Time.frameCount - SaikoComun.Bolsa.ClicPedido > 1 && Input.GetKeyDown(TeclaDisparar.Value)) Disparar(cam);
            if (tiene && !inventarioAbierto && !SaikoComun.Bolsa.Ocupado && Input.GetKeyDown(TeclaRecargar.Value)) Recargar(cam);
            if (espacio == 2) OcultarJuego(cam);

            Electricidad.Actualizar();

            // mantener a Saiko en el suelo hasta que pasen los segundos
            if (aturdida != null)
            {
                if (!congelada && Time.time >= congelarEn) Congelar(aturdida, true);
                if (Time.time >= proximoRegistro) { proximoRegistro = Time.time + 3f; MelonLogger.Msg($"Taser: estado={aturdida.currentActionState} congelada={congelada}"); }
                if (Time.time >= finAturdimiento)
                {
                    if (Electrocutada.Activa) { Electrocutada.Levantar(); congelada = false; } else Congelar(aturdida, false);
                    Electricidad.Terminar();
                    try { aturdida.GetToNormalStance(); } catch { }
                    MelonLogger.Msg("Taser: fin del aturdimiento, Saiko se levanta");
                    aturdida = null;
                }
            }
        }

        static void Congelar(Il2Cpp.YandereController y, bool si)
        {
            congelada = si;
            if (y.anim != null) y.anim.speed = si ? 0f : 1f;
            var ag = y.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (ag != null && ag.isOnNavMesh) { ag.isStopped = si; if (si) ag.velocity = Vector3.zero; }
            y.enabled = !si;
            MelonLogger.Msg("Taser: Saiko " + (si ? "inmovilizada" : "liberada"));
        }

        // usados por el modo de prueba
        internal static IEnumerable<GameObject> Recogibles => recogibles;
        internal static void RecogerForzado(GameObject g, Camera cam)
        {
            g.SetActive(false);
            if (g.name.EndsWith("taser")) { tiene = true; cargaTaser = 1; PonerEnMano(cam); } else baterias++; cargas = cargaTaser + baterias;
        }
        internal static int Cargas => cargas;
        internal static bool Tiene => tiene;
        internal static Il2Cpp.YandereController Aturdida => aturdida;
        internal static void DispararForzado(Camera cam) => Disparar(cam);

        // ---------- guardado ----------
        static readonly List<Vector3> posiciones = new();
        internal static IEnumerable<string> Estado()
        {
            var r = new List<string> { $"taser={(tiene ? 1 : 0)}", $"cargaTaser={cargaTaser}", $"baterias={baterias}" };
            var tomados = new List<string>();
            for (int i = 0; i < recogibles.Count; i++) if (recogibles[i] != null && !recogibles[i].activeSelf) tomados.Add(i.ToString());
            r.Add("recogidos=" + string.Join(",", tomados));
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            var pos = new List<string>(); foreach (var g in recogibles) if (g != null) { var p = g.transform.position; pos.Add($"{g.name.Substring(10)}:{p.x.ToString(ci)}:{p.y.ToString(ci)}:{p.z.ToString(ci)}"); }
            r.Add("objetos=" + string.Join("|", pos));
            return r;
        }
        internal static void Restaurar(Dictionary<string, string> d)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            // mismos objetos en los mismos lugares que en la partida guardada
            if (d.TryGetValue("objetos", out var o) && o.Length > 0)
            {
                foreach (var g in recogibles) if (g != null) Object.Destroy(g);
                recogibles.Clear();
                foreach (var e in o.Split('|'))
                {
                    var x = e.Split(':'); var go = x[0] == "taser" ? CrearTaser() : CrearBateria();
                    Colocar(go, new Vector3(float.Parse(x[1], ci), float.Parse(x[2], ci), float.Parse(x[3], ci)), x[0]);
                }
            }
            if (d.TryGetValue("recogidos", out var rr) && rr.Length > 0) foreach (var i in rr.Split(',')) { int k = int.Parse(i); if (k < recogibles.Count) recogibles[k].SetActive(false); }
            tiene = d.TryGetValue("taser", out var t) && t == "1";
            cargaTaser = d.TryGetValue("cargaTaser", out var c) ? int.Parse(c) : 0;
            baterias = d.TryGetValue("baterias", out var b) ? int.Parse(b) : 0;
            cargas = cargaTaser + baterias;
            if (tiene && Camera.main != null) { PonerEnMano(Camera.main); enMano.SetActive(false); espacio = 1; }
        }

        internal static string Nombre(KeyCode k) => SaikoComun.Teclas.Nombre(k);
        internal static string NombreViejo(KeyCode k)
        {
            var n = k.ToString();
            if (n.StartsWith("Alpha")) return n.Substring(5);
            switch (n)
            {
                case "Mouse0": return "CLIC IZQ."; case "Mouse1": return "CLIC DER."; case "Mouse2": return "CLIC CENTRAL";
                case "Mouse3": return "BOTÓN LATERAL 1"; case "Mouse4": return "BOTÓN LATERAL 2";
                case "Space": return "ESPACIO"; case "LeftShift": return "SHIFT IZQ."; case "RightShift": return "SHIFT DER.";
                case "LeftControl": return "CTRL IZQ."; case "RightControl": return "CTRL DER."; case "LeftAlt": return "ALT IZQ."; case "RightAlt": return "ALT GR";
                case "Return": return "ENTER"; case "Tab": return "TAB"; case "Backspace": return "RETROCESO"; case "CapsLock": return "BLOQ MAYÚS";
                case "UpArrow": return "FLECHA ARRIBA"; case "DownArrow": return "FLECHA ABAJO"; case "LeftArrow": return "FLECHA IZQ."; case "RightArrow": return "FLECHA DER.";
            }
            if (n.StartsWith("Keypad")) return "NUM " + n.Substring(6).ToUpper();
            return n.ToUpper();
        }

        // cambia de espacio: con la taser se esconde lo que el juego tenga en la mano (y vuelve al elegir el espacio 1)
        internal static void Elegir(Camera cam, int e)
        {
            if (e == espacio) return;
            espacio = e;
            SaikoComun.Mano.Actual = e == 2 ? "taser" : null;
            if (enMano != null) { enMano.SetActive(e == 2); if (e == 2) Vista.Sacar(); }
            if (e == 2)
            {
                ocultosJuego.Clear(); OcultarJuego(cam);
            }
            else { foreach (var r in ocultosJuego) if (r != null) r.enabled = true; ocultosJuego.Clear(); }
        }

        // la llave o la mano del juego pueden aparecer después de sacar la taser (por ejemplo, al terminar su animación): se revisa siempre
        static Camera[] camaras; static float proximaCamara; static Transform manoCuerpo; static float buscarMano;
        static void OcultarJuego(Camera cam)
        {
            if (camaras == null || Time.time > proximaCamara) { proximaCamara = Time.time + 1f; var raiz = cam.transform.parent != null ? cam.transform.parent : cam.transform; camaras = raiz.GetComponentsInChildren<Camera>(true); }
            foreach (var c in camaras)
            {
                if (c == null) continue;
                foreach (var r in c.GetComponentsInChildren<Renderer>(false))
                {
                    if (!r.enabled || r.name.StartsWith("SaikoMods") || (enMano != null && r.transform.IsChildOf(enMano.transform))) continue; bool propio = false;
                    for (var t = r.transform; t != null && t != c.transform; t = t.parent) if (t.name.StartsWith("SaikoMods")) { propio = true; break; }
                    if (propio) continue; r.enabled = false; if (!ocultosJuego.Contains(r)) ocultosJuego.Add(r);
                }
            }
            // y la mano derecha del cuerpo, que es la que empuña la taser: ahí el juego cuelga la llave o un ladrillo
            if (manoCuerpo == null && Time.time > buscarMano) { buscarMano = Time.time + 1f; var j = Object.FindObjectOfType<Il2Cpp.PlayerController>(); if (j != null && j.playerAnimModel != null && j.playerAnimModel.isHuman) manoCuerpo = j.playerAnimModel.GetBoneTransform(HumanBodyBones.RightHand); }
            if (manoCuerpo == null) return;
            foreach (var r in manoCuerpo.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled) continue; bool cosa = false; for (var t = r.transform; t != null && t != manoCuerpo; t = t.parent) if (t.name.Contains("Key") || t.name.Contains("rick")) { cosa = true; break; }
                if (cosa) { r.enabled = false; if (!ocultosJuego.Contains(r)) ocultosJuego.Add(r); }
            }
        }
        static void PonerEnMano(Camera cam)
        {
            if (enMano != null) return;
            Vista.Poner(cam); enMano = Vista.Mano;
        }
        internal static void DespuesDeLaCamara() { if (Activada.Value) Electrocutada.Actualizar(); if (Activada.Value && Camera.main != null) Vista.Actualizar(Camera.main, espacio == 2 && enMano != null && !inventarioAbierto && !SaikoComun.Bolsa.Curando, cargaTaser > 0); }

        static Vector3 Pecho(Il2Cpp.YandereController y)
        { try { var h = y.anim != null ? y.anim.GetBoneTransform(HumanBodyBones.Chest) : null; if (h != null) return h.position; } catch { } return y.transform.position + Vector3.up * 1.15f; }

        static void Disparar(Camera cam)
        {
            if (cargaTaser <= 0)
            {
                if (baterias <= 0) { Vista.Vacio(); Avisar(T("Sin carga: busca baterías", "No charge: look for batteries"), 2f); return; }
                Recargar(cam); return;   // primero mete la batería (se ve la animación) y el siguiente clic dispara
            }
            cargaTaser--; cargas = cargaTaser + baterias;
            Il2Cpp.YandereController blanco = null; float mejor = Alcance.Value;
            foreach (var y in Object.FindObjectsOfType<Il2Cpp.YandereController>())
            {
                var d = y.transform.position + Vector3.up * 1f - cam.transform.position;
                if (d.magnitude <= mejor && Vector3.Angle(cam.transform.forward, d) < 35f) { blanco = y; mejor = d.magnitude; }
            }
            var frente = cam.transform.position + cam.transform.forward * Alcance.Value;
            if (Physics.Raycast(cam.transform.position + cam.transform.forward * 0.35f, cam.transform.forward, out var pega, Alcance.Value, ~0, QueryTriggerInteraction.Ignore)) frente = pega.point;
            Vista.Disparo(blanco != null ? Pecho(blanco) : frente, blanco != null);
            if (blanco == null) { Avisar(T($"¡Fallaste! Cargas: {cargas}", $"You missed! Charges: {cargas}"), 2f); MelonLogger.Msg("Taser: disparo sin blanco"); return; }
            if (Electrocutada.Empezar(blanco, cam.transform.position)) congelada = true;
            else
            {
            bool cayo = false;
            try { blanco.GetsPushedDown(true); cayo = true; } catch (System.Exception e) { MelonLogger.Warning("Taser: GetsPushedDown falló: " + e.Message); }
            if (!cayo) { try { blanco.GetStunned(); } catch (System.Exception e) { MelonLogger.Warning("Taser: GetStunned falló: " + e.Message); } }
            congelada = false; congelarEn = Time.time + 1.6f;
            }
              // dejar que termine la caída y luego inmovilizarla
            aturdida = blanco; finAturdimiento = Time.time + Segundos.Value; Electricidad.Empezar(blanco, Segundos.Value);
            if (!Electrocutada.Activa) Avisar(T($"¡Saiko aturdida {Segundos.Value:0} s! Cargas: {cargas}", $"Saiko is down for {Segundos.Value:0} s! Charges: {cargas}"), 3f);
            MelonLogger.Msg($"Taser: Saiko aturdida, estado={blanco.currentActionState}");
        }

        static string T(string es, string en) => SaikoComun.Textos.T(es, en);
        static void Avisar(string t, float s) { aviso = t; finAviso = Time.time + s; }

        // ---------- llave del juego en la mano ----------
        static string llaveEnMano; static float proximaLlave; static string ultimoRegistro = "";
        static void RevisarLlave(Camera cam)
        {
            if (Time.time < proximaLlave) return; proximaLlave = Time.time + 0.5f;
            llaveEnMano = null; var nombres = new List<string>();
            foreach (var r in cam.GetComponentsInChildren<Renderer>(false))
            {
                if (enMano != null && r.transform.IsChildOf(enMano.transform)) continue;
                if (r.transform.name.StartsWith("SaikoMods")) continue;
                bool visible = r.enabled || ocultosJuego.Contains(r);
                if (!visible) continue;
                for (var t = r.transform; t != null && t != cam.transform; t = t.parent)
                {
                    var n = t.name; nombres.Add(n);
                    var nl = n.ToLower();
                    if (nl.Contains("key") || nl.Contains("llave")) { llaveEnMano = n; break; }
                }
                if (llaveEnMano != null) break;
            }
            var reg = string.Join(",", nombres.Distinct().Take(8));
            if (reg != ultimoRegistro) { ultimoRegistro = reg; MelonLogger.Msg("Inventario: en la mano del juego: " + (reg.Length > 0 ? reg : "(nada)") + (llaveEnMano != null ? "  → llave: " + llaveEnMano : "")); }
        }
        static string NombreLlave(string n)
        {
            var limpio = n.Replace("(Clone)", "").Replace("_", " ").Trim();
            foreach (var pre in new[] { "Key", "key", "KEY", "Llave", "llave" }) limpio = limpio.Replace(pre, "");
            limpio = limpio.Trim(' ', '-', '.');
            return limpio.Length > 0 && limpio.Length <= 8 ? "LLAVE " + limpio.ToUpper() : "LLAVE";
        }

        // ---------- inventario interactivo ----------
        static int seleccion = -1; static float escalaAntes = 1f; static KeyCode teclaPausa = KeyCode.None; static System.Action<Camera> accionPendiente;
        static Il2Cpp.MouseLook raton; static int cerroEn;
        internal static void AbrirCerrar(bool abrir)
        {
            if (abrir == inventarioAbierto) return;
            inventarioAbierto = abrir; SaikoComun.Bolsa.Abierta = abrir; cerroEn = Time.frameCount;
            var gm = Object.FindObjectOfType<Il2Cpp.HFPS_GameManager>();
            if (abrir)
            {
                escalaAntes = Time.timeScale > 0 ? Time.timeScale : 1f; Time.timeScale = 0f; seleccion = espacio == 2 ? 1 : 0; Bento.Abrir(seleccion);
                raton = Object.FindObjectOfType<Il2Cpp.MouseLook>(); if (raton != null) raton.enabled = false;   // la cámara sigue al ratón aunque el juego esté en pausa
                // bloquear cámara y movimiento como en los menús del juego, y que no se abra la pausa
                if (gm != null) { try { gm.LockStates(true, false, false, true, 0); } catch { } teclaPausa = gm.ShowPauseMenuKey; gm.ShowPauseMenuKey = KeyCode.None; }
            }
            else
            {
                Time.timeScale = escalaAntes; seleccion = -1; Bento.Cerrar(); if (raton != null) raton.enabled = true; raton = null;
                if (gm != null) { try { gm.LockStates(false, true, true, false, 0); } catch { } if (teclaPausa != KeyCode.None) gm.ShowPauseMenuKey = teclaPausa; }
                Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            }
        }
        // deja una batería en el suelo frente al jugador (se puede volver a recoger)
        internal static void Recargar(Camera cam)
        {
            if (!tiene || Vista.Ocupada) return;
            if (cargaTaser > 0) { Avisar(T("La taser ya está cargada", "The taser is already charged"), 1.2f); return; }
            if (baterias <= 0) { Avisar(T("No tienes baterías", "You have no batteries"), 1.5f); return; }
            baterias--; cargaTaser = 1; cargas = cargaTaser + baterias; Vista.Recarga(); Avisar(T("Taser recargada", "Taser reloaded"), 1.5f);
        }

        // partidas guardadas con el inventario anterior: lo que no cabe en los 6 espacios queda en el suelo
        static void SacarSobrante(Camera cam)
        {
            for (int v = 0; v < 12 && SaikoComun.Bolsa.Usados() > SaikoComun.Bolsa.Espacios; v++)
            {
                var venda = SaikoComun.Bolsa.Buscar("venda"); var bot = SaikoComun.Bolsa.Buscar("botiquin");
                if (venda != null && venda.Cantidad() > 2) venda.Tirar(); else if (baterias > 1) TirarBateria(cam); else if (bot != null && bot.Cantidad() > 0) bot.Tirar(); else if (venda != null && venda.Cantidad() > 0) venda.Tirar(); else TirarBateria(cam);
            }
        }
        internal static void TirarBateria(Camera cam)
        {
            if (baterias <= 0) return;
            baterias--; cargas = cargaTaser + baterias;
            var frente = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            var desde = cam.transform.position + frente * 0.9f;
            if (Physics.Raycast(cam.transform.position, frente, out var pared, 1.0f, ~0, QueryTriggerInteraction.Ignore)) desde = cam.transform.position + frente * Mathf.Max(0.2f, pared.distance - 0.25f);   // no atravesar paredes
            SaikoComun.Recursos.Suelo(desde, out var suelo);
            var go = CrearBateria(); Colocar(go, suelo, "bateria", false);
            Avisar(T("Batería tirada", "Battery dropped"), 1.5f);
        }

        // llaves que el juego tiene en su inventario ("B3-Key" → "B3")
        internal static string LlavesDelJuego(out int n)
        {
            var l = new List<string>(); var inv = Object.FindObjectOfType<Il2Cpp.Inventory>();
            if (inv != null && inv.ItemsCache != null) foreach (var i in inv.ItemsCache) if (i != null && i.ID >= 0 && !string.IsNullOrEmpty(i.Title)) { var x = i.Title.Replace("-Key", "").Replace(" Key", "").Replace("Key", "").Trim(' ', '-', '_'); if (!l.Contains(x)) l.Add(x); }
            n = l.Count; return string.Join(" · ", l).ToUpper();
        }

        internal static void Dibujar()
        {
            if (!Activada.Value) return;
            if (Time.time < finAviso && !inventarioAbierto && Time.timeScale > 0)
            {
                var est = new GUIStyle(); est.fontSize = Screen.height / 36; est.fontStyle = FontStyle.Bold; est.alignment = TextAnchor.MiddleCenter; est.normal.textColor = Color.white;
                GUI.Label(new Rect(0, Screen.height * 0.62f, Screen.width, 60), aviso, est);
            }
        }
    }
}
