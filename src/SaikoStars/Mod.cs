// Saiko no sutoka - Raining Stars: lluvia de meteoros. Estelas chicas y muy rápidas que cruzan una zona fija del cielo, siempre a la misma distancia y sin bajar nunca hacia el suelo.
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using SaikoComun;

[assembly: MelonInfo(typeof(SaikoStars.Mod), "Saiko Raining Stars", "1.0.0", "Angel")]
[assembly: MelonGame("Habupain", "Saiko no sutoka")]

namespace SaikoStars
{
    public class Mod : MelonMod
    {
        class Estrella { public MeshRenderer R; public Vector3 Desde, Hacia; public float Nace, Vida, Arco, Largo, Ancho; public Color C; }
        MelonPreferences_Entry<bool> activada; MelonPreferences_Entry<int> cantidad; Il2Cpp.PlayerController j; float proxima, debe; readonly List<Estrella> cielo = new(); readonly Stack<MeshRenderer> libres = new(); Texture2D estela; System.Random az = new();
        // la zona: un círculo fijo centrado sobre el colegio, desde AltoMin grados sobre el horizonte hasta casi encima
        const float Radio = 1400f, AltoMin = 24f, AltoMax = 74f;
        public override void OnInitializeMelon()
        {
            var c = MelonPreferences.CreateCategory("SaikoStars"); activada = c.CreateEntry("Activada", true, "Meteor shower"); cantidad = c.CreateEntry("Cantidad", 1, "0 low, 1 normal, 2 intense");
            Registro.SiNo("Raining Stars", "Lluvia de estrellas", activada); Registro.Lista("Raining Stars", "Cantidad de estrellas", () => new[] { "POCAS", "NORMAL", "MUCHAS" }, () => Mathf.Clamp(cantidad.Value, 0, 2), v => cantidad.Value = v);
        }
        public override void OnSceneWasLoaded(int i, string n) { j = null; cielo.Clear(); libres.Clear(); debe = 0; }
        float F(float a, float b) => a + (float)az.NextDouble() * (b - a);
        public override void OnUpdate()
        {
            if (j == null) { if (Time.time < proxima) return; proxima = Time.time + 1f; j = UnityEngine.Object.FindObjectOfType<Il2Cpp.PlayerController>(); if (j == null) return; }
            var cam = Camera.main; if (cam == null || !j.gameObject.activeInHierarchy) return; bool ver = activada.Value && (!Cine.Activo || Cine.DeNoche); if (!ver && cielo.Count == 0) return; Cielo.Asegurar(cam); float dt = Time.deltaTime;
            if (ver)
            {
                // ritmo parejo, repartido en toda la zona: sin ráfagas
                debe += dt * new[] { 5f, 14f, 32f }[Mathf.Clamp(cantidad.Value, 0, 2)] * F(0.4f, 1.6f); while (debe >= 1 && cielo.Count < 60) { debe--; Nueva(cam.transform); } if (debe > 4) debe = 0;
            }
            for (int i = cielo.Count - 1; i >= 0; i--)
            {
                var e = cielo[i]; float k = (Time.time - e.Nace) / e.Vida; if (k >= 1 || e.R == null) { if (e.R != null) { e.R.enabled = false; libres.Push(e.R); } cielo.RemoveAt(i); continue; }
                // avanza por un arco del cielo: nunca se acerca ni se aleja
                float an = e.Arco * k; var hacia = e.Desde * Mathf.Cos(an) + e.Hacia * Mathf.Sin(an); var dir = e.Hacia * Mathf.Cos(an) - e.Desde * Mathf.Sin(an); var t = e.R.transform; float largo = Mathf.Min(e.Largo, Radio * an + 4f);
                t.position = cam.transform.position + hacia * Radio - dir * largo * 0.5f; t.rotation = Quaternion.LookRotation(hacia, Vector3.Cross(hacia, dir)); t.localScale = new Vector3(Vector3.Dot(t.right, dir) < 0 ? -largo : largo, e.Ancho, 1); var c = e.C; c.a *= Mathf.Clamp01(k * 6) * Mathf.Clamp01((1 - k) * 3f); e.R.sharedMaterial.color = c;
            }
        }
        void Nueva(Transform cam)
        {
            if (estela == null) { const int L = 256, A = 16; estela = new Texture2D(L, A, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp }; var px = new Color32[L * A]; for (int y = 0; y < A; y++) for (int x = 0; x < L; x++) { float u = x / (L - 1f), v = Mathf.Abs(y - 7.5f) / 8f, cola = Mathf.Pow(u, 1.5f) * Mathf.Clamp01(1.15f - v / Mathf.Lerp(0.35f, 0.85f, u)), cabeza = Mathf.Clamp01(1 - Mathf.Sqrt(Mathf.Pow((u - 0.975f) * 30, 2) + v * v * 1.2f)); px[y * L + x] = new Color(1, Mathf.Lerp(0.86f, 1, u), Mathf.Lerp(0.72f, 1, u), Mathf.Clamp01(cola + cabeza)); } estela.SetPixels32(px); estela.Apply(); }
            // todas cruzan de derecha a izquierda, paralelas a la vista y casi horizontales: una pizca de caída y nada más
            float alto = Mathf.Asin(F(Mathf.Sin(AltoMin * Mathf.Deg2Rad), Mathf.Sin(AltoMax * Mathf.Deg2Rad))), giro = F(0, 2 * Mathf.PI); var d = new Vector3(Mathf.Cos(alto) * Mathf.Cos(giro), Mathf.Sin(alto), Mathf.Cos(alto) * Mathf.Sin(giro)); var lado = Vector3.Cross(d, Vector3.up).normalized; var sube = Vector3.Cross(lado, d).normalized; float cae = F(3f, 11f) * Mathf.Deg2Rad; var rumbo = -cam.right * Mathf.Cos(cae) - cam.up * Mathf.Sin(cae); rumbo -= d * Vector3.Dot(rumbo, d); if (rumbo.sqrMagnitude < 0.04f || Vector3.Dot(d, cam.forward) < 0) rumbo = lado * Mathf.Cos(cae) - sube * Mathf.Sin(cae);
            MeshRenderer r = libres.Count > 0 ? libres.Pop() : null; if (r == null) r = Cielo.Plano("SaikoMods_estrella", Cielo.Brillo(estela)); r.enabled = true; bool viva = az.NextDouble() < 0.12;
            cielo.Add(new Estrella { R = r, Desde = d, Hacia = rumbo.normalized, Nace = Time.time, Vida = F(0.14f, 0.26f), Arco = F(8f, 17f) * Mathf.Deg2Rad, Largo = F(50f, 100f), Ancho = F(4.5f, 6f) * (viva ? 1.3f : 1), C = new Color(1, 1, 1, viva ? 1f : F(0.7f, 1f)) });
        }
    }
}
