using DebugMod.Helpers;
using DebugMod.SaveStates;
using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using System.Reflection.Emit;
using UnityEngine;

namespace DebugMod.Patches;

[HarmonyPatch]
public static partial class BasePatches
{
    // Save coroutines so they can be forcibly stopped
    #region coroutine hooks

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.Invulnerable))]
    [HarmonyPostfix]
    private static void OnInvulnerable(HeroController __instance, IEnumerator __result)
    {
        DebugMod.CurrentInvulnCoro = __result;
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.PlayerDead))]
    [HarmonyPostfix]
    private static void OnPlayerDead(IEnumerator __result)
    {
        DebugMod.CurrentPlayerDeadCoro = __result;
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.PlayerDeadFromHazard))]
    [HarmonyPostfix]
    private static void OnPlayerDeadFromHazard(IEnumerator __result)
    {
        DebugMod.CurrentPlayerDeadFromHazardCoro = __result;
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.Die))]
    [HarmonyPostfix]
    private static void OnDie(IEnumerator __result)
    {
        DebugMod.CurrentDieCoro = __result;
    }

    [HarmonyPatch(typeof(HeroController), nameof(HeroController.HazardRespawn))]
    [HarmonyPostfix]
    private static IEnumerator OnHazardRespawn(IEnumerator __result, HeroController __instance)
    {
        // Simply calling StopCoroutine() doesn't seem to work, but luckily this mess does
        IEnumerator Routine()
        {
            bool savestated = false;

            void SavestateHook(SaveState _)
            {
                savestated = true;
            }

            SaveState.BeforeLoad += SavestateHook;

            try
            {
                while (__result.MoveNext())
                {
                    if (savestated)
                    {
                        HeroController.instance.cState.hazardRespawning = false;
                        HeroController.instance.rb2d.interpolation = RigidbodyInterpolation2D.Interpolate;
                        HeroController.instance.FinishedEnteringScene(setHazardMarker: false);
                        yield break;
                    }
                    yield return __result.Current;
                }
            }
            finally
            {
                SaveState.BeforeLoad -= SavestateHook;
            }
        }

        return Routine();
    }

    #endregion

    #region SceneWatcher

    [HarmonyPatch(typeof(CustomSceneManager), nameof(CustomSceneManager.Start))]
    [HarmonyPostfix]
    private static void OnCustomSceneManagerStart(CustomSceneManager __instance)
    {
        SceneWatcher.OnSceneStart(__instance.gameObject.scene);
    }

#if HK1221_OR_OLDER
    [HarmonyPatch(typeof(HeroController), nameof(HeroController.FinishedEnteringScene))]
    [HarmonyPostfix]
    private static void FinishedEnteringScene()
    {
        SceneWatcher.LoadedSceneInfo.activeInfo = null;
    }

#endif
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.UpdateSceneName))]
    [HarmonyPrefix]
    public static bool UpdateSceneNameOverride(GameManager __instance)
    {
        if (SceneWatcher.LoadedSceneInfo.activeInfo != null)
        {
            string activeScene = SceneWatcher.LoadedSceneInfo.activeInfo.activeSceneWhenLoaded;

            __instance.sceneName = activeScene;

            return false;
        }

        return true;
    }

    #endregion

    // 1.2.2.1 has no FindEntryPoint and already places dreamGate entries via EnterSceneNoGate
#if !HK1221_OR_OLDER
    // Bring back dream gate transitions >:(
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.FindEntryPoint))]
    [HarmonyPrefix]
    private static bool FindEntryPoint(GameManager __instance, ref Vector2? __result, string entryPointName)
    {
        if (entryPointName == "dreamGate" && !__instance.RespawningHero)
        {
            __result = HeroController.instance.gameObject.transform.position;
            return false;
        }

        return true;
    }
#endif

    // Prevent objects in the previous scene overwriting scene data when unloading
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.SaveLevelState))]
    [HarmonyPrefix]
    private static bool SaveLevelState()
    {
        return SaveState.loadingSavestate == null;
    }

}