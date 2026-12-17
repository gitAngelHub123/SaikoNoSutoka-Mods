// Saiko no sutoka - Head Kiss: un beso en la cabeza cuando Saiko está calmada; por 20 segundos no te hace nada.
// Solo si apuntas al pelo, sobre los ojos. En modo demonio (Yangire, ojos rojos) no se puede.
using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SaikoKiss.Mod), "Saiko Head Kiss", "1.1.0", "Angel")]
[assembly: MelonGame("Habupain", "Saiko no sutoka")]

namespace SaikoKiss
{
    // mientras dura el beso la cámara la mueve este mod
    [HarmonyLib.HarmonyPatch(typeof(Il2Cpp.MouseLook), "Update")]
    static class ParcheCamara { static bool Prefix() => !Beso.Besando && !SaikoComun.Cine.Activo; }

    public class Mod : MelonMod
    {
        Il2Cpp.PlayerController jugador; float proxima;
        public override void OnInitializeMelon()
        {
            var c = MelonPreferences.CreateCategory("SaikoKiss"); Beso.Iniciar(c); SaikoComun.Cine.Corazon = Beso.Corazon;
            SaikoComun.Guardado.Registrar("beso", () => Beso.Estado(), d => Beso.Restaurar(d));
            SaikoComun.Registro.SiNo("Head Kiss", "Beso en la cabeza", Beso.Activado); SaikoComun.Registro.SiNo("Head Kiss", "Final secreto", Beso.FinalSecreto);
            SaikoComun.Registro.Tecla("Head Kiss", "Dar un beso en la cabeza", Beso.Tecla);
        }
        public override void OnSceneWasLoaded(int i, string n) { jugador = null; Beso.NuevaEscena(); SaikoComun.Cine.NuevaEscena(); }
        public override void OnUpdate()
        {
            if (jugador == null && Time.time >= proxima) { proxima = Time.time + 1f; jugador = UnityEngine.Object.FindObjectOfType<Il2Cpp.PlayerController>(); }
            if (SaikoComun.Cine.Activo) { if (SaikoComun.Cine.De == "SaikoKiss") { Beso.Corazones(); SaikoComun.Cine.Actualizar(); } return; } if (jugador != null && jugador.gameObject.activeInHierarchy) Beso.Actualizar(jugador);
        }
        public override void OnLateUpdate() { if (SaikoComun.Cine.Activo) { if (SaikoComun.Cine.De == "SaikoKiss") SaikoComun.Cine.Tarde(); return; } if (jugador != null && jugador.gameObject.activeInHierarchy) Beso.Camara(); Beso.Aviso(); }
        public override void OnGUI() { if (!SaikoComun.Cine.Activo && jugador != null && jugador.gameObject.activeInHierarchy) Beso.Dibujar(); }
    }

    internal static class Beso
    {
        const string M = "SaikoKiss"; const float Acercar = 0.85f, Quieto = 0.45f, Volver = 0.7f;
        internal static MelonPreferences_Entry<bool> Activado; internal static MelonPreferences_Entry<KeyCode> Tecla; static MelonPreferences_Entry<float> Segundos; internal static MelonPreferences_Entry<bool> FinalSecreto; const int ParaFinal = 6;   // besos en una partida para el final secreto
        internal static int Total;
        internal static bool Besando; static float empezo, pazHasta = -1; static bool sono; static Il2Cpp.YandereController ella; static Il2Cpp.YandereAI ia; static Il2Cpp.PlayerController pc;
        static Vector3 camLocal; static Quaternion camGiro, cabezaMira = Quaternion.identity; static string aviso = ""; static float finAviso, mirar, buscar; static bool segundaVoz, yaBesada; static float revisarFase;
        static readonly List<(GameObject g, float nace, float fase)> corazones = new(); static Material matCorazon;

        internal static void Iniciar(MelonPreferences_Category c)
        { Activado = c.CreateEntry("Activado", true, "Enable the head kiss"); Tecla = c.CreateEntry("Tecla", KeyCode.F, "Kiss key"); Segundos = c.CreateEntry("Segundos", 20f, "Seconds she stays calm"); FinalSecreto = c.CreateEntry("FinalSecreto", true, "Secret ending"); }
        internal static void NuevaEscena() { Besando = false; yaBesada = false; Total = 0; pazHasta = -1; ella = null; ia = null; pc = null; corazones.Clear(); }

        // español si el juego está en español (Language = 5); en cualquier otro idioma, inglés
        internal static string T(string es, string en) => SaikoComun.Textos.T(es, en);
        static readonly HashSet<Il2Cpp.AIState> Peligro = new() { Il2Cpp.AIState.Chasing, Il2Cpp.AIState.Attacking, Il2Cpp.AIState.KnockedOut, Il2Cpp.AIState.FoundYou, Il2Cpp.AIState.ScarePlayer, Il2Cpp.AIState.PushPlayerDown, Il2Cpp.AIState.Kill, Il2Cpp.AIState.KillFromFront, Il2Cpp.AIState.KillFromBehind, Il2Cpp.AIState.Harrass, Il2Cpp.AIState.RoomChase, Il2Cpp.AIState.RideOnTheBack, Il2Cpp.AIState.ChokePlayer, Il2Cpp.AIState.DragPlayerToRoom, Il2Cpp.AIState.FakeAttack, Il2Cpp.AIState.StranglePlayer, Il2Cpp.AIState.DropKick, Il2Cpp.AIState.BunnyHop, Il2Cpp.AIState.ChasePlayer, Il2Cpp.AIState.StandingChoking, Il2Cpp.AIState.KickOnTheGuts, Il2Cpp.AIState.GetsPushedDown, Il2Cpp.AIState.BadEnding, Il2Cpp.AIState.BadEndingYangire, Il2Cpp.AIState.BadEndingYandere, Il2Cpp.AIState.SwitchSaikoState, Il2Cpp.AIState.GetStunned, Il2Cpp.AIState.Intro };
        // calmada = estado "Yandere" del juego y sin enojo; "Yangire" es el modo demonio
        internal static bool Calmada(Il2Cpp.YandereController y)
            => y.mood != null && y.enabled && y.anim != null && y.anim.enabled && y.mood.saikoState == Il2Cpp.SaikoState.Yandere && y.mood.mood != Il2Cpp.YandereMood.Angry && (ia == null || !Peligro.Contains(ia.currentState));

        // ¿la mira cae en el pelo? esfera de la cabeza, y el punto debe quedar sobre los ojos
        internal static bool ApuntaAlPelo(Il2Cpp.YandereController y, Transform cam, out Vector3 corona)
        {
            corona = default; var h = y.anim.GetBoneTransform(HumanBodyBones.Head); if (h == null) return false; var a = y.anim.GetBoneTransform(HumanBodyBones.LeftEye); var b = y.anim.GetBoneTransform(HumanBodyBones.RightEye);
            var ojos = a != null && b != null ? (a.position + b.position) / 2 : h.position + Vector3.up * 0.08f; var arriba = (ojos - y.anim.GetBoneTransform(HumanBodyBones.Neck).position).normalized; arriba = Vector3.Lerp(arriba, Vector3.up, 0.6f).normalized;
            var atras = Vector3.ProjectOnPlane(h.position - ojos, arriba); var centro = ojos + arriba * 0.055f + atras * 0.6f; const float radio = 0.155f; corona = centro + arriba * radio;
            var o = centro - cam.position; float t = Vector3.Dot(o, cam.forward); if (t < 0.15f || t > 1.75f) return false; float d2 = o.sqrMagnitude - t * t; if (d2 > radio * radio) return false;
            var p = cam.position + cam.forward * (t - Mathf.Sqrt(radio * radio - d2)); return Vector3.Dot(p - ojos, arriba) > 0.02f;
        }

        internal static void Actualizar(Il2Cpp.PlayerController j)
        {
            pc = j; Corazones(); RevisarFase(); if (pazHasta > 0) Paz();
            if (!Activado.Value || Besando || pazHasta > 0 || Time.timeScale <= 0 || SaikoComun.Bolsa.Abierta || SaikoComun.Bolsa.Ocupado || SaikoComun.Bolsa.Curando || Time.time < mirar) return; 
            var cam = Camera.main; if (cam == null) return;
            if (ella == null || !ella.gameObject.activeInHierarchy) { if (Time.time < buscar) return; buscar = Time.time + 0.5f; ella = UnityEngine.Object.FindObjectOfType<Il2Cpp.YandereController>(); ia = UnityEngine.Object.FindObjectOfType<Il2Cpp.YandereAI>(); if (ella == null) return; }
            if ((ella.transform.position - cam.transform.position).sqrMagnitude > 9f || ella.anim == null || !ApuntaAlPelo(ella, cam.transform, out _)) return;
            if (yaBesada && Calmada(ella)) { if (Input.GetKeyDown(Tecla.Value)) Avisar(T("Ya le diste un beso. Otra vez será, cuando se le pase la próxima rabia", "You already kissed her. Try again after her next rage passes"), 2.2f); return; }
            if (!Calmada(ella)) { if (Input.GetKeyDown(Tecla.Value)) Avisar(T("Así no se deja: está fuera de sí", "Not like this: she is out of her mind"), 1.6f); return; }
            verHasta = Time.time + 0.12f; if (Input.GetKeyDown(Tecla.Value)) Empezar(cam);
        }
        internal static void Empezar(Camera cam)
        {
            yaBesada = true; Besando = true; empezo = Time.time; sono = false; segundaVoz = false; finAviso = 0; camLocal = cam.transform.localPosition; camGiro = cam.transform.localRotation; pazHasta = Time.time + Acercar + Segundos.Value;
            if (pc != null) pc.enabled = false; Detener(); MelonLogger.Msg($"Beso: estado={ia?.currentState}, {Segundos.Value} s de calma");
        }
        // un beso por fase: vuelve a estar disponible cuando pasa por el modo demonio
        static void RevisarFase()
        {
            if (!yaBesada || pazHasta > 0 || Time.time < revisarFase) return; revisarFase = Time.time + 0.25f;
            if (ella == null || !ella.gameObject.activeInHierarchy) { ella = UnityEngine.Object.FindObjectOfType<Il2Cpp.YandereController>(); if (ella == null) return; }
            if (ella.mood != null && ella.mood.saikoState == Il2Cpp.SaikoState.Yangire) { yaBesada = false; MelonLogger.Msg("Beso: pasó por el modo demonio, disponible otra vez cuando se calme"); }
        }
        internal static IEnumerable<string> Estado() => new[] { "dado=" + (yaBesada ? 1 : 0), "total=" + Total };
        internal static void Restaurar(Dictionary<string, string> d) { yaBesada = d.TryGetValue("dado", out var v) && v == "1"; Total = d.TryGetValue("total", out var t) && int.TryParse(t, out var n) ? n : 0; }
        static void Detener()
        {
            ella.enabled = false; if (ia != null) ia.enabled = false; if (ella.mood != null) ella.mood.enabled = false;   // el ánimo también se detiene: si no, podía volverse demonio a mitad de la calma
            var ag = ella.playerAgent; if (ag != null && ag.isOnNavMesh) { ag.isStopped = true; ag.velocity = Vector3.zero; }
            var a = ella.anim; foreach (var p in new[] { "isWalking", "isRunning", "isStalkingRight", "isStalkingLeft", "Searching", "Attacking", "NewAttacking", "Crouching", "isLookingAround" }) try { a.SetBool(p, false); } catch { } try { a.SetFloat("speed", 0f); a.SetFloat("turn", 0f); } catch { }
            a.CrossFadeInFixedTime("Idle440", 0.35f, 0);
        }
        internal static void Camara()
        {
            if (!Besando) { MirarJugador(); return; }
            var cam = Camera.main; if (cam == null || ella == null) { Terminar(); return; } float t = Time.time - empezo; var tr = cam.transform;
            tr.localPosition = camLocal; tr.localRotation = camGiro; var p0 = tr.position; var r0 = tr.rotation; ApuntaAlPelo(ella, tr, out var corona);
            var lado = Vector3.ProjectOnPlane(p0 - corona, Vector3.up).normalized; var p1 = corona + lado * 0.10f + Vector3.up * 0.045f; var r1 = Quaternion.LookRotation(corona - Vector3.up * 0.06f - lado * 0.05f - p1);
            float k = t < Acercar ? t / Acercar : t < Acercar + Quieto ? 1 : 1 - (t - Acercar - Quieto) / Volver; k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(k)); tr.position = Vector3.Lerp(p0, p1, k); tr.rotation = Quaternion.Slerp(r0, r1, k);
            if (!sono && t >= Acercar) { sono = true; SaikoComun.Recursos.Sonar(M, "beso.wav", 0.9f); for (int i = 0; i < 6; i++) Corazon(corona, i * 0.12f); }
            if (t >= Acercar + Quieto + Volver) { tr.localPosition = camLocal; tr.localRotation = camGiro; Terminar(); Total++; MelonLogger.Msg($"Beso: van {Total} de {ParaFinal}"); if (FinalSecreto.Value && Total >= ParaFinal && SaikoComun.Cine.Empezar("SaikoKiss", "final.txt", ella, pc)) { pazHasta = -1; return; } Contenta(); }
            else MirarJugador();
        }
        static void Terminar() { Besando = false; if (pc != null) pc.enabled = true; var cam = Camera.main; if (cam != null) { cam.transform.localPosition = camLocal; cam.transform.localRotation = camGiro; } }
        static void Contenta() { if (ella == null) return; Decir("Thank-youuu-senpai"); try { ella.anim.CrossFadeInFixedTime("ExcitedAndTell", 0.25f, 0); } catch { } var h = ella.anim.GetBoneTransform(HumanBodyBones.Head); if (h != null) for (int i = 0; i < 4; i++) Corazon(h.position + Vector3.up * 0.2f, i * 0.2f); }
        static void Decir(string n)
        {
            foreach (var c in Resources.FindObjectsOfTypeAll<AudioClip>()) if (c.name.StartsWith(n, StringComparison.Ordinal))
            { var o = new GameObject("SaikoMods_voz"); o.transform.SetParent(ella.anim.GetBoneTransform(HumanBodyBones.Head), false); var f = o.AddComponent<AudioSource>(); f.clip = c; f.spatialBlend = 0.7f; f.minDistance = 2f; f.maxDistance = 20f; f.Play(); UnityEngine.Object.Destroy(o, c.length + 0.2f); return; }
        }
        // 20 segundos tranquila: no persigue, no ataca y te sigue con la mirada
        static void Paz()
        {
            if (ella == null || !ella.gameObject.activeInHierarchy) { pazHasta = -1; return; }
            if (!ella.anim.enabled) { pazHasta = -1; if (ella.mood != null) ella.mood.enabled = true; return; }   // la electrocutaron: manda la taser
            if (ella.enabled && !Besando) { pazHasta = -1; Reanudar(); return; }
            float queda = pazHasta - Time.time; if (!Besando && !segundaVoz && queda < Segundos.Value * 0.55f) { segundaVoz = true; Decir("Ireallylikeyouso"); }
            if (queda > 0) return; pazHasta = -1; cabezaMira = Quaternion.identity; Reanudar(); var ag = ella.playerAgent; if (ag != null && ag.isOnNavMesh) ag.isStopped = false; try { ella.anim.CrossFadeInFixedTime("Idle440", 0.3f, 0); } catch { } MelonLogger.Msg("Beso: terminó la calma");
        }
        static void Reanudar() { if (ella == null) return; ella.enabled = true; if (ia != null) ia.enabled = true; if (ella.mood != null) ella.mood.enabled = true; }
        static void MirarJugador()
        {
            if (pazHasta < 0 || ella == null || !ella.anim.enabled) return; var cam = Camera.main; if (cam == null) return; var d = Vector3.ProjectOnPlane(cam.transform.position - ella.transform.position, Vector3.up); if (d.sqrMagnitude < 0.04f) return;
            if (!Besando) ella.transform.rotation = Quaternion.RotateTowards(ella.transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 110f);
            var h = ella.anim.GetBoneTransform(HumanBodyBones.Head); if (h == null) return; float lado = Mathf.Sin(Time.time * 1.3f) * 7f; h.rotation = Quaternion.AngleAxis(lado, ella.transform.forward) * h.rotation;   // ladea la cabeza, contenta
        }

        internal static void Corazon(Vector3 p, float espera)
        {
            if (matCorazon == null) matCorazon = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave, mainTexture = SaikoComun.Recursos.Imagen(M, "corazon.png"), renderQueue = 3100 };
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = "SaikoMods_corazon"; UnityEngine.Object.Destroy(g.GetComponent<Collider>()); var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = matCorazon; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.transform.position = p + UnityEngine.Random.insideUnitSphere * 0.1f; g.transform.localScale = Vector3.zero; corazones.Add((g, Time.time + espera, UnityEngine.Random.value * 6f));
        }
        internal static void Corazones()
        {
            var cam = Camera.main; for (int i = corazones.Count - 1; i >= 0; i--)
            {
                var (g, nace, fase) = corazones[i]; float e = (Time.time - nace) / 1.7f; if (g == null || e > 1) { if (g != null) UnityEngine.Object.Destroy(g); corazones.RemoveAt(i); continue; } if (e < 0) continue;
                g.transform.position += new Vector3(Mathf.Sin(Time.time * 3 + fase) * 0.07f, 0.32f, Mathf.Cos(Time.time * 3 + fase) * 0.07f) * Time.deltaTime; g.transform.localScale = Vector3.one * 0.085f * Mathf.Min(1, e * 6) * Mathf.Min(1, (1 - e) * 3); if (cam != null) g.transform.rotation = cam.transform.rotation;
            }
        }
        // aviso: copia exacta de la fila del juego ("Q Empujar"), alineada justo encima de ella
        static GameObject fila; static RectTransform cuadro; static UnityEngine.UI.Text letra, texto; static Transform panel; static float verHasta, reintento;
        static Transform Cuadro(Transform f) => f.Find("KeySptrite");
        static void Copiar()
        {
            panel = null; foreach (var t in Resources.FindObjectsOfTypeAll<RectTransform>()) if (t.name == "Panel_InteractButtons" && t.gameObject.scene.IsValid()) { panel = t; break; }
            var original = panel != null ? panel.Find("Layout/Key_1") : null; if (original == null) { MelonLogger.Warning("Beso: no encontré el botón del juego"); return; }
            fila = UnityEngine.Object.Instantiate(original.gameObject, panel.parent); fila.name = "SaikoMods_AvisoBeso"; cuadro = Cuadro(fila.transform).GetComponent<RectTransform>(); cuadro.gameObject.SetActive(true); var raton = fila.transform.Find("MouseSprite"); if (raton != null) raton.gameObject.SetActive(false);
            letra = cuadro.Find("Key").GetComponent<UnityEngine.UI.Text>(); texto = fila.transform.Find("KeyName").GetComponent<UnityEngine.UI.Text>(); letra.gameObject.SetActive(true); texto.gameObject.SetActive(true); fila.SetActive(false);
        }
        internal static void Aviso()
        {
            bool ver = Time.time < verHasta && !Besando && !SaikoComun.Bolsa.Abierta && !SaikoComun.Bolsa.Ocupado && Time.timeScale > 0;
            try
            {
                if (fila == null) { if (!ver || Time.time < reintento) return; reintento = Time.time + 2f; Copiar(); if (fila == null) return; }
                if (fila.activeSelf != ver) fila.SetActive(ver); if (!ver) return;
                var k = SaikoComun.Teclas.Nombre(Tecla.Value); if (letra.text != k) letra.text = k; var frase = T("Dar un beso", "Kiss her head"); if (texto.text != frase) texto.text = frase;
                // la fila del juego que esté a la vista (la de más arriba); si no hay, el mismo lugar donde saldría
                Transform guia = null; foreach (var n in new[] { "Layout/Key_1", "Layout/Key_2" }) { var f = panel.Find(n); if (f == null || !f.gameObject.activeInHierarchy) continue; var c = Cuadro(f); if (c != null && c.gameObject.activeInHierarchy && (guia == null || c.position.y > guia.position.y)) guia = c; }
                float esc = cuadro.lossyScale.y, alto = cuadro.rect.height * esc * 1.22f; var destino = guia != null ? guia.position : new Vector3(Screen.width / 2f + 133f * Screen.height / 1080f, Screen.height / 2f, cuadro.position.z);
                fila.transform.position += destino + Vector3.up * alto - cuadro.position;
            }
            catch (Exception e) { MelonLogger.Warning("Beso: aviso: " + e.Message); try { if (fila != null) UnityEngine.Object.Destroy(fila); } catch { } fila = null; reintento = Time.time + 2f; }
        }
        static void Avisar(string t, float s) { aviso = t; finAviso = Time.time + s; }
        internal static void Dibujar()
        {
            if (Besando)   // se cierran los ojos un instante en el beso
            {
                float t = Time.time - empezo, k = Mathf.Clamp01(1 - Mathf.Abs(t - Acercar - 0.12f) / 0.32f); k = Mathf.SmoothStep(0, 1, k); if (k <= 0) return;
                GUI.color = Color.black; float h = Screen.height * 0.52f * k; GUI.DrawTexture(new Rect(0, 0, Screen.width, h), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(0, Screen.height - h, Screen.width, h), Texture2D.whiteTexture); GUI.color = Color.white; return;
            }
            if (Time.time >= finAviso || SaikoComun.Bolsa.Abierta) return; var e = new GUIStyle(); e.fontSize = Screen.height / 36; e.fontStyle = FontStyle.Bold; e.alignment = TextAnchor.MiddleCenter; e.normal.textColor = new Color(1f, 0.78f, 0.85f); GUI.Label(new Rect(0, Screen.height * 0.58f, Screen.width, 60), aviso, e);
        }
    }
}
