using Modding;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace DebugMod.Helpers;

internal static class Localization
{
    private static readonly List<string> sheets = [$"Mods.{DebugMod.Id}"];
    private static Dictionary<string, string> fallbackSheet;

    internal static Dictionary<string, string> FallbackSheet
    {
        get
        {
            if (fallbackSheet == null)
            {
                LoadFallbackSheet();
            }

            return fallbackSheet ?? [];
        }
    }

    private static void LoadFallbackSheet()
    {
        string location = typeof(DebugMod).Assembly.Location;
#if !HK1221_OR_OLDER
        if (string.IsNullOrEmpty(location))
        {
            location = HotReloadedAssemblyLocation();
        }
#endif

        try
        {
            string path = Path.Combine(Path.GetDirectoryName(location), "languages", "en.json");
            Dictionary<string, object> dictionary = JsonUtil.FromJson<Dictionary<string, object>>(File.ReadAllText(path));

            fallbackSheet = [];
            foreach (KeyValuePair<string, object> pair in dictionary)
            {
                fallbackSheet.Add(pair.Key, (string)pair.Value);
            }
        }
        catch (Exception e)
        {
            DebugMod.LogError($"Could not load fallback sheet: {e}");
            fallbackSheet = [];
        }
    }

#if !HK1221_OR_OLDER
    // HACK: assemblies hot reloaded by the Modding API are loaded from memory, so their path is only known to the ModLoader
    private static string HotReloadedAssemblyLocation()
    {
        FieldInfo field = typeof(ModLoader).GetField("ModInstancesByAssembly", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new MissingFieldException(nameof(ModLoader), "ModInstancesByAssembly");
        var modsByAssembly = (Dictionary<string, List<ModLoader.ModInstance>>)field.GetValue(null);
        foreach (KeyValuePair<string, List<ModLoader.ModInstance>> pair in modsByAssembly)
        {
            if (pair.Value.Any(mod => mod.Mod == DebugMod.instance))
            {
                return pair.Key;
            }
        }

        throw new InvalidOperationException("Could not find the assembly location of DebugMod");
    }
#endif

    internal static string Get(string key)
    {
        // TODO(port): backport I18N for HK, until then only the english fallback sheet is used

        if (FallbackSheet.TryGetValue(key, out string value))
        {
            return value;
        }

        DebugMod.LogError($"'{key}' is not a valid key in the language sheet.");
        return key;
    }

    internal static void AddSheet(string sheet)
    {
        sheets.Add(sheet);
    }
}