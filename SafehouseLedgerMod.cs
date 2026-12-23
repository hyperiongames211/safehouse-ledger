using Il2Cpp;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SafehouseLedger.SafehouseLedgerMod), "Safehouse Ledger", "1.1.2", "hyperiongames211", "https://github.com/hyperiongames211/safehouse-ledger")]
[assembly: MelonGame("Hinterland", "TheLongDark")]

namespace SafehouseLedger;

public sealed class SafehouseLedgerMod : MelonMod
{
    private const float PeekRefreshIntervalSeconds = 0.25f;

    private static SafehouseLedgerMod _instance;
    private readonly BaseRegistry _registry = new();

    private bool _dirty;
    private float _dirtyTimer;

    private static bool _peekDirty;
    private static bool _peekToggledOn = true;
    private int _activePeekTargetId;
    private PeekSnapshot _activePeekSnapshot;
    private float _peekRefreshTimer;

    internal static bool IsLoadingScene { get; set; }
    internal static bool IsPeekOverlayActive { get; private set; }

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
        ClearPeekTarget();
    }

    public override void OnSceneWasInitialized(int buildIndex, string sceneName)
    {
        IsLoadingScene = false;
        ClearPeekTarget();

        if (!IsGameplaySceneActive())
            return;

        if (Settings.Instance.AutoUpdate)
            RequestActiveBaseRefresh(immediate: true);
    }

    public override void OnUpdate()
    {
        if (IsLoadingScene || !IsGameplaySceneActive())
        {
            ClearPeekTarget();
            return;
        }

        if (_dirty)
        {
            _dirtyTimer -= Time.unscaledDeltaTime;
            if (_dirtyTimer <= 0f)
                FlushIfDirty();
        }

        UpdateContainerPeek();

        if (!CanAcceptHotkey())
            return;

        if (Input.GetKeyDown(Settings.Instance.RegisterBaseKey))
            HandleRegisterOrUpdateHotkey();
        else if (Input.GetKeyDown(Settings.Instance.RemoveBaseKey))
            HandleRemoveHotkey();
        else if (Settings.Instance.ContainerPeekToggleKey != KeyCode.None &&
                 Input.GetKeyDown(Settings.Instance.ContainerPeekToggleKey))
        {
            _peekToggledOn = !_peekToggledOn;
            if (!_peekToggledOn)
                ClearPeekTarget();
            string state = _peekToggledOn ? "enabled" : "disabled";
            ShowHudMessage($"Container Peek {state}.");
        }
    }

    public override void OnGUI()
    {
        if (!IsPeekOverlayActive || Event.current == null || Event.current.type != EventType.Repaint)
            return;

        ContainerPeekOverlay.Draw(_activePeekSnapshot);
    }

    internal static void MarkPeekDirty()
    {
        _peekDirty = true;
    }

    private void ClearPeekTarget()
    {
        _activePeekTargetId = 0;
        _activePeekSnapshot = null;
        _peekRefreshTimer = 0f;
        _peekDirty = false;
        IsPeekOverlayActive = false;
    }

    private void UpdateContainerPeek()
    {
        if (!Settings.Instance.EnableContainerPeek || !_peekToggledOn || !CanShowPeekOverlay())
        {
            ClearPeekTarget();
            return;
        }

        // Container Peek is intentionally restricted to registered bases.
        if (FindCurrentBase() == null)
        {
            ClearPeekTarget();
            return;
        }

        (Container container, CuringStorage curing) = FindPeekTarget();
        if (curing != null)
        {
            int curingId = curing.GetInstanceID();
            _peekRefreshTimer -= Time.unscaledDeltaTime;

            if (curingId != _activePeekTargetId || _peekDirty || _peekRefreshTimer <= 0f)
            {
                _activePeekTargetId = curingId;
                _activePeekSnapshot = ContainerPeekScanner.ScanCuringStorage(curing);
                _peekDirty = false;
                _peekRefreshTimer = PeekRefreshIntervalSeconds;
            }

            IsPeekOverlayActive = _activePeekSnapshot != null && !_activePeekSnapshot.IsEmpty;
            return;
        }

        if (!ShouldPeekContainer(container))
        {
            ClearPeekTarget();
            return;
        }

        int containerId = container.GetInstanceID();
        _peekRefreshTimer -= Time.unscaledDeltaTime;

        if (containerId != _activePeekTargetId || _peekDirty || _peekRefreshTimer <= 0f)
        {
            _activePeekTargetId = containerId;
            _activePeekSnapshot = ContainerPeekScanner.ScanContainer(container);
            _peekDirty = false;
            _peekRefreshTimer = PeekRefreshIntervalSeconds;
        }

        IsPeekOverlayActive = _activePeekSnapshot != null && !_activePeekSnapshot.IsEmpty;
    }

    private static (Container Container, CuringStorage Curing) FindPeekTarget()
    {
        PlayerManager pm = GameManager.GetPlayerManagerComponent();
        if (pm == null)
            return (null, null);

        float range = 2.5f;
        GlobalParameters globals = GameManager.GetGlobalParameters();
        if (globals != null && globals.m_MaxPickupRange > 0.1f)
            range = globals.m_MaxPickupRange;

        GameObject rayTarget = pm.GetInteractiveObjectUnderCrosshairs(range);
        if (rayTarget != null)
        {
            var resolved = ResolvePeekObject(rayTarget);
            if (resolved.Container != null || resolved.Curing != null)
                return resolved;
        }

        Panel_HUD hud = InterfaceManager.GetPanel<Panel_HUD>();
        if (hud != null &&
            hud.m_HoverTextObject != null &&
            hud.m_HoverTextObject.activeInHierarchy &&
            hud.m_PreviousItemUnderCrosshairs != null)
        {
            GameObject hudTarget = hud.m_PreviousItemUnderCrosshairs;
            Transform cam = GameManager.GetMainCamera()?.transform;
            if (cam == null || (hudTarget.transform.position - cam.position).sqrMagnitude <= 25f)
                return ResolvePeekObject(hudTarget);
        }

        return (null, null);
    }

    private static (Container Container, CuringStorage Curing) ResolvePeekObject(GameObject target)
    {
        if (target == null)
            return (null, null);

        if (Settings.Instance.PeekIncludeCuringBoxes)
        {
            CuringStorage curing = target.GetComponent<CuringStorage>() ?? target.GetComponentInParent<CuringStorage>();
            if (curing != null && curing.gameObject.activeInHierarchy)
                return (null, curing);
        }

        Container direct = target.GetComponent<Container>();
        if (direct != null)
            return (direct, null);

        ContainerInteraction interaction = target.GetComponent<ContainerInteraction>();
        if (interaction != null && interaction.m_Container != null)
            return (interaction.m_Container, null);

        Container parent = target.GetComponentInParent<Container>();
        if (parent != null)
            return (parent, null);

        ContainerInteraction parentInteraction = target.GetComponentInParent<ContainerInteraction>();
        if (parentInteraction != null && parentInteraction.m_Container != null)
            return (parentInteraction.m_Container, null);

        OpenClose openClose = target.GetComponent<OpenClose>() ?? target.GetComponentInParent<OpenClose>();
        if (openClose != null && openClose.m_LinkedObjects != null)
        {
            for (int i = 0; i < openClose.m_LinkedObjects.Count; i++)
            {
                OpenClose linkedObj = openClose.m_LinkedObjects[i];
                if (linkedObj == null)
                    continue;

                GameObject linked = linkedObj.gameObject;
                if (linked == null)
                    continue;

                if (Settings.Instance.PeekIncludeCuringBoxes)
                {
                    CuringStorage linkedCuring = linked.GetComponent<CuringStorage>();
                    if (linkedCuring != null && linkedCuring.gameObject.activeInHierarchy)
                        return (null, linkedCuring);
                }

                Container linkedContainer = linked.GetComponent<Container>();
                if (linkedContainer != null && linkedContainer.gameObject.activeInHierarchy)
                    return (linkedContainer, null);
            }
        }

        return (null, null);
    }

    private static bool ShouldPeekContainer(Container container)
    {
        if (container == null || !container.gameObject.activeInHierarchy)
            return false;

        if (container.m_IsCorpse && !Settings.Instance.PeekIncludeCorpses)
            return false;

        if (container.IsLocked() && !Settings.Instance.PeekIncludeLocked)
            return false;

        if (!container.IsInspected() && !Settings.Instance.PeekIncludeUnsearched)
            return false;

        var items = container.m_Items;
        return items != null && items.Count > 0;
    }

    private static bool CanShowPeekOverlay()
    {
        if (GameManager.m_IsPaused || InterfaceManager.IsOverlayActiveCached())
            return false;

        PlayerManager pm = GameManager.GetPlayerManagerComponent();
        if (pm == null || !pm.ControlModeAllowsInterface())
            return false;

        if (pm.IsInPlacementMode() || pm.IsInspectModeActive())
            return false;

        return true;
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
