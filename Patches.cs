extern alias Il2CppCorlib;

using HarmonyLib;
using Il2Cpp;
using UnityEngine;

namespace SafehouseLedger;

internal static class Patches
{
    private static void MarkDirtyIfAuto()
    {
        SafehouseLedgerMod.MarkPeekDirty();

        if (!Settings.Instance.AutoUpdate || SafehouseLedgerMod.IsLoadingScene)
            return;

        SafehouseLedgerMod.MarkActiveBaseDirty();
    }

    [HarmonyPatch(typeof(Container), nameof(Container.AddGear))]
    [HarmonyPostfix]
    private static void Container_AddGear_Postfix() => MarkDirtyIfAuto();

    [HarmonyPatch(typeof(Container), nameof(Container.RemoveGear), new[] { typeof(GearItem) })]
    [HarmonyPostfix]
    private static void Container_RemoveGear1_Postfix() => MarkDirtyIfAuto();

    [HarmonyPatch(typeof(Container), nameof(Container.RemoveGear), new[] { typeof(GearItem), typeof(bool) })]
    [HarmonyPostfix]
    private static void Container_RemoveGear2_Postfix() => MarkDirtyIfAuto();

    [HarmonyPatch(typeof(Container), nameof(Container.DestroyGear))]
    [HarmonyPostfix]
    private static void Container_DestroyGear_Postfix() => MarkDirtyIfAuto();

    [HarmonyPatch(typeof(Container), nameof(Container.MarkAsInspected))]
    [HarmonyPostfix]
    private static void Container_MarkAsInspected_Postfix() => MarkDirtyIfAuto();

    [HarmonyPatch(typeof(CuringStorage), nameof(CuringStorage.AddItem))]
    [HarmonyPostfix]
    private static void CuringStorage_AddItem_Postfix() => SafehouseLedgerMod.MarkPeekDirty();

    [HarmonyPatch(typeof(CuringStorage), nameof(CuringStorage.RemoveItem))]
    [HarmonyPostfix]
    private static void CuringStorage_RemoveItem_Postfix() => SafehouseLedgerMod.MarkPeekDirty();

    [HarmonyPatch(typeof(CuringStorage), nameof(CuringStorage.CloseCuringStorage))]
    [HarmonyPostfix]
    private static void CuringStorage_CloseCuringStorage_Postfix() => SafehouseLedgerMod.MarkPeekDirty();

    [HarmonyPatch(typeof(PlayerManager), nameof(PlayerManager.GetInteractiveObjectHoverText))]
    [HarmonyPostfix]
    private static void PlayerManager_GetInteractiveObjectHoverText_Postfix(ref string __result)
    {
        if (Settings.Instance.EnableContainerPeek &&
            Settings.Instance.PeekHideNativePrompt &&
            SafehouseLedgerMod.IsPeekOverlayActive)
        {
            __result = string.Empty;
        }
    }

    [HarmonyPatch(typeof(Panel_Container), nameof(Panel_Container.Enable), new[] { typeof(bool) })]
    [HarmonyPostfix]
    private static void Panel_Container_Enable1_Postfix(bool enable)
    {
        if (!enable && Settings.Instance.AutoUpdate)
            SafehouseLedgerMod.FlushIfDirty();
    }

    [HarmonyPatch(typeof(Panel_Container), nameof(Panel_Container.Enable), new[] { typeof(bool), typeof(bool), typeof(Il2CppCorlib::Il2CppSystem.Action) })]
    [HarmonyPostfix]
    private static void Panel_Container_Enable3_Postfix(bool enable)
    {
        if (!enable && Settings.Instance.AutoUpdate)
            SafehouseLedgerMod.FlushIfDirty();
    }

    [HarmonyPatch(typeof(GearManager), nameof(GearManager.Add))]
    [HarmonyPostfix]
    private static void GearManager_Add_Postfix() => MarkDirtyIfAuto();

    [HarmonyPatch(typeof(GearManager), nameof(GearManager.Remove))]
    [HarmonyPostfix]
    private static void GearManager_Remove_Postfix() => MarkDirtyIfAuto();

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.AddGear))]
    [HarmonyPostfix]
    private static void Inventory_AddGear_Postfix() => MarkDirtyIfAuto();

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveGear), new[] { typeof(GameObject) })]
    [HarmonyPostfix]
    private static void Inventory_RemoveGear1_Postfix() => MarkDirtyIfAuto();

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveGear), new[] { typeof(GameObject), typeof(bool) })]
    [HarmonyPostfix]
    private static void Inventory_RemoveGear2_Postfix() => MarkDirtyIfAuto();

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.DestroyGear), new[] { typeof(GameObject) })]
    [HarmonyPostfix]
    private static void Inventory_DestroyGear1_Postfix() => MarkDirtyIfAuto();

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.DestroyGear), new[] { typeof(GearItem) })]
    [HarmonyPostfix]
    private static void Inventory_DestroyGear2_Postfix() => MarkDirtyIfAuto();

    [HarmonyPatch(typeof(Panel_Log), nameof(Panel_Log.Enable))]
    [HarmonyPrefix]
    private static void Panel_Log_Enable_Prefix(Panel_Log __instance, bool enable)
    {
        if (!enable)
            return;

        NotesWriter.EnsureUnlimitedNotesLength(__instance);
        if (Settings.Instance.AutoUpdate)
            SafehouseLedgerMod.RequestActiveBaseRefresh(immediate: true);
        else
            SafehouseLedgerMod.FlushIfDirty();
    }

    [HarmonyPatch(typeof(Panel_Log), nameof(Panel_Log.OnEnterGeneralNotes))]
    [HarmonyPrefix]
    private static void Panel_Log_OnEnterGeneralNotes_Prefix(Panel_Log __instance)
    {
        NotesWriter.EnsureUnlimitedNotesLength(__instance);
    }

    [HarmonyPatch(typeof(Panel_Log), nameof(Panel_Log.UpdateNotesPage))]
    [HarmonyPrefix]
    private static void Panel_Log_UpdateNotesPage_Prefix(Panel_Log __instance)
    {
        NotesWriter.EnsureUnlimitedNotesLength(__instance);
    }

    [HarmonyPatch(typeof(SaveGameSystem), nameof(SaveGameSystem.SaveGame))]
    [HarmonyPrefix]
    private static void SaveGameSystem_SaveGame_Prefix()
    {
        if (Settings.Instance.AutoUpdate)
            SafehouseLedgerMod.RequestActiveBaseRefresh(immediate: true);
        else
            SafehouseLedgerMod.FlushIfDirty();
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.LoadScene))]
    [HarmonyPrefix]
    private static void GameManager_LoadScene_Prefix()
    {
        OnBeforeSceneChange();
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.LoadSceneWithLoadingScreen))]
    [HarmonyPrefix]
    private static void GameManager_LoadSceneWithLoadingScreen_Prefix()
    {
        OnBeforeSceneChange();
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.LoadSceneAsynchronously))]
    [HarmonyPrefix]
    private static void GameManager_LoadSceneAsynchronously_Prefix()
    {
        OnBeforeSceneChange();
    }

    private static void OnBeforeSceneChange()
    {
        if (SafehouseLedgerMod.IsLoadingScene)
            return;

        if (Settings.Instance.AutoUpdate)
            SafehouseLedgerMod.RequestActiveBaseRefresh(immediate: true);
        else
            SafehouseLedgerMod.FlushIfDirty();

        SafehouseLedgerMod.IsLoadingScene = true;
    }
}
