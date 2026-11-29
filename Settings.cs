using DebugMod.Helpers;
using DebugMod.Keybinds;
using DebugMod.MonoBehaviours;
using DebugMod.UI;
using Modding;
using System;
using System.Collections.Generic;
#if !HK1221_OR_OLDER
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
#endif

namespace DebugMod;

public class Settings
{
    public Dictionary<string, Binding> binds = new();

    private string lastLoadedPack = "";
    private string mainPanelCurrentTab;
    private int showHitBoxes;
    private bool showCursorWhileUnpaused;
    private bool loadSavestateOnDeath;

    private bool mainPanelVisible = true;
    private bool enemiesPanelVisible = true;
    private bool consoleVisible = true;
    private bool infoPanelVisible = true;
    private bool saveStatePanelVisible = true;
    private bool saveStatePanelExpanded = false;

    private bool logUnityExceptions = true;
    private bool noclipGivesInvincibility = true;

    private float noclipSpeedModifier = 1f;
    private bool altInfoPanel;
    private bool expandedInfoPanel;
    private float fastForwardMultiplier = 4f;

    private bool disableBossHpBars;
    
    private bool safeSavestateLoading;
    private bool savestateNumpadKeys;

    private LanguageSetting language;

    public string LastLoadedPack
    {
        get => lastLoadedPack;
        set
        {
            lastLoadedPack = value;
            DebugMod.SaveSettings();
        }
    }

    public string MainPanelCurrentTab
    {
        get => mainPanelCurrentTab;
        set
        {
            mainPanelCurrentTab = value;
            DebugMod.SaveSettings();
        }
    }

    public int ShowHitBoxes
    {
        get => showHitBoxes;
        set
        {
            showHitBoxes = value;
            DebugMod.SaveSettings();
        }
    }

    public bool ShowCursorWhileUnpaused
    {
        get => showCursorWhileUnpaused;
        set
        {
            showCursorWhileUnpaused = value;
            DebugMod.SaveSettings();
        }
    }

    public bool LoadSavestateOnDeath
    {
        get => loadSavestateOnDeath;
        set
        {
            loadSavestateOnDeath = value;
            DebugMod.SaveSettings();
        }
    }

    public bool MainPanelVisible
    {
        get => mainPanelVisible;
        set
        {
            mainPanelVisible = value;
            DebugMod.SaveSettings();
        }
    }

    public bool EnemiesPanelVisible
    {
        get => enemiesPanelVisible;
        set
        {
            enemiesPanelVisible = value;
            DebugMod.SaveSettings();
        }
    }

    public bool ConsoleVisible
    {
        get => consoleVisible;
        set
        {
            consoleVisible = value;
            DebugMod.SaveSettings();
        }
    }

    public bool InfoPanelVisible
    {
        get => infoPanelVisible;
        set
        {
            infoPanelVisible = value;
            DebugMod.SaveSettings();
        }
    }

    public bool SaveStatePanelVisible
    {
        get => saveStatePanelVisible;
        set
        {
            saveStatePanelVisible = value;
            DebugMod.SaveSettings();
        }
    }

    public bool SaveStatePanelExpanded
    {
        get => saveStatePanelExpanded;
        set
        {
            saveStatePanelExpanded = value;
            DebugMod.SaveSettings();
        }
    }

    public bool LogUnityExceptions
    {
        get => logUnityExceptions;
        set
        {
            logUnityExceptions = value;
            DebugMod.SaveSettings();
        }
    }

    public bool NoclipGivesInvincibility
    {
        get => noclipGivesInvincibility;
        set
        {
            noclipGivesInvincibility = value;
            DebugMod.SaveSettings();
        }
    }

    public float NoClipSpeedModifier
    {
        get => noclipSpeedModifier;
        set
        {
            noclipSpeedModifier = value;
            DebugMod.SaveSettings();
        }
    }

    public bool AltInfoPanel
    {
        get => altInfoPanel;
        set
        {
            altInfoPanel = value;
            DebugMod.SaveSettings();
        }
    }

    public bool ExpandedInfoPanel
    {
        get => expandedInfoPanel;
        set
        {
            expandedInfoPanel = value;
            DebugMod.SaveSettings();
        }
    }

    public float FastForwardMultiplier
    {
        get => fastForwardMultiplier;
        set
        {
            fastForwardMultiplier = value;
            DebugMod.SaveSettings();
        }
    }

    public bool DisableBossHpBars
    {
        get => disableBossHpBars;
        set
        {
            disableBossHpBars = value;
            DebugMod.SaveSettings();
        }
    }

    public bool SafeSaveStateLoading
    {
        get => safeSavestateLoading;
        set
        {
            safeSavestateLoading = value;
            DebugMod.SaveSettings();
        }
    }

    public bool SavestateNumpadKeys
    {
        get => savestateNumpadKeys;
        set
        {
            savestateNumpadKeys = value;
            DebugMod.SaveSettings();
        }
    }

#if !HK1221_OR_OLDER
    [JsonConverter(typeof(StringEnumConverter))]
#endif
    public LanguageSetting Language
    {
        get => language;
        set
        {
            language = value;
            DebugMod.SaveSettings();
        }
    }
    
    private IMenuMod.MenuEntry EnumMenuEntry<T>(string name, string description,
        Func<Settings, T> get, Action<Settings, T> set, Action apply = null) where T : Enum
    {
        return new()
        {
            Name = name,
            Description = description,
            Values = Enum.GetNames(typeof(T)),
            Saver = opt =>
            {
                set(this, (T)Enum.ToObject(typeof(T), opt));
                apply?.Invoke();
            },
            Loader = () => Convert.ToInt32(get(this)),
        };
    }

    private IMenuMod.MenuEntry BoolMenuEntry(string name, string description,
        Func<Settings, bool> get, Action<Settings, bool> set, Action apply = null) {
        return new() {
            Name = name,
            Description = description,
            Values = [ "No", "Yes" ],
            Saver = opt =>
            {
                set(this, opt == 1);
                apply?.Invoke();
            },
            Loader = () => get(this) ? 1 : 0,
        };
    }

    public List<IMenuMod.MenuEntry> GetMenuData(IMenuMod.MenuEntry toggleButtonEntry)
    {
        return
        [
            toggleButtonEntry,
            EnumMenuEntry("Language", "Language override for DebugMod's UI.",
                g => g.Language, (g, v) => g.Language = v),
            // TODO: "Toggle All UI Keybind": "Press this key to toggle DebugMod's UI."
            // TODO: "Toggle Command Palette Keybind": "Press this key to toggle the command palette."
            // TODO: "Noclip Speed Multiplier": "You can also hold shift in noclip to get an additional 2x multiplier."
            BoolMenuEntry("Alternate Info Panel Style", "Adds some decoration to the info panel.",
                s => s.AltInfoPanel, (s, v) => s.AltInfoPanel = v, RebuildInfoPanel),
            BoolMenuEntry("Expanded Info Panel", "Shows additional niche info on the info panel.",
                s => s.ExpandedInfoPanel, (s, v) => s.ExpandedInfoPanel = v, RebuildInfoPanel),
            // TODO: "Fast-Forward Multiplier": "The time scale used when fast-forward is active."
            BoolMenuEntry("Disable Boss HP Bars", "Make bosses use the default HP bar.",
                s => s.DisableBossHpBars, (s, v) => s.DisableBossHpBars = v, RebuildHpBars),
            BoolMenuEntry("Safe Savestate Loading", "Fixes some obscure issues for savestates, but makes loading take longer.",
                s => s.SafeSaveStateLoading, (s, v) => s.SafeSaveStateLoading = v),
            BoolMenuEntry("Savestate Numpad Keys", "Whether to select savestates using the numpad instead of the regular number keys.",
                s => s.SavestateNumpadKeys, (s, v) => s.SavestateNumpadKeys = v),
        ];
    }

    private static void RebuildInfoPanel()
    {
        InfoPanel.Instance.Destroy();
        InfoPanel.BuildPanel();
    }

    private static void RebuildHpBars()
    {
        foreach (EnemyHandle enemy in EnemiesPanel.enemyPool)
        {
            enemy.DestroyUI();
        }
    }
}