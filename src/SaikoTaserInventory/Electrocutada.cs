// Saiko electrocutada: grita, se sacude, se desploma como muñeca de trapo y queda tostada y humeando.
// Al terminar se recompone desde donde cayó. Usa la voz y los sonidos que ya trae el juego.
using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SaikoTaserInventory
{
    internal static class Electrocutada
    {
        const float Sacudida = 1.35f;
        class Hueso { public Transform T; public Quaternion Rot, Meta; public Vector3 Pos; public Rigidbody Cuerpo; public Joint Union; public Collider Col; }
        static Il2Cpp.YandereController ella; static Il2Cpp.YandereAI ia; static readonly List<Hueso> huesos = new(), todos = new(); static readonly List<Collider> apagados = new(); static readonly List<(Rigidbody r, bool k)> rigidos = new();
        static float desde; static int fase; static Vector3 empuje; static bool sonoCaida; static Hueso cadera, cabeza;
        internal static bool Activa => ella != null;

        static Transform B(HumanBodyBones b) { try { return ella.anim.GetBoneTransform(b); } catch { return null; } }
        internal static bool Empezar(Il2Cpp.YandereController y, Vector3 desdeDonde)
        {
            try
            {
                if (ella != null) Cortar(); if (y.anim == null || !y.anim.isHuman) return false;
                ella = y; desde = Time.time; fase = 0; sonoCaida = false; empuje = Vector3.ProjectOnPlane(y.transform.position - desdeDonde, Vector3.up).normalized;
                todos.Clear(); huesos.Clear(); foreach (var t in B(HumanBodyBones.Hips).GetComponentsInChildren<Transform>(true)) todos.Add(new Hueso { T = t, Rot = t.localRotation, Pos = t.localPosition });
                y.anim.enabled = false; y.enabled = false; ia = y.GetComponent<Il2Cpp.YandereAI>(); if (ia == null && y.mood != null) ia = y.mood.ai; if (ia != null) ia.enabled = false;
                var ag = y.playerAgent; if (ag != null && ag.isOnNavMesh) { ag.isStopped = true; ag.velocity = Vector3.zero; }
                foreach (var a in y.GetComponentsInChildren<AudioSource>(true)) a.Stop();   // corta lo que venía diciendo
                foreach (var tx in Resources.FindObjectsOfTypeAll<UnityEngine.UI.Text>()) if (tx.gameObject.scene.IsValid() && (tx.name == "Subtitles" || (tx.transform.parent != null && tx.transform.parent.name == "Subtitles"))) tx.text = "";
                Gritar(); Tostado.Empezar(y); Grito.Mostrar(); return true;
            }
            catch (Exception e) { MelonLogger.Warning("Electrocutada: " + e); try { Cortar(); } catch { } return false; }
        }
        static void Gritar()
        {
            var voz = Clip("ahhhhhhhh") ?? Clip("anime_scream") ?? Clip("Scream"); if (voz == null) { MelonLogger.Warning("Electrocutada: no encontré su grito"); return; }
            var o = new GameObject("SaikoMods_grito"); o.transform.SetParent(B(HumanBodyBones.Head), false); var f = o.AddComponent<AudioSource>(); f.clip = voz; f.spatialBlend = 0.75f; f.minDistance = 3f; f.maxDistance = 30f; f.volume = 1f; f.Play(); if (voz.name.StartsWith("ahhh")) f.time = 0.27f; UnityEngine.Object.Destroy(o, voz.length + 0.2f);
        }
        static AudioClip Clip(string n) { foreach (var c in Resources.FindObjectsOfTypeAll<AudioClip>()) if (c.name.StartsWith(n, StringComparison.Ordinal)) return c; return null; }

        // ---------- muñeca de trapo ----------
        static Hueso Parte(HumanBodyBones b, HumanBodyBones hasta, float radio, float masa, Hueso padre, float giro)
        {
            var t = B(b); if (t == null) return null; var h = todos.Find(x => x.T == t); if (h == null) return null; float e = Mathf.Max(0.0001f, t.lossyScale.x);
            var fin = B(hasta); Vector3 d = fin != null ? t.InverseTransformPoint(fin.position) : Vector3.up * 0.16f / e; int eje = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (Mathf.Abs(d.x) > Mathf.Abs(d.z) ? 0 : 2) : (Mathf.Abs(d.y) > Mathf.Abs(d.z) ? 1 : 2);
            var c = t.gameObject.AddComponent<CapsuleCollider>(); c.direction = eje; c.radius = radio / e; c.height = Mathf.Max(d.magnitude, radio * 2 / e); c.center = d * 0.5f; h.Col = c;
            var r = t.gameObject.AddComponent<Rigidbody>(); r.mass = masa; r.drag = 0.25f; r.angularDrag = 1.2f; r.maxDepenetrationVelocity = 1.5f; r.solverIterations = 14; r.interpolation = RigidbodyInterpolation.Interpolate; h.Cuerpo = r;
            if (padre != null)
            {
                var j = t.gameObject.AddComponent<CharacterJoint>(); j.connectedBody = padre.Cuerpo; j.enableProjection = true; j.enablePreprocessing = false; h.Union = j;
Limite("lowTwistLimit", j, -giro * 0.6f); Limite("highTwistLimit", j, giro * 0.6f); Limite("swing1Limit", j, giro); Limite("swing2Limit", j, giro * 0.8f);
            }
            huesos.Add(h); return h;
        }
        // el juego no incluye estas propiedades en C#, pero la función nativa existe; si no, quedan los límites de fábrica
        struct LimiteUnion { public float limit, bounciness, contactDistance; }
        delegate void PonerLimite(IntPtr union, ref LimiteUnion l); static readonly Dictionary<string, PonerLimite> nativas = new(); static bool sinLimites;
        static void Limite(string n, CharacterJoint j, float grados)
        {
            if (sinLimites) return;
            try
            {
                if (!nativas.TryGetValue(n, out var f)) nativas[n] = f = Il2CppInterop.Runtime.IL2CPP.ResolveICall<PonerLimite>($"UnityEngine.CharacterJoint::set_{n}_Injected");
                var l = new LimiteUnion { limit = grados }; f(Il2CppInterop.Runtime.IL2CPP.Il2CppObjectBaseToPtrNotNull(j), ref l);
            }
            catch (Exception e) { sinLimites = true; MelonLogger.Msg("Electrocutada: uso los límites de fábrica (" + e.Message + ")"); }
        }
        static void Desplomar()
        {
            foreach (var c in ella.GetComponentsInChildren<Collider>(false)) if (c.enabled) { c.enabled = false; apagados.Add(c); }
            foreach (var r in ella.GetComponentsInChildren<Rigidbody>(true)) { rigidos.Add((r, r.isKinematic)); r.isKinematic = true; }
            huesos.Clear(); cadera = Parte(HumanBodyBones.Hips, HumanBodyBones.Spine, 0.11f, 11, null, 0); var pecho = Parte(HumanBodyBones.Chest, HumanBodyBones.Neck, 0.105f, 11, cadera, 32); cabeza = Parte(HumanBodyBones.Head, HumanBodyBones.LastBone, 0.085f, 4, pecho, 42);
            foreach (bool izq in new[] { true, false })
            {
                var bz = Parte(izq ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm, izq ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm, 0.04f, 2, pecho, 75); Parte(izq ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm, izq ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand, 0.035f, 1.5f, bz, 48);
                var mu = Parte(izq ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg, izq ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg, 0.065f, 6, cadera, 55); Parte(izq ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg, izq ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot, 0.05f, 4, mu, 40);
            }
            for (int i = 0; i < huesos.Count; i++) for (int k = i + 1; k < huesos.Count; k++) Physics.IgnoreCollision(huesos[i].Col, huesos[k].Col);
            var j = UnityEngine.Object.FindObjectOfType<Il2Cpp.PlayerController>(); var cc = j != null ? j.GetComponent<CharacterController>() : null; if (cc != null) foreach (var h in huesos) Physics.IgnoreCollision(h.Col, cc);
            var lado = Vector3.Cross(Vector3.up, empuje) * (UnityEngine.Random.value < 0.5f ? 1 : -1);
            pecho?.Cuerpo.AddForce((empuje * 1.5f + lado * 0.6f) * 11, ForceMode.Impulse); cabeza?.Cuerpo.AddForce(empuje * 1.2f * 4, ForceMode.Impulse); cadera?.Cuerpo.AddForce(empuje * 0.5f * 11, ForceMode.Impulse);
        }
        static void QuitarFisica()
        {
            foreach (var h in huesos) { if (h.Union != null) UnityEngine.Object.DestroyImmediate(h.Union); if (h.Cuerpo != null) UnityEngine.Object.DestroyImmediate(h.Cuerpo); if (h.Col != null) UnityEngine.Object.DestroyImmediate(h.Col); h.Union = null; h.Cuerpo = null; h.Col = null; }
            huesos.Clear(); foreach (var c in apagados) if (c != null) c.enabled = true; apagados.Clear(); foreach (var (r, k) in rigidos) if (r != null) r.isKinematic = k; rigidos.Clear();
        }

        // después de Update y de las animaciones
        internal static void Actualizar()
        {
            Tostado.Actualizar(); Grito.Actualizar();
            if (ella == null) return; float t = Time.time - desde;
            try
            {
                if (fase == 0)
                {
                    if (Time.timeScale <= 0) return; float f = Mathf.Clamp01(t * 8) * Mathf.Clamp01((Sacudida - t) * 5 + 0.3f);   // rígida, arqueada y temblando
                    foreach (var h in todos) h.T.localRotation = h.Rot;
                    void G(HumanBodyBones b, float x, float y, float z, float te) { var q = B(b); if (q != null) q.localRotation *= Quaternion.Euler(x * f + UnityEngine.Random.Range(-te, te) * f, y * f + UnityEngine.Random.Range(-te, te) * f, z * f + UnityEngine.Random.Range(-te, te) * f); }
                    G(HumanBodyBones.Spine, -8, 0, 0, 3); G(HumanBodyBones.Chest, -10, 0, 0, 4); G(HumanBodyBones.Neck, -14, 0, 0, 6); G(HumanBodyBones.Head, -16, 0, 0, 9);
                    foreach (var b in new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand }) G(b, 0, 0, 0, 13);
                    foreach (var b in new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg }) G(b, 0, 0, 0, 3.5f);
                    if (t >= Sacudida) { Desplomar(); fase = 1; }
                }
                else if (fase == 1)
                {
                    if (!sonoCaida && t > Sacudida + 0.45f) { sonoCaida = true; var c = Clip("falldown"); if (c != null) AudioSource.PlayClipAtPoint(c, cadera.T.position, 1f); }
                    if (t < 5f && UnityEngine.Random.value < Time.deltaTime * 5f) { var h = huesos[UnityEngine.Random.Range(3, huesos.Count)]; h.Cuerpo.AddTorque(UnityEngine.Random.onUnitSphere * 1.2f, ForceMode.Impulse); }   // últimos espasmos
                    if (t > 7f) { foreach (var h in huesos) h.Cuerpo.isKinematic = true; fase = 2; MelonLogger.Msg($"Electrocutada: quedó en el suelo, cadera a {cadera.T.position.y - ella.transform.position.y:0.00} m"); }
                }
                else if (fase == 3)   // se recompone: de la postura del suelo a la animación del juego
                {
                    float k = Mathf.SmoothStep(0, 1, (Time.time - desde) / 0.9f); foreach (var h in todos) if (h.T != null) { h.T.localRotation = Quaternion.Slerp(h.Meta, h.T.localRotation, k); h.T.localPosition = Vector3.Lerp(h.Pos, h.T.localPosition, k); }
                    if (k >= 1) { ella = null; todos.Clear(); }
                }
            }
            catch (Exception e) { MelonLogger.Warning("Electrocutada: " + e.Message); Cortar(); }
        }
        // fin del aturdimiento
        internal static void Levantar()
        {
            if (ella == null) return;
            try
            {
                var p = cadera?.T != null ? cadera.T.position : ella.transform.position; var giro = ella.transform.rotation;
                QuitarFisica(); foreach (var h in todos) h.Meta = h.T.localRotation; var mundo = cadera.T.position; var ag = ella.playerAgent;
                if (ag != null && UnityEngine.AI.NavMesh.SamplePosition(p, out var n, 1.5f, -1)) { ag.Warp(n.position); ella.transform.rotation = giro; }
                cadera.T.position = mundo; foreach (var h in todos) h.Pos = h.T.localPosition;
                ella.anim.enabled = true; ella.enabled = true; if (ia != null) ia.enabled = true; if (ag != null && ag.isOnNavMesh) ag.isStopped = false; fase = 3; desde = Time.time;
            }
            catch (Exception e) { MelonLogger.Warning("Electrocutada: al levantarse: " + e.Message); Cortar(); }
        }
        static void Cortar()
        {
            var y = ella; ella = null; QuitarFisica(); foreach (var h in todos) if (h.T != null) { h.T.localRotation = h.Rot; } todos.Clear();
            if (y != null) { if (y.anim != null) y.anim.enabled = true; y.enabled = true; } if (ia != null) ia.enabled = true;
        }
        internal static void NuevaEscena() { ella = null; ia = null; huesos.Clear(); todos.Clear(); apagados.Clear(); rigidos.Clear(); Tostado.NuevaEscena(); Grito.NuevaEscena(); }
    }

    // piel morena tostada, ropa y pelo con hollín, y humo
    internal static class Tostado
    {
        static readonly List<(Material m, string prop, Color de, Color a)> tonos = new(); static float desde = -1; static Transform[] puntos; static readonly List<(GameObject g, float nace, Vector3 vel, float vida)> humo = new(); static Material matHumo; static float proximo; static readonly HashSet<int> ya = new();
        internal static void NuevaEscena() { tonos.Clear(); humo.Clear(); desde = -1; puntos = null; ya.Clear(); }
        internal static void Empezar(Il2Cpp.YandereController y)
        {
            var l = new List<Transform>(); foreach (var b in new[] { HumanBodyBones.Head, HumanBodyBones.Chest, HumanBodyBones.Hips, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm }) { var t = y.anim.GetBoneTransform(b); if (t != null) l.Add(t); }
            puntos = l.ToArray(); desde = Time.time; if (!ya.Add(y.GetInstanceID())) return;   // ya está tostada: solo vuelve a humear
            foreach (var r in y.GetComponentsInChildren<SkinnedMeshRenderer>(false))
                foreach (var m in r.materials)
                {
                    string n = m.name.ToLower(); if (n.Contains("eye") || n.Contains("paper") || n.Contains("book")) continue;
                    var c = n.Contains("body") ? new Color(0.74f, 0.47f, 0.30f) : n.Contains("hair") ? new Color(0.70f, 0.60f, 0.52f) : new Color(0.66f, 0.58f, 0.50f);
                    foreach (var p in new[] { "_MainColor", "_Color" }) if (m.HasProperty(p)) { var o = m.GetColor(p); tonos.Add((m, p, o, new Color(o.r * c.r, o.g * c.g, o.b * c.b, o.a))); break; }
                }
            MelonLogger.Msg($"Tostado: {tonos.Count} materiales");
        }
        internal static void Actualizar()
        {
            if (desde < 0) return; float t = Time.time - desde;
            if (t < 3f) { float k = Mathf.SmoothStep(0, 1, (t - 0.25f) / 1.6f); foreach (var (m, p, de, a) in tonos) if (m != null && m.GetColor(p) != a) m.SetColor(p, Color.Lerp(de, a, k)); }
            if (t > 0.5f && t < 20f && Time.time > proximo && puntos != null && puntos.Length > 0 && puntos[0] != null) { proximo = Time.time + (t < 6f ? 0.09f : 0.28f); Bocanada(puntos[UnityEngine.Random.Range(0, puntos.Length)].position); }
            var cam = Camera.main;
            for (int i = humo.Count - 1; i >= 0; i--)
            {
                var (g, nace, vel, vida) = humo[i]; float e = (Time.time - nace) / vida; if (g == null || e >= 1) { if (g != null) UnityEngine.Object.Destroy(g); humo.RemoveAt(i); continue; }
                g.transform.position += vel * Time.deltaTime; g.transform.localScale = Vector3.one * Mathf.Lerp(0.12f, 0.62f, Mathf.Sqrt(e)); if (cam != null) g.transform.rotation = Quaternion.LookRotation(g.transform.position - cam.transform.position) * Quaternion.Euler(0, 0, nace * 900 % 360 + e * 50);
                var b = new MaterialPropertyBlock(); b.SetColor("_TintColor", new Color(0.30f, 0.29f, 0.30f, 0.20f * Mathf.Sin(Mathf.PI * Mathf.Sqrt(e)))); g.GetComponent<MeshRenderer>().SetPropertyBlock(b);
            }
        }
        static void Bocanada(Vector3 p)
        {
            if (matHumo == null) { matHumo = new Material(Shader.Find("Legacy Shaders/Particles/Alpha Blended")) { hideFlags = HideFlags.HideAndDontSave }; matHumo.mainTexture = SaikoComun.Recursos.Imagen("SaikoTaserInventory", "humo.png"); }
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = "SaikoMods_humo"; UnityEngine.Object.Destroy(g.GetComponent<Collider>()); var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = matHumo; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.transform.position = p + UnityEngine.Random.insideUnitSphere * 0.12f; g.transform.localScale = Vector3.one * 0.1f; humo.Add((g, Time.time, new Vector3(UnityEngine.Random.Range(-0.08f, 0.08f), UnityEngine.Random.Range(0.32f, 0.6f), UnityEngine.Random.Range(-0.08f, 0.08f)), UnityEngine.Random.Range(1.6f, 2.8f)));
        }
    }

    // "¡AHHHHHHH!" que se escribe y tiembla mientras grita
    internal static class Grito
    {
        static GameObject lienzo; static UnityEngine.UI.Text texto; static float desde = -1;
        internal static void NuevaEscena() { desde = -1; try { if (lienzo != null) lienzo.SetActive(false); } catch { lienzo = null; } }
        internal static void Mostrar()
        {
            try { if (lienzo == null || texto == null) { lienzo = SaikoComun.Lienzo.Crear("SaikoMods_Grito", 95); texto = SaikoComun.Lienzo.Texto(lienzo.transform, "grito", "", 74, new Color(0.86f, 0.05f, 0.05f), TextAnchor.MiddleCenter, 0, 215, 1500, 130); texto.gameObject.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black; } lienzo.SetActive(true); desde = Time.time; }
            catch (Exception e) { MelonLogger.Warning("Grito: " + e.Message); lienzo = null; texto = null; }
        }
        internal static void Actualizar()
        {
            if (desde < 0 || lienzo == null) return; float t = Time.time - desde; if (t > 2.6f) { desde = -1; lienzo.SetActive(false); return; }
            int h = Mathf.Clamp((int)(t * 12f), 0, 14); texto.text = (SaikoComun.Textos.EnEspanol ? "¡A" : "A") + new string('H', h) + (t > 1.25f ? "!" : ""); float f = t < 1.5f ? 7f : 2f; texto.rectTransform.anchoredPosition = new Vector2(UnityEngine.Random.Range(-f, f), 215 + UnityEngine.Random.Range(-f, f)); texto.color = new Color(0.86f, 0.05f, 0.05f, Mathf.Clamp01((2.6f - t) * 2f));
        }
    }
}
