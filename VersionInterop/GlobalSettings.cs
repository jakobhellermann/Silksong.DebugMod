#if HK1221_OR_OLDER
using DebugMod.Helpers;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// ReSharper disable once CheckNamespace
namespace Modding
{
    // https://github.com/hk-modding/api/blob/master/Assembly-CSharp/ModSaveData.cs
    public interface IGlobalSettings<S>
    {
        void OnLoadGlobal(S s);

        S OnSaveGlobal();
    }

    // https://github.com/hk-modding/api/blob/master/Assembly-CSharp/IMenuMod.cs
    // The 1.2.2.1 Modding API has no mod menus, so the entries are never shown.
    public interface IMenuMod
    {
        bool ToggleButtonInsideMenu { get; }

        List<MenuEntry> GetMenuData(MenuEntry? toggleButtonEntry);

        public struct MenuEntry
        {
            public string Name;
            public string Description;
            public string[] Values;
            public Action<int> Saver;
            public Func<int> Loader;
        }
    }
}

namespace DebugMod
{
    // The 1.2.2.1 Modding API never calls IGlobalSettings
    internal static class GlobalSettingsPolyfill
    {
        private static string SettingsPath<S>(Modding.IGlobalSettings<S> mod) =>
            Path.Combine(Application.persistentDataPath, $"{mod.GetType().Name}.GlobalSettings.json");

        public static void LoadGlobalSettings<S>(this Modding.IGlobalSettings<S> mod)
        {
            string path = SettingsPath(mod);
            if (!File.Exists(path)) return;

            mod.OnLoadGlobal(JsonUtil.FromJson<S>(File.ReadAllText(path)));
        }

        public static void SaveGlobalSettings<S>(this Modding.IGlobalSettings<S> mod)
        {
            File.WriteAllText(SettingsPath(mod), JsonUtil.ToJson(mod.OnSaveGlobal()));
        }
    }
}
#endif
