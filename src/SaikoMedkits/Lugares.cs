// Zonas del colegio (escena LevelNew) y cuántas curas lleva cada una. "min.y" es la altura del suelo.
using System.Collections.Generic;
using UnityEngine;

namespace SaikoMedkits
{
    internal static class Lugares
    {
        static Bounds B(float x0, float y, float z0, float x1, float z1) { var b = new Bounds(); b.SetMinMax(new Vector3(x0, y, z0), new Vector3(x1, y + 2.6f, z1)); return b; }
        // nombre, zona, botiquines, vendas, preferir muebles
        internal static List<(string, Bounds, int, int, bool)> Buscar() => new()
        {
            ("enfermería", B(-4.6f, 4.1f, 38.5f, 7.7f, 49.6f), 5, 10, true),
            ("azotea", B(-20.5f, 8.0f, 31.2f, 51.0f, 48.2f), 3, 6, false),
            ("baño oeste 1", B(-27.8f, 0.1f, 37.6f, -21.9f, 44.9f), 1, 2, true),
            ("baño oeste 2", B(-27.6f, 0.1f, 50.0f, -21.8f, 57.3f), 1, 2, true),
            ("baño este 1", B(52.6f, 0.1f, 37.6f, 58.4f, 44.9f), 1, 2, true),
            ("baño este 2", B(52.7f, 0.1f, 50.0f, 58.6f, 57.3f), 1, 2, true),
        };
    }
}
