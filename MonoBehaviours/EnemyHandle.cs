using DebugMod.Helpers;
using DebugMod.UI;
using DebugMod.UI.Canvas;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Bounds = UnityEngine.Bounds;
using USceneManager = UnityEngine.SceneManagement.SceneManager;

namespace DebugMod.MonoBehaviours;
#nullable enable

public class EnemyHandle : MonoBehaviour
{
    private static int BarWidth => UICommon.ScaleWidth(150);
    private static int BarHeight => UICommon.ScaleHeight(32);
    private static int BossBarWidth => UICommon.ScaleWidth(900);
    private static int BossNameHeight => UICommon.ScaleHeight(30);
    private static int BossNameTextSize => UICommon.ScaleHeight(18);
    private static int BossNameOffset => BossNameHeight + 2;

    private static List<EnemyHandle> bosses = [];

#if !HK1221_OR_OLDER
    private HealthManager hm;
#endif
    private tk2dSprite? sprite;
    private BoxCollider2D collider;
    private CanvasPanel? hpBar;
    private Texture2D? barTexture;
    private Texture2D? yellowBarTexture;
    private int maxHP;
    private bool maxHPSet;
    private bool isBoss;

    private int lastHealth;
    private int damageCounter;
    private int decayingDamageCounter;
    private float lastDamageTime;

    private PlayMakerFSM? staggerFsm;

#if HK1221_OR_OLDER
    // TODO(port/1.2.2.1): HealthManager
    public int HP
    {
        get => throw new NotImplementedException();
        set => throw new NotImplementedException();
    }
#else
    public int HP
    {
        get => hm.hp;
        set => hm.hp = value;
    }
#endif

    public int MaxHP => maxHP;
    public string Name => gameObject.name;

    public void Awake()
    {
#if !HK1221_OR_OLDER
        hm = GetComponent<HealthManager>();
#endif
        sprite = GetComponent<tk2dSprite>();
        collider = GetComponent<BoxCollider2D>();

        staggerFsm = gameObject.GetTemplatedFsm("stun_control");

        if (!EnemiesPanel.enemyPool.Contains(this))
        {
            EnemiesPanel.enemyPool.Add(this);
        }
    }

    public void OnDestroy()
    {
        EnemiesPanel.enemyPool.Remove(this);
        DestroyUI();
    }

    public void OnEnable() => Awake();
    public void OnDisable() => OnDestroy();

    public void DestroyUI()
    {
        hpBar?.Destroy();
        hpBar = null;
        bosses.Remove(this);
    }

    public void Update()
    {
        if (!EnemiesPanel.ActivelyUpdating())
        {
            hpBar?.ActiveSelf = false;
            return;
        }

        if (HP < 0 || HP > 9999)
        {
            maxHPSet = false;
            if (HP >= 0)
            {
                maxHP = HP;
            }
        }
        // The third check is to differentiate FSMs that temporarily set
        // the boss HP to 9999 from the debug mod "infinite health" button
        else if (!maxHPSet || maxHP < HP || HP < 5000 && maxHP >= 9000)
        {
            maxHP = HP;
            maxHPSet = true;
        }

        if (EnemiesPanel.hpBars)
        {
            if (hpBar == null)
            {
                string normalizedName = gameObject.name.Replace("(Clone)", "");
                string bossDisplayName = "";

                foreach ((string displayName, string sceneName, string goName) in bossPatterns)
                {
                    if (normalizedName == goName && USceneManager.GetSceneByName(sceneName).isLoaded)
                    {
                        isBoss = !DebugMod.settings.DisableBossHpBars;
                        bossDisplayName = displayName;
                        break;
                    }
                }

                barTexture = new Texture2D(1, 1);
                barTexture.SetPixel(0, 0, Color.red.SetAlpha(0.5f));
                barTexture.Apply();

                hpBar = new CanvasPanel($"{gameObject.name} HP Bar");
                hpBar.Size = new Vector2(isBoss ? BossBarWidth : BarWidth, BarHeight);

                CanvasImage bar = hpBar.Add(new CanvasImage("Bar"));
                bar.SetImage(barTexture);

                if (isBoss)
                {
                    CanvasText bossName = hpBar.Add(new CanvasText("BossName"));
                    bossName.LocalPosition = new Vector2(0, -BossNameOffset);
                    bossName.Size = new Vector2(hpBar.Size.x, BossNameHeight);
                    bossName.FontSize = BossNameTextSize;
                    bossName.Alignment = TextAnchor.LowerCenter;
                    bossName.Text = bossDisplayName;
                    bossName.DropShadow = true;

                    CanvasText damageCounterText = hpBar.Add(new CanvasText("DamageCounter"));
                    damageCounterText.LocalPosition = new Vector2(0, -BossNameOffset);
                    damageCounterText.Size = new Vector2(hpBar.Size.x, BossNameHeight);
                    damageCounterText.FontSize = BossNameTextSize;
                    damageCounterText.Alignment = TextAnchor.LowerRight;
                    damageCounterText.DropShadow = true;

                    yellowBarTexture = new Texture2D(1, 1);
                    yellowBarTexture.SetPixel(0, 0, Color.yellow.SetAlpha(0.5f));
                    yellowBarTexture.Apply();

                    CanvasImage recentDamage = hpBar.Add(new CanvasImage("RecentDamage"));
                    recentDamage.SetImage(yellowBarTexture);
                }

                CanvasText text = hpBar.Add(new CanvasText("HP"));
                text.Size = hpBar.Size;
                text.FontSize = UICommon.ScaleHeight(20);
                text.Alignment = TextAnchor.MiddleCenter;
                text.DropShadow = true;

                CanvasBorder border = hpBar.Add(new CanvasBorder("Border"));
                border.Size = hpBar.Size;
                border.Thickness = 2;

                if (staggerFsm != null)
                {
                    CanvasText staggerText = hpBar.Add(new CanvasText("Combo"));
                    staggerText.LocalPosition = new Vector2(0, -BossNameOffset);
                    staggerText.Size = new Vector2(hpBar.Size.x, BossNameHeight);
                    staggerText.Text = GetStaggerText();
                    staggerText.FontSize = BossNameTextSize;
                    staggerText.Alignment = TextAnchor.LowerLeft;
                    staggerText.DropShadow = true;
                }

                hpBar.Build();

                // Move HP bar behind UI
                hpBar.GameObject.transform.SetAsFirstSibling();

                if (isBoss) bosses.Add(this);
            }

            Vector2 barPos = transform.position;

            if (isBoss)
            {
                int bossIndex = bosses.IndexOf(this);
                if (bossIndex == -1) bossIndex = 0;

                barPos.x = (Screen.width - hpBar.Size.x) / 2f;
                barPos.y = Screen.height - UICommon.ScreenMargin - hpBar.Size.y * (bossIndex + 1) - BossNameHeight * bossIndex;

                // Values were found by scrubbing through Elden Ring boss fight footage frame by frame.
                // The decay percent was originally 2%, but was lowered to adjust for Silksong's combat.
                float recentDamageDecayPercent = 0.005f; // per frame on 60fps
                float recentDamageDecayDelay = 0.7f;
                float damageCounterResetDelay = 2f;

                int damage = lastHealth - HP;
                if (damage > 0 && damage < 5000)
                {
                    damageCounter += damage;
                    lastDamageTime = Time.realtimeSinceStartup;

                    if (damage > MaxHP * recentDamageDecayPercent || decayingDamageCounter > 0)
                    {
                        decayingDamageCounter += damage;
                        decayingDamageCounter = Math.Min(decayingDamageCounter, MaxHP - HP);
                    }
                }
                else if (damage < 0)
                {
                    // Otherwise it would look like the boss had more health than they actually did
                    decayingDamageCounter = 0;
                }
                lastHealth = HP;

                if (Time.realtimeSinceStartup - lastDamageTime > damageCounterResetDelay)
                {
                    damageCounter = 0;
                }

                if (Time.realtimeSinceStartup - lastDamageTime > recentDamageDecayDelay)
                {
                    decayingDamageCounter -= Math.Max(1, Mathf.RoundToInt(MaxHP * recentDamageDecayPercent * 60 * Time.unscaledDeltaTime));
                    decayingDamageCounter = Math.Max(0, decayingDamageCounter);
                }

                hpBar.Get<CanvasImage>("RecentDamage").LocalPosition = new(hpBar.Size.x * Mathf.Clamp01(HP / (float)MaxHP), 0);
                hpBar.Get<CanvasImage>("RecentDamage").Size = new Vector2(hpBar.Size.x * Mathf.Clamp01(decayingDamageCounter / (float)MaxHP), BarHeight);

                hpBar.Get<CanvasText>("DamageCounter").Text = damageCounter > 0 ? damageCounter.ToString() : "";
            }
            else
            {
                Bounds bounds = sprite?.GetBounds() ?? collider?.bounds ?? new(transform.position, new Vector3(1, 1, 0));
                barPos.y += (bounds.max.y - bounds.min.y) / 2f;

                // Alternative method which is smoother, but looks worse for very short or tall enemies:
                //if (collider) barPos.y += collider.size.y + collider.offset.y;

                if (Camera.main) barPos = Camera.main.WorldToScreenPoint(barPos);

                barPos.x -= BarWidth / 2f;
                barPos.y = Screen.height - barPos.y - hpBar.Size.y;
            }

            hpBar.LocalPosition = barPos;
            hpBar.Get<CanvasImage>("Bar").Size = new Vector2(hpBar.Size.x * Mathf.Clamp01(HP / (float)MaxHP), BarHeight);
            hpBar.Get<CanvasText>("HP").LocalPosition = Vector2.zero;
            hpBar.Get<CanvasText>("HP").Text = $"{HP}/{MaxHP}";

            if (staggerFsm != null)
            {
                hpBar.Get<CanvasText>("Combo").Text = GetStaggerText();
            }
        }

        hpBar?.ActiveSelf = EnemiesPanel.hpBars;
    }

    private string GetStaggerText()
    {
        if (staggerFsm == null) return "Stun disabled"; // shouldn't be called

        FsmInt max = staggerFsm.FsmVariables.GetFsmInt("Stun Hit Max");
        FsmFloat hits = staggerFsm.FsmVariables.GetFsmFloat("Hits Total");

        FsmState inComboState = staggerFsm.GetState("In Combo")!;
        FsmStateAction? comboCheckAction = inComboState.Actions[3];

        if (!comboCheckAction.Active)
        {
            return $"{GetStunControlPrefix()} {hits.Value:0.##}/{max.Value + 0.1f}";
        }

        // Unsure if this is even used here, but it might make sense for the eventual HK port _shrug_
        // prefixes combos as such: t.t (h.h/m)

        FsmInt comboMax = staggerFsm.FsmVariables.GetFsmInt("Stun Combo");
        FsmFloat comboHits = staggerFsm.FsmVariables.GetFsmFloat("Combo Counter");
        FsmFloat comboTime = staggerFsm.FsmVariables.GetFsmFloat("Combo Time");

        string comboCount = staggerFsm.ActiveStateName == "In Combo" ? comboHits.Value.ToString() : "_";

        Wait waitAction = inComboState.GetFirstActionOrDefault<Wait>()!;
        float time = comboTime.Value - waitAction.timer;
        return $"{GetStunControlPrefix()} {time:.0} ({comboCount}/{comboMax.Value}) {hits?.Value:0.##}/{max?.Value + 0.1f}";
    }

    private string GetStunControlPrefix()
    {
        if (staggerFsm == null) return ""; // shouldn't be called

        return staggerFsm.ActiveStateName == "Stop" ? "NoStun" : "";
    }

    private static readonly (string displayName, string sceneName, string goName)[] bossPatterns =
    [
        ("Absolute Radiance", "GG_Radiance", "Absolute Radiance"),
        ("Broken Vessel", "Abyss_19", "Infected Knight"),
        ("Broken Vessel", "GG_Broken_Vessel", "Infected Knight"),
        ("Brooding Mawlek", "Crossroads_09", "Mawlek Body"),
        ("Brooding Mawlek", "GG_Brooding_Mawlek", "Mawlek Body"),
        ("Brooding Mawlek", "GG_Brooding_Mawlek_V", "Mawlek Body"),
        ("Brothers Oro & Mato", "GG_Nailmasters", "Mato"),
        ("Brothers Oro & Mato", "GG_Nailmasters", "Oro"),
        ("Crystal Guardian", "GG_Crystal_Guardian", "Mega Zombie Beam Miner (1)"),
        ("Crystal Guardian", "Mines_18", "Mega Zombie Beam Miner (1)"),
        ("Crystal Guardian", "Mines_18_boss", "Mega Zombie Beam Miner (1)"),
        ("Dung Defender", "GG_Dung_Defender", "Dung Defender"),
        ("Dung Defender", "Waterways_05", "Dung Defender"),
        ("Dung Defender", "Waterways_05_boss", "Dung Defender"),
        ("Elder Hu", "Fungus2_32", "Ghost Warrior Hu"),
        ("Elder Hu", "GG_Ghost_Hu", "Ghost Warrior Hu"),
        ("Enraged Guardian", "GG_Crystal_Guardian_2", "Zombie Beam Miner Rematch"),
        ("Enraged Guardian", "Mines_32", "Zombie Beam Miner Rematch"),
        ("Failed Champion", "Dream_01_False_Knight", "False Knight Dream"),
        ("Failed Champion", "GG_Failed_Champion", "False Knight Dream"),
        ("False Knight", "Crossroads_10", "False Knight New"),
        ("False Knight", "Crossroads_10_boss", "False Knight New"),
        ("False Knight", "GG_False_Knight", "False Knight New"),
        ("Flukemarm", "GG_Flukemarm", "Fluke Mother"),
        ("Flukemarm", "Waterways_12", "Fluke Mother"),
        ("Flukemarm", "Waterways_12_boss", "Fluke Mother"),
        ("Galien", "Deepnest_40", "Ghost Warrior Galien"),
        ("Galien", "GG_Ghost_Galien", "Ghost Warrior Galien"),
        ("God Tamer", "GG_God_Tamer", "Lancer"),
        ("God Tamer", "GG_God_Tamer", "Lobster"),
        ("God Tamer", "Room_Colosseum_Gold", "Lobster"),
        ("Gorb", "Cliffs_02", "Ghost Warrior Slug"),
        ("Gorb", "Cliffs_02_boss", "Ghost Warrior Slug"),
        ("Gorb", "GG_Ghost_Gorb", "Ghost Warrior Slug"),
        ("Gorb", "GG_Ghost_Gorb_V", "Ghost Warrior Slug"),
        ("Great Nailsage Sly", "GG_Sly", "Sly Boss"),
        ("Grey Prince Zote", "Dream_Mighty_Zote", "Grey Prince"),
        ("Grey Prince Zote", "GG_Grey_Prince_Zote", "Grey Prince"),
        ("Gruz Mother", "Crossroads_04", "Giant Fly"),
        ("Gruz Mother", "GG_Gruz_Mother", "Giant Fly"),
        ("Gruz Mother", "GG_Gruz_Mother_V", "Giant Fly"),
        ("Hive Knight", "GG_Hive_Knight", "Hive Knight"),
        ("Hive Knight", "Hive_05", "Hive Knight"),
        ("Hollow Knight", "Room_Final_Boss_Core", "Hollow Knight Boss"),
        ("Hornet Protector", "Fungus1_04", "Hornet Boss 1"),
        ("Hornet Protector", "Fungus1_04_boss", "Hornet Boss 1"),
        ("Hornet Protector", "GG_Hornet_1", "Hornet Boss 1"),
        ("Hornet Sentinel", "Deepnest_East_Hornet", "Hornet Boss 2"),
        ("Hornet Sentinel", "Deepnest_East_Hornet_boss", "Hornet Boss 2"),
        ("Hornet Sentinel", "GG_Hornet_2", "Hornet Boss 2"),
        ("Lost Kin", "Dream_03_Infected_Knight", "Lost Kin"),
        ("Lost Kin", "GG_Lost_Kin", "Lost Kin"),
        ("Mantis Lords", "Fungus2_15", "Mantis Lord"),
        ("Mantis Lords", "Fungus2_15", "Mantis Lord S1"),
        ("Mantis Lords", "Fungus2_15", "Mantis Lord S2"),
        ("Mantis Lords", "Fungus2_15_boss", "Mantis Lord"),
        ("Mantis Lords", "Fungus2_15_boss", "Mantis Lord S1"),
        ("Mantis Lords", "Fungus2_15_boss", "Mantis Lord S2"),
        ("Mantis Lords", "GG_Mantis_Lords", "Mantis Lord"),
        ("Mantis Lords", "GG_Mantis_Lords", "Mantis Lord S1"),
        ("Mantis Lords", "GG_Mantis_Lords", "Mantis Lord S2"),
        ("Markoth", "Deepnest_East_10", "Ghost Warrior Markoth"),
        ("Markoth", "GG_Ghost_Markoth", "Ghost Warrior Markoth"),
        ("Markoth", "GG_Ghost_Markoth_V", "Ghost Warrior Markoth"),
        ("Marmu", "Fungus3_40", "Ghost Warrior Marmu"),
        ("Marmu", "Fungus3_40_boss", "Ghost Warrior Marmu"),
        ("Marmu", "GG_Ghost_Marmu", "Ghost Warrior Marmu"),
        ("Marmu", "GG_Ghost_Marmu_V", "Ghost Warrior Marmu"),
        ("Massive Moss Charger", "Fungus1_29", "Mega Moss Charger"),
        ("Massive Moss Charger", "GG_Mega_Moss_Charger", "Mega Moss Charger"),
        ("Nightmare King Grimm", "GG_Grimm_Nightmare", "Nightmare Grimm Boss"),
        ("Nightmare King Grimm", "Grimm_Nightmare", "Nightmare Grimm Boss"),
        ("No Eyes", "Fungus1_35", "Ghost Warrior No Eyes"),
        ("No Eyes", "GG_Ghost_No_Eyes", "Ghost Warrior No Eyes"),
        ("No Eyes", "GG_Ghost_No_Eyes_V", "Ghost Warrior No Eyes"),
        ("Nosk", "Deepnest_32", "Mimic Spider"),
        ("Nosk", "GG_Nosk", "Mimic Spider"),
        ("Nosk", "GG_Nosk_V", "Mimic Spider"),
        ("Oblobbles", "GG_Oblobbles", "Mega Fat Bee"),
        ("Oblobbles", "GG_Oblobbles", "Mega Fat Bee (1)"),
        ("Oblobbles", "Room_Colosseum_Silver", "Mega Fat Bee"),
        ("Oblobbles", "Room_Colosseum_Silver", "Mega Fat Bee (1)"),
        ("Paintmaster Sheo", "GG_Painter", "Sheo Boss"),
        ("Pale Lurker", "GG_Lurker", "Pale Lurker"),
        ("Pure Vessel", "GG_Hollow_Knight", "HK Prime"),
        ("Radiance", "Dream_Final_Boss", "Radiance"),
        ("Sisters of Battle", "GG_Mantis_Lords_V", "Mantis Lord"),
        ("Sisters of Battle", "GG_Mantis_Lords_V", "Mantis Lord S1"),
        ("Sisters of Battle", "GG_Mantis_Lords_V", "Mantis Lord S2"),
        ("Sisters of Battle", "GG_Mantis_Lords_V", "Mantis Lord S3"),
        ("Soul Master", "GG_Soul_Master", "Mage Lord"),
        ("Soul Master", "GG_Soul_Master", "Mage Lord Phase2"),
        ("Soul Master", "Ruins1_24", "Mage Lord"),
        ("Soul Master", "Ruins1_24", "Mage Lord Phase2"),
        ("Soul Master", "Ruins1_24_boss", "Mage Lord"),
        ("Soul Master", "Ruins1_24_boss", "Mage Lord Phase2"),
        ("Soul Tyrant", "Dream_02_Mage_Lord", "Dream Mage Lord"),
        ("Soul Tyrant", "Dream_02_Mage_Lord", "Dream Mage Lord Phase2"),
        ("Soul Tyrant", "GG_Soul_Tyrant", "Dream Mage Lord"),
        ("Soul Tyrant", "GG_Soul_Tyrant", "Dream Mage Lord Phase2"),
        ("Soul Warrior", "GG_Mage_Knight", "Mage Knight"),
        ("Soul Warrior", "GG_Mage_Knight_V", "Mage Knight"),
        ("Soul Warrior", "Ruins1_23", "Mage Knight"),
        ("Soul Warrior", "Ruins1_31", "Mage Knight"),
        ("Soul Warrior", "Ruins1_31b", "Mage Knight"),
        ("The Collector", "GG_Collector", "Jar Collector"),
        ("The Collector", "GG_Collector_V", "Jar Collector"),
        ("The Collector", "Ruins2_11", "Jar Collector"),
        ("The Collector", "Ruins2_11_boss", "Jar Collector"),
        ("Traitor Lord", "Fungus3_23", "Mantis Traitor Lord"),
        ("Traitor Lord", "Fungus3_23_boss", "Mantis Traitor Lord"),
        ("Traitor Lord", "GG_Traitor_Lord", "Mantis Traitor Lord"),
        ("Troupe Master Grimm", "GG_Grimm", "Grimm Boss"),
        ("Troupe Master Grimm", "Grimm_Main_Tent", "Grimm Boss"),
        ("Troupe Master Grimm", "Grimm_Main_Tent_boss", "Grimm Boss"),
        ("Uumuu", "Fungus3_archive_02", "Mega Jellyfish"),
        ("Uumuu", "Fungus3_archive_02_boss", "Mega Jellyfish"),
        ("Uumuu", "GG_Uumuu", "Mega Jellyfish GG"),
        ("Uumuu", "GG_Uumuu_V", "Mega Jellyfish GG"),
        ("Vengefly King", "Fungus1_20_v02", "Giant Buzzer"),
        ("Vengefly King", "GG_Vengefly", "Giant Buzzer Col"),
        ("Vengefly King", "GG_Vengefly_V", "Giant Buzzer Col"),
        ("Vengefly King", "GG_Vengefly_V", "Giant Buzzer Col (1)"),
        ("Watcher Knights", "GG_Watcher_Knights", "Black Knight 1"),
        ("Watcher Knights", "GG_Watcher_Knights", "Black Knight 2"),
        ("Watcher Knights", "GG_Watcher_Knights", "Black Knight 3"),
        ("Watcher Knights", "GG_Watcher_Knights", "Black Knight 4"),
        ("Watcher Knights", "GG_Watcher_Knights", "Black Knight 5"),
        ("Watcher Knights", "GG_Watcher_Knights", "Black Knight 6"),
        ("Watcher Knights", "Ruins2_03", "Black Knight 1"),
        ("Watcher Knights", "Ruins2_03", "Black Knight 2"),
        ("Watcher Knights", "Ruins2_03", "Black Knight 3"),
        ("Watcher Knights", "Ruins2_03", "Black Knight 4"),
        ("Watcher Knights", "Ruins2_03", "Black Knight 5"),
        ("Watcher Knights", "Ruins2_03", "Black Knight 6"),
        ("Watcher Knights", "Ruins2_03_boss", "Black Knight 1"),
        ("Watcher Knights", "Ruins2_03_boss", "Black Knight 2"),
        ("Watcher Knights", "Ruins2_03_boss", "Black Knight 3"),
        ("Watcher Knights", "Ruins2_03_boss", "Black Knight 4"),
        ("Watcher Knights", "Ruins2_03_boss", "Black Knight 5"),
        ("Watcher Knights", "Ruins2_03_boss", "Black Knight 6"),
        ("White Defender", "Dream_04_White_Defender", "White Defender"),
        ("White Defender", "GG_White_Defender", "White Defender"),
        ("Winged Nosk", "GG_Nosk_Hornet", "Hornet Nosk"),
        ("Xero", "GG_Ghost_Xero", "Ghost Warrior Xero"),
        ("Xero", "GG_Ghost_Xero_V", "Ghost Warrior Xero"),
        ("Xero", "RestingGrounds_02", "Ghost Warrior Xero"),
        ("Xero", "RestingGrounds_02_boss", "Ghost Warrior Xero"),
        ("Zote the Mighty", "GG_Mighty_Zote", "Zote Boss"),
    ];
}