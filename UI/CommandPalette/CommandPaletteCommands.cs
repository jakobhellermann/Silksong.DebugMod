using DebugMod.Helpers;
using DebugMod.Keybinds;
using DebugMod.SaveStates;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DebugMod.UI.CommandPalette;

public static class CommandPaletteCommands
{
    public static void Initialize()
    {
        CommandPaletteRegistry registry = DebugMod.CommandPaletteRegistry;

        foreach (var category in DebugMod.bindActions.Values.GroupBy(action => action.Category))
        {
            registry.RegisterSubmenu(
                () => Localization.Get(category.Key),
                () => category.Where(action => !action.IsHeld)
                    .Select<BindAction, CommandPaletteItem>(action => new CommandPaletteItem.ActionItem(action.LocalizeName, action.Invoke))
            );
        }

        registry.RegisterSubmenu(() => Localization.Get("COMMANDPALETTE_SAVESTATE_FILES"), FileSavestates);
        registry.RegisterSubmenu(() => Localization.Get("COMMANDPALETTE_WARP"), TeleportPoints);
    }

    #region Teleport

    private static readonly Lazy<Dictionary<string, List<string>>> scenesByArea =
        new(() => JsonUtil.Deserialize<Dictionary<string, List<string>>>("DebugMod.Resources.scenes_by_area.jsonc"));

    private static readonly string[] sceneBlacklist = [];

#if HK1578_OR_OLDER
    private static readonly Lazy<Dictionary<string, List<string>>> transitionGates =
        new(() => JsonUtil.Deserialize<Dictionary<string, List<string>>>("DebugMod.Resources.transition_gates.jsonc"));
#endif

    private static IEnumerable<CommandPaletteItem> TeleportPoints()
    {
#if HK1578_OR_OLDER
        Dictionary<string, List<string>> gatesByScene = transitionGates.Value
            .Where(kv => Application.CanStreamedLevelBeLoaded(kv.Key))
            .ToDictionary(kv => kv.Key, kv => kv.Value);
#else
        Dictionary<string, SceneTeleportMap.SceneInfo> teleportMap = SceneTeleportMap.GetTeleportMap();
        if (teleportMap == null) yield break;
        Dictionary<string, List<string>> gatesByScene = teleportMap.ToDictionary(kv => kv.Key, kv => kv.Value.TransitionGates);
#endif

        HashSet<string> uncategorizedScenes = [..gatesByScene.Keys];

        foreach ((string area, List<string> scenes) in scenesByArea.Value)
        {
            List<string> toAdd = [.. scenes.Where(gatesByScene.ContainsKey)];
            if (toAdd.Count == 0) continue;
            
            foreach (string scene in toAdd)
            {
                if (!uncategorizedScenes.Contains(scene)) { continue; }
                uncategorizedScenes.Remove(scene);
            }
            
            yield return new CommandPaletteItem.SubmenuItem(area, () => toAdd.Select<string, CommandPaletteItem>(scene =>
                new CommandPaletteItem.SubmenuItem(
                    scene,
                    () => gatesByScene[scene].OrderBy(g => g).Select<string, CommandPaletteItem>(gate =>
                        new CommandPaletteItem.ActionItem(gate, () => GameManager.instance.StartCoroutine(Teleport(scene, gate)))),
                    searchChildren: false
                )));
        }
        
        foreach (string scene in sceneBlacklist) uncategorizedScenes.Remove(scene);
        uncategorizedScenes.RemoveWhere(scene => gatesByScene[scene].Count == 0);
        
        // When a DLC releases, accept any scenes we don't yet know about to remain searchable
        if (uncategorizedScenes.Count > 0)
        {
            uncategorizedScenes = [.. uncategorizedScenes.OrderBy(scene => scene)];
            
            DebugMod.LogDebug($"Uncategorized scenes found: [{string.Join(", ", uncategorizedScenes)}]"); 
            
            yield return new CommandPaletteItem.SubmenuItem("Uncategorized", () => uncategorizedScenes.Select<string, CommandPaletteItem>(scene =>
                new CommandPaletteItem.SubmenuItem(
                    scene,
                    () => gatesByScene[scene].OrderBy(g => g).Select<string, CommandPaletteItem>(gate =>
                        new CommandPaletteItem.ActionItem(gate, () => GameManager.instance.StartCoroutine(Teleport(scene, gate)))),
                    searchChildren: false
            )));
        }
    }

    private static IEnumerator Teleport(string scene, string gate)
    {
        if (UIManager.instance.uiState.ToString() == "PAUSED")
            yield return GameManager.instance.PauseGameToggle();
        
        GameManager.instance.BeginSceneTransition(new GameManager.SceneLoadInfo
        {
            SceneName = scene,
            EntryGateName = gate,
        });
    }

    #endregion

    #region Savestates

    private static IEnumerable<CommandPaletteItem> FileSavestates()
    {
        foreach (SaveState state in SaveStateManager.AllSavestates)
        {
            SaveState snapshot = new() { data = state.data.DeepCopy() };
            yield return new CommandPaletteItem.ActionItem(state.ToString(), () =>
            {
                SaveStateManager.SetQuickState(snapshot);
                SaveStateManager.LoadState(SaveStateManager.GetQuickState());
            });
        }
    }

    #endregion
}
