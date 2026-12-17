// Lágrimas de sangre que bajan por la cara y gotean, y el cuchillo que se suelta de la mano como en el video original (cae derecho y acostado, con el mango un poco más abajo, y queda quieto).
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SaikoComun
{
    public static partial class Cine
    {
        class Llanto { public Parte P; public float De, A, T0, Dur, Gotas, Debe, Ahora = -1; public int[] T; public float[] S; public List<int> Puntas = new(); }
        static readonly Dictionary<string, Llanto> llantos = new();
        static void PrepararLlanto(Actor a, Parte p, Il2CppStructArray<Vector2> uv)   // u del dibujo = avance de la lágrima: 0 en el ojo, 1 abajo
        {
            var l = new Llanto { P = p }; int n = p.Tri.Length / 3; var s = new float[n]; var ix = new int[n]; for (int i = 0; i < n; i++) { s[i] = Mathf.Max(uv[p.Tri[i * 3]].x, Mathf.Max(uv[p.Tri[i * 3 + 1]].x, uv[p.Tri[i * 3 + 2]].x)); ix[i] = i; } Array.Sort(ix, (x, y) => s[x].CompareTo(s[y])); l.T = new int[n * 3]; l.S = new float[n]; for (int i = 0; i < n; i++) { l.S[i] = s[ix[i]]; for (int q = 0; q < 3; q++) l.T[i * 3 + q] = p.Tri[ix[i] * 3 + q]; } for (int i = 0; i < p.N; i++) if (uv[i].x > 0.94f) l.Puntas.Add(i); p.Tri = null; llantos[a.Nombre] = l;
        }
        static void Llorar(float dt)
        {
            foreach (var (n, l) in llantos)
            {
                if (!actores.TryGetValue(n, out var a) || a.Propio == null || a.G == null) continue; float f = Mathf.Lerp(l.De, l.A, l.Dur <= 0 ? 1 : Mathf.Clamp01((Reloj - l.T0) / l.Dur)); if (deshechos.TryGetValue(n, out var d) && d.Ahora > 0.22f) f = 0;
                if (Mathf.Abs(f - l.Ahora) > 0.002f) { l.Ahora = f; int k = 0; while (k < l.S.Length && l.S[k] <= f) k++; var t = new Il2CppStructArray<int>(k * 3); if (k > 0) System.Runtime.InteropServices.Marshal.Copy(l.T, 0, t.Pointer + 4 * IntPtr.Size, k * 3); l.P.Malla.SetTriangles(t, 0, false); }
                if (l.Gotas <= 0 || f < 0.9f || dt <= 0 || l.Puntas.Count == 0) continue; l.Debe += dt * l.Gotas; while (l.Debe >= 1) { l.Debe--; int v = l.Puntas[UnityEngine.Random.Range(0, l.Puntas.Count)] * 3; particulas.Add(new Pavesa { P = a.Propio.Raiz.TransformPoint(new Vector3(l.P.P1[v], l.P.P1[v + 1], l.P.P1[v + 2])), V = Vector3.down * 0.15f, Nace = Reloj, Vida = 1.3f, Tam = UnityEngine.Random.Range(0.006f, 0.011f), C = new Color(0.46f, 0.0f, 0.02f, 1), Celda = 4, Cae = true }); }
            }
        }

        // ---------- cuchillo ----------
        static GameObject cuchilloSuelto; static Vector3 cuP, cuEje; static Quaternion cuR; static float cuT0, cuPiso, cuGrueso, manoAbre, manoAbreMeta; static Vector3 cuCentro;
        static void SoltarCuchillo()
        {
            if (ella?.knifes == null || ella.knifes.Length == 0 || ella.knifes[0] == null) return; var k = ella.knifes[0]; if (!k.activeInHierarchy) return; if (cuchilloSuelto != null) Object.Destroy(cuchilloSuelto);
            MeshFilter mf = null; foreach (var m in k.GetComponentsInChildren<MeshFilter>(false)) if (m.sharedMesh != null && (mf == null || m.sharedMesh.bounds.size.magnitude > mf.sharedMesh.bounds.size.magnitude)) mf = m; if (mf == null) { k.SetActive(false); return; }
            var o = mf.transform; cuchilloSuelto = new GameObject("SaikoMods_cuchillo") { layer = mf.gameObject.layer }; cuchilloSuelto.transform.position = o.position; cuchilloSuelto.transform.rotation = o.rotation; cuchilloSuelto.transform.localScale = o.lossyScale; cuchilloSuelto.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh; cuchilloSuelto.AddComponent<MeshRenderer>().sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials; creados.Add(cuchilloSuelto); k.SetActive(false);
            var b = mf.sharedMesh.bounds; var e = Vector3.Scale(b.size, o.lossyScale); e = new Vector3(Mathf.Abs(e.x), Mathf.Abs(e.y), Mathf.Abs(e.z)); int largo = e.x > e.y && e.x > e.z ? 0 : e.y > e.z ? 1 : 2, fino = e.x < e.y && e.x < e.z ? 0 : e.y < e.z ? 1 : 2; Vector3 Eje(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward; cuCentro = b.center; cuGrueso = e[fino] * 0.5f; cuP = o.TransformPoint(b.center); cuR = o.rotation; cuT0 = Reloj;
            var la = cuR * Eje(largo); var mano = ella.anim.GetBoneTransform(HumanBodyBones.RightHand).position; if (Vector3.Dot(la, mano - cuP) < 0) la = -la; cuEje = la;   // apunta hacia el mango
            finoLocal = Eje(fino); cuPiso = float.MinValue; foreach (var h in Physics.RaycastAll(cuP + Vector3.up * 0.1f, Vector3.down, 4f)) if (h.normal.y > 0.7f && h.point.y > cuPiso && !h.collider.isTrigger && h.collider.GetComponentInParent<Animator>() == null) cuPiso = h.point.y; if (cuPiso == float.MinValue) cuPiso = escena.y; MelonLogger.Msg($"Cine: cuchillo suelto a {cuP.y - cuPiso:F2} m del suelo, mide {e[largo]:F2} m");
        }
        static Vector3 finoLocal;
        static void CaerCuchillo(float dt)
        {
            manoAbre = Mathf.MoveTowards(manoAbre, manoAbreMeta, dt * 9); if (manoAbre > 0 && ella?.anim != null && actores.TryGetValue("ella", out var a))
            { Transform B(HumanBodyBones x) => ella.anim.GetBoneTransform(x); var H = B(HumanBodyBones.RightHand); var m = B(HumanBodyBones.RightMiddleProximal); var i = B(HumanBodyBones.RightIndexProximal); var l = B(HumanBodyBones.RightLittleProximal); if (H != null && m != null && i != null && l != null) { var dd = (m.position - H.position).normalized; var pa = Vector3.Cross(i.position - H.position, l.position - H.position).normalized; AbrirDedos(a, false, (dd + pa * 0.28f).normalized, pa, 0.72f * manoAbre); } }
            if (cuchilloSuelto == null) return; float t = Reloj - cuT0, alto = cuP.y - cuPiso - cuGrueso, caida = Mathf.Min(alto, 0.5f * 9.8f * t * t), k = alto <= 0 ? 1 : caida / alto; var hor = Vector3.ProjectOnPlane(cuEje, Vector3.up); hor = hor.sqrMagnitude < 0.01f ? Vector3.ProjectOnPlane(ella.transform.forward, Vector3.up).normalized : hor.normalized;
            float incl = k < 1 ? Mathf.Lerp(Mathf.Asin(Mathf.Clamp(cuEje.y, -1, 1)) * Mathf.Rad2Deg, -15f, Mathf.SmoothStep(0, 1, k * 1.6f)) : Mathf.Lerp(-15f, 0, Mathf.Clamp01((t - Mathf.Sqrt(2 * Mathf.Max(0, alto) / 9.8f)) / 0.06f)); var eje = Quaternion.AngleAxis(-incl, Vector3.Cross(Vector3.up, hor)) * hor; if (Mathf.Sign(eje.y) != Mathf.Sign(incl) && Mathf.Abs(incl) > 0.5f) eje = Quaternion.AngleAxis(incl, Vector3.Cross(Vector3.up, hor)) * hor;
            var r = Quaternion.FromToRotation(cuEje, eje) * cuR; var fi = r * finoLocal; var arriba = Vector3.ProjectOnPlane(Vector3.up, eje).normalized; if (Vector3.Dot(fi, arriba) < 0) arriba = -arriba; float acuesta = Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - 0.72f) / 0.28f)); r = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(fi, arriba), acuesta) * r;
            cuchilloSuelto.transform.rotation = r; var c = new Vector3(cuP.x, cuP.y - caida, cuP.z); cuchilloSuelto.transform.position = c - r * Vector3.Scale(cuCentro, cuchilloSuelto.transform.localScale);
        }
        static void QuitarBruja() { llantos.Clear(); cuchilloSuelto = null; manoAbre = manoAbreMeta = 0; }
        static bool OrdenBruja(string[] p)
        {
            float O(int i, float d) => p.Length > i ? N(p[i]) : d;
            switch (p[0])
            {
                case "llora": { if (!llantos.TryGetValue(p[1], out var l)) { MelonLogger.Warning("Cine: " + p[1] + " no tiene lágrimas"); return true; } l.De = Mathf.Max(0, l.Ahora); l.A = N(p[2]); l.T0 = Reloj; l.Dur = O(3, 0); l.Gotas = O(4, 0); return true; }   // llora personaje hasta(0-1) segundos [gotas por segundo]
                case "suelta_cuchillo": manoAbreMeta = 1; SoltarCuchillo(); return true;
                case "mano_floja": manoAbreMeta = N(p[1]); return true;
            }
            return false;
        }
    }
}
