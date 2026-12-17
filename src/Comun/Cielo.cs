// Cosas que pasan en el cielo (estrellas fugaces). La cámara del juego corta a 30 m: si Night City no está,
// se alarga solo para la capa del cielo y todo lo demás se sigue cortando igual que antes.
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace SaikoComun
{
    public static class Cielo
    {
        public const int Capa = 1; static Camera lista;
        public static bool Asegurar(Camera cam)
        {
            if (cam == null) return false; if ((cam.cullingMask & (1 << Capa)) == 0) cam.cullingMask |= 1 << Capa; if (cam.farClipPlane >= 2000) return true; if (lista == cam && cam.farClipPlane > 1000) return true;
            float antes = cam.farClipPlane; var d = new Il2CppStructArray<float>(32); for (int i = 0; i < 32; i++) d[i] = i == Capa ? 0 : antes; cam.layerCullDistances = d; cam.farClipPlane = 2600; lista = cam; return true;
        }
        public static Material Brillo(Texture2D t) => new(Shader.Find("Sprites/Default")) { mainTexture = t, hideFlags = HideFlags.HideAndDontSave, renderQueue = 2890 };   // después del cielo del juego (si no, lo tapa) y detrás de todo lo que tenga profundidad: techos, casas y torres
        public static MeshRenderer Plano(string n, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = n; g.layer = Capa; UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>()); var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return r;
        }
        // modelo .smd1 con colores propios por vértice, sin niebla ni luces del juego (la luz se calcula una vez)
        public static GameObject Modelo(string mod, string archivo, Vector3 luz, int capa = Capa)
        {
            luz = luz.normalized; using var r = new System.IO.BinaryReader(System.IO.File.OpenRead(Recursos.Ruta(mod, archivo))); r.ReadInt32(); string T() => System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); var g = new GameObject(archivo);
            var m = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 2400, color = Color.white }; m.SetInt("_SrcBlend", 1); m.SetInt("_DstBlend", 0); m.SetInt("_Cull", 2); m.SetInt("_ZWrite", 1);
            int partes = r.ReadInt32(); for (int p = 0; p < partes; p++)
            {
                var o = new GameObject(T()) { layer = capa }; o.transform.SetParent(g.transform, false); int nv = r.ReadInt32(); var v = new Il2CppStructArray<Vector3>(nv); var n = new Vector3[nv]; var c = new Il2CppStructArray<Color32>(nv); for (int i = 0; i < nv; i++) { v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); n[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }
                var t = new System.Collections.Generic.List<int>(); int ns = r.ReadInt32(); for (int s = 0; s < ns; s++) { T(); var b = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); r.ReadSingle(); r.ReadSingle(); float e = r.ReadSingle(); int ni = r.ReadInt32(); for (int i = 0; i < ni; i++) { int q = r.ReadUInt16(); t.Add(q); float l = 0.22f + 0.78f * Mathf.Max(0, Vector3.Dot(n[q], luz)); c[q] = new Color(Mathf.Clamp01(b.r * (l * 0.75f + e)), Mathf.Clamp01(b.g * (l * 0.75f + e)), Mathf.Clamp01(b.b * (l * 0.8f + e)), 1); } }
                var x = new Mesh { hideFlags = HideFlags.HideAndDontSave }; x.vertices = v; x.colors32 = c; x.SetTriangles(new Il2CppStructArray<int>(t.ToArray()), 0); x.RecalculateBounds(); o.AddComponent<MeshFilter>().sharedMesh = x; var rr = o.AddComponent<MeshRenderer>(); rr.sharedMaterial = m; rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rr.receiveShadows = false;
            }
            return g;
        }
        static Texture2D halo;
        public static Texture2D Halo()
        {
            if (halo != null) return halo; const int L = 64; halo = new Texture2D(L, L, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; var px = new Color32[L * L]; for (int y = 0; y < L; y++) for (int x = 0; x < L; x++) { float u = (x - 31.5f) / 32, v = (y - 31.5f) / 32; px[y * L + x] = new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - Mathf.Sqrt(u * u + v * v)), 2.4f)); } halo.SetPixels32(px); halo.Apply(); return halo;
        }
    }
}
