// El brazo del propio cuerpo del jugador sostiene lo que lleva en la mano: la muñeca va a su lugar detrás de la empuñadura,
// la mano se orienta con el objeto y los dedos se cierran alrededor. Se llama en LateUpdate, después de mover el objeto.
using UnityEngine;

namespace SaikoComun
{
    // cómo se toma un objeto, medido en los ejes del objeto (X derecha, Y arriba, Z adelante)
    public class Toma
    {
        public Vector3 Muneca, Dedos, Palma;            // dónde va la muñeca, hacia dónde apuntan los nudillos y hacia dónde mira la palma
        public Vector3[,] Falange = new Vector3[5, 3];  // dirección de cada hueso: pulgar, índice, medio, anular y meñique
        public Vector3 Codo = new(0.45f, -1f, -0.25f);  // hacia dónde cae el codo, desde la vista del jugador
    }

    public static class Agarre
    {
        static readonly HumanBodyBones[] brazo = { HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand };
        public static bool Sujetar(Animator a, Transform objeto, Toma t, Transform vista, float peso)
        {
            if (a == null || objeto == null || t == null || !a.isHuman || !a.isActiveAndEnabled || peso <= 0) return false;
            var A = a.GetBoneTransform(brazo[0]); var B = a.GetBoneTransform(brazo[1]); var H = a.GetBoneTransform(brazo[2]); int b0 = (int)HumanBodyBones.RightThumbProximal; Transform F(int f, int k) => a.GetBoneTransform((HumanBodyBones)(b0 + f * 3 + k)); if (A == null || B == null || H == null || F(1, 0) == null || F(2, 0) == null || F(4, 0) == null) return false;
            var q = objeto.rotation; var meta = Vector3.Lerp(H.position, objeto.TransformPoint(t.Muneca), peso);
            // si no alcanza (mirando muy arriba o muy abajo), el hombro acompaña en vez de que la mano se suelte
            float l1 = (B.position - A.position).magnitude, l2 = (H.position - B.position).magnitude, max = (l1 + l2) * 0.985f; var d = meta - A.position; if (d.magnitude > max) A.position += d.normalized * (d.magnitude - max); else if (d.magnitude < 0.16f) A.position -= (d.sqrMagnitude > 1e-5f ? d.normalized : vista.forward) * (0.16f - d.magnitude);
            d = meta - A.position; float r = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + 0.01f, max), cos = Mathf.Clamp((l1 * l1 + r * r - l2 * l2) / (2 * l1 * r), -1, 1); var eje = d.normalized;
            var cae = Vector3.ProjectOnPlane(vista.right * t.Codo.x + Vector3.up * t.Codo.y + Vector3.ProjectOnPlane(vista.forward, Vector3.up).normalized * t.Codo.z, eje).normalized; var codo = A.position + eje * (l1 * cos) + cae * (l1 * Mathf.Sqrt(1 - cos * cos));
            A.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(B.position - A.position, codo - A.position), 1) * A.rotation; B.rotation = Quaternion.FromToRotation(H.position - B.position, meta - B.position) * B.rotation;
            var dedos = (F(2, 0).position - H.position).normalized; var palma = Vector3.Cross(F(4, 0).position - H.position, F(1, 0).position - H.position).normalized;
            var fin = Quaternion.LookRotation(q * t.Dedos, q * t.Palma) * Quaternion.Inverse(Quaternion.LookRotation(dedos, palma)) * H.rotation; var ante = (H.position - B.position).normalized;
            float tuerce = Vector3.SignedAngle(Vector3.ProjectOnPlane(palma, ante), Vector3.ProjectOnPlane(q * t.Palma, ante), ante); B.rotation = Quaternion.AngleAxis(tuerce * 0.55f, ante) * B.rotation;
            H.rotation = Quaternion.Slerp(H.rotation, fin, peso);
            for (int f = 0; f < 5; f++) for (int k = 0; k < 3; k++)
            {
                var h = F(f, k); if (h == null) continue; var s = k < 2 ? F(f, k + 1) : null; if (s == null && h.childCount > 0) s = h.GetChild(0); var v = s != null ? s.position - h.position : h.position - F(f, k - 1).position; if (v.sqrMagnitude < 1e-9f) continue;
                h.rotation = Quaternion.Slerp(h.rotation, Quaternion.FromToRotation(v, q * t.Falange[f, k].normalized) * h.rotation, peso);
            }
            return true;
        }
    }
}
