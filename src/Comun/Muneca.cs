// Caída con física para las escenas (la misma idea que la taser): el cuerpo se suelta, choca con el piso de verdad y después se recompone.
using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SaikoComun
{
    public static partial class Cine
    {
        class Pieza { public Transform T; public Rigidbody R; public Joint J; public Collider C; }
        static readonly List<Pieza> piezas = new(); static readonly List<(Transform t, Vector3 p, Quaternion q)> antesCaida = new(); static readonly List<Collider> chocaban = new(); static readonly List<(Rigidbody r, bool k)> cuerpos = new(); static Actor caido;
        struct TopeUnion { public float limit, bounciness, contactDistance; }
        delegate void PonerTope(IntPtr union, ref TopeUnion l); static readonly Dictionary<string, PonerTope> topes = new(); static bool sinTopes;
        static void Tope(string n, CharacterJoint j, float g)
        {
            if (sinTopes) return; try { if (!topes.TryGetValue(n, out var f)) topes[n] = f = Il2CppInterop.Runtime.IL2CPP.ResolveICall<PonerTope>($"UnityEngine.CharacterJoint::set_{n}_Injected"); var l = new TopeUnion { limit = g }; f(Il2CppInterop.Runtime.IL2CPP.Il2CppObjectBaseToPtrNotNull(j), ref l); }
            catch (Exception e) { sinTopes = true; MelonLogger.Msg("Cine: caída con límites de fábrica (" + e.Message + ")"); }
        }
        static Pieza Trozo(Animator an, HumanBodyBones b, HumanBodyBones hasta, float radio, float masa, Pieza padre, float giro)
        {
            var t = an.GetBoneTransform(b); if (t == null) return null; float e = Mathf.Max(0.0001f, t.lossyScale.x); var fin = hasta == HumanBodyBones.LastBone ? null : an.GetBoneTransform(hasta); var d = fin != null ? t.InverseTransformPoint(fin.position) : Vector3.up * 0.16f / e; int eje = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (Mathf.Abs(d.x) > Mathf.Abs(d.z) ? 0 : 2) : (Mathf.Abs(d.y) > Mathf.Abs(d.z) ? 1 : 2);
            var c = t.gameObject.AddComponent<CapsuleCollider>(); c.direction = eje; c.radius = radio / e; c.height = Mathf.Max(d.magnitude, radio * 2 / e); c.center = d * 0.5f; var r = t.gameObject.AddComponent<Rigidbody>(); r.mass = masa; r.drag = 0.25f; r.angularDrag = 1.2f; r.maxDepenetrationVelocity = 1.5f; r.solverIterations = 14; r.interpolation = RigidbodyInterpolation.Interpolate; var h = new Pieza { T = t, R = r, C = c };
            if (padre != null) { var j = t.gameObject.AddComponent<CharacterJoint>(); j.connectedBody = padre.R; j.enableProjection = true; j.enablePreprocessing = false; h.J = j; Tope("lowTwistLimit", j, -giro * 0.6f); Tope("highTwistLimit", j, giro * 0.6f); Tope("swing1Limit", j, giro); Tope("swing2Limit", j, giro * 0.8f); }
            piezas.Add(h); return h;
        }
        static void Desplomar(Actor a, Vector3 empuje)
        {
            Recomponer(); caido = a; a.Colocado = false; var an = a.A; antesCaida.Clear(); foreach (var t in an.GetBoneTransform(HumanBodyBones.Hips).GetComponentsInChildren<Transform>(true)) antesCaida.Add((t, t.localPosition, t.localRotation)); an.enabled = false;
            foreach (var c in a.G.GetComponentsInChildren<Collider>(false)) if (c.enabled) { c.enabled = false; chocaban.Add(c); } foreach (var r in a.G.GetComponentsInChildren<Rigidbody>(true)) { cuerpos.Add((r, r.isKinematic)); r.isKinematic = true; }
            var cad = Trozo(an, HumanBodyBones.Hips, HumanBodyBones.Spine, 0.11f, 11, null, 0); var pec = Trozo(an, HumanBodyBones.Chest, HumanBodyBones.Neck, 0.105f, 11, cad, 32); var cab = Trozo(an, HumanBodyBones.Head, HumanBodyBones.LastBone, 0.085f, 4, pec, 42);
            foreach (var l in new[] { "Left", "Right" }) { var b = Trozo(an, Hueso(l + "UpperArm"), Hueso(l + "LowerArm"), 0.04f, 2, pec, 75); Trozo(an, Hueso(l + "LowerArm"), Hueso(l + "Hand"), 0.035f, 1.5f, b, 48); var m = Trozo(an, Hueso(l + "UpperLeg"), Hueso(l + "LowerLeg"), 0.065f, 6, cad, 55); Trozo(an, Hueso(l + "LowerLeg"), Hueso(l + "Foot"), 0.05f, 4, m, 40); }
            for (int i = 0; i < piezas.Count; i++) for (int k = i + 1; k < piezas.Count; k++) Physics.IgnoreCollision(piezas[i].C, piezas[k].C); var cc = pc != null ? pc.GetComponent<CharacterController>() : null; if (cc != null) foreach (var h in piezas) Physics.IgnoreCollision(h.C, cc);
            var e = a.G.transform.rotation * empuje; pec?.R.AddForce(e * 11, ForceMode.Impulse); cab?.R.AddForce(e * 3, ForceMode.Impulse); cad?.R.AddForce(e * 4, ForceMode.Impulse);
        }
        static void Recomponer()
        {
            if (caido == null) return; foreach (var h in piezas) { if (h.J != null) Object.DestroyImmediate(h.J); if (h.R != null) Object.DestroyImmediate(h.R); if (h.C != null) Object.DestroyImmediate(h.C); } piezas.Clear(); foreach (var c in chocaban) if (c != null) c.enabled = true; chocaban.Clear(); foreach (var (r, k) in cuerpos) if (r != null) r.isKinematic = k; cuerpos.Clear();
            foreach (var (t, p, q) in antesCaida) if (t != null) { t.localPosition = p; t.localRotation = q; } antesCaida.Clear(); if (caido.A != null) caido.A.enabled = true; if (caido.G != null) caido.Colocado = true; caido = null;
        }
    }
}
