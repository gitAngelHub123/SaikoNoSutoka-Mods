// Director de cine compartido por los finales de los mods (Amor corrupto, Policía, Exorcismo).
// La escena la dirige un guion de texto (Mods/<Mod>/recursos/<guion>.txt), con los personajes, las animaciones y las voces del propio juego.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SaikoComun
{
    public static partial class Textos
    {
        public static bool Ingles;   // solo para pruebas
        // español si el juego está en español (Language = 5); en cualquier otro idioma, inglés
        public static bool EnEspanol => !Ingles && PlayerPrefs.GetInt("Language", 0) == 5;
        public static string T(string es, string en) => EnEspanol ? es : en;
    }
    public static partial class Cine
    {
        static string M = "SaikoKiss"; public static string De => M;   // mod dueño de la escena en curso
        public static bool Activo { get; private set; } public static bool DeNoche { get; private set; } = true;
        public static Action<Vector3, float> Corazon;

        class Actor
        {
            public Vector3? AlcIzq, AlcDer; public float PesoIzq, PesoDer, MetaIzq, MetaDer, Flota, FlotaFrec = 1, Incl, InclMeta, Lado, LadoMeta, InclVel = 60;
            public string Nombre; public GameObject G; public Animator A; public bool Copia;
            public Vector3 Pos, Meta; public float Giro, MetaGiro, T0, Dur; public bool Colocado;
            public float Mirar, MirarMeta, SaltoT0 = -1, SaltoDur, SaltoAlto; public int Saltos; public float HablaHasta; public SkinnedMeshRenderer Cara; public readonly Dictionary<int, (float de, float a, float t0, float d)> Formas = new(); public Actor MirarA; public Cuerpo Propio; public Vector3? CodoIzq, CodoDer; public Actor Sobre; public Vector3 SobreEn; public float SobreGiro; public float SobreT0, SobreDur, MiraMax = 65, OjosPeso, OjosMeta; public Vector3 SobreDeP; public Quaternion SobreDeR; public Actor OjosA; public bool OjosCam; public float PiernasPeso, PiernasMeta, PiernasVel = 3, PiT0, PiDur; public Vector3 PiDe, PiA; public Quaternion PieI = Quaternion.identity, PieD = Quaternion.identity; public bool PieListo; public Vector3? Esposada; public bool Acelera, OjosFijos; public Quaternion OjoI = Quaternion.identity, OjoD = Quaternion.identity; public Agarre AgarraIzq, AgarraDer; public Quaternion CaraLocal; public bool TieneCara;
        }
        static readonly Dictionary<string, Actor> actores = new();
        static readonly Dictionary<string, Light> luces = new();
        static readonly List<(Behaviour c, bool antes)> apagados = new();
        static readonly List<GameObject> creados = new(); static readonly List<Renderer> escondidos = new(); static readonly List<(GameObject g, bool antes)> objetos = new();
        static Actor manoDe, manoEn; static bool manoIzq, tomados; static float manoFrente = 0.1f, manoAlto, manoPeso, manoMeta;
        static Il2Cpp.YandereController ella; static Il2Cpp.YandereAI ia; static Il2Cpp.PlayerController pc;
        static Vector3 escena; static float escenaGiro;
        static Vector3 camP, camM, camP0, camM0; static float camF, camF0, camT0, camDur, fovAntes; static bool camPuesta; static Actor camA; static float caDist, caAng, caAlto, caMira;
        static Color ambienteAntes; static float temblor; static List<string> lineas = new(); static int pos; static float seguir; static bool saltado, saltarYa;
        public static bool Anotar; public static float RelojReal; static void AvanzarReal() => RelojReal += Time.captureFramerate > 0 ? 1f / Time.captureFramerate : Time.unscaledDeltaTime;
        public static float Reloj;   // segundos desde que empezó la escena

        // ---------- interfaz: franjas de cine, fundido, subtítulos y título ----------
        static GameObject lienzo; static RawImage tapa, arriba, abajo; static Text sub, titulo, bajada, omitir;
        static Color tapaColor = Color.black; static float tapaA, tapaMeta, tapaVel; static float subHasta, tituloDesde = -1, tituloHasta, tituloFundido = 1f; static float franjas;
        static AudioSource musica, fondo; static float musVol, musMeta, musVel, fonVol, fonMeta, fonVel;

        static Texture2D Blanco() => Texture2D.whiteTexture;
        static void CrearLienzo()
        {
            if (lienzo != null) return;
            lienzo = Lienzo.Crear("SaikoMods_Final", 500); var p = lienzo.transform;
            arriba = Lienzo.Imagen(p, "arriba", Blanco(), 0, 540 + 70, 4000, 140); abajo = Lienzo.Imagen(p, "abajo", Blanco(), 0, -540 - 70, 4000, 140); arriba.color = abajo.color = Color.black;
            tapa = Lienzo.Imagen(p, "tapa", Blanco(), 0, 0, 4000, 2400); tapa.color = new Color(0, 0, 0, 0);
            sub = Lienzo.Texto(p, "subtitulo", "", 40, Color.white, TextAnchor.MiddleCenter, 0, -388, 1500, 120);
            titulo = Lienzo.Texto(p, "titulo", "", 108, new Color(0.86f, 0.10f, 0.17f), TextAnchor.MiddleCenter, 0, 40, 1800, 160);
            bajada = Lienzo.Texto(p, "bajada", "", 40, new Color(1f, 0.85f, 0.88f), TextAnchor.MiddleCenter, 0, -80, 1500, 160);
            omitir = Lienzo.Texto(p, "omitir", "", 24, new Color(1, 1, 1, 0.45f), TextAnchor.MiddleRight, 700, -510, 460, 40);
        }

        // ---------- inicio y fin ----------
        public static bool Empezar(string mod, string guion, Il2Cpp.YandereController y, Il2Cpp.PlayerController j)
        {
            try
            {
                if (Activo) return false; M = mod; ella = y; pc = j; ia = Object.FindObjectOfType<Il2Cpp.YandereAI>(); if (ella == null || ella.anim == null || Camera.main == null) return false;
                lineas = guion != null ? new List<string>(File.ReadAllLines(Recursos.Ruta(M, guion))) : new List<string>(); pos = 0; seguir = 0; saltado = false; Reloj = 0; RelojReal = 0;
                sinFranjas = false; FijarCalidad(); CrearLienzo(); tapaA = tapaMeta = 0; franjas = 0; sub.text = titulo.text = bajada.text = ""; tituloDesde = -1; temblor = 0; camPuesta = false; camA = null; colas.Clear(); LimpiarExtra(); fovAntes = Camera.main.fieldOfView; ambienteAntes = RenderSettings.ambientLight;
                Activo = true; DeNoche = true; Bolsa.Ocupado = true; Congelar(); MelonLogger.Msg("Cine: empieza, luz ambiente " + ambienteAntes.ToString()); return true;
            }
            catch (Exception e) { MelonLogger.Error("Cine: no pudo empezar: " + e); Cortar(); return false; }
        }
        static void Apagar(Behaviour c) { if (c == null || !c.enabled) return; apagados.Add((c, true)); c.enabled = false; }
        static void Congelar()
        {
            apagados.Clear(); Apagar(pc); Apagar(ella); Apagar(ia); Apagar(ella.mood); Apagar(ella.playerAgent); foreach (var c in ella.GetComponentsInChildren<MonoBehaviour>(true)) if (c != null && c.GetIl2CppType().Name.Contains("LookAtIK")) Apagar(c);   // el juego le gira la cabeza y los ojos hacia el jugador: en la escena manda el guion
            ella.anim.enabled = true; ella.anim.applyRootMotion = false; ella.anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var p in ella.anim.parameters) { if (p.type == AnimatorControllerParameterType.Bool) ella.anim.SetBool(p.name, false); else if (p.type == AnimatorControllerParameterType.Trigger) ella.anim.ResetTrigger(p.name); else if (p.type == AnimatorControllerParameterType.Float) ella.anim.SetFloat(p.name, 0); }
            Apagar(Object.FindObjectOfType<Il2Cpp.CameraMotionController>()); var ma = Camera.main.GetComponent<Animator>(); if (ma != null) Apagar(ma);
            escondidos.Clear(); if (pc != null) foreach (var r in pc.GetComponentsInChildren<Renderer>(false)) if (r.enabled) { r.enabled = false; escondidos.Add(r); }
            manoDe = null; manoPeso = manoMeta = 0; objetos.Clear(); if (ella.knifes != null) foreach (var k in ella.knifes) if (k != null) objetos.Add((k, k.activeSelf)); if (ella.bookObj != null) objetos.Add((ella.bookObj, ella.bookObj.activeSelf));
            foreach (var c in Object.FindObjectsOfType<Canvas>()) if (c.isRootCanvas && c.gameObject != lienzo) Apagar(c);
            foreach (var c in Object.FindObjectsOfType<Camera>()) if (c != Camera.main && c.targetTexture == null) Apagar(c);   // brazos y linterna en primera persona
            var cc = pc != null ? pc.GetComponent<CharacterController>() : null; if (cc != null) cc.enabled = false;
            foreach (var a in Object.FindObjectsOfType<AudioSource>()) if (a.isPlaying && a.loop) { apagados.Add((a, true)); a.enabled = false; }   // música y ambiente de la partida
            var act = new Actor { Nombre = "ella", G = ella.gameObject, A = ella.anim, Pos = ella.transform.position, Meta = ella.transform.position, Giro = ella.transform.eulerAngles.y, MetaGiro = ella.transform.eulerAngles.y, Colocado = true }; actores["ella"] = act;
        }
        static void Limpiar()
        {
            foreach (var a in actores.Values) if (a.Copia && a.G != null) Object.Destroy(a.G); actores.Clear();
            foreach (var l in luces.Values) if (l != null) Object.Destroy(l.gameObject); luces.Clear(); QuitarAspecto(); lineasUI = ruidoUI = destelloUI = null;
            LimpiarExtra(); foreach (var g in creados) if (g != null) Object.Destroy(g); creados.Clear();
            if (musica != null) { musica.Stop(); Object.Destroy(musica.gameObject); musica = null; } if (fondo != null) { fondo.Stop(); Object.Destroy(fondo.gameObject); fondo = null; }
            if (lienzo != null) Object.Destroy(lienzo); lienzo = null; Activo = false; Bolsa.Ocupado = false;
        }
        // algo falló: la partida sigue como si nada
        public static void Cortar()
        {
            try { QuitarAspecto(); if (ella != null && animadorElla != null) ella.anim.runtimeAnimatorController = animadorElla; } catch { } animadorElla = null;
            foreach (var (c, _) in apagados) if (c != null) c.enabled = true; apagados.Clear(); foreach (var r in escondidos) if (r != null) r.enabled = true; escondidos.Clear(); foreach (var (g, b) in objetos) if (g != null) g.SetActive(b); objetos.Clear(); var cc = pc != null ? pc.GetComponent<CharacterController>() : null; if (cc != null) cc.enabled = true;
            if (Camera.main != null && fovAntes > 1) { Camera.main.fieldOfView = fovAntes; RenderSettings.ambientLight = ambienteAntes; } try { DevolverHora(); if (ella != null) Limpia(false); } catch { } horaGuardada = false; Limpiar();
        }
        public static void NuevaEscena() { if (Activo || lienzo != null) { apagados.Clear(); Limpiar(); } }
        static void AlMenu() { try { QuitarAspecto(); DevolverHora(); Limpia(false); } catch { } horaGuardada = false; MelonLogger.Msg($"Cine: terminó a los {Reloj:0.0} s; vuelve al menú"); Cursor.visible = true; Cursor.lockState = CursorLockMode.None; Time.timeScale = 1; UnityEngine.SceneManagement.SceneManager.LoadScene(0); }

        // ---------- cada cuadro ----------
        public static void Actualizar()
        {
            if (!Activo) return; float dt = Time.deltaTime; Reloj += dt;
            try
            {
                if (ella == null || Camera.main == null) { Cortar(); return; }
                if (lineas.Count > 0 && !saltado && Reloj > 1.5f && (saltarYa || Input.GetKeyDown(KeyCode.Escape))) { saltado = true; saltarYa = false; tapaColor = Color.black; tapaMeta = 1; tapaVel = 2; musMeta = 0; musVel = 2; sub.text = ""; int f = lineas.FindIndex(l => Es(l, "marca fin")); pos = f < 0 ? lineas.Count : f; seguir = Reloj + 0.7f; }
                while (Activo && pos < lineas.Count && Reloj >= seguir) Orden(lineas[pos++]); AplicarRampas(); ActualizarPelicula();
            }
            catch (Exception e) { MelonLogger.Error($"Cine: línea {pos}: {e}"); Cortar(); }
        }
        static bool Es(string l, string marca) { int c = l.IndexOf("//", StringComparison.Ordinal); return (c >= 0 ? l.Substring(0, c) : l).Trim() == marca; }
        static void Buscar(string marca) { int i = lineas.FindIndex(l => Es(l, marca)); if (i < 0) MelonLogger.Warning("Cine: falta en el guion: " + marca); if (i >= 0) pos = i; }

        public static void Tarde()
        {
            if (!Activo) return; AvanzarReal(); float dt = Time.deltaTime; var cam = Camera.main; if (cam == null) return;
            foreach (var a in actores.Values) if (a.G != null && a.Colocado)
            {
                Colocar(a);
            }
            MoverPuertas(); MoverHojas(); Encima(); Piernas(dt); AplicarCapturas(dt); AplicarFundidos(); AplicarSuelo(dt); AplicarPatadas(); AplicarPies(dt);
            if (camPuesta)
            {
                if (camA != null && camA.A != null) { Cara(camA, out var cp, out var cm); float s = 1 - Mathf.Exp(-dt * 7); camP = Vector3.Lerp(camP, cp, s); camM = Vector3.Lerp(camM, cm, s); }
                float k = camDur <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - camT0) / camDur)); var p = Vector3.Lerp(camP0, camP, k); var m = Vector3.Lerp(camM0, camM, k); float f = Mathf.Lerp(camF0, camF, k);
                if (Volar(out var vp, out var vm, out var vf)) { p = vp; m = vm; f = vf; camP = camP0 = p; camM = camM0 = m; camF = camF0 = f; camDur = 0; }
                cam.transform.position = p; if ((m - p).sqrMagnitude > 0.0001f) cam.transform.rotation = Quaternion.LookRotation(m - p); cam.fieldOfView = f;
            }
            CamaraFina(cam);
            foreach (var a in actores.Values) if (a.A != null && a.TieneCara)   // girar la cabeza hacia la cámara
            {
                a.Mirar = Mathf.MoveTowards(a.Mirar, a.MirarMeta, dt * 1.4f); if (a.Mirar <= 0) continue; var h = a.A.GetBoneTransform(HumanBodyBones.Head); if (h == null) continue;
                var cara = h.rotation * a.CaraLocal * Vector3.forward; var ojos = h.position + Vector3.up * 0.08f; var hacia = (a.MirarA != null && a.MirarA.A != null ? HuesoDe(a.MirarA, HumanBodyBones.Head).position + Vector3.up * 0.08f : cam.transform.position) - ojos; if (a.MiraMax < 65) { var lo = Quaternion.Inverse(a.G.transform.rotation) * hacia.normalized; float ya = Mathf.Clamp(Mathf.Atan2(lo.x, lo.z) * Mathf.Rad2Deg, -a.MiraMax, a.MiraMax), pi = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(lo.y, -1, 1)) * Mathf.Rad2Deg, -18, 18); hacia = a.G.transform.rotation * Quaternion.Euler(-pi, ya, 0) * Vector3.forward; }   // cuello natural: se mide desde el cuerpo
                var giro = Quaternion.FromToRotation(cara, hacia); giro.ToAngleAxis(out float ang, out var eje); if (ang > 180) ang -= 360; if (a.MiraMax >= 65) ang = Mathf.Clamp(ang, -65, 65);
                h.rotation = Quaternion.AngleAxis(ang * Mathf.SmoothStep(0, 1, a.Mirar), eje) * h.rotation;
            }
            foreach (var a in actores.Values) if (a.OjosFijos && a.A != null) { var oi = a.A.GetBoneTransform(HumanBodyBones.LeftEye); var od = a.A.GetBoneTransform(HumanBodyBones.RightEye); if (oi != null) oi.localRotation = a.OjoI; if (od != null) od.localRotation = a.OjoD; }
            Reojo(dt, cam); Amanecer_(); Torcer(); Brazos(dt); Cubrir(dt); CaerCuchillo(dt); AplicarManosSuelo(); Mano(dt); Temblar(); foreach (var a in actores.Values) if (a.Propio == null) Estilizar(a); Impacto(); foreach (var a in actores.Values) if (a.Propio != null && a.G != null) Mover(a); Esposas(); Caras(); Colas(dt); Efectos(dt, cam); EfectosDemonio(dt, cam); Chispas(cam); Enfocar(); Pantalla(dt); PantallaFina(dt);
        }
        // un brazo se estira hasta un punto del mundo
        static Transform Brazo(Actor q, bool izq, Vector3 meta, float peso)
        {
            var a = q.A.GetBoneTransform(izq ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm); var b = q.A.GetBoneTransform(izq ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm); var m = q.A.GetBoneTransform(izq ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            meta = Vector3.Lerp(m.position, meta, peso); for (int i = 0; i < 8; i++) { b.rotation = Quaternion.FromToRotation(m.position - b.position, meta - b.position) * b.rotation; a.rotation = Quaternion.FromToRotation(m.position - a.position, meta - a.position) * a.rotation; } return m;
        }
        static void Mano(float dt)
        {
            manoPeso = Mathf.MoveTowards(manoPeso, manoMeta, dt * 1.5f); float k = Mathf.SmoothStep(0, 1, manoPeso); if (k <= 0 || manoDe == null || manoEn == null || manoDe.G == null || manoEn.G == null) return;
            if (tomados)   // de la mano: las dos se juntan a medio camino
            {
                var p = manoDe.A.GetBoneTransform(HumanBodyBones.Hips).position; var q = manoEn.A.GetBoneTransform(HumanBodyBones.Hips).position; var medio = (p + q) / 2 + Vector3.down * 0.08f + manoDe.G.transform.forward * (0.06f + 0.05f * Mathf.Sin(Reloj * 4.6f)); bool izq = manoIzq;
                Brazo(manoDe, izq, medio, k); Brazo(manoEn, !izq, medio + Vector3.down * 0.02f, k); return;
            }
            // caricia: la mano va recta con el antebrazo y apoyada sobre la curva de la cabeza (una esfera), sin atravesarla; se mueve muy poco a los lados
            var h = manoEn.A.GetBoneTransform(HumanBodyBones.Head); var f = Vector3.ProjectOnPlane(manoDe.G.transform.position - manoEn.G.transform.position, Vector3.up).normalized; var lado = Vector3.Cross(Vector3.up, f); float va = Mathf.Sin(Reloj * 2.6f);
            h.rotation = Quaternion.AngleAxis(-2.2f * va * k, f) * Quaternion.AngleAxis(9f * k, lado) * h.rotation;   // ella baja un poco la cabeza y la ladea siguiendo la mano
            HumanBodyBones D(HumanBodyBones iz, HumanBodyBones de) => manoIzq ? iz : de; var codo = manoDe.A.GetBoneTransform(D(HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm)); var hombro = manoDe.A.GetBoneTransform(D(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm)); var palma = manoDe.A.GetBoneTransform(D(HumanBodyBones.LeftMiddleProximal, HumanBodyBones.RightMiddleProximal)); var indice = manoDe.A.GetBoneTransform(D(HumanBodyBones.LeftIndexProximal, HumanBodyBones.RightIndexProximal)); var menique = manoDe.A.GetBoneTransform(D(HumanBodyBones.LeftLittleProximal, HumanBodyBones.RightLittleProximal)); if (palma == null || indice == null || menique == null) return;
            var centro = h.position + Vector3.up * manoAlto; float radio = manoFrente, largo; Transform m = null; float ang = 30f * Mathf.Deg2Rad;
            for (int v = 0; v < 3; v++)
            {
                m = m ?? manoDe.A.GetBoneTransform(D(HumanBodyBones.LeftHand, HumanBodyBones.RightHand)); largo = (palma.position - m.position).magnitude; var normal = (f * Mathf.Sin(ang) + Vector3.up * Mathf.Cos(ang) + lado * (0.14f * va)).normalized; var dir = Vector3.ProjectOnPlane(-f, normal).normalized;
                m = Brazo(manoDe, manoIzq, centro + normal * radio - dir * largo * 0.8f, k); var ante = m.position - codo.position; ang = Mathf.Lerp(ang, Mathf.Clamp(Mathf.Atan2(ante.y, -Vector3.Dot(ante, f)), 0.15f, 1.0f), 0.7f);
            }
            var recta = (m.position - codo.position).normalized; var dedos = (palma.position - m.position).normalized; var dorso = Vector3.Cross(dedos, indice.position - menique.position) * (manoIzq ? 1 : -1); var arribaMano = Vector3.ProjectOnPlane(Vector3.up + lado * (0.14f * va), recta).normalized;
            var meta = Quaternion.LookRotation(recta, arribaMano) * Quaternion.Inverse(Quaternion.LookRotation(dedos, dorso)); m.rotation = Quaternion.Slerp(Quaternion.identity, meta, k) * m.rotation;
        }
        static void Pantalla(float dt)
        {
            if (lienzo == null) return; franjas = Mathf.MoveTowards(franjas, franjasMeta, dt * 1.2f); float b = sinFranjas ? 0 : Mathf.SmoothStep(0, 1, franjas) * 105; arriba.rectTransform.anchoredPosition = new Vector2(0, 540 + 70 - b); abajo.rectTransform.anchoredPosition = new Vector2(0, -540 - 70 + b);
            tapaA = Mathf.MoveTowards(tapaA, tapaMeta, dt * tapaVel); tapa.color = new Color(tapaColor.r, tapaColor.g, tapaColor.b, tapaA);
            if (subHasta > 0 && Reloj > subHasta) { sub.text = ""; subHasta = -1; }
            if (tituloDesde >= 0) { float a = Mathf.Clamp01((Reloj - tituloDesde) / tituloFundido) * Mathf.Clamp01((tituloHasta - Reloj) / tituloFundido); Alfa(titulo, a); Alfa(bajada, Mathf.Clamp01(a * 1.3f - 0.3f)); if (Reloj > tituloHasta) tituloDesde = -1; }
            if (musica != null) { musVol = Mathf.MoveTowards(musVol, musMeta, dt * musVel); musica.volume = musVol; }
            if (fondo != null) { fonVol = Mathf.MoveTowards(fonVol, fonMeta, dt * fonVel); fondo.volume = fonVol; }
        }
        static void Alfa(Text t, float a) { var c = t.color; c.a = a; t.color = c; var s = t.GetComponent<Shadow>(); if (s != null) s.effectColor = new Color(0, 0, 0, 0.85f * a); }

        // ---------- órdenes del guion ----------
        static float N(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static Vector3 Local(string x, string y, string z) => escena + Quaternion.Euler(0, escenaGiro, 0) * new Vector3(N(x), N(y), N(z));
        static string Idioma(string resto) { var p = resto.Split('|'); return (p.Length > 1 ? Textos.T(p[0], p[1]) : p[0]).Trim().Replace("\\n", "\n"); }
        static Actor Act(string n) { if (!actores.TryGetValue(n, out var a)) throw new Exception("no existe el personaje " + n); if (a.Colocado && a.G != null) Colocar(a); return a; }
        static void Colocar(Actor a)
        {
            if (recorridos.TryGetValue(a.Nombre, out var ru)) { EnRuta(a, ru, false); return; }
            float k = a.Dur <= 0 ? 1 : Mathf.Clamp01((Reloj - a.T0) / a.Dur); if (a.Acelera) k *= k; var po = Vector3.Lerp(a.Pos, a.Meta, k); if (a.SaltoT0 >= 0) { float q = (Reloj - a.SaltoT0) / a.SaltoDur; if (q >= a.Saltos) a.SaltoT0 = -1; else { q -= Mathf.Floor(q); po.y += a.SaltoAlto * 4 * q * (1 - q); } } if (a.Flota != 0) po.y += a.Flota * Mathf.Sin(Reloj * a.FlotaFrec); a.G.transform.position = po; a.G.transform.rotation = Quaternion.Euler(0, Mathf.LerpAngle(a.Giro, a.MetaGiro, Mathf.SmoothStep(0, 1, k)), 0) * Quaternion.Euler(a.Incl, 0, a.Lado);
        }

        public static void Orden(string linea)
        {
            int c = linea.IndexOf("//", StringComparison.Ordinal); if (c >= 0) linea = linea.Substring(0, c); linea = linea.Trim(); if (linea.Length == 0) return;
            var p = linea.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries); string R(int desde) { int i = 0; for (int k = 0; k < desde; k++) { while (i < linea.Length && linea[i] != ' ') i++; while (i < linea.Length && linea[i] == ' ') i++; } return linea.Substring(i); }
            float O(int i, float d) => p.Length > i ? N(p[i]) : d;
            switch (p[0])
            {
                case "marca": break;
                case "ir": Buscar("marca " + p[1]); break;
                case "espera": seguir = Mathf.Max(seguir, Reloj - Time.deltaTime) + N(p[1]); break;
                case "escena": escena = new Vector3(N(p[1]), N(p[2]), N(p[3])); escenaGiro = N(p[4]); break;
                case "escena_aqui": escena = ella.transform.position; escenaGiro = ella.transform.eulerAngles.y; break;
                case "pon": { var a = Act(p[1]); recorridos.Remove(p[1]); a.Pos = a.Meta = Local(p[2], p[3], p[4]); a.Giro = a.MetaGiro = escenaGiro + N(p[5]); a.Dur = 0; a.Colocado = true; a.G.SetActive(true); a.G.transform.position = a.Pos; a.G.transform.rotation = Quaternion.Euler(0, a.Giro, 0); break; }
                case "mueve": { var a = Act(p[1]); recorridos.Remove(p[1]); a.Pos = a.G.transform.position; a.Giro = a.G.transform.eulerAngles.y; a.Meta = Local(p[2], p[3], p[4]); a.MetaGiro = escenaGiro + N(p[5]); a.Dur = N(p[6]); a.Acelera = p.Length > 7 && p[7] == "parte"; a.T0 = Reloj; break; }
                case "copia": Copiar(p[1], R(2)); break;
                case "animador": { var a = Act(p[1]); a.A.runtimeAnimatorController = Act(p[2]).A.runtimeAnimatorController; a.A.Rebind(); break; }
                case "quien": { var t = Ruta(R(1)); MelonLogger.Msg("QUIEN " + (t != null) + " " + R(1)); if (t != null) foreach (var r in t.GetComponentsInChildren<Renderer>(true)) MelonLogger.Msg($"   {r.name} activo={r.gameObject.activeSelf} enabled={r.enabled}"); break; }
                case "saca": { var a = Act(p[1]); if (a.Copia) { Object.Destroy(a.G); actores.Remove(p[1]); } else a.G.transform.position = Vector3.down * 50; break; }
                case "parte": { foreach (var t in Act(p[1]).G.GetComponentsInChildren<Transform>(true)) if (t.name == R(3)) t.gameObject.SetActive(p[2] == "1"); break; }
                case "anim": { var a = Act(p[1]); int capa = (int)O(4, 0); int h = Animator.StringToHash(p[2]); if (!a.A.HasState(capa, h)) { MelonLogger.Warning("Cine: " + p[1] + " no tiene " + p[2]); break; } float mez = O(3, 0.3f), ini = O(5, 0); if (mez <= 0) a.A.Play(h, capa, ini); else a.A.CrossFadeInFixedTime(h, mez, capa, ini); break; }
                case "valor": Valor(Act(p[1]).A, p[2], N(p[3]), O(4, 0)); break;   // valor personaje parámetro número [segundos]
                case "peso": Act(p[1]).A.SetLayerWeight((int)N(p[2]), N(p[3])); break;
                case "ritmo": Act(p[1]).A.speed = N(p[2]); break;
                case "mira": Act(p[1]).MirarA = null; Mirada(Act(p[1]), N(p[2])); break;
                case "miraa": Act(p[1]).MirarA = Act(p[2]); Mirada(Act(p[1]), N(p[3])); break;
                case "cam": Camara(Local(p[1], p[2], p[3]), Local(p[4], p[5], p[6]), O(7, 50), O(8, 0)); break;
                case "camcara": { var a = Act(p[1]); caDist = N(p[2]); caAng = N(p[3]); caAlto = N(p[4]); caMira = O(7, 0); Cara(a, out var cp, out var cm); Camara(cp, cm, O(5, 40), O(6, 0)); camA = a; break; }
                case "tiembla": break;   // el usuario no quiere temblores de pantalla en ninguna cinemática (2026-12-15): la orden se acepta y no hace nada
                case "voz": Voz(R(1)); break;
                case "sonido": DelJuego(R(2), N(p[1])); break;
                case "propio": if (Anotar) MelonLogger.Msg($"SUENA {RelojReal:F3} propio:{p[1]}"); Recursos.Sonar(M, p[1], O(2, 1)); break;
                case "musica": Musica(p[1], O(2, 0.6f), O(3, 1.5f)); break;
                case "fondo": if (fondo != null) Object.Destroy(fondo.gameObject); fondo = Recursos.SonidoEn(M, p[1], Camera.main.transform, 0); if (fondo != null) { fondo.spatialBlend = 0; fonVol = 0; fonMeta = O(2, 0.5f); fonVel = fonMeta / Mathf.Max(0.05f, O(3, 1)); } break;
                case "fondo_vol": fonMeta = N(p[1]); fonVel = 1f / Mathf.Max(0.05f, O(2, 1)); break;
                case "captura": Capturar(p); break;
                case "apoya": Apoyar(Act(p[1]), p); break;
                case "baranda": Baranda(p); break;
                case "ruta": Recorrer(Act(p[1]), p); break;
                case "funde": Fundir(Act(p[1]), N(p[2]), p.Length > 3 && p[3] == "aqui"); break;
                case "empuja": { var a = Act(p[1]); recorridos.Remove(p[1]); a.Pos = a.G.transform.position; a.Giro = a.MetaGiro = a.G.transform.eulerAngles.y; a.Meta = a.Pos + Quaternion.Euler(0, escenaGiro, 0) * new Vector3(N(p[2]), 0, N(p[3])); a.Dur = N(p[4]); a.Acelera = false; a.T0 = Reloj; break; }   // empuja personaje derecha adelante segundos: se mueve desde donde está
                case "salta_a": { var a = Act(p[1]); recorridos.Remove(p[1]); var b = Act(p[2]); a.Pos = a.G.transform.position; a.Giro = a.MetaGiro = a.G.transform.eulerAngles.y; a.Meta = b.G.transform.position; a.MetaGiro = b.G.transform.eulerAngles.y + 180; a.Dur = N(p[3]); a.Acelera = false; a.T0 = Reloj; break; }   // salta_a personaje otro segundos: termina en el mismo punto (animaciones en pareja)
                case "musica_juego": MusicaDelJuego(R(4), N(p[1]), N(p[2]), N(p[3])); break;   // musica_juego volumen fundido segundo_inicial nombre: pista del propio juego, sin copiarla
                case "musica_vol": musMeta = N(p[1]); musVel = 1f / Mathf.Max(0.05f, O(2, 1)); break;
                case "sub": sub.text = Idioma(R(2)); sub.color = Color.white; subHasta = Reloj + N(p[1]); break;
                case "subella": sub.text = Idioma(R(2)); sub.color = new Color(1f, 0.74f, 0.82f); subHasta = Reloj + N(p[1]); break;
                case "titulo": titulo.text = Idioma(R(2)); bajada.text = ""; tituloDesde = Reloj; tituloHasta = Reloj + N(p[1]); Alfa(titulo, 0); break;
                case "bajada": bajada.text = Idioma(R(1)); Alfa(bajada, 0); break;
                case "texto": titulo.text = ""; bajada.text = Idioma(R(2)); bajada.rectTransform.anchoredPosition = new Vector2(0, 0); tituloDesde = Reloj; tituloHasta = Reloj + N(p[1]); Alfa(bajada, 0); break;
                case "bajada_y": bajada.rectTransform.anchoredPosition = new Vector2(0, N(p[1])); break;
                case "tapa": tapaColor = p[1] == "blanca" ? Color.white : p[1] == "rosa" ? new Color(1f, 0.80f, 0.87f) : p[1] == "roja" ? new Color(0.35f, 0, 0.02f) : Color.black; tapaMeta = N(p[2]); { float s = O(3, 0); if (s <= 0) tapaA = tapaMeta; else tapaVel = 1f / s; } break;
                case "omitir": omitir.text = Idioma(R(1)); break;
                case "luz": Luz(p); break;
                case "ambiente": RenderSettings.ambientLight = new Color(N(p[1]), N(p[2]), N(p[3])); RenderSettings.ambientIntensity = 1; break;
                case "niebla": RenderSettings.fog = p[1] != "0"; if (p.Length > 4) { RenderSettings.fogColor = new Color(N(p[2]), N(p[3]), N(p[4])); RenderSettings.fogDensity = N(p[1]); } break;
                case "corazones": { var h = Act(p[1]).A.GetBoneTransform(p.Length > 5 ? Hueso(p[5]) : HumanBodyBones.Head); int n = (int)N(p[2]); for (int i = 0; i < n; i++) Corazon?.Invoke(h.position + Vector3.up * (p.Length > 5 ? 0.06f : 0.15f) + UnityEngine.Random.insideUnitSphere * O(4, 0.15f), i * O(3, 0.15f)); break; }
                case "ojos": Ojos(p[1] == "rojos"); break;
                case "emocion": { var l = ella.GetComponentInChildren<Il2CppRogoDigital.Lipsync.LipSync>(true); bool num = float.TryParse(p[p.Length - 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float ts); if (l != null) l.SetEmotion(string.Join(" ", p, 1, p.Length - 1 - (num ? 1 : 0)), num ? ts : 0.4f); break; }
                case "lista": Listar(p[1], R(2)); break;
                case "mano": if (p[1] == "no") manoMeta = 0; else { manoDe = Act(p[1]); manoIzq = p[2] == "izq"; manoEn = Act(p[3]); manoAlto = N(p[4]); manoFrente = O(5, 0.1f); manoMeta = 1; tomados = false; } break;
                case "manos": manoDe = Act(p[1]); manoIzq = p[2] == "izq"; manoEn = Act(p[3]); tomados = true; manoPeso = manoMeta = 1; break;
                case "cuchillo": foreach (var k in ella.knifes) if (k != null) k.SetActive(false); if (p[1] == "1" && ella.knifes.Length > 0) ella.knifes[0].SetActive(true); break;
                case "diario": if (ella.bookObj != null) ella.bookObj.SetActive(p[1] == "1"); break;
                case "cartel": Cartel(p); break;
                case "hora": QuitarAlbaCielo(); Hora(p[1]); break;
                case "alumna":   // alumna nombre  pelo: tono sat brillo  ojos: tono
                    Copiar(p[1], "sane elissu"); { var a = Act(p[1]); a.A.runtimeAnimatorController = Act("ella").A.runtimeAnimatorController; a.A.Rebind(); foreach (var t in a.G.GetComponentsInChildren<Transform>(true)) { var n = t.name; if (n == "hair.003") t.gameObject.SetActive(true); else if (n.StartsWith("eyeglow") || n.StartsWith("KitchenRustyKnife") || n == "GameObject (2)" || n == "GameObject (3)") t.gameObject.SetActive(false); } Tinte(a, "nagahair", N(p[2]), N(p[3]), N(p[4]), false); Tinte(a, "nagaeye", N(p[5]), 1, 1.1f, true); a.A.SetLayerWeight(1, 0); } break;
                case "alumno":   // alumno nombre base(1|5|salida) peinado  pelo: tono sat brillo      peinados de 5 y salida: a b c; de 1: a
                    { string b = p[2] == "1" ? "FPSPLAYER/boy 1" : p[2] == "salida" ? "ExitPlayer" : "FPSPLAYER/boy 5", pelo = p[2] == "1" ? "hair" : p[3] == "a" ? "hair.001" : p[3] == "b" ? "hair.001 (1)" : "hair.001 (2)"; Copiar(p[1], b); var a = Act(p[1]); foreach (var t in a.G.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("hair")) t.gameObject.SetActive(t.name == pelo); foreach (var mt in new[] { "Material.006", "Material.007", "Material.008", "Material.009" }) Tinte(a, mt, N(p[4]), N(p[5]), N(p[6]), false); a.A.Play("Locomotion", 0, UnityEngine.Random.value); } break;
                case "piercings": { var a = Act(p[1]); string q = p.Length > 2 ? p[2] : "cejas,aros,labio"; if (q.Contains("cejas")) { Piercing(a, "bolita", 0.058f, 0.146f, 0.112f, 0.011f); Piercing(a, "bolita", 0.072f, 0.140f, 0.105f, 0.011f); } if (q.Contains("aros")) { Piercing(a, "aro", 0.108f, 0.052f, 0, 0.034f); Piercing(a, "aro", -0.108f, 0.052f, 0, 0.034f); Piercing(a, "bolita", 0.112f, 0.085f, -0.008f, 0.011f); Piercing(a, "bolita", -0.112f, 0.085f, -0.008f, 0.011f); } if (q.Contains("labio")) Piercing(a, "bolita", 0.014f, 0.016f, 0.122f, 0.010f); } break;
                case "salto": { var a = Act(p[1]); a.SaltoT0 = Reloj; a.SaltoAlto = N(p[2]); a.SaltoDur = N(p[3]); a.Saltos = (int)O(4, 1); break; }
                case "forma": { var a = Act(p[1]); string n = R(4); Forma(a, n, N(p[2]), N(p[3])); break; }   // forma personaje valor segundos nombre de la expresión
                case "habla": Act(p[1]).HablaHasta = Reloj + N(p[2]); break;
                case "ojos_blancos": OjosBlancos(Act(p[1]), p[2] == "1"); break;
                case "melena": Melena(Act(p[1]), N(p[2]), N(p[3]), N(p[4])); break;
                case "uniforme": Uniforme(Act(p[1])); break;
                case "piercing": Piercing(Act(p[1]), p[2], N(p[3]), N(p[4]), N(p[5]), O(6, 0.012f)); break;   // piercing nombre aro|bolita  derecha arriba adelante tamaño (metros, desde el hueso de la cabeza)
                case "abre": { var d = Local(p[1], p[2], p[3]); foreach (var r in Object.FindObjectsOfType<MeshRenderer>()) if (r.enabled && (r.bounds.center - d).sqrMagnitude < N(p[4]) * N(p[4]) && (r.name.StartsWith("door", StringComparison.OrdinalIgnoreCase) || r.name.StartsWith("glass") || r.name.StartsWith("Window") || r.name.StartsWith("SHW_Door")) && !r.name.StartsWith("door_frame")) { r.enabled = false; escondidos.Add(r); } break; }
                case "limpia": Limpia(p[1] == "1"); break;
                case "tinte": Tinte(Act(p[1]), p[2], N(p[3]), N(p[4]), N(p[5]), p[6] == "1"); break;
                case "oculta": foreach (var r in Object.FindObjectsOfType<MeshRenderer>()) if (r.name == R(1) && r.enabled) { r.enabled = false; escondidos.Add(r); } break;
                case "camcartel": { var g = carteles[p[1]].transform; Camara(g.position - g.forward * N(p[2]) - Vector3.up * 0.2f, g.position, O(3, 50), O(4, 0)); break; }
                case "menu": AlMenu(); break;
                case "corta": Cortar(); break;
                case "salta": saltarYa = true; break; case "ingles": Textos.Ingles = p[1] == "1"; break;   // solo para pruebas
                default: if (!Extra(p, R, O) && !OrdenPersona(p, R, O) && !OrdenAspecto(p, R, O) && !OrdenAuto(p, R, O) && !OrdenPelicula(p) && !OrdenEstilo(p) && !OrdenDemonio(p) && !OrdenAlba(p) && !OrdenBruja(p) && !OrdenCuerpo(p)) MelonLogger.Warning("Cine: orden desconocida: " + linea); break;
            }
        }
        static void Cara(Actor a, out Vector3 p, out Vector3 m)
        {
            var h = HuesoDe(a, HumanBodyBones.Head).position + Vector3.up * 0.07f; float k = a.Dur <= 0 ? 1 : Mathf.Clamp01((Reloj - a.T0) / a.Dur); var q = Quaternion.Euler(0, Mathf.LerpAngle(a.Giro, a.MetaGiro, k) + caAng, 0); p = h + q * Vector3.forward * caDist + Vector3.up * caAlto; m = h + Vector3.up * caMira;
        }
        static void Camara(Vector3 p, Vector3 m, float f, float s)
        {
            camA = null; camH = null; vuelo.Clear(); cortes++;
            var t = Camera.main.transform; if (!camPuesta) { camP0 = t.position; camM0 = t.position + t.forward; camF0 = Camera.main.fieldOfView; }
            else if (s > 0) { float k = camDur <= 0 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - camT0) / camDur)); camP0 = Vector3.Lerp(camP0, camP, k); camM0 = Vector3.Lerp(camM0, camM, k); camF0 = Mathf.Lerp(camF0, camF, k); }
            camP = p; camM = m; camF = f; camT0 = Reloj; camDur = s; camPuesta = true;
        }
        static void Mirada(Actor a, float peso)
        {
            if (!a.TieneCara && a.A != null)   // hacia dónde mira la cara en la postura actual, respecto del hueso
            { var h = a.A.GetBoneTransform(HumanBodyBones.Head); var i = a.A.GetBoneTransform(HumanBodyBones.LeftEye); var d = a.A.GetBoneTransform(HumanBodyBones.RightEye); if (h == null) return; Vector3 f = a.G.transform.forward; if (i != null && d != null) { var lado = (d.position - i.position).normalized; f = Vector3.Cross(lado, h.up).normalized; if (Vector3.Dot(f, (d.position + i.position) / 2 - h.position) < 0) f = -f; }   // los ojos están adelante de la cabeza: así no importa en qué postura la pilló la escena
           a.CaraLocal = Quaternion.Inverse(h.rotation) * Quaternion.LookRotation(f, Vector3.up); a.TieneCara = true; }
            a.MirarMeta = peso;
        }
        static Transform Ruta(string ruta)
        {
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) { if (t == null || !t.gameObject.scene.IsValid()) continue; if (!ruta.EndsWith(t.name, StringComparison.Ordinal)) continue; string r = t.name; var q = t; while (q.parent != null) { q = q.parent; r = q.name + "/" + r; } if (r == ruta || r.EndsWith("/" + ruta)) return t; }
            return null;
        }
        // ojos del senpai como en los videos del juego: el blanco es blanco y el iris es verde con cualquier luz (el material del juego los pinta según la luz)
        static Material blancoOjos;
        // el blanco del ojo está pintado en la textura del cuerpo (círculo en 736,442 de 2048 x 1024): se copia esa forma exacta, se pega a la cabeza y se pinta de blanco con brillo
        static void BlancoDeOjos(GameObject g, SkinnedMeshRenderer r, Transform cab = null, int sub = 0, bool alumna = false)
        {
            if (cab == null) foreach (var t in g.GetComponentsInChildren<Transform>(true)) if (t.name == "mixamorig:Head") cab = t; if (cab == null) return; var m = new Mesh(); r.BakeMesh(m); var v = m.vertices; var uv = m.uv; var tr = m.GetIndices(sub); if (v.Length == 0 || uv.Length != v.Length) { MelonLogger.Warning("Cine: no pude leer la cara"); return; }
            bool Dentro(int i) { float dx = (uv[i].x * 2048 - 736) / 70f, dy = ((1 - uv[i].y) * 1024 - 442) / 61f; if (dx * dx + dy * dy < 1) return true; if (!alumna) return false; dx = (uv[i].x * 2048 - 160.5f) / 48f; dy = ((1 - uv[i].y) * 1024 - 809.5f) / 46f; return dx * dx + dy * dy < 1; }   // las alumnas y Saiko usan un círculo distinto para cada ojo
            var nv = new List<Vector3>(); var nt = new List<int>(); var de = new Dictionary<int, int>(); var q = r.transform.rotation; var p = r.transform.position; var suma = new Dictionary<int, Vector3>();
            for (int k = 0; k + 2 < tr.Length; k += 3) { int a = tr[k], b = tr[k + 1], c = tr[k + 2]; if (!Dentro(a) || !Dentro(b) || !Dentro(c)) continue; var A = p + q * v[a]; var B = p + q * v[b]; var C = p + q * v[c]; var n = Vector3.Cross(B - A, C - A); foreach (int i in new[] { a, b, c }) { if (!de.TryGetValue(i, out int w)) { de[i] = w = nv.Count; nv.Add(p + q * v[i]); suma[w] = Vector3.zero; } suma[w] += n; nt.Add(w); } }
            Object.Destroy(m); if (nt.Count == 0) { MelonLogger.Warning("Cine: no encontré el blanco de los ojos"); return; } var vv = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(nv.Count); for (int i = 0; i < nv.Count; i++) vv[i] = cab.InverseTransformPoint(nv[i] + suma[i].normalized * 0.0012f); var tt = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<int>(nt.Count); for (int i = 0; i < nt.Count; i++) tt[i] = nt[i];
            var me = new Mesh { name = "SaikoMods_blanco_ojos", hideFlags = HideFlags.HideAndDontSave }; me.vertices = vv; me.triangles = tt; me.RecalculateBounds(); if (blancoOjos == null) blancoOjos = new Material(Shader.Find("Unlit/Color")) { name = "SaikoMods_blanco", hideFlags = HideFlags.HideAndDontSave, color = new Color(1.25f, 1.25f, 1.28f, 1) };
            var o = new GameObject("SaikoMods_blanco_ojos"); o.transform.SetParent(cab, false); o.layer = r.gameObject.layer; o.AddComponent<MeshFilter>().sharedMesh = me; var mr = o.AddComponent<MeshRenderer>(); mr.sharedMaterial = blancoOjos; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
        }
        // lo mismo para Asuki, sus compañeras y Saiko limpia: con luz de día el blanco del ojo se veía gris oscuro
        static void OjosBlancos(Actor a, bool si)
        {
            foreach (var t in a.G.GetComponentsInChildren<Transform>(true)) if (t.name == "SaikoMods_blanco_ojos") { Object.Destroy(t.gameObject); } if (!si) return; var cab = a.A.GetBoneTransform(HumanBodyBones.Head);
            foreach (var r in a.G.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { if (r.name != "body" || !r.enabled || !r.gameObject.activeInHierarchy || r.sharedMesh == null) continue; var ms = r.sharedMaterials; for (int i = 0; i < ms.Length && i < r.sharedMesh.subMeshCount; i++) if (ms[i] != null && ms[i].name.StartsWith("nagabody")) { int nf = r.sharedMesh.blendShapeCount; var pesos = new float[nf]; for (int f = 0; f < nf; f++) { pesos[f] = r.GetBlendShapeWeight(f); r.SetBlendShapeWeight(f, 0); }   // con la cara en reposo: con los ojos cerrados el blanco quedaba corrido
                try { BlancoDeOjos(a.G, r, cab, i, true); if (!a.Copia) { var b = cab.Find("SaikoMods_blanco_ojos"); if (b != null) creados.Add(b.gameObject); } } catch (Exception e) { MelonLogger.Warning("Cine: blanco de los ojos: " + e.Message); } for (int f = 0; f < nf; f++) r.SetBlendShapeWeight(f, pesos[f]); return; } } MelonLogger.Warning("Cine: no encontré la cara de " + a.Nombre);
        }
        static Material ojosClaros; public static string OjosSombra = "Unlit/Texture";
        static void OjosClaros(GameObject g)
        {
            foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var ms = r.sharedMaterials; bool cambio = false; for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null) continue; string nm = ms[i].name.Replace(" (Instance)", ""); if (nm != "eyes") continue; if (ojosClaros == null) { var sh = Shader.Find(OjosSombra); if (sh == null) { MelonLogger.Warning("Cine: no está el sombreador " + OjosSombra); return; } ojosClaros = new Material(sh) { name = "SaikoMods_ojos", hideFlags = HideFlags.HideAndDontSave, mainTexture = ms[i].mainTexture }; }
                    ms[i] = ojosClaros; cambio = true;
                }
                if (cambio) { r.sharedMaterials = ms; try { BlancoDeOjos(g, r); } catch (Exception e) { MelonLogger.Warning("Cine: blanco de los ojos: " + e.Message); } }
            }
        }
        static void Copiar(string n, string ruta)
        {
            if (actores.TryGetValue(n, out var v) && v.Copia) Object.Destroy(v.G); var o = Ruta(ruta) ?? throw new Exception("no encontré " + ruta);
            bool estaba = o.gameObject.activeSelf; o.gameObject.SetActive(false); var g = Object.Instantiate(o.gameObject); o.gameObject.SetActive(estaba); g.name = "SaikoMods_" + n; g.transform.SetParent(null, true); g.transform.localScale = o.lossyScale;
            foreach (var b in g.GetComponentsInChildren<MonoBehaviour>(true)) if (b != null) Object.DestroyImmediate(b); foreach (var b in g.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(b); foreach (var b in g.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(b); foreach (var b in g.GetComponentsInChildren<Camera>(true)) b.enabled = false;
            foreach (var b in g.GetComponentsInChildren<Joint>(true)) Object.DestroyImmediate(b); foreach (var b in g.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(b); foreach (var b in g.GetComponentsInChildren<Collider>(true)) b.enabled = false;
            var an = g.GetComponent<Animator>(); if (an == null) an = g.GetComponentInChildren<Animator>(true); if (an != null) { an.enabled = true; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; foreach (var otro in g.GetComponentsInChildren<Animator>(true)) if (otro.gameObject != an.gameObject) otro.enabled = false; }
            foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { r.enabled = true; r.updateWhenOffscreen = true; } actores[n] = new Actor { Nombre = n, G = g, A = an, Copia = true }; OjosClaros(g); g.transform.position = Vector3.down * 50; g.SetActive(true); EnCapa(actores[n]);
        }
        static void Luz(string[] p)   // luz nombre x y z r g b fuerza alcance [foco mx my mz ángulo]
        {
            if (p.Length == 2) { if (luces.TryGetValue(p[1], out var x) && x != null) Object.Destroy(x.gameObject); luces.Remove(p[1]); return; }
            if (!luces.TryGetValue(p[1], out var l) || l == null) { l = new GameObject("SaikoMods_luz_" + p[1]).AddComponent<Light>(); luces[p[1]] = l; l.shadows = LightShadows.Soft; l.renderMode = LightRenderMode.ForcePixel; }
            l.transform.position = Local(p[2], p[3], p[4]); l.color = new Color(N(p[5]), N(p[6]), N(p[7])); l.intensity = N(p[8]); l.range = N(p[9]); l.type = p.Length > 13 ? LightType.Spot : LightType.Point; if (p.Length > 13) { l.transform.rotation = Quaternion.LookRotation(Local(p[10], p[11], p[12]) - l.transform.position); l.spotAngle = N(p[13]); }
        }
        // ---------- noche, día y atardecer ----------
        static readonly List<(Light l, Color c, float i, Quaternion g, LightShadows s)> soles = new(); static readonly List<(GameObject g, bool a)> cieloCiudad = new(); static readonly List<(Material m, Color c)> tonos = new(); static GameObject cupula; static Color nieblaC, fondoC; static float nieblaD, nieblaA, nieblaZ, lejos; static bool niebla, horaGuardada; static CameraClearFlags fondoF;
        static void GuardarHora()
        {
            if (horaGuardada) return; horaGuardada = true; var cam = Camera.main; soles.Clear(); cieloCiudad.Clear(); tonos.Clear(); niebla = RenderSettings.fog; nieblaC = RenderSettings.fogColor; nieblaD = RenderSettings.fogDensity; nieblaA = RenderSettings.fogStartDistance; nieblaZ = RenderSettings.fogEndDistance; fondoC = cam.backgroundColor; fondoF = cam.clearFlags; lejos = cam.farClipPlane;
            foreach (var l in Object.FindObjectsOfType<Light>()) if (l.type == LightType.Directional && l.enabled) { soles.Add((l, l.color, l.intensity, l.transform.rotation, l.shadows)); MelonLogger.Msg($"Cine: luz del cielo {l.name} {l.color.ToString()} x{l.intensity} giro={l.transform.eulerAngles.ToString()}"); }
            var ci = GameObject.Find("SaikoMods_Ciudad"); if (ci != null) for (int i = 0; i < ci.transform.childCount; i++) { var h = ci.transform.GetChild(i); if (h.name == "cielo" || h.name == "luna" || h.name == "halo" || h.name == "torres") cieloCiudad.Add((h.gameObject, h.gameObject.activeSelf)); else if (h.name == "cerca" || h.name == "casas" || h.name == "torres") { var m = h.GetComponent<MeshRenderer>().sharedMaterial; if (!tonos.Exists(t => t.m == m)) tonos.Add((m, m.color)); } }
        }
        static void DevolverHora()
        {
            if (!horaGuardada) return; if (cupula != null) Object.Destroy(cupula); cupula = null; foreach (var (l, c, i, g, s) in soles) if (l != null) { l.color = c; l.intensity = i; l.transform.rotation = g; l.shadows = s; } foreach (var (g, a) in cieloCiudad) if (g != null) g.SetActive(a); foreach (var (m, c) in tonos) if (m != null) m.color = c;
            RenderSettings.ambientLight = ambienteAntes; RenderSettings.fog = niebla; RenderSettings.fogColor = nieblaC; RenderSettings.fogDensity = nieblaD; RenderSettings.fogStartDistance = nieblaA; RenderSettings.fogEndDistance = nieblaZ; var cam = Camera.main; if (cam != null) { cam.backgroundColor = fondoC; cam.clearFlags = fondoF; cam.farClipPlane = lejos; }
        }
        static void Hora(string h)
        {
            GuardarHora(); DevolverHora(); DeNoche = h == "noche"; if (DeNoche) return; bool tarde = h == "tarde"; var cam = Camera.main;
            foreach (var (g, a) in cieloCiudad) if (g != null) g.SetActive(tarde && a && g.name == "torres"); foreach (var (m, _) in tonos) if (m != null) m.color = tarde ? new Color(1.8f, 1.15f, 0.95f) : new Color(2.1f, 2.0f, 1.7f);
            var sol = tarde ? new Color(1f, 0.56f, 0.30f) : new Color(1f, 0.95f, 0.86f); foreach (var (l, _, _, _, _) in soles) if (l != null) { l.color = sol; l.intensity = tarde ? 1.25f : 1.15f; if (tarde) l.transform.rotation = Quaternion.LookRotation(-HaciaSol + Vector3.down * 0.18f); }
            RenderSettings.ambientLight = tarde ? new Color(0.50f, 0.36f, 0.40f) : new Color(0.74f, 0.75f, 0.77f); RenderSettings.fog = true; RenderSettings.fogColor = tarde ? new Color(0.96f, 0.56f, 0.40f) : new Color(0.80f, 0.88f, 0.96f); RenderSettings.fogStartDistance = 60; RenderSettings.fogEndDistance = 420; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = RenderSettings.fogColor; if (cam.farClipPlane < 2000) cam.farClipPlane = 2000; Cupula(tarde);
        }
        static readonly Vector3 HaciaSol = new Vector3(-0.20f, 0.10f, -1f).normalized;   // el atardecer queda detrás del portón
        static void Cupula(bool tarde)
        {
            const int N = 72, K = 22; const float R = 900; var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); Color Cielo(Vector3 d)
            {
                float e = Mathf.Clamp01(d.y); if (!tarde) return Color.Lerp(new Color(0.80f, 0.90f, 1f), new Color(0.28f, 0.55f, 0.93f), Mathf.Pow(e, 0.55f));
                var b = e < 0.18f ? Color.Lerp(new Color(1f, 0.62f, 0.32f), new Color(0.96f, 0.45f, 0.42f), e / 0.18f) : Color.Lerp(new Color(0.96f, 0.45f, 0.42f), new Color(0.30f, 0.24f, 0.52f), Mathf.Clamp01((e - 0.18f) / 0.5f)); float q = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(d, HaciaSol)), 14); return b + new Color(0.45f, 0.32f, 0.12f) * q;
            }
            for (int k = 0; k <= K; k++) for (int n = 0; n <= N; n++) { float e = -0.12f + (Mathf.PI / 2 + 0.12f) * Mathf.Pow(k / (float)K, 1.4f), a = 2 * Mathf.PI * n / N; var d = new Vector3(Mathf.Cos(e) * Mathf.Cos(a), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Sin(a)); v.Add(d * R); var col = Cielo(d); col.a = 1; c.Add(col); }
            for (int k = 0; k < K; k++) for (int n = 0; n < N; n++) { int i = k * (N + 1) + n; t.AddRange(new[] { i, i + 1, i + N + 2, i, i + N + 2, i + N + 1 }); }
            if (tarde) { int o = v.Count; var der = Vector3.Cross(Vector3.up, HaciaSol).normalized; var arr = Vector3.Cross(HaciaSol, der); foreach (var (r, col) in new[] { (62f, new Color(1f, 0.80f, 0.50f)), (44f, new Color(1f, 0.95f, 0.78f)) }) { o = v.Count; v.Add(HaciaSol * (R - 10)); c.Add(col); for (int n = 0; n <= 40; n++) { float a = 2 * Mathf.PI * n / 40; v.Add(HaciaSol * (R - 10) + (der * Mathf.Cos(a) + arr * Mathf.Sin(a)) * r); c.Add(col); } for (int n = 0; n < 40; n++) t.AddRange(new[] { o, o + 1 + n, o + 2 + n }); } }
            var m = new Mesh { hideFlags = HideFlags.HideAndDontSave }; var vv = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(v.ToArray()); var cc = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Color32>(c.Count); for (int i = 0; i < c.Count; i++) cc[i] = c[i]; m.vertices = vv; m.colors32 = cc; m.SetTriangles(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<int>(t.ToArray()), 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 2500);
            var mat = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 1000 }; mat.SetInt("_SrcBlend", 1); mat.SetInt("_DstBlend", 0); mat.SetInt("_Cull", 0); mat.SetInt("_ZWrite", 0); mat.color = Color.white;
            cupula = new GameObject("SaikoMods_CieloFinal") { layer = 1 }; cupula.AddComponent<MeshFilter>().sharedMesh = m; var r0 = cupula.AddComponent<MeshRenderer>(); r0.sharedMaterial = mat; r0.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; cupula.transform.position = Camera.main.transform.position; Camera.main.cullingMask |= 1 << 1;
        }
        // ---------- ropa y piel limpias (texturas que el juego trae sin usar), y colores de la alumna nueva ----------
        static readonly List<(Material m, Texture t)> telas = new();
        static Texture2D DelJuegoT(string n) { foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>()) if (t.name == n) return t; return null; }
        static void Limpia(bool si)
        {
            foreach (var (m, t) in telas) if (m != null) m.SetTexture("_MainTex", t); telas.Clear(); foreach (var g in manchas) if (g != null) g.SetActive(!si); if (!si) { manchas.Clear(); return; }
            var piel = DelJuegoT("body_diffuse_2"); var ropa = DelJuegoT("cloth_diffuse_1"); MelonLogger.Msg($"Cine: limpia piel={piel != null} ropa={ropa != null}");
            foreach (var r in ella.GetComponentsInChildren<SkinnedMeshRenderer>(true)) foreach (var m in r.sharedMaterials) if (m != null && !telas.Exists(x => x.m == m)) { var n = m.name; var nueva = n.StartsWith("nagabody") ? piel : n.StartsWith("nagacloth") ? ropa : null; if (nueva == null) continue; telas.Add((m, m.GetTexture("_MainTex"))); m.SetTexture("_MainTex", nueva); }
            foreach (var lista in new[] { ella.feetDecals, ella.bloodDecals, ella.glassShardsArms, ella.glassShardsFeets }) if (lista != null) foreach (var g in lista) if (g != null && g.activeSelf) { g.SetActive(false); manchas.Add(g); }
        }
        static readonly List<GameObject> manchas = new();
        // cambia el color de un material conservando luces y sombras del dibujo; soloColor = no toca blancos, negros ni grises (para los ojos)
        static void Tinte(Actor a, string material, float tono, float sat, float brillo, bool soloColor)
        {
            foreach (var r in a.G.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var ms = r.sharedMaterials; bool cambio = false; for (int i = 0; i < ms.Length; i++) if (ms[i] != null && ms[i].name.StartsWith(material, StringComparison.Ordinal))
                {
                    var m = new Material(ms[i]) { hideFlags = HideFlags.HideAndDontSave }; var o = m.GetTexture("_MainTex"); if (o == null) continue; const int L = 512; var rt = RenderTexture.GetTemporary(L, L, 0, RenderTextureFormat.ARGB32); var act = RenderTexture.active; Graphics.Blit(o, rt); RenderTexture.active = rt; var t = new Texture2D(L, L, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Repeat }; t.ReadPixels(new Rect(0, 0, L, L), 0, 0); RenderTexture.active = act; RenderTexture.ReleaseTemporary(rt);
                    var px = t.GetPixels32(); for (int k = 0; k < px.Length; k++) { Color c = px[k]; Color.RGBToHSV(c, out float h, out float s, out float v); if (soloColor && (s < 0.22f || v < 0.12f)) continue; var n = Color.HSVToRGB(tono, soloColor ? Mathf.Clamp01(s * sat) : sat, Mathf.Clamp01(v * brillo)); n.a = c.a; px[k] = n; }
                    t.SetPixels32(px); t.Apply(); m.SetTexture("_MainTex", t); if (m.HasProperty("_MainColor")) m.SetColor("_MainColor", Color.white); if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black); ms[i] = m; cambio = true;
                }
                if (cambio) { if (!a.Copia) originales.Add((r, r.sharedMaterials)); r.sharedMaterials = ms; }
            }
        }
        // camisa limpia y clara: se promedia el dibujo (borra las salpicaduras) y se aclara lo gris
        static readonly Dictionary<string, Texture2D> uniformes = new();
        static void Uniforme(Actor a)
        {
            foreach (var r in a.G.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var ms = r.sharedMaterials; bool cambio = false; for (int i = 0; i < ms.Length; i++) if (ms[i] != null && (ms[i].name.StartsWith("Material.004") || ms[i].name.StartsWith("Material.005")))
                {
                    var o = ms[i].GetTexture("_MainTex"); if (o == null) continue;
                    if (!uniformes.TryGetValue(o.name, out var t) || t == null)
                    {
                        RenderTexture Chica(Texture de, int l) { var n = RenderTexture.GetTemporary(l, l, 0, RenderTextureFormat.ARGB32); n.filterMode = FilterMode.Bilinear; Graphics.Blit(de, n); return n; } var antes = RenderTexture.active; var pasos = new List<RenderTexture>(); Texture u = o; foreach (int l in new[] { 1024, 512, 256, 128, 64, 128, 256 }) { var n = Chica(u, l); pasos.Add(n); u = n; }
                        RenderTexture.active = (RenderTexture)u; t = new Texture2D(256, 256, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave }; t.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); RenderTexture.active = antes; foreach (var n in pasos) RenderTexture.ReleaseTemporary(n);
                        var px = t.GetPixels32(); for (int k = 0; k < px.Length; k++) { Color c = px[k]; Color.RGBToHSV(c, out float h, out float s, out float v); var n = s < 0.28f && v > 0.22f ? Color.HSVToRGB(0.62f, 0.04f, Mathf.Clamp01(v * 1.15f + 0.22f)) : c; n.a = 1; px[k] = n; } t.SetPixels32(px); t.Apply(); uniformes[o.name] = t;
                    }
                    var m = new Material(ms[i]) { hideFlags = HideFlags.HideAndDontSave }; m.SetTexture("_MainTex", t); ms[i] = m; cambio = true;
                }
                if (cambio) { if (!a.Copia) originales.Add((r, r.sharedMaterials)); r.sharedMaterials = ms; }
            }
        }
        // ---------- expresiones de las copias ----------
        static SkinnedMeshRenderer CaraDe(Actor a) { if (a.Cara == null) foreach (var r in a.G.GetComponentsInChildren<SkinnedMeshRenderer>(false)) if (r.enabled && r.name == "body" && r.sharedMesh != null && r.sharedMesh.blendShapeCount > 10) { a.Cara = r; break; } if (a.Cara == null) { int mas = 0; foreach (var r in a.G.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.sharedMesh != null && r.sharedMesh.blendShapeCount > mas) { mas = r.sharedMesh.blendShapeCount; a.Cara = r; } } return a.Cara; }
        static void Forma(Actor a, string n, float valor, float seg) { var r = CaraDe(a); if (r == null) return; int i = r.sharedMesh.GetBlendShapeIndex(n); if (i < 0) { for (int k = 0; k < r.sharedMesh.blendShapeCount; k++) if (r.sharedMesh.GetBlendShapeName(k).EndsWith(n, StringComparison.Ordinal)) i = k; if (i < 0) { MelonLogger.Warning("Cine: no existe la expresión " + n); return; } } if (valor < 0) { a.Formas.Remove(i); return; } a.Formas[i] = (r.GetBlendShapeWeight(i), valor, Reloj, Mathf.Max(0.01f, seg)); }
        static void Caras()
        {
            foreach (var a in actores.Values)
            {
                if (a.G == null || a.Propio != null || (a.Formas.Count == 0 && (!a.Copia || a.HablaHasta <= 0))) continue; var r = CaraDe(a); if (r == null) continue; foreach (var f in a.Formas) r.SetBlendShapeWeight(f.Key, Mathf.Lerp(f.Value.de, f.Value.a, Mathf.SmoothStep(0, 1, Mathf.Clamp01((Reloj - f.Value.t0) / f.Value.d))));
                if (a.HablaHasta > 0) { bool si = Reloj < a.HablaHasta; float v = si ? Mathf.Clamp01(Mathf.PerlinNoise(Reloj * 11f, 3) * 1.7f - 0.35f) : 0; int m = r.sharedMesh.GetBlendShapeIndex("A E I"), o = r.sharedMesh.GetBlendShapeIndex("O U W"); if (m >= 0) r.SetBlendShapeWeight(m, v * 75); if (o >= 0) r.SetBlendShapeWeight(o, si ? Mathf.Clamp01(Mathf.PerlinNoise(3, Reloj * 7f) - 0.55f) * 120 : 0); if (!si) a.HablaHasta = 0; }
            }
        }
        // ---------- melena larga: el flequillo del juego sin los lentes + mechones propios (arte/pelo_largo.py), todo fijo a la cabeza ----------
        class Cola { public Transform T; public Vector3 Antes; public Vector2 Ang, Vel; public bool Lista; }
        static readonly List<Cola> colas = new();
        static void Melena(Actor a, float tono, float sat, float brillo)
        {
            SkinnedMeshRenderer pelo = null; foreach (var r in a.G.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name == "hair.003") pelo = r; var h = a.A.GetBoneTransform(HumanBodyBones.Head); if (pelo == null || h == null) return;
            pelo.gameObject.SetActive(true); Tinte(a, "nagahair", tono, sat, brillo, false); int hueso = 0; var hs = pelo.bones; for (int i = 0; i < hs.Length; i++) if (hs[i] == h) hueso = i; var aCabeza = pelo.sharedMesh.bindposes[hueso];
            // flequillo: sin lentes (1583-1821), sin el moño ni su amarra (1541-1582, 1822-1855) y sin lo que cuelga más abajo del cuello
            var foto = new Mesh(); pelo.BakeMesh(foto); var v = foto.vertices; var tri = foto.triangles; var uv = foto.uv; var nn = foto.normals; var tr = pelo.transform; var alModelo = aCabeza.inverse; var V = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(v.Length); var N2 = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(v.Length); var sirve = new bool[v.Length];
            for (int i = 0; i < v.Length; i++) { var l = h.InverseTransformPoint(tr.position + tr.rotation * v[i]); V[i] = l; N2[i] = h.InverseTransformDirection(tr.rotation * nn[i]); sirve[i] = (i < 1541 || i > 1855) && alModelo.MultiplyPoint3x4(l).y * 1000f > 17.95f; }
            var T = new List<int>(); for (int i = 0; i < tri.Length; i += 3) if (sirve[tri[i]] && sirve[tri[i + 1]] && sirve[tri[i + 2]]) { T.Add(tri[i]); T.Add(tri[i + 1]); T.Add(tri[i + 2]); } MelonLogger.Msg($"Cine: melena, flequillo {T.Count / 3} de {tri.Length / 3} triángulos, altura {alModelo.MultiplyPoint3x4(V[0]).y * 1000f:0.0}");
            var cap = new Mesh { hideFlags = HideFlags.HideAndDontSave }; cap.vertices = V; cap.normals = N2; cap.uv = uv; cap.SetTriangles(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<int>(T.ToArray()), 0); cap.RecalculateTangents(); Object.Destroy(foto);
            var mat = pelo.sharedMaterial; GameObject Pieza(string n, Mesh m) { var g = new GameObject("SaikoMods_" + n); g.transform.SetParent(h, false); g.layer = pelo.gameObject.layer; g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; return g; } Pieza("flequillo", cap);
            var molde = Recursos.Modelo(M, "melena.smd1"); var mm = molde.GetComponentInChildren<MeshFilter>().sharedMesh; var lv = mm.vertices; var ln = mm.normals; var LV = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(lv.Length); var LN = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(lv.Length); var LU = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector2>(lv.Length);
            for (int i = 0; i < lv.Length; i++) { LV[i] = aCabeza.MultiplyPoint3x4(lv[i]); LN[i] = aCabeza.MultiplyVector(ln[i]).normalized; LU[i] = new Vector2(0.30f + 0.05f * (i / 136 % 3), 0.80f); } var larga = new Mesh { hideFlags = HideFlags.HideAndDontSave }; larga.vertices = LV; larga.normals = LN; larga.uv = LU; larga.SetTriangles(mm.triangles, 0); larga.RecalculateTangents(); Object.Destroy(molde);
            colas.Add(new Cola { T = Pieza("melena", larga).transform }); pelo.gameObject.SetActive(false);
        }
        static void Colas(float dt)   // la melena se queda un poco atrás cuando ella se mueve o salta
        {
            if (dt <= 0) return; foreach (var q in colas)
            {
                if (q.T == null) continue; var h = q.T.parent; var v = q.Lista ? (h.position - q.Antes) / dt : Vector3.zero; q.Antes = h.position; if (v.magnitude > 12) v = Vector3.zero; q.Lista = true; var raiz = h; while (raiz.parent != null) raiz = raiz.parent; var l = raiz.InverseTransformDirection(v); var meta = new Vector2(Mathf.Clamp(l.z * 5f + l.y * 3f, -9, 14) + 1.2f * Mathf.Sin(Reloj * 1.7f), Mathf.Clamp(l.x * 6f, -10, 10) + 1.2f * Mathf.Sin(Reloj * 1.3f));
                q.Vel += ((meta - q.Ang) * 70f - q.Vel * 9f) * dt; q.Ang += q.Vel * dt; q.T.localRotation = Quaternion.identity; q.T.localPosition = Vector3.zero; var g = Quaternion.AngleAxis(q.Ang.x, raiz.right) * Quaternion.AngleAxis(-q.Ang.y, raiz.forward); var piv = h.position + raiz.up * 0.25f; q.T.rotation = g * h.rotation; q.T.position = piv + g * (h.position - piv);
            }
        }
        static Mesh aro; static Material plata;
        static void Piercing(Actor a, string tipo, float der, float arr, float ade, float tam)
        {
            var h = a.A.GetBoneTransform(HumanBodyBones.Head); if (h == null) return; if (plata == null) plata = new Material(Shader.Find("Standard")) { hideFlags = HideFlags.HideAndDontSave, color = new Color(0.86f, 0.87f, 0.92f) }; plata.SetFloat("_Metallic", 0.65f); plata.SetFloat("_Glossiness", 0.8f); plata.EnableKeyword("_EMISSION"); plata.SetColor("_EmissionColor", new Color(0.18f, 0.18f, 0.2f));
            GameObject g; if (tipo == "bolita") { g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(g.GetComponent<Collider>()); }
            else
            {
                if (aro == null) { const int N = 20, K = 8; var v = new List<Vector3>(); var t = new List<int>(); for (int i = 0; i <= N; i++) for (int k = 0; k <= K; k++) { float x = 2 * Mathf.PI * i / N, y = 2 * Mathf.PI * k / K, r = 0.5f + 0.09f * Mathf.Cos(y); v.Add(new Vector3(0.09f * Mathf.Sin(y), r * Mathf.Cos(x), r * Mathf.Sin(x))); } for (int i = 0; i < N; i++) for (int k = 0; k < K; k++) { int o = i * (K + 1) + k; t.AddRange(new[] { o, o + 1, o + K + 2, o, o + K + 2, o + K + 1 }); } aro = new Mesh { hideFlags = HideFlags.HideAndDontSave }; aro.vertices = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(v.ToArray()); aro.SetTriangles(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<int>(t.ToArray()), 0); aro.RecalculateNormals(); var pr = aro.vertices[0]; if (aro.normals[0].y < 0) { var ti = t.ToArray(); for (int i = 0; i < ti.Length; i += 3) (ti[i + 1], ti[i + 2]) = (ti[i + 2], ti[i + 1]); aro.SetTriangles(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<int>(ti), 0); aro.RecalculateNormals(); } }
                g = new GameObject("aro"); g.AddComponent<MeshFilter>().sharedMesh = aro; g.AddComponent<MeshRenderer>();
            }
            g.name = "SaikoMods_piercing"; g.GetComponent<MeshRenderer>().sharedMaterial = plata; var tr = a.G.transform; g.transform.position = h.position + tr.right * der + tr.up * arr + tr.forward * ade; g.transform.rotation = tr.rotation; g.transform.localScale = Vector3.one * tam; g.transform.SetParent(h, true);
        }
        // dibujo pintado en la pared que haya desde x y z hacia ese giro: cartel nombre archivo x y z giro ancho alto   (cartel nombre = quitar)
        static readonly Dictionary<string, GameObject> carteles = new();
        static void Cartel(string[] p)
        {
            if (carteles.TryGetValue(p[1], out var v) && v != null) Object.Destroy(v); carteles.Remove(p[1]); if (p.Length < 9) return;
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = "SaikoMods_" + p[1]; Object.DestroyImmediate(g.GetComponent<Collider>()); var r = g.GetComponent<MeshRenderer>(); r.material = new Material(Shader.Find("Sprites/Default")) { mainTexture = Recursos.Imagen(M, p[2]), hideFlags = HideFlags.HideAndDontSave }; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var de = Local(p[3], p[4], p[5]); var hacia = Quaternion.Euler(0, escenaGiro + N(p[6]), 0) * Vector3.forward; bool hay = Physics.Raycast(de, hacia, out var pega, 15f, ~0, QueryTriggerInteraction.Ignore); g.transform.position = hay ? pega.point + pega.normal * 0.02f : de; g.transform.rotation = Quaternion.LookRotation(hay ? -pega.normal : hacia); MelonLogger.Msg($"Cine: cartel {p[1]} en {g.transform.position.ToString()} relativo {(Quaternion.Euler(0, -escenaGiro, 0) * (g.transform.position - escena)).ToString()} {(hay ? pega.collider.name : "SIN PARED")}"); g.transform.localScale = new Vector3(N(p[7]), N(p[8]), 1); creados.Add(g); carteles[p[1]] = g;
        }
        static void Voz(string n)
        {
            var labios = ella.GetComponentInChildren<Il2CppRogoDigital.Lipsync.LipSync>(true);
            if (labios != null) foreach (var d in Resources.FindObjectsOfTypeAll<Il2CppRogoDigital.Lipsync.LipSyncData>()) if (d.name.StartsWith(n, StringComparison.OrdinalIgnoreCase) || (d.clip != null && d.clip.name.StartsWith(n, StringComparison.OrdinalIgnoreCase))) { if (labios.audioSource != null) { labios.audioSource.enabled = true; labios.audioSource.spatialBlend = 0.2f; labios.audioSource.volume = 1; } labios.Play(d); return; }
            DelJuego(n, 1);
        }
        static void DelJuego(string n, float vol)
        {
            foreach (var c in Resources.FindObjectsOfTypeAll<AudioClip>()) if (c.name.StartsWith(n, StringComparison.OrdinalIgnoreCase)) { if (Anotar) MelonLogger.Msg($"SUENA {RelojReal:F3} {c.name}"); var o = new GameObject("SaikoMods_son"); var f = o.AddComponent<AudioSource>(); f.clip = c; f.spatialBlend = 0; f.volume = vol; f.Play(); creados.Add(o); Object.Destroy(o, c.length + 0.3f); return; }
            MelonLogger.Warning("Cine: no encontré el sonido " + n);
        }
        static void MusicaDelJuego(string n, float vol, float fundido, float desde)
        {
            AudioClip c = null; foreach (var q in Resources.FindObjectsOfTypeAll<AudioClip>()) if (q.name.StartsWith(n, StringComparison.OrdinalIgnoreCase)) { c = q; break; } if (c == null) { MelonLogger.Warning("Cine: no encontré la música " + n); return; }
            if (musica != null) Object.Destroy(musica.gameObject); var o = new GameObject("SaikoMods_musica"); o.transform.SetParent(Camera.main.transform, false); musica = o.AddComponent<AudioSource>(); musica.clip = c; musica.spatialBlend = 0; musica.loop = true; musica.volume = 0; musica.Play(); if (desde > 0 && desde < c.length) musica.time = desde; musVol = 0; musMeta = vol; musVel = vol / Mathf.Max(0.05f, fundido);
        }
        static void Musica(string archivo, float vol, float fundido)
        {
            if (musica != null) Object.Destroy(musica.gameObject); musica = Recursos.SonidoEn(M, archivo, Camera.main.transform, 0); if (musica == null) return; musica.spatialBlend = 0; musica.loop = true; musVol = 0; musMeta = vol; musVel = vol / Mathf.Max(0.05f, fundido);
        }
        // ojos del modo demonio, con el material que ya usa el juego
        static void Ojos(bool rojos)
        {
            foreach (var r in ella.GetComponentsInChildren<MeshRenderer>(true)) if (r.name.StartsWith("eyeglow", StringComparison.Ordinal)) { r.gameObject.SetActive(rojos); r.enabled = rojos; if (rojos) { var m = r.material; var k = m.color; if (k.a < 0.6f || k.maxColorComponent < 0.5f) { if (k.maxColorComponent < 0.5f) k = new Color(1f, 0.16f, 0.12f); k.a = 1; m.color = k; } } }
            if (ia != null) ia.forcedEyeLit = rojos;
        }
        static void Listar(string que, string filtro)
        {
            if (que == "voces") foreach (var d in Resources.FindObjectsOfTypeAll<Il2CppRogoDigital.Lipsync.LipSyncData>()) MelonLogger.Msg($"VOZ {d.name} | {(d.clip != null ? d.clip.name : "-")} | {d.length:0.0} | {d.transcript}");
            if (que == "lineas") { var f = ella.GetComponentInChildren<Il2Cpp.YandereFacialControl>(true); foreach (var pr in typeof(Il2Cpp.YandereFacialControl).GetProperties()) if (pr.PropertyType.Name.Contains("Array") && pr.PropertyType.ToString().Contains("LipSyncVoice")) { var v = (Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2Cpp.LipSyncVoice>)pr.GetValue(f); if (v != null) foreach (var x in v) if (x != null) MelonLogger.Msg($"LINEA {pr.Name} | {(x.clip != null ? x.clip.name : "-")} | {x.voiceline} | mapa={x.translationMap} anim={x.animName}"); } }
            if (que == "piso")   // dónde está el suelo de verdad y dónde termina el cuerpo, vértice por vértice
            {
                var a = Act(filtro); var ca = a.A.GetBoneTransform(HumanBodyBones.Hips).position; float piso = float.MinValue; foreach (var h in Physics.RaycastAll(ca + Vector3.up * 0.6f, Vector3.down, 4f)) if (h.normal.y > 0.7f && h.point.y > piso && !h.collider.isTrigger && h.collider.GetComponentInParent<Animator>() == null) piso = h.point.y;
                float min = 99; Vector3 don = Vector3.zero; string de = ""; foreach (var r in a.G.GetComponentsInChildren<SkinnedMeshRenderer>(false)) { if (!r.enabled || r.sharedMesh == null) continue; var m = new Mesh(); r.BakeMesh(m); var v = m.vertices; var q = r.transform.rotation; var p = r.transform.position; for (int i = 0; i < v.Length; i++) { var w = p + q * v[i]; if (w.y < min) { min = w.y; don = w; de = r.name; } } Object.Destroy(m); }
                HumanBodyBones cer = HumanBodyBones.Hips; float dm = 99; for (int b = 0; b < (int)HumanBodyBones.LastBone; b++) { var t = a.A.GetBoneTransform((HumanBodyBones)b); if (t != null && (t.position - don).magnitude < dm) { dm = (t.position - don).magnitude; cer = (HumanBodyBones)b; } }
                MelonLogger.Msg($"PISO {filtro} t={Reloj:F2} suelo={piso:F3} cuerpo={min:F3} aire={min - piso:F3} en {de} cerca de {cer}; hueso más bajo a {dm:F2}");
            }
            if (que == "pies") { var a = Act(filtro); var q = Quaternion.Inverse(a.G.transform.rotation); var t = a.A.GetCurrentAnimatorStateInfo(0); string P(HumanBodyBones b) { var v = q * (a.A.GetBoneTransform(b).position - a.G.transform.position); return $"{v.x:F3},{v.y:F3},{v.z:F3}"; } MelonLogger.Msg($"PIES {t.normalizedTime % 1:F3} {t.length:F3} izq {P(HumanBodyBones.LeftFoot)} der {P(HumanBodyBones.RightFoot)} cadera {P(HumanBodyBones.Hips)}"); }
            if (que == "piezas") { var h = new SortedDictionary<string, int>(); foreach (var b in Ruta(filtro == "ella" ? "x" : filtro)?.GetComponentsInChildren<MonoBehaviour>(true) ?? ella.GetComponentsInChildren<MonoBehaviour>(true)) if (b != null) { string n = b.GetIl2CppType().Name + (b.enabled ? "" : "(apagado)"); h[n] = h.TryGetValue(n, out var k) ? k + 1 : 1; } var l = new List<string>(); foreach (var e in h) l.Add(e.Key + "x" + e.Value); MelonLogger.Msg("PIEZAS " + filtro + ": " + string.Join(", ", l)); }
            if (que == "huesos") { var he = Act(filtro).A.GetBoneTransform(HumanBodyBones.Head); var t = new System.Text.StringBuilder(); foreach (var x in he.GetComponentsInChildren<Transform>(true)) if (x != he) t.Append(x.name).Append("<").Append(x.parent.name).Append(" "); MelonLogger.Msg("HUESOS " + filtro + ": " + t); }
            if (que == "formas") { foreach (var r in Act(filtro).G.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.sharedMesh != null && r.sharedMesh.blendShapeCount > 0) { var t = new System.Text.StringBuilder(); for (int i = 0; i < r.sharedMesh.blendShapeCount; i++) t.Append(r.sharedMesh.GetBlendShapeName(i)).Append(", "); MelonLogger.Msg($"FORMAS {r.name}: {t}"); } }
            if (que == "sonidos") { var t = new System.Text.StringBuilder(); foreach (var c in Resources.FindObjectsOfTypeAll<AudioClip>()) t.Append($"{c.name}|{c.length:0.0}\n"); System.IO.File.WriteAllText(System.IO.Path.Combine(MelonLoader.Utils.MelonEnvironment.UserDataDirectory, "sonidos.txt"), t.ToString()); }
            if (que == "emociones") { var l = ella.GetComponentInChildren<Il2CppRogoDigital.Lipsync.LipSync>(true); foreach (var e in l.emotions) MelonLogger.Msg("EMOCION " + e.emotion); }
            if (que == "actor") { var a = Act(filtro); MelonLogger.Msg($"ACTOR {filtro} {a.G.transform.position.ToString()} giro={a.G.transform.eulerAngles.y:0}"); foreach (HumanBodyBones b in new[] { HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot }) { var t = a.A.GetBoneTransform(b); if (t != null) MelonLogger.Msg($"  {b} mundo={t.position.ToString()} local={a.G.transform.InverseTransformPoint(t.position).ToString()}"); } }
            if (que == "camara") MelonLogger.Msg($"CAMARA {Camera.main.transform.position.ToString()} {Camera.main.transform.eulerAngles.ToString()} fov={Camera.main.fieldOfView} relativa={(Quaternion.Euler(0, -escenaGiro, 0) * (Camera.main.transform.position - escena)).ToString()}");
        }
    }
}
