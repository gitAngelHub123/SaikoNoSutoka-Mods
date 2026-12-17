// Desde que termina la llamada hasta que llega la policía, Saiko queda violenta: no se calma sola, ni con caricias ni con el diario,
// no se va a descansar y no perdona (la patada con piedra, papel o tijera es su forma de perdonar). Todo lo que la calma en el juego pasa por estas funciones.
using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;

namespace SaikoPolice
{
    internal static class Furia
    {
        internal static bool Activa { get; private set; } static YandereController ella; static bool permAntes; static float revisar; internal static int Frenadas;
        internal static void Empezar() { Activa = true; ella = null; revisar = 0; quieta = -1; Frenadas = 0; Mantener(); MelonLogger.Msg("Policía: Saiko queda violenta hasta que lleguen"); }
        internal static void Terminar() { if (!Activa) return; Activa = false; try { if (ella != null && ella.mood != null) ella.mood.isPermYangire = permAntes; } catch { } ella = null; MelonLogger.Msg($"Policía: fin de la furia ({Frenadas} intentos de calmarse frenados)"); }
        internal static void Olvidar() { Activa = false; ella = null; }
        // estados en que deja de cazar; si se queda en uno, se la manda de vuelta
        static readonly HashSet<string> Tranquila = new("GetsCalmDown TiredSaiko TakeRest PassiveMode GiveSpace GetBookFromPlayer PostRPS LetsPlayRPS LetsPlayRPSKey GiveSenpaiGift GiveKeyToPlayer TellPlayerCode TalkToPlayer TalkInPlace GoToAndTalk SitOnOfficeTable YandereCookingEvent CountingTen LockRoomAndCount ComeHere FollowAndPoint WaitForPlayer TeasePlayerWithKey WaitForPlayerToComeInside OffersKeyBack FakeOfferKey GiveMeKey GiveMeDiary OpenTheDoorForPlayer HangTheKey WaitForPlayerToCloseCloseToExit SwitchSaikoState WaitingIdle".Split(' '));
        static float quieta = -1;
        static void Despertar()
        {
            var ia = ella.GetComponent<YandereAI>(); var e = ia != null ? ia.currentState.ToString() : ""; if (e == "ScarePlayer") { ella.DetectPlayerWithCrazy(false); return; }   // estaba a tu espalda esperando que te dieras vuelta
            if (!Tranquila.Contains(e)) { quieta = -1; return; } if (quieta < 0) { quieta = UnityEngine.Time.time; return; } if (UnityEngine.Time.time < quieta + 2f) return;
            quieta = -1; ella.AlertToPlayerPosition(true, true); MelonLogger.Msg("Policía: Saiko estaba en " + e + ", vuelve a cazar");
        }
        // si por otro camino quedó calmada, vuelve a enojarse
        internal static void Mantener()
        {
            if (!Activa || UnityEngine.Time.time < revisar) return; revisar = UnityEngine.Time.time + 0.5f;
            try
            {
                if (ella == null || !ella.gameObject.activeInHierarchy) { ella = UnityEngine.Object.FindObjectOfType<YandereController>(); if (ella == null || ella.mood == null) return; permAntes = ella.mood.isPermYangire; }
                if (!ella.enabled || ella.mood == null) return; ella.mood.isPermYangire = true; if (ella.mood.saikoState == SaikoState.Yandere) { ella.ForceSwitchToYangire(); MelonLogger.Msg("Policía: Saiko vuelve a ponerse violenta"); }
                Despertar();
            }
            catch (Exception e) { MelonLogger.Warning("Policía: no pude enojarla: " + e.Message); revisar = UnityEngine.Time.time + 3f; }
        }
        internal static bool Frenar() { if (Activa) Frenadas++; return !Activa; }
    }
    [HarmonyPatch(typeof(YandereMoodController), nameof(YandereMoodController.SwitchSaikoState))] static class FrenaAnimo { static bool Prefix(SaikoState state) => state != SaikoState.Yandere || Furia.Frenar(); }
    [HarmonyPatch(typeof(YandereController), nameof(YandereController.SwitchSaikoState))] static class FrenaCambio { static bool Prefix(YandereController __instance) => __instance.mood == null || __instance.mood.saikoState != SaikoState.Yangire || Furia.Frenar(); }
    [HarmonyPatch(typeof(YandereController), nameof(YandereController.CalmSaiko))] static class FrenaCaricia { static bool Prefix() => Furia.Frenar(); }
    [HarmonyPatch(typeof(YandereController), nameof(YandereController.CalmSaikoToYandere))] static class FrenaCalma1 { static bool Prefix() => Furia.Frenar(); }
    [HarmonyPatch(typeof(YandereController), nameof(YandereController.CalmSaikoToYandereForce))] static class FrenaCalma2 { static bool Prefix() => Furia.Frenar(); }
    [HarmonyPatch(typeof(YandereController), nameof(YandereController.CalmSaikoToYandereActingForce))] static class FrenaCalma3 { static bool Prefix() => Furia.Frenar(); }
    [HarmonyPatch(typeof(YandereController), nameof(YandereController.GoTakeRest))] static class FrenaDescanso { static bool Prefix() => Furia.Frenar(); }
    [HarmonyPatch(typeof(YandereController), nameof(YandereController.SaikoRunningTired))] static class FrenaCansancio { static bool Prefix() => Furia.Frenar(); }
    [HarmonyPatch(typeof(YandereController), nameof(YandereController.GoToWaitForPlayerToSleepPosition))] static class FrenaEspera { static bool Prefix() => Furia.Frenar(); }
    [HarmonyPatch(typeof(YandereController), nameof(YandereController.CanTakeRest))] static class NoDescansa { static bool Prefix(ref bool __result) { if (!Furia.Activa) return true; __result = false; return false; } }
    // en vez de pararse a tu espalda a esperar para asustarte, se lanza
    [HarmonyPatch(typeof(YandereController), nameof(YandereController.ScarePlayer))] static class NoAsusta { static bool Prefix(YandereController __instance) { if (!Furia.Activa) return true; __instance.DetectPlayerWithCrazy(false); return false; } }
    // al atraparte no hay patada de perdón ni juego de manos: ataca de verdad
    [HarmonyPatch(typeof(YandereController), nameof(YandereController.KillPlayerFromFront))] static class NoPerdona { static void Prefix(ref bool bypassMercy) { if (Furia.Activa) bypassMercy = true; } }
    [HarmonyPatch(typeof(YandereController), nameof(YandereController.LetsPlayRPS))] static class NoJuega { static bool Prefix(YandereController __instance) { if (Furia.Frenar()) return true; __instance.KillPlayerFromFront(KillType.StabNeck, true, true); return false; } }
}
