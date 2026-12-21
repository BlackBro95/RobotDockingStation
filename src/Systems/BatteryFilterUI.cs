using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    // The stock side screen is shared by many buildings; show our row only for Flydos.
    internal sealed class BatteryFilterUI : MonoBehaviour
    {
        private static bool fallbackMenu;
        private static bool fallbackReported;
        internal static bool FallbackMenu => fallbackMenu || !NativeFieldsAvailable;
        private TreeFilterableSideScreen screen;
        private GameObject row;
        private MultiToggle toggle;
        private LocText label;
        private ToolTip tooltip;
        private FlydoBatteryPolicy robot;
        private TreeFilterable filter;
        private HashSet<Tag> lastTags = new HashSet<Tag>();
        private bool? lastAvailable, lastAutomatic;
        private Color labelColor;
        // Optional private UI members: do not let a renamed field prevent
        // Harmony from loading the entire mod or poison this component's type initializer.
        private static readonly FieldInfo Dirty = AccessTools.Field(typeof(TreeFilterableSideScreen), "visualDirty");
        private static readonly FieldInfo TemplateRow = AccessTools.Field(typeof(TreeFilterableSideScreen), "onlyallowTransportItemsRow");
        private static readonly FieldInfo TemplateToggle = AccessTools.Field(typeof(TreeFilterableSideScreen), "onlyAllowTransportItemsCheckBox");
        private static bool NativeFieldsAvailable => Dirty != null && Dirty.FieldType == typeof(bool) &&
            !Dirty.IsInitOnly && TemplateRow != null && typeof(GameObject).IsAssignableFrom(TemplateRow.FieldType) &&
            TemplateToggle != null && typeof(MultiToggle).IsAssignableFrom(TemplateToggle.FieldType);
        private void UseFallback(string reason)
        {
            fallbackMenu = true;
            if (row != null) { row.SetActive(false); UnityEngine.Object.Destroy(row); }
            row = null;
            if (!fallbackReported)
            {
                fallbackReported = true;
                Debug.LogWarning("[RobotDockingStation] Native automatic checkbox unavailable; using robot menu: " + reason);
            }
        }
        internal void Bind(TreeFilterableSideScreen owner, GameObject target)
        {
            screen = owner;
            robot = target == null ? null : target.GetComponent<FlydoBatteryPolicy>();
            filter = robot == null ? null : target.GetComponent<TreeFilterable>();
            lastAvailable = lastAutomatic = null;
            lastTags.Clear();
            if (robot == null) { if (row != null) row.SetActive(false); return; }
            if (FallbackMenu) { UseFallback("native filter members or row unavailable"); return; }
            if (row == null)
            {
                try
                {
                    var template = TemplateRow.GetValue(owner) as GameObject;
                    var templateToggle = TemplateToggle.GetValue(owner) as MultiToggle;
                    if (template == null || templateToggle == null) throw new InvalidOperationException("Missing native filter row");
                    row = UnityEngine.Object.Instantiate(template, template.transform.parent, false);
                    row.name = "RDS_AutomaticBatteryRow";
                    row.transform.SetSiblingIndex(template.transform.GetSiblingIndex() + 1);
                    toggle = row.GetComponentInChildren<MultiToggle>(true);
                    label = row.GetComponentInChildren<LocText>(true);
                    if (toggle == null || label == null) throw new InvalidOperationException("Missing checkbox or label");
                    tooltip = toggle.transform.parent.GetComponent<ToolTip>();
                    labelColor = label.color;
                    toggle.onClick = Click;
                }
                catch (Exception e)
                {
                    UseFallback(e.ToString());
                    return;
                }
            }
            Refresh();
        }
        private void Click()
        {
            if (robot == null || !robot.CanUseAutomatic) return;
            robot.ToggleAutomatic();
            Refresh();
        }
        internal void BeginNativeEdit() { if (robot != null) robot.BeginNativeEdit(); }
        internal void Refresh()
        {
            if (row == null || screen == null) return;
            if (FallbackMenu) { UseFallback("native filter fallback already active"); return; }
            bool visible = robot != null && string.IsNullOrEmpty(screen.CurrentSearchValue);
            if (row.activeSelf != visible) row.SetActive(visible);
            if (!visible) return;
            bool available = robot.CanUseAutomatic;
            bool automatic = available && robot.IsAutomatic;
            if (lastAvailable != available || lastAutomatic != automatic)
            {
                label.SetText(RdsLocalization.Get("battery.filter.automatic", "Automatic"));
                toggle.ChangeState(automatic ? 1 : 0);
                toggle.enabled = available;
                label.color = available ? labelColor : new Color(labelColor.r, labelColor.g, labelColor.b, 0.5f);
                if (tooltip != null) tooltip.SetSimpleTooltip(available ?
                    (RdsLocalization.Get("battery.filter.follow_the_global_dock_filter_edit_a_battery", "Follow the global dock filter. Edit a battery to return to manual mode.")) :
                    (RdsLocalization.Get("battery.filter.build_a_dock_to_enable_automatic_mode", "Build a dock to enable automatic mode.")));
                lastAvailable = available; lastAutomatic = automatic;
            }
            if (filter != null && !lastTags.SetEquals(filter.AcceptedTags))
            {
                lastTags = new HashSet<Tag>(filter.AcceptedTags);
                try { Dirty.SetValue(screen, true); }
                catch (Exception e) { UseFallback(e.ToString()); }
            }
        }
    }
    [HarmonyPatch(typeof(TreeFilterableSideScreen), nameof(TreeFilterableSideScreen.SetTarget))]
    internal static class BatteryFilterTargetPatch
    {
        private static void Postfix(TreeFilterableSideScreen __instance, GameObject __0)
        {
            var target = __0;
            var ui = __instance.GetComponent<BatteryFilterUI>();
            if (ui == null && (target == null || target.GetComponent<FlydoBatteryPolicy>() == null)) return;
            if (ui == null) ui = __instance.gameObject.AddComponent<BatteryFilterUI>();
            ui.Bind(__instance, target);
        }
    }
    [HarmonyPatch(typeof(TreeFilterableSideScreen), nameof(TreeFilterableSideScreen.Update))]
    internal static class BatteryFilterUpdatePatch
    {
        private static void Prefix(TreeFilterableSideScreen __instance) => __instance.GetComponent<BatteryFilterUI>()?.Refresh();
    }
    // A deliberate click on Tudo must leave automatic mode even when the set is empty.
    [HarmonyPatch(typeof(TreeFilterableSideScreen), "SetAllCheckboxState")]
    internal static class BatteryFilterAllPatch
    {
        private static void Prefix(TreeFilterableSideScreen __instance) => __instance.GetComponent<BatteryFilterUI>()?.BeginNativeEdit();
    }
}
