// La taser en la mano: sacarla, balanceo al caminar, retroceso, gatillo, recarga del cartucho y rayos del disparo.
using UnityEngine;

namespace SaikoTaserInventory
{
    internal static class Vista
    {
        static GameObject mano; static Transform cuerpo, cartucho, gatillo; static Light luz; static readonly Rayo[] rayos = new Rayo[5];
        static float sacada, disparo = -9, recarga = -9, vacio = -9, paso, velocidad; static Vector3 destino, posAntes; static bool dio, guardada;
        const float DuraRayo = 0.75f, DuraRecarga = 0.75f;
        static Vector3 Base = new(0.125f, -0.098f, 0.375f);
        internal static bool Ocupada => Time.time - recarga < DuraRecarga || Time.time - disparo < 0.45f || Time.time - sacada < 0.25f;
        internal static GameObject Mano => mano;
        // cómo la toma la mano derecha: palma contra la empuñadura, índice en el gatillo y pulgar por el otro lado
        static readonly SaikoComun.Toma toma = new()
        {
            Muneca = new(0.035f, -0.068f, -0.156f), Dedos = new(-0.10f, 0.02f, 1f), Palma = new(-1f, 0f, -0.10f), Falange = new Vector3[5, 3]
            {
                { new(-0.45f, 0.55f, 0.70f), new(-0.45f, 0.10f, 0.90f), new(-0.10f, -0.05f, 1f) },
                { new(-0.10f, 0.12f, 1f), new(-0.45f, 0.02f, 0.88f), new(-0.95f, 0f, 0.20f) },
                { new(-0.75f, 0f, 0.66f), new(-0.90f, 0f, -0.45f), new(-0.15f, 0f, -1f) },
                { new(-0.78f, 0f, 0.62f), new(-0.90f, 0f, -0.48f), new(-0.15f, 0f, -1f) },
                { new(-0.82f, 0f, 0.56f), new(-0.88f, 0f, -0.52f), new(-0.15f, 0f, -1f) },
            }
        };
        static Il2Cpp.PlayerController dueno; static float buscarDueno;
        static void Tomarla(Camera cam)
        {
            if (dueno == null) { if (Time.time < buscarDueno) return; buscarDueno = Time.time + 1f; dueno = Object.FindObjectOfType<Il2Cpp.PlayerController>(); if (dueno == null) return; }
            SaikoComun.Agarre.Sujetar(dueno.playerAnimModel, mano.transform, toma, cam.transform, 1);
        }
        // para pruebas: mueve una medida de la toma ("muneca 0.036 -0.078 -0.148", "dedos", "palma", "codo", "fFK" = falange K del dedo F)
        internal static void Ajustar(string t) { var w = t.Split('_'); float N(int i) => float.Parse(w[i], System.Globalization.CultureInfo.InvariantCulture); var v = new Vector3(N(1), N(2), N(3)); switch (w[0]) { case "muneca": toma.Muneca = v; break; case "dedos": toma.Dedos = v; break; case "palma": toma.Palma = v; break; case "codo": toma.Codo = v; break; case "base": Base = v; break; default: toma.Falange[w[0][1] - '0', w[0][2] - '0'] = v; break; } }

        internal static void Poner(Camera cam)
        {
            if (mano != null) return;
            mano = new GameObject("SaikoMods_TaserEnMano"); mano.transform.SetParent(cam.transform, false);
            var m = SaikoComun.Recursos.Modelo("SaikoTaserInventory", "taser.smd1"); m.transform.SetParent(mano.transform, false); m.transform.localPosition = new Vector3(0, -0.06f, 0);
            cuerpo = m.transform.Find("cuerpo"); cartucho = m.transform.Find("cartucho"); gatillo = m.transform.Find("gatillo");
            foreach (var r in m.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            luz = new GameObject("luz").AddComponent<Light>(); luz.type = LightType.Point; luz.transform.SetParent(mano.transform, false);
            Sacar();
        }
        internal static void Sacar() { sacada = Time.time; }
        internal static void Vacio() { vacio = Time.time; SaikoComun.Recursos.Sonar("SaikoTaserInventory", "vacio.wav", 0.6f); }
        internal static void Recarga() { recarga = Time.time; MelonLoader.MelonCoroutines.Start(SonidoRecarga()); }
        // cargador de pistola que ya trae el juego: sale, entra
        static AudioClip sale, entra;
        static System.Collections.IEnumerator SonidoRecarga()
        {
            if (sale == null || entra == null) foreach (var c in Resources.FindObjectsOfTypeAll<AudioClip>()) { if (c.name == "G18_magout") sale = c; else if (c.name == "G18_magin") entra = c; }
            if (sale == null || entra == null) { SaikoComun.Recursos.Sonar("SaikoTaserInventory", "vacio.wav", 0.6f); yield break; }
            Tocar(sale); float f = Time.time + 0.42f; while (Time.time < f) yield return null; Tocar(entra);
        }
        static void Tocar(AudioClip c) { var cam = Camera.main; if (cam == null) return; var o = new GameObject("SaikoMods_recarga"); o.transform.SetParent(cam.transform, false); var a = o.AddComponent<AudioSource>(); a.clip = c; a.spatialBlend = 0; a.volume = 0.9f; a.Play(); Object.Destroy(o, c.length + 0.1f); }
        internal static void Disparo(Vector3 punto, bool acierto)
        {
            disparo = Time.time; destino = punto; dio = acierto; SaikoComun.Recursos.Sonar("SaikoTaserInventory", "disparo.wav", 0.9f);
            for (int i = 0; i < rayos.Length; i++) if (rayos[i] == null || !rayos[i].Vivo) rayos[i] = new Rayo("rayo" + i);
        }
        static Color led = Color.clear;
        // después de que el juego mueve la cámara, para que los rayos salgan justo del cañón
        internal static void Actualizar(Camera cam, bool visible, bool cargada)
        {
            if (mano != null)
            {
                bool guardar = SaikoComun.Bolsa.Curando;   // se guarda mientras te curas y vuelve a salir
                if (guardar && mano.activeSelf) { mano.SetActive(false); guardada = true; } else if (!guardar && guardada) { guardada = false; if (Taser.espacio == 2) { mano.SetActive(true); Sacar(); } }
            }
            float t = Time.time - disparo; bool rayo = t < DuraRayo && mano != null && visible;
            if (mano != null && visible)
            {
                float dt = Time.deltaTime; var p = cam.transform.position; if (dt > 0) velocidad = Mathf.Lerp(velocidad, Vector3.ProjectOnPlane(p - posAntes, Vector3.up).magnitude / dt, dt * 8); posAntes = p;
                paso += dt * Mathf.Clamp(velocidad, 0, 8) * 2.1f; float an = Mathf.Clamp01(velocidad / 4f);
                var pos = Base + new Vector3(Mathf.Sin(paso) * 0.010f * an, -Mathf.Abs(Mathf.Cos(paso)) * 0.012f * an + Mathf.Sin(Time.time * 1.6f) * 0.0025f, 0); var rot = new Vector3(Mathf.Sin(Time.time * 1.6f + 1) * 0.5f, -5f, Mathf.Sin(paso) * 1.5f * an);
                float s = Mathf.Clamp01((Time.time - sacada) / 0.32f); s = 1 - (1 - s) * (1 - s) * (1 - s); pos += new Vector3(0.05f, -0.28f, -0.08f) * (1 - s); rot += new Vector3(38, -25, 12) * (1 - s);
                if (t >= 0 && t < 1f)   // retroceso seco y temblor mientras dura la descarga
                {
                    float g = Mathf.Exp(-t * 9f) * Mathf.Min(1, t * 40f); pos += new Vector3(0, 0.018f, -0.075f) * g; rot += new Vector3(-17f, 2f, 5f) * g;
                    if (rayo) { pos += Random.insideUnitSphere * 0.0016f; rot += Random.insideUnitSphere * 0.5f; }
                }
                float c = (Time.time - recarga) / DuraRecarga; float sale = 0;
                if (c >= 0 && c < 1) { float k = Mathf.Sin(c * Mathf.PI); rot += new Vector3(-10, 28, 24) * k; pos += new Vector3(-0.05f, 0.03f, 0.01f) * k; sale = c < 0.35f ? c / 0.35f : Mathf.Clamp01((0.75f - c) / 0.35f); }
                mano.transform.localPosition = pos; mano.transform.localEulerAngles = rot;
                if (cartucho != null) cartucho.localPosition = new Vector3(0, -0.10f * sale * sale, 0.05f * sale);
                if (gatillo != null) { float a = Mathf.Max(t >= 0 && t < 0.3f ? 1 - t / 0.3f : 0, Time.time - vacio < 0.15f ? 1 : 0); gatillo.localPosition = new Vector3(0, 0, -0.0055f * a); }
                Tomarla(cam);
                // luz: tenue para verla en la oscuridad (verde con carga, roja sin carga) y destellos azules al disparar
                if (rayo) { luz.transform.localPosition = new Vector3(0, 0.02f, 0.28f); luz.range = 7f; luz.color = new Color(0.45f, 0.7f, 1f); luz.intensity = Random.Range(1.2f, 3.4f) * (1 - t / DuraRayo * 0.6f); }
                else { luz.transform.localPosition = new Vector3(-0.10f, 0.10f, -0.06f); luz.range = 0.45f; luz.intensity = 1.1f; luz.color = cargada ? new Color(0.8f, 1f, 0.85f) : new Color(1f, 0.72f, 0.68f); }
            }
            for (int i = 0; i < rayos.Length; i++)
            {
                var r = rayos[i]; if (r == null) continue; if (!rayo) { r.Esconder(); continue; }
                var boca = mano.transform.TransformPoint(new Vector3(i % 2 == 0 ? 0.0125f : -0.0125f, 0.027f, 0.127f)); float fin = 1 - t / DuraRayo;
                if (i < 2) r.Mostrar(boca, destino + Random.insideUnitSphere * 0.02f, 0.0055f * (0.5f + fin), 0.085f);                         // los dos rayos principales
                else if (i == 2) r.Mostrar(boca, mano.transform.TransformPoint(new Vector3(-0.0125f, 0.027f, 0.127f)), 0.0016f, 0.006f);   // arco entre electrodos
                else if (dio || Random.value < 0.6f) r.Mostrar(Vector3.Lerp(boca, destino, i == 3 ? 0.5f : 0.75f), destino + Random.insideUnitSphere * 0.45f, 0.003f, 0.07f); else r.Esconder();
            }
        }
        internal static void NuevaEscena() { mano = null; dueno = null; cuerpo = cartucho = gatillo = null; luz = null; disparo = recarga = vacio = -9; for (int i = 0; i < rayos.Length; i++) rayos[i] = null; }
    }
}
