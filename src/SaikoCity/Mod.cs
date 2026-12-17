// Saiko no sutoka - Night City: casas y calles alrededor del colegio, edificios altos al fondo, cielo estrellado y luna llena.
// La cámara del juego corta a 30 m: se alarga solo para la capa de la ciudad; todo lo demás se sigue cortando a 30 m.
using System;
using System.IO;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SaikoCity.Mod), "Saiko Night City", "1.0.0", "Angel")]
[assembly: MelonGame("Habupain", "Saiko no sutoka")]

namespace SaikoCity
{
    public class Mod : MelonMod
    {
        MelonPreferences_Entry<bool> activada; MelonPreferences_Entry<int> distancia; Il2Cpp.PlayerController jugador; float proxima, vidriosEn;
        const int Capa = 1, CapaChica = 3; const float Lejos = 2600f; static readonly Vector3 Centro = new(12, 0, 25), HaciaLuna = new Vector3(0.7747f, 0.4067f, -0.4842f);
        readonly List<GameObject> simples = new(); GameObject ciudad; Camera cam; Material cieloJuego; float lejosJuego; bool puesta, separadas; int nivel = -1; float nieblaDesde, nieblaHasta; readonly List<(GameObject g, int hasta)> partes = new(); readonly List<MeshRenderer> escondidos = new(); readonly List<(MeshRenderer r, Material m)> vidrios = new();

        public override void OnInitializeMelon()
        {
            activada = MelonPreferences.CreateCategory("SaikoCity").CreateEntry("Activada", true, "Ciudad y luna llena");
            distancia = MelonPreferences.GetCategory("SaikoCity").CreateEntry("DistanciaDibujado", 0, "Distancia de dibujado: 0 alta (toda la ciudad), 1 media (casas), 2 baja (colegio y lo más cercano)");
            SaikoComun.Registro.Lista("Night City", "Distancia de dibujado", () => new[] { "ALTA", "MEDIA", "BAJA" }, () => Mathf.Clamp(distancia.Value, 0, 2), v => distancia.Value = v); SaikoComun.Registro.Opciones[^1].Grafica = true;
            SaikoComun.Registro.SiNo("Night City", "Ciudad y luna llena", activada);
        }
        public override void OnSceneWasLoaded(int i, string n) { FinalOriginal.Olvidar(); jugador = null; ciudad = null; cam = null; puesta = separadas = false; nivel = -1; partes.Clear(); simples.Clear(); cieloJuego = null; escondidos.Clear(); vidrios.Clear(); vidriosEn = -1; }
        public override void OnUpdate()
        {
            FinalOriginal.Actualizar(activada.Value);
            if (jugador == null && Time.time >= proxima) { proxima = Time.time + 1f; jugador = UnityEngine.Object.FindObjectOfType<Il2Cpp.PlayerController>(); if (jugador != null) vidriosEn = Time.time + 2f; }
            if (jugador == null || !jugador.gameObject.activeInHierarchy) return;
            try { if (activada.Value) Poner(); else if (puesta) Quitar(); } catch (Exception e) { LoggerInstance.Error("Ciudad: " + e); activada.Value = false; }
        }
        void Poner()
        {
            if (ciudad == null) Construir();
            var c = Camera.main; if (c == null) return;
            if (cam != c || !puesta)
            {
                cam = c; puesta = true; if (nivel < 0) { nieblaDesde = RenderSettings.fogStartDistance; nieblaHasta = RenderSettings.fogEndDistance; } nivel = -1; lejosJuego = c.farClipPlane < 200f ? c.farClipPlane : 30f; c.cullingMask |= 1 << Capa;
                if (RenderSettings.skybox != null) { cieloJuego = RenderSettings.skybox; RenderSettings.skybox = null; } ciudad.SetActive(true);
                // bloques grises del juego al otro lado de la calle: en su lugar van las casas
                if (escondidos.Count == 0) foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>()) if (r.name.StartsWith("building01_7") && r.enabled) escondidos.Add(r);
                foreach (var r in escondidos) if (r != null) r.enabled = false;
                LoggerInstance.Msg($"Ciudad puesta: corte del juego {lejosJuego} m, {escondidos.Count} bloques reemplazados");
            }
            if (c.farClipPlane != Lejos) c.farClipPlane = Lejos;
            if (!separadas) { separadas = true; Separar(); }
            if (nivel != distancia.Value)
            {
                nivel = Mathf.Clamp(distancia.Value, 0, 2); distancia.Value = nivel;
                // el colegio mide 80 m de punta a punta: nunca se corta antes de eso, o se verían huecos hacia la calle
                float corte = new[] { 170f, 120f, 90f }[nivel], fin = new[] { 150f, 110f, 80f }[nivel]; var d = new Il2CppStructArray<float>(32); for (int i = 0; i < 32; i++) d[i] = i == Capa ? 0f : i == CapaChica ? new[] { 45f, 32f, 20f }[nivel] : corte; c.layerCullDistances = d;
                RenderSettings.fogStartDistance = nieblaDesde; RenderSettings.fogEndDistance = fin; foreach (var (g, hasta) in partes) if (g != null) g.SetActive(nivel <= hasta);
                LoggerInstance.Msg($"Distancia de dibujado {nivel}: colegio {corte} m, niebla {nieblaDesde}-{fin} (original {nieblaDesde}-{nieblaHasta})");
            }
            if (vidriosEn > 0 && Time.time > vidriosEn) { vidriosEn = -1; AclararVidrios(); }
        }
        // adornos chicos sin colisión (libros, manillas, papeles...): van a una capa propia que se deja de dibujar antes; de lejos ni se notan
        void Separar()
        {
            int n = 0, total = 0; foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>())
            {
                total++; var g = r.gameObject; if (g.layer != 0 || r.bounds.size.magnitude > 1.3f || r.name.StartsWith("SaikoMods") || g.GetComponent<Collider>() != null) continue;
                if (r.GetComponentInParent<Rigidbody>() != null || r.GetComponentInParent<Il2Cpp.PlayerController>() != null || r.GetComponentInParent<Il2Cpp.YandereController>() != null || r.GetComponentInParent<Il2Cpp.InventoryItem>() != null) continue;
                if (r.transform.root.name.StartsWith("SaikoMods")) continue; g.layer = CapaChica; n++;
            }
            foreach (var c in Resources.FindObjectsOfTypeAll<Camera>()) if ((c.cullingMask & 1) != 0) c.cullingMask |= 1 << CapaChica;
            LoggerInstance.Msg($"Ciudad: {n} adornos chicos de {total} objetos con distancia propia");
        }
        // los vidrios que dan afuera son casi opacos por dentro: se aclaran para ver la ciudad
        void AclararVidrios()
        {
            var claros = new Dictionary<string, Material>();
            foreach (var r in Resources.FindObjectsOfTypeAll<MeshRenderer>())
            {
                if (!r.gameObject.scene.IsValid()) continue; var m = r.sharedMaterial; if (m == null) continue; bool noche = m.name.StartsWith("SHW_Glass_01Night"); if (!noche && !(m.name.StartsWith("Robot_Color") && (r.name.StartsWith("glass") || r.name.StartsWith("Window")))) continue;
                string k = noche ? "noche" : "comun"; claros.TryGetValue(k, out var claro);
                if (claro == null) claro = new Material(m) { name = "SaikoMods_vidrio_afuera", color = new Color(0.30f, 0.42f, 0.75f, noche ? 0.05f : 0.06f), hideFlags = HideFlags.HideAndDontSave }; claros[k] = claro; vidrios.Add((r, m)); r.sharedMaterial = claro;
            }
            LoggerInstance.Msg($"Ciudad: {vidrios.Count} vidrios que dan afuera aclarados");
        }
        void Quitar()
        {
            RenderSettings.fogEndDistance = nieblaHasta; puesta = false; if (ciudad != null) ciudad.SetActive(false); if (cieloJuego != null) RenderSettings.skybox = cieloJuego;
            foreach (var r in escondidos) if (r != null) r.enabled = true; foreach (var (r, m) in vidrios) if (r != null) r.sharedMaterial = m; vidrios.Clear(); vidriosEn = Time.time + 0.1f;
            if (cam != null) { cam.farClipPlane = lejosJuego; cam.layerCullDistances = new Il2CppStructArray<float>(32); } cam = null;
        }

        static Material Liso(int cola, bool profundidad)
        {
            var m = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave, renderQueue = cola };   // sin niebla y con color por vértice
            m.SetInt("_SrcBlend", 1); m.SetInt("_DstBlend", 0); m.SetInt("_Cull", 2); m.SetInt("_ZWrite", profundidad ? 1 : 0); m.SetInt("_ZTest", 4); m.color = Color.white; return m;
        }
        void Construir()
        {
            ciudad = new GameObject("SaikoMods_Ciudad"); var mc = Liso(2400, true); var ms = Liso(1000, false); int tri = 0;
            using (var r = new BinaryReader(File.OpenRead(SaikoComun.Recursos.Ruta("SaikoCity", "ciudad.smc1"))))
            {
                if (new string(r.ReadChars(4)) != "SMC1") throw new Exception("archivo de ciudad desconocido"); int n = r.ReadInt32();
                for (int p = 0; p < n; p++)
                {
                    string nombre = System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); int nv = r.ReadInt32(); var v = new Il2CppStructArray<Vector3>(nv); var c = new Il2CppStructArray<Color32>(nv);
                    for (int i = 0; i < nv; i++) { v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); c[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte()); }
                    int ni = r.ReadInt32(); var t = new Il2CppStructArray<int>(ni); for (int i = 0; i < ni; i++) t[i] = r.ReadUInt16(); tri += ni / 3;
                    var m = new Mesh { hideFlags = HideFlags.HideAndDontSave }; m.vertices = v; m.colors32 = c; m.SetTriangles(t, 0); m.RecalculateBounds(); var parte = Parte(nombre, m, nombre == "cielo" ? ms : mc); if (nombre == "arboles") simples.Add(parte); else partes.Add((parte, nombre == "torres" ? 0 : nombre == "casas" ? 1 : 2));
                }
            }
            Muro(); Arboles();
            Disco("halo", "halo.png", 590f, 1001, new Color(1, 1, 1, 0.55f)); Disco("luna", "luna.png", 240f, 1002, new Color(0.86f, 0.87f, 0.92f, 1));
            LoggerInstance.Msg($"Ciudad: {tri} triángulos");
        }
        // Árboles del barrio: el mismo árbol 3D del patio (Tree01). Su malla viene unida a otras y sin acceso de lectura, así que se lee
        // del archivo del propio juego; no se distribuye nada ajeno. Si esa versión del juego cambió, quedan los árboles simples.
        void Arboles()
        {
            try
            {
                MeshRenderer modelo = null; foreach (var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>()) if (r.name.StartsWith("Tree01") && r.sharedMaterials.Length == 2) { modelo = r; break; }
                if (modelo == null) throw new Exception("no está el árbol del patio"); string d = Application.dataPath;
                if (new FileInfo(Path.Combine(d, "level1")).Length != 20338096 || new FileInfo(Path.Combine(d, "level1.resS")).Length != 18744636) throw new Exception("otra versión del juego");
                const int Nv = 700, Paso = 44, Corteza = 672, Hojas = 780, Base = 11281; var b = Trozo(Path.Combine(d, "level1.resS"), 2548760 + Base * Paso, Nv * Paso); var x = Trozo(Path.Combine(d, "level1"), 2711184 + 44688, (Corteza + Hojas) * 2);
                var v = new Vector3[Nv]; var n = new Vector3[Nv]; var t = new Vector4[Nv]; var c = new Color32[Nv]; var u = new Vector2[Nv]; var u2 = new Vector2[Nv]; var ix = new int[Corteza + Hojas]; var raiz = new Vector3(15.01f, -0.87f, -9.83069f);
                float H(int o) => Mathf.HalfToFloat(BitConverter.ToUInt16(b, o));
                for (int i = 0; i < Nv; i++)
                {
                    int o = i * Paso; v[i] = new Vector3(BitConverter.ToSingle(b, o), BitConverter.ToSingle(b, o + 4), BitConverter.ToSingle(b, o + 8)) - raiz; n[i] = new Vector3(H(o + 12), H(o + 14), H(o + 16)); t[i] = new Vector4(H(o + 20), H(o + 22), H(o + 24), H(o + 26)); c[i] = new Color32(b[o + 28], b[o + 29], b[o + 30], b[o + 31]); u[i] = new Vector2(H(o + 32), H(o + 34)); u2[i] = new Vector2(BitConverter.ToSingle(b, o + 36), BitConverter.ToSingle(b, o + 40));
                    if (Mathf.Abs(v[i].x) > 3 || Mathf.Abs(v[i].z) > 3 || v[i].y < -0.5f || v[i].y > 9) throw new Exception("el árbol no está donde se esperaba");
                }
                for (int i = 0; i < ix.Length; i++) { ix[i] = BitConverter.ToUInt16(x, i * 2) - Base; if (ix[i] < 0 || ix[i] >= Nv) throw new Exception("triángulos fuera de rango"); }
                var sitios = new List<float[]>(); foreach (var l in File.ReadAllLines(SaikoComun.Recursos.Ruta("SaikoCity", "arboles.txt"))) { var q = l.Split(' '); if (q.Length == 4) sitios.Add(Array.ConvertAll(q, w => float.Parse(w, System.Globalization.CultureInfo.InvariantCulture))); }
                var grupos = new Dictionary<int, List<float[]>>(); foreach (var s in sitios) { int k = (int)((Mathf.Atan2(s[1] - Centro.z, s[0] - Centro.x) + Mathf.PI) / (2 * Mathf.PI) * 8) % 8; if (!grupos.TryGetValue(k, out var g)) grupos[k] = g = new(); g.Add(s); }
                foreach (var g in grupos.Values)   // una malla por cada octavo del barrio
                {
                    int m = g.Count; var V = new Il2CppStructArray<Vector3>(m * Nv); var N = new Il2CppStructArray<Vector3>(m * Nv); var T = new Il2CppStructArray<Vector4>(m * Nv); var C = new Il2CppStructArray<Color32>(m * Nv); var U = new Il2CppStructArray<Vector2>(m * Nv); var U2 = new Il2CppStructArray<Vector2>(m * Nv); var A = new Il2CppStructArray<int>(m * Corteza); var B = new Il2CppStructArray<int>(m * Hojas);
                    for (int a = 0; a < m; a++)
                    {
                        var giro = Quaternion.Euler(0, g[a][3] * Mathf.Rad2Deg, 0); float esc = g[a][2] * 0.86f; var p = new Vector3(g[a][0], -0.98f, g[a][1]); int o = a * Nv;
                        for (int i = 0; i < Nv; i++) { V[o + i] = p + giro * v[i] * esc; N[o + i] = giro * n[i]; var w = giro * (Vector3)t[i]; T[o + i] = new Vector4(w.x, w.y, w.z, t[i].w); C[o + i] = c[i]; U[o + i] = u[i]; U2[o + i] = u2[i]; }
                        for (int i = 0; i < Corteza; i++) A[a * Corteza + i] = ix[i] + o; for (int i = 0; i < Hojas; i++) B[a * Hojas + i] = ix[Corteza + i] + o;
                    }
                    var malla = new Mesh { hideFlags = HideFlags.HideAndDontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; malla.vertices = V; malla.normals = N; malla.tangents = T; malla.colors32 = C; malla.uv = U; malla.uv2 = U2; malla.subMeshCount = 2; malla.SetTriangles(A, 0); malla.SetTriangles(B, 1); malla.RecalculateBounds();
                    var parte = Parte("arboles3d", malla, null); parte.GetComponent<MeshRenderer>().sharedMaterials = modelo.sharedMaterials; partes.Add((parte, 2));
                }
                foreach (var s in simples) s.SetActive(false); LoggerInstance.Msg($"Ciudad: {sitios.Count} árboles 3D del juego en {grupos.Count} grupos");
            }
            catch (Exception e) { LoggerInstance.Warning("Ciudad: quedan los árboles simples (" + e.Message + ")"); foreach (var s in simples) partes.Add((s, 2)); }
        }
        static byte[] Trozo(string archivo, long desde, int largo) { using var f = new FileStream(archivo, FileMode.Open, FileAccess.Read, FileShare.ReadWrite); f.Seek(desde, SeekOrigin.Begin); var b = new byte[largo]; int n = 0; while (n < largo) { int k = f.Read(b, n, largo - n); if (k <= 0) throw new Exception("archivo corto"); n += k; } return b; }
        // muro de 4 m como el de un colegio (zócalo y pilares de piedra, estuco claro) alrededor de todo el colegio, con la abertura del portón; tapa la calle vista desde las ventanas
        void Muro()
        {
Material Piedra(string f) { var m = new Material(Shader.Find("Legacy Shaders/Diffuse")) { hideFlags = HideFlags.HideAndDontSave }; m.mainTexture = SaikoComun.Recursos.Imagen("SaikoCity", f); m.mainTexture.wrapMode = TextureWrapMode.Repeat; m.mainTexture.filterMode = FilterMode.Trilinear; m.mainTexture.anisoLevel = 8; return m; }
            var pano = Piedra("muro.jpg"); var pilar = Piedra("piedra.jpg");
            const float x0 = -35f, x1 = 63.2f, z0 = -27.9f, z1 = 66f, y = -0.95f, alto = 4f;
            foreach (var (a, b) in new[] { (new Vector2(x0, z0), new Vector2(9.6f, z0)), (new Vector2(20.4f, z0), new Vector2(x1, z0)), (new Vector2(x1, z0), new Vector2(x1, z1)), (new Vector2(x1, z1), new Vector2(x0, z1)), (new Vector2(x0, z1), new Vector2(x0, z0)) })
            {
                var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); var t2 = new List<int>(); var actual = t; float esc = 4f; var dir = (b - a).normalized; var lado = new Vector2(-dir.y, dir.x); float largo = (b - a).magnitude;
                void Cara(Vector3 p, Vector3 q, Vector3 r, Vector3 s, float u0, float u1, float v0, float v1) { int i = v.Count; v.Add(p); v.Add(q); v.Add(r); v.Add(s); var no = Vector3.Cross(q - p, s - p).normalized; for (int k = 0; k < 4; k++) n.Add(no); u.Add(new Vector2(u0, v0)); u.Add(new Vector2(u0, v1)); u.Add(new Vector2(u1, v1)); u.Add(new Vector2(u1, v0)); actual.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }
                void Bloque(float s0, float s1, float g, float h0, float h1)   // a lo largo del muro, grosor g
                {
                    Vector3 P(float s, float w, float h) { var q = a + dir * s + lado * w; return new Vector3(q.x, y + h, q.y); } float m = g / 2;
                    Cara(P(s1, m, h0), P(s1, m, h1), P(s0, m, h1), P(s0, m, h0), s1 / esc, s0 / esc, h0 / esc, h1 / esc); Cara(P(s0, -m, h0), P(s0, -m, h1), P(s1, -m, h1), P(s1, -m, h0), s0 / esc, s1 / esc, h0 / esc, h1 / esc);
                    Cara(P(s0, m, h1), P(s1, m, h1), P(s1, -m, h1), P(s0, -m, h1), s0 / esc, s1 / esc, 0.02f, 0.02f + g / esc); Cara(P(s0, m, h0), P(s0, m, h1), P(s0, -m, h1), P(s0, -m, h0), 0.05f, 0.05f + g / esc, h0 / esc, h1 / esc); Cara(P(s1, -m, h0), P(s1, -m, h1), P(s1, m, h1), P(s1, m, h0), 0.05f, 0.05f + g / esc, h0 / esc, h1 / esc);
                }
                int tramos = Mathf.Max(1, Mathf.RoundToInt(largo / 8f)); for (int i = 0; i < tramos; i++) Bloque(largo * i / tramos, largo * (i + 1) / tramos, 0.28f, 0, alto);
                actual = t2; esc = 2.6f; for (int i = 0; i <= tramos; i++) { float s0 = largo * i / tramos; Bloque(s0 - 0.34f, s0 + 0.34f, 0.68f, 0, alto + 0.12f); Bloque(s0 - 0.44f, s0 + 0.44f, 0.88f, alto + 0.12f, alto + 0.26f); Bloque(s0 - 0.3f, s0 + 0.3f, 0.6f, alto + 0.26f, alto + 0.36f); }   // pilares de piedra con capitel
                Bloque(0, largo, 0.42f, 0, 1.12f); Bloque(0, largo, 0.52f, alto - 0.02f, alto + 0.1f);   // zócalo y remate
                var mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave }; mesh.vertices = v.ToArray(); mesh.normals = n.ToArray(); mesh.uv = u.ToArray(); mesh.subMeshCount = 2; mesh.SetTriangles(new Il2CppStructArray<int>(t.ToArray()), 0); mesh.SetTriangles(new Il2CppStructArray<int>(t2.ToArray()), 1); mesh.RecalculateBounds();
                var g0 = new GameObject("muro"); g0.transform.SetParent(ciudad.transform, false); g0.AddComponent<MeshFilter>().sharedMesh = mesh; var r0 = g0.AddComponent<MeshRenderer>(); var dos = new Il2CppReferenceArray<Material>(2); dos[0] = pano; dos[1] = pilar; r0.sharedMaterials = dos; r0.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // sin sombra: no oscurece el patio
            }
        }
        GameObject Parte(string n, Mesh m, Material mat)
        {
            var g = new GameObject(n) { layer = Capa }; g.transform.SetParent(ciudad.transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera; return g;
        }
        void Disco(string n, string archivo, float tam, int cola, Color c)
        {
            var m = new Mesh { hideFlags = HideFlags.HideAndDontSave }; var v = new Il2CppStructArray<Vector3>(4); var u = new Il2CppStructArray<Vector2>(4); for (int i = 0; i < 4; i++) { float a = i == 1 || i == 2 ? 1 : 0, b = i >= 2 ? 1 : 0; v[i] = new Vector3(a - 0.5f, b - 0.5f, 0) * tam; u[i] = new Vector2(a, b); }
            var t = new Il2CppStructArray<int>(6); t[0] = 0; t[1] = 2; t[2] = 1; t[3] = 0; t[4] = 3; t[5] = 2; m.vertices = v; m.uv = u; var cs = new Il2CppStructArray<Color32>(4); for (int i = 0; i < 4; i++) cs[i] = new Color32(255, 255, 255, 255); m.colors32 = cs; m.SetTriangles(t, 0); m.RecalculateBounds();
            var mat = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave, renderQueue = cola, mainTexture = SaikoComun.Recursos.Imagen("SaikoCity", archivo), color = c };
            var g = Parte(n, m, mat); g.transform.position = Centro + HaciaLuna * 1500f; g.transform.rotation = Quaternion.LookRotation(HaciaLuna);
        }
    }
}
