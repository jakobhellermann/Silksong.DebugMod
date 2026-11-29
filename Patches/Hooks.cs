using HarmonyLib;
using Modding;
using UnityEngine;

namespace DebugMod.Patches;

[HarmonyPatch]
public static partial class BasePatches
{
    internal static void AddHooks()
    {
        ModHooks.AfterSavegameLoadHook += OnAfterSavegameLoad;
        ModHooks.NewGameHook += DebugMod.LoadCharacter;
        ModHooks.BeforePlayerDeadHook += OnBeforePlayerDead;
        ModHooks.BeforeSceneLoadHook += OnBeforeSceneLoad;
        ModHooks.FinishedLoadingModsHook += DebugMod.OnFinishedLoadingMods;
        ModHooks.TakeHealthHook += OnTakeHealth;
        ModHooks.GetPlayerIntHook += OnGetPlayerInt;
        ModHooks.ColliderCreateHook += OnColliderCreate;
#if HK1578_OR_OLDER
        ModHooks.CursorHook += OnCursor;
#endif
    }

    internal static void RemoveHooks()
    {
        ModHooks.AfterSavegameLoadHook -= OnAfterSavegameLoad;
        ModHooks.NewGameHook -= DebugMod.LoadCharacter;
        ModHooks.BeforePlayerDeadHook -= OnBeforePlayerDead;
        ModHooks.BeforeSceneLoadHook -= OnBeforeSceneLoad;
        ModHooks.FinishedLoadingModsHook -= DebugMod.OnFinishedLoadingMods;
        ModHooks.TakeHealthHook -= OnTakeHealth;
        ModHooks.GetPlayerIntHook -= OnGetPlayerInt;
        ModHooks.ColliderCreateHook -= OnColliderCreate;
#if HK1578_OR_OLDER
        ModHooks.CursorHook -= OnCursor;
#endif
    }

    private static void OnAfterSavegameLoad(SaveGameData saveGameData)
    {
        DebugMod.LoadCharacter();
    }

    private static void OnBeforePlayerDead()
    {
        DebugMod.LogConsole("Hero death detected");
        DebugMod.LogConsole($"\tGame playtime: {PlayerData.instance.playTime}");
        DebugMod.LogConsole($"\tRespawn scene: {PlayerData.instance.respawnScene}");
        DebugMod.LogConsole($"\tShade scene: {PlayerData.instance.shadeScene}");
        DebugMod.LogConsole($"\tShade geo: {PlayerData.instance.geoPool}");
    }

    private static string OnBeforeSceneLoad(string sceneName)
    {
        DebugMod.OnLevelUnload();
        return sceneName;
    }

    // TODO(port/1.2.2.1) last hit tracking
#if !HK1221_OR_OLDER
    [HarmonyPatch(typeof(HealthManager), nameof(HealthManager.TakeDamage))]
    [HarmonyPrefix]
    private static void TakeDamage(HealthManager __instance, HitInstance hitInstance)
    {
        DebugMod.lastHit = hitInstance;
        DebugMod.lastDamage = __instance.damageOverride ? 1 : Mathf.RoundToInt(hitInstance.DamageDealt * hitInstance.Multiplier);
    }
#endif
}
