// Misión del celular: la llave del escritorio (Llave.cs) cuelga en la sala de electricidad y abre el cajón de la oficina (ahí está el
// cargador), el celular está sin batería en la caja fuerte negra (Black Safe), se carga en el enchufe de la oficina solo si
// hay luz (Saiko puede cortarla) y agarra señal únicamente en la azotea.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;
using SaikoComun;

namespace SaikoPolice
{
    // celular con pantalla propia: cada cuadro de pantallas.png es una pantalla distinta
    internal class Telefono
    {
        internal readonly GameObject G; readonly MeshFilter vidrio; int n = -1; static Material mat;
        internal const int Muerto = 0, Cargando = 1, SinCorriente = 12, SinSenal = 13, Buscando = 14, ConSenal = 15, Marca1 = 16, Llamando = 19, Hablando = 20, Cortada = 21;
        internal Telefono(string nombre, int pantalla)
        {
            G = Recursos.Modelo("SaikoPolice", "celular.smd1"); G.name = nombre; var p = G.transform.Find("pantalla"); if (p != null) p.GetComponent<Renderer>().enabled = false;
            if (mat == null) mat = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave, mainTexture = Recursos.Imagen("SaikoPolice", "pantallas.png") };
            var q = new GameObject("vidrio"); q.transform.SetParent(G.transform, false); q.transform.localPosition = new Vector3(0, 0.073f, -0.0056f); var v = new Il2CppStructArray<Vector3>(4); var c = new Il2CppStructArray<Color32>(4); var t = new Il2CppStructArray<int>(6);
            for (int i = 0; i < 4; i++) { v[i] = new Vector3((i == 1 || i == 2 ? 1 : -1) * 0.0335f, (i >= 2 ? 1 : -1) * 0.067f, 0); c[i] = new Color32(255, 255, 255, 255); } t[0] = 0; t[1] = 2; t[2] = 1; t[3] = 0; t[4] = 3; t[5] = 2;
            var m = new Mesh { hideFlags = HideFlags.HideAndDontSave }; m.vertices = v; m.colors32 = c; m.SetTriangles(t, 0); m.RecalculateBounds(); vidrio = q.AddComponent<MeshFilter>(); vidrio.sharedMesh = m; var r = q.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Ver(pantalla);
        }
        internal void Ver(int k)
        {
            if (k == n || vidrio == null) return; n = k; float x = k % 8 / 8f, y = 1 - (k / 8 + 1) / 3f; var u = new Il2CppStructArray<Vector2>(4); for (int i = 0; i < 4; i++) u[i] = new Vector2(x + (i == 1 || i == 2 ? 0.1248f : 0.0002f), y + (i >= 2 ? 0.3331f : 0.0002f)); vidrio.sharedMesh.uv = u;
        }
        internal void Quitar() { if (G != null) UnityEngine.Object.Destroy(G); }
    }

    internal static class Mision
    {
        const string M = "SaikoPolice"; const float SegundosCarga = 30f;   // de 0 a 100 %
        static readonly CultureInfo ci = CultureInfo.InvariantCulture;
        static bool abierto;   // el cajón
        static int cargador;   // 0 en el cajón, 1 lo tengo, 2 puesto en el enchufe, 3 tirado en el suelo
        static Vector3 cargadorEn; static bool TengoCargador => cargador == 1 || cargador == 2;
        static int celular;    // 0 sin encontrar, 1 lo tengo, 2 cargando en el enchufe
        static float carga, corrido, arriba = -1; static bool celularPuesto, senal, listo; static float colocarEn = -1, reintento;
        static Telefono suelto, enCarga; static Transform cajon; static Vector3 cajonBase; static GameObject cargadorG, placa, cable; static Light luzCarga; static Vector3 enchufe, dondeCarga;
        static GameObject lienzo; static UnityEngine.UI.RawImage iCargador, iCelular; static UnityEngine.UI.Text nivel;
        static string E => Teclas.Nombre(KeyCode.E);
        static void Di(string es, string en, float s, bool mira = false) => Aviso.Poner(Textos.T(es, en), s, mira);

        internal static bool Tengo => celular == 1;
        internal static bool Cargado => carga >= 100f;
        internal static bool Senal => senal;
        internal static bool EnAzotea { get { var c = Camera.main; return c != null && c.transform.position.y > 8.6f; } }

        internal static void Iniciar(MelonPreferences_Category c)
        {
            Llave.Iniciar();
            // los dos van en los espacios generales del inventario, uno cada uno, mientras los llevas encima
            Bolsa.Ocupan["celular"] = () => Policia.Activado.Value ? (celular == 1 ? 1 : 0) + (cargador == 1 ? 1 : 0) : 0;
            Bolsa.Registrar(new ObjetoBolsa { Id = "celular", Nombre = "CELULAR", Maximo = 1, Boton = "USAR", Cantidad = () => Policia.Activado.Value && celular == 1 ? 1 : 0, Tecla = () => Policia.TeclaLlamar.Value, NoSePuede = () => null, Usar = () => Policia.Apretar = true, Tirar = () => Tirar(true), Icono = () => Recursos.Imagen(M, "icono_celular.png"), Detalle = () =>
                Cargado ? Textos.T("Batería completa.\n\nCon señal puedes llamar a la policía. Adentro no agarra: hay que subir a la azotea.", "Full battery.\n\nWith a signal you can call the police. Not inside: go up to the rooftop.")
                : (carga < 1 ? Textos.T("Está sin batería.", "The battery is dead.") : Textos.T($"Batería al {(int)carga} %: no alcanza para llamar.", $"Battery at {(int)carga} %: not enough to call.")) + "\n\n" + (TengoCargador ? Textos.T("Cárgalo en el enchufe de la oficina.", "Charge it at the office outlet.") : Textos.T("Falta encontrar su cargador.", "You still need its charger.")) });
            Bolsa.Registrar(new ObjetoBolsa { Id = "cargador", Nombre = "CARGADOR", Maximo = 1, Boton = "USAR", Cantidad = () => Policia.Activado.Value && cargador == 1 ? 1 : 0, Tecla = () => KeyCode.None, NoSePuede = () => "EN EL ENCHUFE", Usar = () => { }, Tirar = () => Tirar(false), Icono = () => Recursos.Imagen(M, "icono_cargador.png"), Detalle = () => Textos.T("Es del celular.\n\nSe conecta en el enchufe de la oficina.", "It belongs to the cellphone.\n\nPlug it in at the office outlet.") });
            Botin.Soltar["celular"] = p => { if (!Policia.Activado.Value || celular != 0 || suelto != null) return; var caja = GameObject.Find("SaikoMods_CajaFuerte"); Soltar(p, (caja != null ? caja.transform.rotation : Quaternion.identity) * Quaternion.Euler(12, 0, 0), 1f); celularPuesto = true; };
        }
        internal static void NuevaEscena()
        {
            Llave.NuevaEscena(); cargador = celular = 0; abierto = celularPuesto = senal = listo = false; carga = corrido = 0; arriba = colocarEn = -1; suelto = enCarga = null; cajon = null; cargadorG = placa = cable = null; luzCarga = null; if (lienzo != null) UnityEngine.Object.Destroy(lienzo); lienzo = null;
        }

        // ---------- guardar y cargar ----------
        static string P(GameObject g) { if (g == null) return ""; var p = g.transform.position; var q = g.transform.rotation; return string.Join(":", new[] { p.x, p.y, p.z, q.x, q.y, q.z, q.w, g.transform.localScale.x }.Select(v => v.ToString(ci))); }
        internal static IEnumerable<string> Estado() => new[] { "v=3", "fase=" + (celular > 0 ? 1 : 0), "llave=" + Llave.Estado(), "cajon=" + (abierto ? 1 : 0), "cargador=" + cargador, "cargadorEn=" + string.Join(":", new[] { cargadorEn.x, cargadorEn.y, cargadorEn.z }.Select(v => v.ToString(ci))), "celular=" + celular, "carga=" + carga.ToString("0.0", ci), "suelto=" + (suelto != null ? P(suelto.G) : "") };
        internal static void Restaurar(Dictionary<string, string> d)
        {
            string S(string k) => d.TryGetValue(k, out var x) ? x : ""; int N(string k) => int.TryParse(S(k), out var x) ? x : 0; if (!d.ContainsKey("fase")) return;
            suelto?.Quitar(); suelto = null; enCarga?.Quitar(); enCarga = null; if (cable != null) UnityEngine.Object.Destroy(cable); cable = null; if (cargadorG != null) UnityEngine.Object.Destroy(cargadorG); cargadorG = null; senal = false; arriba = -1; colocarEn = -1;
            if (!d.ContainsKey("v"))   // partida de antes de la misión: si ya tenía el celular, queda cargado
            {
                Llave.Restaurar(""); cargador = 0; abierto = false; corrido = 0; celular = N("fase"); carga = celular == 1 ? 100 : 0; celularPuesto = celular == 1; var x = S("mapa").Split(':');
                if (celular == 0 && x.Length == 4) { Soltar(new Vector3(float.Parse(x[0], ci), float.Parse(x[1], ci), float.Parse(x[2], ci)), Quaternion.Euler(0, float.Parse(x[3], ci), 0) * Quaternion.Euler(90, 0, 0), 1.25f); celularPuesto = true; } return;
            }
            Llave.Restaurar(S("llave")); abierto = N("cajon") == 1; corrido = abierto ? 1 : 0; cargador = N("cargador"); celular = N("celular"); float.TryParse(S("carga"), NumberStyles.Float, ci, out carga);
            var ce = S("cargadorEn").Split(':'); if (cargador == 3 && ce.Length == 3) cargadorEn = new Vector3(float.Parse(ce[0], ci), float.Parse(ce[1], ci), float.Parse(ce[2], ci)); else if (cargador == 3) cargador = 1;
            var q = S("suelto").Split(':').Select(v => float.TryParse(v, NumberStyles.Float, ci, out var f) ? f : 0).ToArray(); if (celular == 0 && q.Length == 8) Soltar(new Vector3(q[0], q[1], q[2]), new Quaternion(q[3], q[4], q[5], q[6]), q[7]); celularPuesto = celular > 0 || suelto != null;
        }

        // ---------- poner las cosas ----------
        static void Soltar(Vector3 p, Quaternion r, float escala)
        {
            suelto = new Telefono("SaikoMods_celular", Telefono.Muerto); var t = suelto.G.transform; t.position = p; t.rotation = r; t.localScale = Vector3.one * escala; var l = new GameObject("brillo").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(0, 0.07f, -0.12f); l.type = LightType.Point; l.range = 0.5f; l.intensity = 0.55f; l.color = new Color(1f, 0.45f, 0.4f);
        }
        static void Colocar()
        {
            if (!celularPuesto && !(Botin.TaserEnCaja?.Invoke() == true && Botin.CajaAbierta?.Invoke() != true))   // sin la caja fuerte (o si ya estaba abierta): en un escondite cualquiera
            {
                celularPuesto = true; var l = Sitios.Escondites(1); if (l.Count == 0) l = Sitios.Piso(1);
                foreach (var q in l) { var p = q; if (Physics.Raycast(q + Vector3.up * 0.25f, Vector3.down, out var h, 1.6f, ~0, QueryTriggerInteraction.Ignore) && h.normal.y > 0.7f) p = h.point; Soltar(p + Vector3.up * 0.008f, Quaternion.Euler(0, UnityEngine.Random.Range(0f, 360f), 0) * Quaternion.Euler(90, 0, 0), 1.25f); MelonLogger.Msg("Policía: celular en " + p.ToString()); break; }
            }
        }
        // el cajón es el del escritorio de la oficina, que el juego trae modelado pero quieto; el enchufe es propio
        static void Armar()
        {
            listo = true;
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t.name != "draws" || !t.gameObject.scene.IsValid() || t.parent == null || !t.parent.name.StartsWith("Office Table")) continue; var r = t.GetComponentInChildren<MeshRenderer>(true); if (r == null || (r.bounds.center - new Vector3(14.75f, 5.1f, 22.6f)).magnitude > 1.5f) continue; cajon = t; cajonBase = t.position; break;
            }
            if (cajon == null) MelonLogger.Warning("Policía: no encontré el cajón del escritorio");
            enchufe = new Vector3(15.97f, 4.50f, 17.935f); if (Physics.Raycast(new Vector3(15.97f, 4.50f, 18.6f), Vector3.back, out var h, 1.2f, ~0, QueryTriggerInteraction.Ignore) && h.normal.z > 0.9f) enchufe = h.point;
            placa = Recursos.Modelo(M, "enchufe.smd1"); placa.name = "SaikoMods_enchufe"; placa.transform.position = enchufe; dondeCarga = enchufe + new Vector3(-0.15f, -0.394f, 0.088f);
            MelonLogger.Msg($"Policía: enchufe en {enchufe.ToString()}, cajón {(cajon != null ? cajonBase.ToString() : "-")}");
        }
        static void Objetos()
        {
            // cargador dentro del cajón
            if ((cargador == 0 || cargador == 3) && cargadorG == null) { cargadorG = Recursos.Modelo(M, "cargador.smd1"); cargadorG.name = "SaikoMods_cargador"; cargadorG.transform.localScale = Vector3.one * 1.15f; cargadorG.transform.rotation = Quaternion.Euler(0, 205, 0); var l = new GameObject("brillo").AddComponent<Light>(); l.transform.SetParent(cargadorG.transform, false); l.transform.localPosition = new Vector3(0, 0.16f, 0); l.type = LightType.Point; l.range = 0.6f; l.intensity = 0.7f; l.color = new Color(1f, 0.95f, 0.85f); }
            if (TengoCargador && cargadorG != null) { UnityEngine.Object.Destroy(cargadorG); cargadorG = null; }
            if (cargadorG != null && cargador == 3) { cargadorG.transform.position = cargadorEn; if (!cargadorG.activeSelf) cargadorG.SetActive(true); }
            else if (cargadorG != null) { cargadorG.transform.position = new Vector3(14.72f, 5.042f, 22.46f) + Vector3.back * (0.42f * Mathf.SmoothStep(0, 1, corrido)); if (cargadorG.activeSelf != corrido > 0) cargadorG.SetActive(corrido > 0); }
            if (abierto && corrido < 1) corrido = Mathf.Min(1, corrido + Time.deltaTime / 0.6f);
            if (cajon != null) { var p = cajonBase + Vector3.back * (0.42f * Mathf.SmoothStep(0, 1, corrido)); if ((cajon.position - p).sqrMagnitude > 1e-7f) { cajon.position = p; foreach (var c in cajon.GetComponentsInChildren<Collider>(true)) c.enabled = corrido <= 0; } }
            // cable puesto en la pared y celular cargando
            if (cargador == 2 && cable == null) { cable = Recursos.Modelo(M, "cable.smd1"); cable.name = "SaikoMods_cable"; cable.transform.position = enchufe; }
            if (celular == 2 && enCarga == null)
            {
                enCarga = new Telefono("SaikoMods_celular_carga", Telefono.Cargando); var t = enCarga.G.transform; t.position = dondeCarga; t.rotation = Quaternion.Euler(0, 180, 0) * Quaternion.Euler(20, 0, 0); t.localScale = Vector3.one * 1.15f;
                luzCarga = new GameObject("luz").AddComponent<Light>(); luzCarga.transform.SetParent(t, false); luzCarga.transform.localPosition = new Vector3(0, 0.09f, -0.2f); luzCarga.type = LightType.Point; luzCarga.range = 0.9f;
            }
            if (celular != 2 && enCarga != null) { enCarga.Quitar(); enCarga = null; }
            if (enCarga != null) { bool hay = HayLuz(); enCarga.Ver(Cargado ? Telefono.Cargando + 10 : hay ? Telefono.Cargando + Mathf.Clamp((int)(carga / 10), 0, 9) : Telefono.SinCorriente); if (luzCarga != null) { luzCarga.color = hay || Cargado ? new Color(0.45f, 1f, 0.6f) : new Color(1f, 0.4f, 0.35f); luzCarga.intensity = hay || Cargado ? 0.8f : 0.4f; } }
        }
        internal static bool HayLuz() { var m = Il2Cpp.DoorAndKeyManager.instance; return m != null && m.electricity != null && m.electricity.isPoweredOn; }
        static bool Mira(Camera c, Vector3 p, float dist, float ang) { var d = p - c.transform.position; return d.magnitude < dist && Vector3.Angle(c.transform.forward, d) < ang; }

        // ---------- cada cuadro ----------
        internal static void Actualizar()
        {
            Llave.Actualizar(abierto); if (!Guardado.Cargando && !celularPuesto) { if (colocarEn < 0) colocarEn = Time.time + 2.5f; else if (Time.time >= colocarEn) { colocarEn = Time.time + 2f; Colocar(); } }
            if (!listo) { if (reintento < 1.2f) { reintento += Time.deltaTime; return; } reintento = 0; Armar(); } Objetos();
            if (celular == 2 && !Cargado && HayLuz()) { carga = Mathf.Min(100, carga + Time.deltaTime * 100f / SegundosCarga); if (Cargado) { var c0 = Camera.main; bool cerca = c0 != null && (c0.transform.position - enchufe).magnitude < 14; Recursos.Sonar(M, "enchufar.wav", cerca ? 0.5f : 0); if (cerca) Di("El celular terminó de cargar", "The cellphone is fully charged", 3f); } }
            // señal: solo en la azotea, y tarda un poco en agarrar
            if (celular == 1 && Cargado && EnAzotea) { if (arriba < 0) arriba = Time.time; if (!senal && Time.time > arriba + 2.5f) { senal = true; Recursos.Sonar(M, "senal.wav", 0.8f); Di($"¡El celular agarró señal!\n[{Teclas.Nombre(Policia.TeclaLlamar.Value)}] Llamar a la policía (110)", $"The cellphone got a signal!\n[{Teclas.Nombre(Policia.TeclaLlamar.Value)}] Call the police (110)", 6f); } } else { arriba = -1; senal = false; }
        }
        // objetos y lugares que se usan con E; false si no hay nada a la vista
        internal static bool Apretar;   // para pruebas: hace de tecla E por un cuadro
        internal static void Usar(Camera cam)
        {
            bool e = Input.GetKeyDown(KeyCode.E) || Apretar; Apretar = false; var pc = suelto != null ? suelto.G.transform.TransformPoint(new Vector3(0, 0.07f, 0)) : Vector3.zero;
            if (suelto != null && Mira(cam, pc, 2.2f, 18f) && Apunta.Es("celular", Vector3.Angle(cam.transform.forward, pc - cam.transform.position)))
            {
                Di($"[{E}] Recoger el celular", $"[{E}] Pick up the cellphone", 0.1f, true); if (!e || !Cabe()) return; suelto.Quitar(); suelto = null; celular = 1; Recursos.Sonar(M, "colgar.wav", 0.4f);
                if (carga >= 1) { Di($"Celular guardado: batería al {(int)carga} %", $"Cellphone stored: battery at {(int)carga} %", 3f); return; }
                Di("Un celular... pero está sin batería.\n" + (TengoCargador ? "El cargador sirve: hay un enchufe en la oficina." : "Hay que encontrar su cargador."), "A cellphone... but the battery is dead.\n" + (TengoCargador ? "The charger fits: there is an outlet in the office." : "You need to find its charger."), 6f); return;
            }
            var frente = new Vector3(14.75f, 5.14f, 22.2f) + Vector3.back * (0.2f * corrido);
            if (cajon != null && !abierto && Mira(cam, frente, 2f, 20f))
            {
                if (!Llave.Tengo) { Di("Cajón con llave", "Locked drawer", 0.1f, true); if (e) DelJuego.Sonar("DOOR_Locked_Metal_Door_Locked_Try_Open_stereo", frente, 0.5f); return; }
                Di($"[{E}] Abrir el cajón con la llave", $"[{E}] Unlock the drawer", 0.1f, true); if (e) { Llave.Usar(); abierto = true; DelJuego.Sonar("DoorUnlock02", frente, 0.7f); Recursos.Sonar(M, "cajon.wav", 0.8f); } return;
            }
            if (cargadorG != null && (corrido >= 1 || cargador == 3) && Mira(cam, cargadorG.transform.position, 2.2f, 24f)) { Di($"[{E}] Recoger el cargador", $"[{E}] Pick up the charger", 0.1f, true); if (e && Cabe()) { cargador = 1; Recursos.Sonar(M, "desenchufar.wav", 0.5f); Di("Cargador de celular. " + (celular == 1 ? "Hay un enchufe en esta oficina." : "Falta el celular."), "Cellphone charger. " + (celular == 1 ? "There is an outlet in this office." : "Now you need the cellphone."), 4f); } return; }
            if (listo && (Mira(cam, enchufe, 2.3f, 16f) || Mira(cam, dondeCarga + Vector3.up * 0.08f, 2.3f, 16f)))
            {
                if (celular == 2)
                {
                    string es = Cargado ? "Carga completa" : HayLuz() ? $"Cargando: {(int)carga} %" : $"No hay luz: no está cargando ({(int)carga} %)\nHay que conectarla en la sala de electricidad", en = Cargado ? "Fully charged" : HayLuz() ? $"Charging: {(int)carga} %" : $"No power: it is not charging ({(int)carga} %)\nTurn it on in the electrical room";
                    Di($"{es}\n[{E}] Sacar el celular", $"{en}\n[{E}] Take the cellphone", 0.1f, true); if (e && Cabe()) { celular = 1; Recursos.Sonar(M, "desenchufar.wav", 0.6f); if (Cargado) Di("Batería completa. Adentro no hay señal:\nhay que subir a la azotea.", "Full battery. There is no signal inside:\ngo up to the rooftop.", 5f); } return;
                }
                if (celular == 1 && !Cargado && TengoCargador) { Di($"[{E}] Poner a cargar el celular", $"[{E}] Charge the cellphone", 0.1f, true); if (e) { celular = cargador = 2; Recursos.Sonar(M, HayLuz() ? "enchufar.wav" : "desenchufar.wav", 0.7f); if (!HayLuz()) Di("No pasa nada... no hay luz.\nHay que conectarla en la sala de electricidad.", "Nothing happens... the power is out.\nTurn it on in the electrical room.", 5f); } return; }
                if (!TengoCargador) { Di("Un enchufe" + (celular == 1 ? ". Falta el cargador" : ""), "A power outlet" + (celular == 1 ? ". The charger is missing" : ""), 0.1f, true); return; } if (cargador == 1 && celular == 0) { Di("Un enchufe. Falta el celular", "A power outlet. The cellphone is missing", 0.1f, true); return; }
            }
        }
        static bool Cabe() { if (Bolsa.Cabe(1)) return true; Di("Inventario lleno: usa o tira algo", "Inventory full: use or drop something", 2.5f); return false; }
        // lo deja en el suelo, frente al jugador (se puede volver a recoger)
        static void Tirar(bool esCelular)
        {
            var cam = Camera.main; if (cam == null || (esCelular ? celular : cargador) != 1) return; if (esCelular && Policia.EnLlamada) { Di("No ahora: estás en una llamada", "Not now: you are on a call", 2f); return; }
            var f = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized; float d = 0.95f; if (Physics.Raycast(cam.transform.position, f, out var pared, 1.15f, ~0, QueryTriggerInteraction.Ignore)) d = Mathf.Max(0.2f, pared.distance - 0.3f);
            Recursos.Suelo(cam.transform.position + f * d + Vector3.Cross(Vector3.up, f) * UnityEngine.Random.Range(-0.3f, 0.3f), out var s);
            if (esCelular) { Policia.Bajar(); celular = 0; suelto?.Quitar(); Soltar(s + Vector3.up * 0.008f, Quaternion.Euler(0, UnityEngine.Random.Range(0f, 360f), 0) * Quaternion.Euler(90, 0, 0), 1.25f); Di("Celular tirado", "Cellphone dropped", 1.5f); }
            else { cargador = 3; cargadorEn = s + Vector3.up * 0.01f; Di("Cargador tirado", "Charger dropped", 1.5f); } Recursos.Sonar(M, "colgar.wav", 0.4f);
        }
        // aprieta la tecla de llamar sin poder llamar: lo saca, lo mira y dice por qué. Devuelve la pantalla que se ve, o -1 si no lo tiene encima
        internal static int PorQueNo()
        {
            if (celular == 0) return -1; if (celular == 2) { Di("El celular quedó cargando en la oficina", "The cellphone is charging in the office", 3f); return -1; }
            if (!Cargado) { if (carga < 1) Di("Sin batería. " + (TengoCargador ? "Hay que cargarlo en el enchufe de la oficina" : "Falta el cargador"), "Dead battery. " + (TengoCargador ? "Charge it at the office outlet" : "The charger is missing"), 3f); else Di($"Batería al {(int)carga} %: no aguanta una llamada.\nHay que cargarlo completo", $"Battery at {(int)carga} %: not enough for a call.\nCharge it fully", 3f); return Telefono.Muerto; }
            if (!EnAzotea) { Di("Sin señal. En la azotea debería agarrar", "No signal. It should work on the rooftop", 3f); return Telefono.SinSenal; } Di("Buscando señal...", "Searching for signal...", 2f); return Telefono.Buscando;
        }

        // ---------- íconos ----------
        internal static void Iconos(bool ver)
        {
            try
            {
                bool hay = ver && !Bolsa.Abierta && (Bolsa.HayPantalla ? celular == 2 : cargador == 1 || celular > 0); if (lienzo == null) { if (!hay) return; lienzo = Lienzo.Crear("SaikoMods_Celular", 84); var p = lienzo.transform; iCargador = Lienzo.Imagen(p, "cargador", Recursos.Imagen(M, "icono_cargador.png"), 812, -212, 60, 60); iCelular = Lienzo.Imagen(p, "celular", Recursos.Imagen(M, "icono_celular.png"), 884, -206, 64, 64); nivel = Lienzo.Texto(p, "nivel", "", 22, Color.white, TextAnchor.MiddleCenter, 884, -252, 130, 28); }
                if (lienzo.activeSelf != hay) lienzo.SetActive(hay); if (!hay) return; iCargador.enabled = cargador == 1; iCelular.enabled = nivel.enabled = celular > 0; if (celular == 0) return;
                bool corte = celular == 2 && !Cargado && !HayLuz(); nivel.text = corte ? Textos.T("SIN LUZ", "NO POWER") : senal ? Textos.T("SEÑAL", "SIGNAL") : $"{(int)carga} %"; nivel.color = corte || carga < 1 ? new Color(1f, 0.45f, 0.4f) : Cargado ? new Color(0.6f, 1f, 0.7f) : new Color(1f, 0.88f, 0.6f); iCelular.color = celular == 2 ? new Color(1, 1, 1, 0.55f) : Color.white;
            }
            catch (Exception e) { MelonLogger.Warning("Policía: íconos: " + e.Message); lienzo = null; }
        }
        // para pruebas: 2 cajón abierto, 3 cargador, 4 celular, 5 cargando, 6 cargado y en la mano
        internal static void Dar(int n) { if (n >= 2) abierto = true; if (n >= 3) cargador = Math.Max(cargador, 1); if (n >= 4) { suelto?.Quitar(); suelto = null; celular = 1; celularPuesto = true; } if (n >= 5) celular = cargador = 2; if (n >= 6) { celular = 1; carga = 100; } }
        internal static void Cargar(int n) => carga = n;
        internal static void ProbarLlave(int n) { Llave.Restaurar(""); MelonLogger.Msg($"clavo {n}: {Llave.Colgar(n)}"); }
        internal static void Cuenta() => MelonLogger.Msg($"MISION llave={Llave.Estado()} tengo={Llave.Tengo} cajon={abierto}/{corrido:0.00} cargador={cargador} celular={celular} carga={carga:0.0} luz={HayLuz()} señal={senal} azotea={EnAzotea} suelto={(suelto != null ? suelto.G.transform.position.ToString() : "-")} cam={Camera.main?.transform.position.ToString()}");
    }
}
