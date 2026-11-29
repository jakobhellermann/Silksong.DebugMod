#if HK1221_OR_OLDER
using Modding;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DebugMod;

// Static view of the instance hooks of the Modding API before 1.3.1.5
internal static class ModHooks
{
    public static event AfterSavegameLoadHandler AfterSavegameLoadHook
    {
        add => Modding.ModHooks.Instance.AfterSavegameLoadHook += value;
        remove => Modding.ModHooks.Instance.AfterSavegameLoadHook -= value;
    }

    public static event VoidHandler BeforePlayerDeadHook
    {
        add => Modding.ModHooks.Instance.BeforePlayerDeadHook += value;
        remove => Modding.ModHooks.Instance.BeforePlayerDeadHook -= value;
    }

    public static event BeforeSceneLoadHandler BeforeSceneLoadHook
    {
        add => Modding.ModHooks.Instance.BeforeSceneLoadHook += value;
        remove => Modding.ModHooks.Instance.BeforeSceneLoadHook -= value;
    }

    public static event ColliderCreateHandler ColliderCreateHook
    {
        add => Modding.ModHooks.Instance.ColliderCreateHook += value;
        remove => Modding.ModHooks.Instance.ColliderCreateHook -= value;
    }

    public static event CursorHandler CursorHook
    {
        add => Modding.ModHooks.Instance.CursorHook += value;
        remove => Modding.ModHooks.Instance.CursorHook -= value;
    }

    public static event NewGameHandler NewGameHook
    {
        add => Modding.ModHooks.Instance.NewGameHook += value;
        remove => Modding.ModHooks.Instance.NewGameHook -= value;
    }

    public delegate int GetIntProxy(string name, int orig);

    private static readonly Dictionary<GetIntProxy, Modding.GetIntProxy> getPlayerIntHandlers = [];

    // The hook of 1.2.2.1 replaces the value instead of receiving the original one
    public static event GetIntProxy GetPlayerIntHook
    {
        add
        {
            Modding.GetIntProxy handler = name => value(name, PlayerData.instance.GetIntInternal(name));
            getPlayerIntHandlers.Add(value, handler);
            Modding.ModHooks.Instance.GetPlayerIntHook += handler;
        }
        remove
        {
            Modding.ModHooks.Instance.GetPlayerIntHook -= getPlayerIntHandlers[value];
            getPlayerIntHandlers.Remove(value);
        }
    }

    public static IMod GetMod(string name) => ModLoader.LoadedMods.Find(mod => mod.GetName() == name);

    public static event TakeHealthProxy TakeHealthHook
    {
        add => Modding.ModHooks.Instance.TakeHealthHook += value;
        remove => Modding.ModHooks.Instance.TakeHealthHook -= value;
    }

    private static event Action finishedLoadingModsHook;
    private static CoroutineHost coroutineHost;

    private class CoroutineHost : MonoBehaviour;

    public static event Action FinishedLoadingModsHook
    {
        add
        {
            if (ModLoader.Loaded)
            {
                value();
                return;
            }

            finishedLoadingModsHook += value;
            if (!coroutineHost)
            {
                coroutineHost = new GameObject(nameof(FinishedLoadingModsHook)).AddComponent<CoroutineHost>();
                Object.DontDestroyOnLoad(coroutineHost.gameObject);
                coroutineHost.StartCoroutine(WaitForMods());
            }
        }
        remove => finishedLoadingModsHook -= value;
    }

    private static IEnumerator WaitForMods()
    {
        yield return new WaitUntil(() => ModLoader.Loaded);
        finishedLoadingModsHook?.Invoke();
        Object.Destroy(coroutineHost.gameObject);
    }
}
#endif
