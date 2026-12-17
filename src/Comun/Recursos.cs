// Recursos en disco de los mods: imágenes PNG, sonidos WAV y modelos SMD1 (arte/modelos.py), de Mods/<Mod>/recursos.
// El juego suelta lo que solo está referido desde el mod ("garbage collected"): todo queda colgado de un objeto
// permanente de la escena (AudioSource, MeshFilter, RawImage), que es lo que lo mantiene vivo.
using System;
using System.Collections.Generic;
using System.IO;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;

namespace SaikoComun
{
    public static class Recursos
    {
        static GameObject raiz; static readonly Dictionary<string, GameObject> moldes = new(); static readonly Dictionary<string, AudioSource> fuentes = new();
        public static string Ruta(string mod, string archivo) => Path.Combine(MelonLoader.Utils.MelonEnvironment.ModsDirectory, mod, "recursos", archivo);
        static Transform Raiz()
        {
            if (raiz == null) { raiz = new GameObject("SaikoMods_Recursos"); UnityEngine.Object.DontDestroyOnLoad(raiz); }
            return raiz.transform;
        }

        public static Texture2D Imagen(string mod, string archivo, bool pixelado = false)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(t, File.ReadAllBytes(Ruta(mod, archivo)))) throw new Exception("imagen ilegible: " + archivo);
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = pixelado ? FilterMode.Point : FilterMode.Bilinear; t.hideFlags = HideFlags.HideAndDontSave; return t;
        }

        // ---------- modelos ----------
        static readonly Dictionary<string, Material> materiales = new();
        static Material Mat(string n, Color c, float metal, float suave, float emision)
        {
            if (materiales.TryGetValue(n, out var m) && m != null) return m;
            m = new Material(Shader.Find("Standard")) { name = "SaikoMods_" + n, hideFlags = HideFlags.HideAndDontSave };
            m.color = c; m.SetFloat("_Metallic", metal); m.SetFloat("_Glossiness", suave);
            if (emision > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emision); }
            return materiales[n] = m;
        }
        // copia nueva del modelo; cada parte es un hijo con su nombre ("cuerpo", "gatillo"...)
        public static GameObject Modelo(string mod, string archivo)
        {
            string k = mod + "/" + archivo;
            if (!moldes.TryGetValue(k, out var molde) || molde == null) { molde = Leer(Ruta(mod, archivo)); molde.transform.SetParent(Raiz(), false); molde.SetActive(false); moldes[k] = molde; }
            var g = UnityEngine.Object.Instantiate(molde); g.SetActive(true); return g;
        }
        static GameObject Leer(string ruta)
        {
            using var r = new BinaryReader(File.OpenRead(ruta));
            if (new string(r.ReadChars(4)) != "SMD1") throw new Exception("modelo desconocido");
            string Texto() => System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
            var g = new GameObject(Path.GetFileNameWithoutExtension(ruta)); int partes = r.ReadInt32();
            for (int p = 0; p < partes; p++)
            {
                var o = new GameObject(Texto()); o.transform.SetParent(g.transform, false);
                int nv = r.ReadInt32(); var v = new Il2CppStructArray<Vector3>(nv); var n = new Il2CppStructArray<Vector3>(nv);
                for (int i = 0; i < nv; i++) { v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); n[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }
                var m = new Mesh { hideFlags = HideFlags.HideAndDontSave }; m.vertices = v; m.normals = n;
                int ns = r.ReadInt32(); m.subMeshCount = ns; var ms = new Il2CppReferenceArray<Material>(ns);
                for (int s = 0; s < ns; s++)
                {
                    string nm = Texto(); var c = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); float metal = r.ReadSingle(), suave = r.ReadSingle(), em = r.ReadSingle();
                    int ni = r.ReadInt32(); var ix = new Il2CppStructArray<int>(ni); for (int i = 0; i < ni; i++) ix[i] = r.ReadUInt16();
                    m.SetTriangles(ix, s); ms[s] = Mat(nm, c, metal, suave, em);
                }
                m.RecalculateBounds();
                o.AddComponent<MeshFilter>().sharedMesh = m; o.AddComponent<MeshRenderer>().sharedMaterials = ms;
            }
            return g;
        }

        // ---------- sonidos (WAV mono de 16 bits) ----------
        static AudioSource Fuente(string mod, string archivo)
        {
            string k = mod + "/" + archivo;
            if (fuentes.TryGetValue(k, out var f) && f != null) return f;
            var b = File.ReadAllBytes(Ruta(mod, archivo)); int tasa = BitConverter.ToInt32(b, 24), n = (b.Length - 44) / 2;
            var x = new Il2CppStructArray<float>(n); for (int i = 0; i < n; i++) x[i] = BitConverter.ToInt16(b, 44 + i * 2) / 32768f;
            var clip = AudioClip.Create(k, n, 1, tasa, false); clip.SetData(x, 0); clip.hideFlags = HideFlags.HideAndDontSave;
            var o = new GameObject("sonido_" + archivo); o.transform.SetParent(Raiz(), false);
            f = o.AddComponent<AudioSource>(); f.playOnAwake = false; f.clip = clip; f.spatialBlend = 0; return fuentes[k] = f;
        }
        public static void Sonar(string mod, string archivo, float volumen = 1f)
        {
            try { var f = Fuente(mod, archivo); f.volume = volumen; f.Stop(); f.Play(); }
            catch (Exception e) { if (avisados.Add(archivo)) MelonLogger.Warning($"Sonido {archivo}: {e.Message}"); }
        }
        public static void Callar(string mod, string archivo) { if (fuentes.TryGetValue(mod + "/" + archivo, out var f) && f != null) f.Stop(); }
        // sonido que nace de un punto del mundo y se repite (por ejemplo, la electricidad sobre Saiko)
        public static AudioSource SonidoEn(string mod, string archivo, Transform donde, float volumen)
        {
            try
            {
                var o = new GameObject("SaikoMods_sonido"); o.transform.SetParent(donde, false); var f = o.AddComponent<AudioSource>();
                f.clip = Fuente(mod, archivo).clip; f.loop = true; f.volume = volumen; f.spatialBlend = 1f; f.minDistance = 1.5f; f.maxDistance = 14f; f.rolloffMode = AudioRolloffMode.Linear; f.Play(); return f;
            }
            catch (Exception e) { if (avisados.Add(archivo)) MelonLogger.Warning($"Sonido {archivo}: {e.Message}"); return null; }
        }
        static readonly HashSet<string> avisados = new();

        // suelo (o mueble) de verdad debajo de un punto: salta zonas invisibles, al jugador, a Saiko y los objetos de los mods
        public static bool Suelo(Vector3 p, out Vector3 suelo)
        {
            var o = p; bool nav = UnityEngine.AI.NavMesh.SamplePosition(p + Vector3.down * 1.5f, out var piso, 2f, -1);
            for (int k = 0; k < 14; k++)
            {
                if (!Physics.Raycast(o, Vector3.down, out var h, 6f - (p.y - o.y), ~0, QueryTriggerInteraction.Ignore)) break;
                var c = h.collider; bool sirve = h.normal.y > 0.6f && c.GetComponentInParent<Il2Cpp.PlayerController>() == null && c.GetComponentInParent<Il2Cpp.YandereController>() == null && c.attachedRigidbody == null;
                if (sirve && nav && h.point.y > piso.position.y + 0.2f)   // más arriba que el piso: solo vale si es un mueble que se ve
                { var r = c.GetComponent<Renderer>(); if (r == null) r = c.GetComponentInChildren<Renderer>(); sirve = r != null && r.enabled && Mathf.Abs(r.bounds.max.y - h.point.y) < 0.6f; }
                if (sirve) { suelo = h.point; return true; } o = h.point + Vector3.down * 0.02f;
            }
            suelo = nav ? new Vector3(p.x, piso.position.y, p.z) : p + Vector3.down * 1.6f; return nav;
        }
    }

    // Objetos sueltos que un mod puede pedirle a otro ("bateria", "botiquin", "venda"); cada mod guarda los suyos en la partida
    public static class Botin
    {
        public static readonly Dictionary<string, Action<Vector3>> Soltar = new();
        public static Func<bool> TaserEnCaja;   // true: la taser está en la caja fuerte (Black Safe) y no se reparte por el mapa
        public static Func<bool> CajaAbierta;   // true: la caja fuerte ya se abrió en esta partida
        public static bool Poner(string que, Vector3 donde) { if (!Soltar.TryGetValue(que, out var f)) return false; f(donde); return true; }
    }
    // Varios mods pueden tener algo que recoger en el mismo lugar (la caja fuerte): solo responde el que está más al centro de la vista.
    // Cada uno pregunta en cada cuadro con su ángulo; decide el mejor del cuadro anterior.
    public static class Apunta
    {
        static int cuadro = -9; static string mejor, elegido; static float angulo;
        public static bool Es(string quien, float a)
        {
            if (Time.frameCount != cuadro) { elegido = Time.frameCount - cuadro == 1 ? mejor : null; cuadro = Time.frameCount; mejor = null; angulo = 999; }
            if (a < angulo) { angulo = a; mejor = quien; } return elegido == null || elegido == quien;
        }
    }
    // sonidos que ya trae el juego, por nombre
    public static class DelJuego
    {
        static readonly Dictionary<string, AudioClip> clips = new();
        public static void Sonar(string nombre, Vector3 donde, float volumen = 1f)
        {
            if (!clips.TryGetValue(nombre, out var c) || c == null) { foreach (var x in Resources.FindObjectsOfTypeAll<AudioClip>()) if (x.name == nombre) { c = x; break; } if (c == null) return; clips[nombre] = c; }
            AudioSource.PlayClipAtPoint(c, donde, volumen);
        }
    }

    // Objetos que otros mods agregan al inventario (Taser + Inventory los muestra; sin él, se usan con su tecla)
    public class ObjetoBolsa
    {
        public string Id, Nombre, Descripcion, Boton; public int Maximo;
        public Func<int> Cantidad; public Func<string> NoSePuede;   // null = se puede usar; si no, el motivo
        public Action Usar, Tirar; public Func<KeyCode> Tecla; public int Ocupa = 1;
        public Func<string> Detalle; public Func<Texture2D> Icono;   // Detalle: descripción que cambia con el estado; Icono: dibujo propio (los objetos que lo traen se muestran solos en el inventario)
    }
    public static class Bolsa
    {
        public static readonly List<ObjetoBolsa> Objetos = new();
        public static void Registrar(ObjetoBolsa o) { Objetos.RemoveAll(x => x.Id == o.Id); Objetos.Add(o); }
        public static ObjetoBolsa Buscar(string id) => Objetos.Find(x => x.Id == id);
        public static bool Curando;   // true mientras se usa un botiquín o una venda
        public static int ClicPedido = -10;   // cuadro en que otro mod está usando el clic (poner una vela): la taser no dispara
        public static bool Ocupado;   // true con otra pantalla del mod abierta (teclado de la caja fuerte, nota)
        public const int Espacios = 6;   // espacios generales: batería 1, venda 1, botiquín 2
        public static readonly Dictionary<string, Func<int>> Ocupan = new();   // cada mod dice cuántos espacios usa
        public static int Usados() { int n = 0; foreach (var f in Ocupan.Values) n += f(); return n; }
        public static bool Cabe(int espacios) => !HayPantalla || Usados() + espacios <= Espacios;   // sin el inventario no habría cómo tirar nada: no hay límite
        public static bool Abierta;   // true con el inventario abierto
        public static bool HayPantalla;   // true si está instalado Taser + Inventory: los objetos se ven ahí
    }

    // Interfaz con componentes del juego (Canvas), a 1920x1080 y escalada a la pantalla
    public static class Lienzo
    {
        static Font letra;
        public static Font Letra()
        {
            if (letra != null) return letra;
            foreach (var f in Resources.FindObjectsOfTypeAll<Font>()) if (f.dynamic && f.name.Contains("Arial")) letra = f;
            if (letra == null) foreach (var f in Resources.FindObjectsOfTypeAll<Font>()) if (f.dynamic) { letra = f; break; }
            return letra;
        }
        public static GameObject Crear(string nombre, int orden)
        {
            var g = new GameObject(nombre); UnityEngine.Object.DontDestroyOnLoad(g);
            var c = g.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = orden;
            var s = g.AddComponent<UnityEngine.UI.CanvasScaler>(); s.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 1f; return g;
        }
        // centro y tamaño en píxeles de 1920x1080, con el origen al centro de la pantalla
        public static RectTransform Caja(Transform p, string n, float x, float y, float w, float h)
        { var g = new GameObject(n); g.transform.SetParent(p, false); var r = g.AddComponent<RectTransform>(); r.sizeDelta = new Vector2(w, h); r.anchoredPosition = new Vector2(x, y); return r; }
        public static UnityEngine.UI.RawImage Imagen(Transform p, string n, Texture t, float x, float y, float w, float h)
        { var i = Caja(p, n, x, y, w, h).gameObject.AddComponent<UnityEngine.UI.RawImage>(); i.texture = t; i.raycastTarget = false; return i; }
        public static UnityEngine.UI.Text Texto(Transform p, string n, string s, int tam, Color c, TextAnchor a, float x, float y, float w, float h, bool sombra = true)
        {
            var r = Caja(p, n, x, y, w, h); var t = r.gameObject.AddComponent<UnityEngine.UI.Text>(); t.font = Letra(); t.text = s; t.fontSize = tam; t.fontStyle = FontStyle.Bold; t.color = c; t.alignment = a; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            if (sombra) { var o = r.gameObject.AddComponent<UnityEngine.UI.Shadow>(); o.effectColor = new Color(0, 0, 0, 0.85f); o.effectDistance = new Vector2(2, -2); }
            return t;
        }
        // posición del ratón en las mismas unidades
        public static Vector2 Raton() { float e = Screen.height / 1080f; var m = Input.mousePosition; return new Vector2((m.x - Screen.width / 2f) / e, (m.y - Screen.height / 2f) / e); }
    }
}
