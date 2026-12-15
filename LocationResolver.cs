using Il2Cpp;
using UnityEngine;

namespace SafehouseLedger;

internal static class LocationResolver
{
    public static (string Region, string Location, bool IsOutdoor) ResolveCurrentLocation(Vector3 playerPos)
    {
        string sceneName = GameManager.m_ActiveScene ?? string.Empty;
        bool isOutdoor = GameManager.IsOutDoorsScene(sceneName);

        string region = ResolveRegionName(sceneName);
        string location = ResolveSubLocationName(sceneName, region, isOutdoor, playerPos);

        return (region, location, isOutdoor);
    }

    private static string ResolveRegionName(string sceneName)
    {
        string regionId = GameManager.TryGetCurrentRegionName();
        if (string.IsNullOrWhiteSpace(regionId) && !string.IsNullOrEmpty(sceneName))
            regionId = InterfaceManager.GetRegionForScene(sceneName);

        if (!string.IsNullOrWhiteSpace(regionId))
        {
            regionId = regionId.Trim();

            // Convert internal region scene IDs (e.g. "CoastalRegion") to localized names ("Coastal Highway").
            string display = InterfaceManager.GetNameForScene(regionId);
            if (!string.IsNullOrWhiteSpace(display) &&
                !string.Equals(display, regionId, StringComparison.OrdinalIgnoreCase))
            {
                return display.Trim();
            }

            string locId = InterfaceManager.GetLocIDForScene(regionId, warnIfNotAvailable: false);
            if (!string.IsNullOrWhiteSpace(locId))
            {
                string localized = Localization.Get(locId);
                if (!string.IsNullOrWhiteSpace(localized) && localized != locId)
                    return localized.Trim();
            }

            return regionId;
        }

        return "Unknown Region";
    }

    private static string ResolveSubLocationName(string sceneName, string region, bool isOutdoor, Vector3 playerPos)
    {
        // Indoor scenes map directly via SceneNameMapping (e.g., QuonsetGasStation -> "Quonset Garage").
        if (!isOutdoor && !string.IsNullOrEmpty(sceneName))
        {
            string sceneDisplay = InterfaceManager.GetNameForScene(sceneName);
            if (!string.IsNullOrWhiteSpace(sceneDisplay) &&
                !string.Equals(sceneDisplay, sceneName, StringComparison.OrdinalIgnoreCase))
            {
                return sceneDisplay.Trim();
            }
        }

        // Check indoor space trigger (e.g., Mountaineer's Hut or transition caves in outdoor scenes).
        PlayerManager pm = GameManager.GetPlayerManagerComponent();
        IndoorSpaceTrigger trigger = pm?.m_IndoorSpaceTrigger;
        if (trigger != null && !string.IsNullOrWhiteSpace(trigger.m_TriggerID))
        {
            string localized = Localization.Get(trigger.m_TriggerID);
            if (!string.IsNullOrWhiteSpace(localized) && localized != trigger.m_TriggerID)
                return localized.Trim();
        }

        // Fall back to nearest DisplayLocationLabel within 80m.
        string nearestLabel = FindNearestDisplayLocationLabel(playerPos, maxDistance: 80f);
        if (!string.IsNullOrWhiteSpace(nearestLabel))
            return nearestLabel;

        // Fall back to scene display name or cleaned scene name.
        if (!string.IsNullOrEmpty(sceneName))
        {
            string sceneDisplay = InterfaceManager.GetNameForScene(sceneName);
            if (!string.IsNullOrWhiteSpace(sceneDisplay))
                return sceneDisplay.Trim();
        }

        return region;
    }

    private static string FindNearestDisplayLocationLabel(Vector3 playerPos, float maxDistance)
    {
        var labels = DisplayLocationLabel.m_DisplayLocationLabels;
        if (labels == null)
            return null;

        float bestDistSq = maxDistance * maxDistance;
        string bestName = null;

        for (int i = 0; i < labels.Count; i++)
        {
            DisplayLocationLabel label = labels[i];
            if (label == null || !label.gameObject.activeInHierarchy)
                continue;

            float distSq = (label.transform.position - playerPos).sqrMagnitude;
            if (distSq > bestDistSq)
                continue;

            string text = label.m_LocalizedLabel?.Text();
            if (string.IsNullOrWhiteSpace(text))
                text = label.m_Label;

            if (!string.IsNullOrWhiteSpace(text))
            {
                bestDistSq = distSq;
                bestName = text.Trim();
            }
        }

        return bestName;
    }
}
