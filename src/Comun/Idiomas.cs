// Textos de los mods: el código los escribe en español y aquí está su inglés. Con el juego en español se ven tal cual; en cualquier otro idioma, en inglés.
using System.Collections.Generic;
using MelonLoader;

namespace SaikoComun
{
    public static partial class Textos
    {
        static readonly HashSet<string> faltan = new();
        // traduce un texto fijo; si no está en la tabla (números, marcas, textos ya en inglés) lo devuelve igual
        public static string De(string es)
        {
            if (string.IsNullOrEmpty(es) || EnEspanol) return es; if (Tabla.TryGetValue(es, out var en)) return en;
            foreach (var c in es) if ("áéíóúñÁÉÍÓÚÑ¡¿".IndexOf(c) >= 0) { if (faltan.Add(es)) MelonLogger.Warning("Textos: falta el inglés de: " + es); break; } return es;
        }
        static readonly Dictionary<string, string> Tabla = new()
        {
            // general
            ["NO"] = "NO", ["SÍ"] = "YES", ["VOLVER"] = "BACK", ["RESTAURAR"] = "RESET", ["¿SEGURO? OTRO CLIC"] = "SURE? CLICK AGAIN", ["PULSA UNA TECLA…  (ESC CANCELA)"] = "PRESS A KEY…  (ESC CANCELS)",
            ["MODS"] = "MODS", ["AJUSTES"] = "SETTINGS", ["OPCIONES"] = "OPTIONS", ["GRÁFICOS"] = "GRAPHICS", ["AUDIO"] = "AUDIO", ["CONTROLES"] = "CONTROLS", ["JUGABILIDAD"] = "GAMEPLAY",
            ["Guardar Partida"] = "Save Game", ["Opciones"] = "Options", ["¡Guardado!"] = "Saved!", ["PARTIDA GUARDADA"] = "GAME SAVED",
            // niveles
            ["BAJO"] = "LOW", ["MEDIO"] = "MEDIUM", ["ALTO"] = "HIGH", ["MUY ALTO"] = "VERY HIGH", ["PERSONALIZADO"] = "CUSTOM", ["MUY BAJA"] = "VERY LOW", ["BAJA"] = "LOW", ["MEDIA"] = "MEDIUM", ["ALTA"] = "HIGH", ["MUY ALTA"] = "VERY HIGH",
            ["COMPLETA"] = "FULL", ["FORZADO"] = "FORCED", ["SIN LÍMITE"] = "UNLIMITED", ["DEL JUEGO"] = "GAME DEFAULT", ["MUY CORTA"] = "VERY SHORT", ["CORTA"] = "SHORT", ["LARGA"] = "LONG", ["MUY LARGA"] = "VERY LONG",
            ["LIGERA"] = "LIGHT", ["DENSA"] = "DENSE", ["SIN NIEBLA"] = "NO FOG", ["COMPLETA (SIN BORDES)"] = "BORDERLESS", ["COMPLETA EXCLUSIVA"] = "FULLSCREEN", ["VENTANA"] = "WINDOWED",
            ["PEQUEÑO"] = "SMALL", ["GRANDE"] = "BIG", ["OCULTO"] = "HIDDEN", ["SIEMPRE"] = "ALWAYS", ["SOLO AL CAMBIAR"] = "ONLY WHEN IT CHANGES", ["NUNCA"] = "NEVER", ["APAGADO"] = "OFF",
            ["CADA 2 MINUTOS"] = "EVERY 2 MINUTES", ["CADA 5 MINUTOS"] = "EVERY 5 MINUTES", ["CADA 10 MINUTOS"] = "EVERY 10 MINUTES", ["POCAS"] = "LOW", ["MUCHAS"] = "INTENSE",
            // gráficos
            ["Preajuste de gráficos"] = "Graphics preset", ["Resolución"] = "Resolution", ["Resolución por %"] = "Resolution scale", ["Pantalla"] = "Display mode", ["Sincronización vertical"] = "V-Sync", ["Límite de FPS"] = "FPS limit",
            ["Campo de visión"] = "Field of view", ["Calidad general"] = "Overall quality", ["Calidad de sombras"] = "Shadow quality", ["Distancia de sombras"] = "Shadow distance", ["Sombras suaves"] = "Soft shadows", ["Cascadas de sombras"] = "Shadow cascades",
            ["Calidad de texturas"] = "Texture quality", ["Filtrado anisotrópico"] = "Anisotropic filtering", ["Detalle a distancia (LOD)"] = "Level of detail (LOD)", ["Luces por píxel"] = "Pixel lights", ["Brillo"] = "Brightness", ["Contraste"] = "Contrast", ["Saturación"] = "Saturation",
            ["Adaptación ocular"] = "Eye adaptation", ["Niebla"] = "Fog", ["Ventanas interiores transparentes"] = "See-through indoor windows", ["Suavizado"] = "Smoothing", ["Suavizado de bordes"] = "Edge smoothing",
            ["Bloom (resplandor)"] = "Bloom", ["Desenfoque de movimiento"] = "Motion blur", ["Oclusión ambiental"] = "Ambient occlusion", ["Grano de película"] = "Film grain", ["Viñeta"] = "Vignette", ["Aberración cromática"] = "Chromatic aberration", ["Reflejos"] = "Reflections", ["Profundidad de campo"] = "Depth of field",
            ["Intensidad del bloom"] = "Bloom intensity", ["Intensidad del grano"] = "Grain intensity", ["Intensidad de la viñeta"] = "Vignette intensity", ["Restaurar gráficos"] = "Reset graphics", ["Distancia de dibujado"] = "Draw distance",
            // audio y jugabilidad
            ["Volumen general"] = "Master volume", ["Volumen de objetos"] = "Item volume", ["Música del juego"] = "Game music", ["Voces"] = "Voices", ["Sensibilidad del ratón"] = "Mouse sensitivity", ["Invertir ratón (arriba y abajo)"] = "Invert mouse (up and down)", ["Punto de la mira"] = "Crosshair",
            ["Mostrar vida"] = "Show health", ["Mostrar stamina"] = "Show stamina", ["Autoguardado"] = "Autosave", ["Contador de FPS"] = "FPS counter", ["Restaurar jugabilidad"] = "Reset gameplay",
            // controles
            ["Adelante"] = "Forward", ["Atrás"] = "Backward", ["Izquierda"] = "Left", ["Derecha"] = "Right", ["Saltar"] = "Jump", ["Correr"] = "Run", ["Agacharse"] = "Crouch", ["Usar"] = "Use", ["Recoger"] = "Pick up", ["Agarrar objeto"] = "Grab object", ["Lanzar objeto"] = "Throw object", ["Rotar objeto"] = "Rotate object",
            ["Inventario del juego"] = "Game inventory", ["Menú de pausa"] = "Pause menu", ["Linterna"] = "Flashlight", ["Farol"] = "Lantern", ["Recargar batería"] = "Reload battery", ["Apagar vela"] = "Blow out candle", ["Examinar"] = "Examine", ["Leer"] = "Read", ["Rotar al examinar"] = "Rotate while examining", ["Restaurar controles del juego"] = "Reset game controls",
            ["CLIC IZQ."] = "LEFT CLICK", ["CLIC DER."] = "RIGHT CLICK", ["CLIC CENTRAL"] = "MIDDLE CLICK", ["BOTÓN LATERAL 1"] = "SIDE BUTTON 1", ["BOTÓN LATERAL 2"] = "SIDE BUTTON 2", ["ESPACIO"] = "SPACE", ["SHIFT IZQ."] = "LEFT SHIFT", ["SHIFT DER."] = "RIGHT SHIFT", ["CTRL IZQ."] = "LEFT CTRL", ["CTRL DER."] = "RIGHT CTRL", ["ALT IZQ."] = "LEFT ALT",
            ["RETROCESO"] = "BACKSPACE", ["BLOQ MAYÚS"] = "CAPS LOCK", ["FLECHA ARRIBA"] = "UP ARROW", ["FLECHA ABAJO"] = "DOWN ARROW", ["FLECHA IZQ."] = "LEFT ARROW", ["FLECHA DER."] = "RIGHT ARROW",
            // nombres de las opciones y teclas de cada mod
            ["Saltar pantalla de idioma"] = "Skip language screen", ["Ciudad y luna llena"] = "City and full moon", ["Final del exorcismo"] = "Exorcist ending", ["Beso en la cabeza"] = "Head kiss", ["Final secreto"] = "Secret ending", ["Dar un beso en la cabeza"] = "Kiss her head",
            ["Botiquines y vendas"] = "Medkits and bandages", ["Usar botiquín"] = "Use medkit", ["Usar venda"] = "Use bandage", ["Final del celular y la policía"] = "Cellphone and police ending", ["Llamar a la policía"] = "Call the police", ["Lluvia de estrellas"] = "Meteor shower", ["Cantidad de estrellas"] = "Amount of meteors",
            ["Caja fuerte negra en la oficina"] = "Black safe in the office", ["Saltar intro"] = "Skip intro", ["Ayuda al empezar la partida"] = "Help when a game starts", ["Mostrar ayuda"] = "Show help", ["Third Eye (ojo que avisa)"] = "Third Eye", ["Stamina más lenta"] = "Slower stamina", ["Zapatillas veloces"] = "Running shoes",
            ["Baterías en el mapa"] = "Batteries on the map", ["Inventario: llave"] = "Inventory: key", ["Inventario: taser"] = "Inventory: taser", ["Abrir inventario"] = "Open inventory", ["Taser: recoger"] = "Taser: pick up", ["Taser: disparar"] = "Taser: shoot", ["Taser: recargar"] = "Taser: reload",
            // inventario
            ["VACÍO"] = "EMPTY", ["NO LA TIENES"] = "NOT FOUND YET", ["CARGADA"] = "CHARGED", ["SIN CARGA"] = "NO CHARGE", ["BOTIQUÍN"] = "MEDKIT", ["VENDA"] = "BANDAGE", ["BATERÍA"] = "BATTERY", ["CELULAR"] = "CELLPHONE", ["CARGADOR"] = "CHARGER", ["LLAVES"] = "KEYS", ["LLAVE"] = "KEY", ["SIN LLAVE"] = "NO KEY",
            ["Abre la sala que dice su nombre. Se usa sola al abrir la puerta."] = "Opens the room with its name. It is used when you open the door.", ["Busca las llaves repartidas por el colegio."] = "Look for the keys around the school.",
            ["EN LA MANO"] = "IN HAND", ["EQUIPAR"] = "EQUIP", ["GUARDAR"] = "PUT AWAY", ["YA CARGADA"] = "FULL", ["RECARGAR"] = "RELOAD", ["SIN BATERÍAS"] = "NO BATTERIES", ["TASER CARGADA"] = "TASER IS FULL", ["CARGAR TASER"] = "LOAD TASER", ["TIRAR"] = "DROP", ["USAR"] = "USE", ["EN EL ENCHUFE"] = "AT THE OUTLET",
            ["VIDA LLENA"] = "FULL HEALTH", ["ESPERA"] = "WAIT", ["NO SE PUEDE"] = "NOT NOW", ["ESPACIO LIBRE"] = "FREE SLOT", ["VELA"] = "CANDLE", ["EN LA AZOTEA"] = "ON THE ROOFTOP", ["Aquí cabe una batería o una venda.\n\nUn botiquín ocupa 2 espacios."] = "Holds a battery or a bandage.\n\nA medkit takes 2 slots.", ["Una carga para la taser.\n\nOcupa 1 espacio."] = "One charge for the taser.\n\nTakes 1 slot.",
            ["Está en la caja fuerte negra de la oficina.\n\nEl código está pintado en tres paredes del colegio."] = "It is in the black safe in the office.\n\nThe code is painted on three walls of the school.", ["Hay una sola en todo el colegio. Encuéntrala."] = "There is only one in the whole school. Find it.",
            ["Devuelve la mitad de la vida y corta el sangrado. Tarda 3 segundos."] = "Restores half of your health and stops the bleeding. Takes 3 seconds.", ["Devuelve un cuarto de la vida y corta el sangrado. Tarda menos de 2 segundos."] = "Restores a quarter of your health and stops the bleeding. Takes less than 2 seconds.",
            // caja fuerte
            ["ABIERTA"] = "OPEN", ["ERROR"] = "ERROR",
        };
    }
}
