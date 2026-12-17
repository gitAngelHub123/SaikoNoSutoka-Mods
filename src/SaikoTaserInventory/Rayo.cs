// Rayos eléctricos: cintas que miran a la cámara, con forma quebrada que cambia 25 veces por segundo, y brillo aditivo.
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace SaikoTaserInventory
{
    internal class Rayo
    {
        const int Tramos = 18; readonly GameObject go; readonly Mesh malla; readonly Vector3[] forma = new Vector3[Tramos + 1]; float proximo;
        readonly Il2CppStructArray<Vector3> v = new((Tramos + 1) * 4); static Material mat, nucleo;
        internal bool Vivo => go != null;

        static Material Mat(Color c)
        {
            var s = Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("Mobile/Particles/Additive") ?? Shader.Find("Sprites/Default");
            var m = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; m.mainTexture = SaikoComun.Recursos.Imagen("SaikoTaserInventory", "rayo.png");
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", c); else m.color = c; return m;
        }
        internal Rayo(string nombre)
        {
            if (mat == null) { mat = Mat(new Color(0.10f, 0.28f, 1f, 0.55f)); nucleo = Mat(new Color(1.3f, 1.7f, 2.4f, 0.8f)); }
            go = new GameObject("SaikoMods_" + nombre); malla = new Mesh { hideFlags = HideFlags.HideAndDontSave }; malla.MarkDynamic();
            int n = Tramos + 1; var uv = new Il2CppStructArray<Vector2>(n * 4); var halo = new Il2CppStructArray<int>(Tramos * 6); var centro = new Il2CppStructArray<int>(Tramos * 6);
            for (int i = 0; i < n; i++) for (int c = 0; c < 2; c++) { uv[c * n * 2 + i * 2] = new Vector2(i / (float)Tramos, 0); uv[c * n * 2 + i * 2 + 1] = new Vector2(i / (float)Tramos, 1); }
            for (int i = 0; i < Tramos; i++) for (int c = 0; c < 2; c++)
            { var t = c == 0 ? halo : centro; int a = c * n * 2 + i * 2, k = i * 6; t[k] = a; t[k + 1] = a + 1; t[k + 2] = a + 2; t[k + 3] = a + 2; t[k + 4] = a + 1; t[k + 5] = a + 3; }
            malla.vertices = v; malla.uv = uv; malla.subMeshCount = 2; malla.SetTriangles(halo, 0); malla.SetTriangles(centro, 1);
            go.AddComponent<MeshFilter>().sharedMesh = malla; var r = go.AddComponent<MeshRenderer>(); var ms = new Il2CppReferenceArray<Material>(2); ms[0] = mat; ms[1] = nucleo; r.sharedMaterials = ms;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; go.SetActive(false);
        }
        internal void Esconder() { if (go != null && go.activeSelf) go.SetActive(false); }
        internal void Mostrar(Vector3 a, Vector3 b, float ancho, float desorden)
        {
            if (go == null) return; if (!go.activeSelf) { go.SetActive(true); proximo = 0; }
            if (Time.unscaledTime >= proximo)
            {
                proximo = Time.unscaledTime + 0.04f; forma[0] = forma[Tramos] = Vector3.zero;
                for (int i = 1; i < Tramos; i++)
                {
                    float t = i / (float)Tramos, bolsa = Mathf.Sin(t * Mathf.PI);
                    forma[i] = forma[i - 1] * 0.55f + Random.insideUnitSphere * desorden * (0.35f + bolsa);
                    if (i > Tramos - 4) forma[i] *= (Tramos - i) / 4f;
                }
            }
            var cam = Camera.main; if (cam == null) return; var ojo = cam.transform.position; int n = Tramos + 1; var min = Vector3.Min(a, b); var max = Vector3.Max(a, b);
            for (int i = 0; i < n; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)Tramos) + forma[i]; var q = Vector3.Lerp(a, b, Mathf.Min(n - 1, i + 1) / (float)Tramos) + forma[Mathf.Min(Tramos, i + 1)];
                var dir = i < Tramos ? q - p : b - a; var lado = Vector3.Cross(dir, ojo - p).normalized * ancho;
                v[i * 2] = p - lado * 3.2f; v[i * 2 + 1] = p + lado * 3.2f; v[n * 2 + i * 2] = p - lado * 0.8f; v[n * 2 + i * 2 + 1] = p + lado * 0.8f;
            }
            malla.vertices = v; malla.bounds = new Bounds((min + max) / 2, max - min + Vector3.one * 2);
        }
    }

    // Descarga sobre Saiko: arcos entre huesos al azar, fuertes al principio y sueltos después
    internal static class Electricidad
    {
        static readonly Rayo[] cuerpo = new Rayo[5]; static Transform[] huesos; static float desde, hasta, cambio; static readonly int[] a = new int[5], b = new int[5]; static Light luz; static AudioSource zumbido;
        internal static void Empezar(Il2Cpp.YandereController y, float segundos)
        {
            Terminar(); desde = Time.time; hasta = Time.time + segundos; var l = new System.Collections.Generic.List<Transform>();
            foreach (var s in y.GetComponentsInChildren<SkinnedMeshRenderer>(false)) { if (s.bones == null) continue; foreach (var h in s.bones) if (h != null && !l.Contains(h)) l.Add(h); if (l.Count > 40) break; }
            if (l.Count < 2) { huesos = null; return; }
            huesos = l.ToArray(); for (int i = 0; i < 5; i++) if (cuerpo[i] == null || !cuerpo[i].Vivo) cuerpo[i] = new Rayo("descarga" + i);
            luz = new GameObject("SaikoMods_luz").AddComponent<Light>(); luz.type = LightType.Point; luz.range = 4f; luz.color = new Color(0.45f, 0.7f, 1f);
            zumbido = SaikoComun.Recursos.SonidoEn("SaikoTaserInventory", "arco.wav", luz.transform, 0.7f);
        }
        internal static void Actualizar()
        {
            if (huesos == null) return; if (Time.time > hasta || huesos[0] == null) { Terminar(); return; }
            float t = Time.time - desde; bool fuerte = t < 3.5f; int activos = fuerte ? 5 : (Mathf.PerlinNoise(t * 1.7f, 4) > 0.52f ? 2 : 0);
            if (Time.time > cambio) { cambio = Time.time + 0.09f; for (int i = 0; i < 5; i++) { a[i] = Random.Range(0, huesos.Length); b[i] = Random.Range(0, huesos.Length); for (int k = 0; k < 6; k++) { float d = Vector3.Distance(huesos[a[i]].position, huesos[b[i]].position); if (d > 0.12f && d < 0.6f) break; b[i] = Random.Range(0, huesos.Length); } } }
            for (int i = 0; i < 5; i++) if (i < activos) cuerpo[i].Mostrar(huesos[a[i]].position, huesos[b[i]].position, fuerte ? 0.008f : 0.005f, 0.05f); else cuerpo[i].Esconder();
            if (luz != null) { luz.transform.position = huesos[0].position + Vector3.up * 0.4f; luz.intensity = activos == 0 ? 0 : Random.Range(0.6f, fuerte ? 2.4f : 1f); }
            if (zumbido != null) zumbido.volume = activos == 0 ? 0f : fuerte ? 0.7f : 0.3f;
        }
        internal static void Terminar() { huesos = null; foreach (var r in cuerpo) r?.Esconder(); if (luz != null) Object.Destroy(luz.gameObject); luz = null; zumbido = null; }
    }
}
