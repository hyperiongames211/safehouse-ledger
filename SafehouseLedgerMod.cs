using Il2Cpp;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SafehouseLedger.SafehouseLedgerMod), "Safehouse Ledger", "1.1.1", "hyperiongames211", "https://github.com/hyperiongames211/safehouse-ledger")]
[assembly: MelonGame("Hinterland", "TheLongDark")]

namespace SafehouseLedger;

public sealed class SafehouseLedgerMod : MelonMod
{
    private static SafehouseLedgerMod _instance;
    private readonly BaseRegistry _registry = new();

    private bool _dirty;
    private float _dirtyTimer;

    internal static bool IsLoadingScene { get; set; }

    public override void OnInitializeMelon()
    {
        _instance = this;
        Settings.Initialize();
        HarmonyInstance.PatchAll(typeof(Patches));
        LoggerInstance.Msg("Safehouse Ledger initialized.");
    }

    public override void OnSceneWasLoaded(int buildIndex, string sceneName)
    {
        IsLoadingScene = true;
        _dirty = false;
        _dirtyTimer = 0f;
    }

    public override void OnSceneWasInitialized(int buildIndex, string sceneName)
    {
        IsLoadingScene = false;

        if (!IsGameplaySceneActive())
            return;

        if (Settings.Instance.AutoUpdate)
            RequestActiveBaseRefresh(immediate: true);
    }

    public override void OnUpdate()
    {
        if (IsLoadingScene || !IsGameplaySceneActive())
            return;

        if (_dirty)
        {
            _dirtyTimer -= Time.unscaledDeltaTime;
            if (_dirtyTimer <= 0f)
                FlushIfDirty();
        }

        if (!CanAcceptHotkey())
            return;

        if (Input.GetKeyDown(Settings.Instance.RegisterBaseKey))
            HandleRegisterOrUpdateHotkey();
        else if (Input.GetKeyDown(Settings.Instance.RemoveBaseKey))
            HandleRemoveHotkey();
    }

    internal static void MarkActiveBaseDirty()
    {
        if (_instance == null || IsLoadingScene || !IsGameplaySceneActive())
            return;

        if (_instance.FindCurrentBase() == null)
            return;

        _instance._dirty = true;
        _instance._dirtyTimer = Settings.Instance.AutoUpdateDelaySeconds;
    }

    internal static void FlushIfDirty()
    {
        if (_instance == null || !_instance._dirty)
            return;

        _instance._dirty = false;
        _instance._dirtyTimer = 0f;
        _instance.RefreshActiveBase(showToast: false);
    }

    internal static void RequestActiveBaseRefresh(bool immediate)
    {
        if (_instance == null || IsLoadingScene || !IsGameplaySceneActive())
            return;

        if (immediate)
        {
            _instance._dirty = false;
            _instance._dirtyTimer = 0f;
            _instance.RefreshActiveBase(showToast: false);
        }
        else
        {
            MarkActiveBaseDirty();
        }
    }

    private BaseRecord FindCurrentBase()
    {
        Transform playerTransform = GameManager.GetPlayerTransform();
        if (playerTransform == null)
            return null;

        string sceneName = GameManager.m_ActiveScene ?? string.Empty;
        return _registry.FindMatchingBase(sceneName, playerTransform.position);
    }

    private void HandleRegisterOrUpdateHotkey()
    {
        Transform playerTransform = GameManager.GetPlayerTransform();
        if (playerTransform == null)
            return;

        Vector3 playerPos = playerTransform.position;
        string sceneName = GameManager.m_ActiveScene ?? string.Empty;
        (string region, string location, bool isOutdoor) = LocationResolver.ResolveCurrentLocation(playerPos);

        BaseRecord existing = _registry.FindMatchingBase(sceneName, playerPos);
        string suggestedName = existing?.Name ?? location;

        if (!Settings.Instance.PromptForBaseName)
        {
            RegisterAndSyncBase(sceneName, isOutdoor, playerPos, suggestedName, region, location, showToast: true);
            return;
        }

        Panel_Confirmation confirmation = InterfaceManager.GetPanel<Panel_Confirmation>();
        if (confirmation == null)
        {
            RegisterAndSyncBase(sceneName, isOutdoor, playerPos, suggestedName, region, location, showToast: true);
            return;
        }

        string title = existing != null ? "Rename / Update Base" : "Name This Base";
        confirmation.ShowRenamePanel(
            title,
            suggestedName,
            "GAMEPLAY_Confirm",
            "GAMEPLAY_Cancel",
            (Panel_Confirmation.CallbackDelegate)(Action)(() =>
            {
                string entered = confirmation.GetInputFieldText()?.Trim() ?? string.Empty;
                string finalName = string.IsNullOrWhiteSpace(entered) ? suggestedName : entered;
                RegisterAndSyncBase(sceneName, isOutdoor, playerPos, finalName, region, location, showToast: true);
            }),
            null);
    }

    private void HandleRemoveHotkey()
    {
        BaseRecord existing = FindCurrentBase();
        if (existing == null)
        {
            ShowHudMessage("No registered base at this location.");
            return;
        }

        string baseName = existing.Name;
        if (_registry.RemoveBase(existing))
        {
            NotesWriter.RemoveBaseNote(existing);
            _dirty = false;
            ShowHudMessage($"Removed base '{baseName}' from Notes.");
        }
    }

    private void RegisterAndSyncBase(
        string sceneName,
        bool isOutdoor,
        Vector3 anchorPos,
        string name,
        string region,
        string location,
        bool showToast)
    {
        BaseRecord record = _registry.UpsertBase(
            sceneName,
            isOutdoor,
            anchorPos,
            name,
            region,
            location,
            out string previousName);

        BaseScanResult scan = InventoryScanner.Scan(record);
        NotesWriter.WriteBaseNote(record, scan, previousName);

        if (showToast)
            ShowHudMessage($"Base '{record.Name}' synced to Notes ({scan.TotalItemEntries} items).");
    }

    private void RefreshActiveBase(bool showToast)
    {
        Transform playerTransform = GameManager.GetPlayerTransform();
        if (playerTransform == null)
            return;

        string sceneName = GameManager.m_ActiveScene ?? string.Empty;
        BaseRecord record = _registry.FindMatchingBase(sceneName, playerTransform.position);
        if (record == null)
            return;

        (string region, string location, _) = LocationResolver.ResolveCurrentLocation(playerTransform.position);
        record.Region = region;
        record.Location = location;

        BaseScanResult scan = InventoryScanner.Scan(record);
        NotesWriter.WriteBaseNote(record, scan);

        if (showToast)
            ShowHudMessage($"Base '{record.Name}' updated in Notes ({scan.TotalItemEntries} items).");
    }

    private static bool IsGameplaySceneActive()
    {
        string scene = GameManager.m_ActiveScene;
        if (string.IsNullOrWhiteSpace(scene))
            return false;

        if (GameManager.IsEmptySceneActive() || GameManager.MatchesMainMenuSceneName(scene))
            return false;

        return GameManager.GetPlayerTransform() != null && GameManager.GetLogComponent() != null;
    }

    private static bool CanAcceptHotkey()
    {
        if (InputManager.s_IgnoreInput)
            return false;

        PlayerManager pm = GameManager.GetPlayerManagerComponent();
        if (pm == null || !pm.ControlModeAllowsInterface())
            return false;

        Panel_Confirmation confirmation = InterfaceManager.GetPanel<Panel_Confirmation>();
        if (confirmation != null && confirmation.gameObject.activeInHierarchy)
            return false;

        Panel_Log logPanel = InterfaceManager.GetPanel<Panel_Log>();
        if (logPanel != null && logPanel.gameObject.activeInHierarchy)
            return false;

        return true;
    }

    private static void ShowHudMessage(string message)
    {
        if (!Settings.Instance.ShowHudNotifications)
            return;

        HUDMessage.AddMessage(message, highPriority: true, ignoreOverlayActive: false);
    }
}
