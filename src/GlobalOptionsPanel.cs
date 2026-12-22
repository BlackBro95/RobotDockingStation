using System;
using System.Globalization;
using PeterHan.PLib.Options;
using PeterHan.PLib.UI;
using TMPro;
using UnityEngine;

namespace RobotDockingStation
{
    // One entry owns all controls so dependent limits are updated in the same dialog.
    public sealed class GlobalOptionsPanel : IOptionsEntry
    {
        public string Title => RdsLocalization.Get("dock.name", "Robot Docking Station");
        public string Tooltip => "";
        public string Category => "";
        public string Format => "";
        public bool RestartRequired { get; set; } = true;
        private int capacity = 5, input = 120, useful = 100, batteries = 2, reserve = 5;
        private bool instant, verbose, performance, updating;
        private CultureInfo numberCulture = CultureInfo.GetCultureInfo("en-US");
        private string language = RdsLocalization.Auto;
        private bool prefer = true, rescue = true;
        private int delay = 30, timeout = 180, retry = 60;
        private TMP_Text preferLabel, rescueLabel, rescueSummary;
        private readonly KSlider[] bars = new KSlider[8];
        private readonly TMP_InputField[] fields = new TMP_InputField[8];
        private readonly TMP_Text[] captions = new TMP_Text[8];
        private TMP_Text summary, debugLabel, verboseLabel, performanceLabel, languageLabel;
        private string F(double n) => n.ToString("0.##", numberCulture);
        private static string RangeText(int index, int min, int max)
        {
            return string.Format(index == 0 || index >= 6 ? RdsLocalization.Get("options.range.count", "Allowed: {0}–{1}")
                : index < 3 ? RdsLocalization.Get("options.range.watts", "Allowed: {0}–{1} W")
                : RdsLocalization.Get("options.range.seconds", "Allowed: {0}–{1} s"), min, max);
        }

        public void CreateUIEntry(PGridPanel parent, ref int row)
        {
            numberCulture = RdsLocalization.NumberCulture();
            var panel = new PPanel("DockSettings") { Spacing = 7, Alignment = TextAnchor.MiddleCenter };
            AddButtonRow(panel, RdsLocalization.Get("options.rds_language", "RDS language"), "Português (Brasil)",
                () => language = RdsLocalization.NextPreference(language), label => languageLabel = label);
            panel.AddChild(new PLabel { Text = RdsLocalization.Get("options.rds_only_click_to_change_language_save_and", "RDS only. Click to change language.\nSave and restart to apply."), DynamicSize = true });
            AddControl(panel, 0, RdsLocalization.Get("options.eco_parking_slots_per_dock", "ECO parking slots per dock"),
                RdsLocalization.Get("options.eco_slots_share_charging_power_the_maintenance_bay", "ECO slots share charging power.\nThe maintenance bay is independent.\nMore ECO slots = slower charging per robot."));
            AddControl(panel, 1, RdsLocalization.Get("options.total_electrical_consumption_w", "Total electrical consumption (W)"),
                RdsLocalization.Get("options.maximum_draw_with_all_slots_charging_limit_120", "Maximum draw with all slots charging.\nLimit: 120 W per slot."));
            AddControl(panel, 2, RdsLocalization.Get("options.total_useful_charging_power_w", "Total useful charging power (W)"),
                RdsLocalization.Get("options.power_delivered_to_batteries_cannot_exceed_total_electrical", "Power delivered to batteries.\nCannot exceed total electrical consumption."));
            panel.AddChild(new PLabel { Text = RdsLocalization.Get("options.balance_and_charging_estimates", "BALANCE AND CHARGING ESTIMATES") });
            panel.AddChild(new PLabel { Text = "...", DynamicSize = true }.AddOnRealize(g => { summary = g.GetComponentInChildren<TMP_Text>(); Refresh(); }));
            panel.AddChild(new PLabel { Text = RdsLocalization.Get("options.battery_management", "BATTERY MANAGEMENT") });
            AddControl(panel, 6, RdsLocalization.Get("options.target_batteries_per_flydo", "Target batteries per Flydo"), RdsLocalization.Get("options.preventive_supply_target_existing_batteries_are_never_removed", "Preventive supply target.\nExisting batteries are never removed."));
            AddControl(panel, 7, RdsLocalization.Get("options.spare_batteries_per_dock", "Spare batteries per dock"), RdsLocalization.Get("options.independent_physical_reserve_capacity", "Independent physical reserve capacity."));
            AddButtonRow(panel, RdsLocalization.Get("options.prefer_rechargeable", "Prefer rechargeable"), RdsLocalization.Get("options.off", "OFF"),
                () => prefer = !prefer, label => preferLabel = label);
            panel.AddChild(new PLabel { Text = RdsLocalization.Get("options.automatic_rescue", "AUTOMATIC RESCUE") });
            AddButtonRow(panel, RdsLocalization.Get("options.automatic_rescue_2", "Automatic rescue"), RdsLocalization.Get("options.off", "OFF"),
                () => rescue = !rescue, label => rescueLabel = label);
            AddControl(panel, 3, RdsLocalization.Get("options.initial_wait_s", "Initial wait (s)"), RdsLocalization.Get("options.time_for_native_battery_delivery", "Time for native battery delivery."));
            AddControl(panel, 4, RdsLocalization.Get("options.pending_order_timeout_s", "Pending order timeout (s)"), RdsLocalization.Get("options.timer_pauses_during_physical_transport", "Timer pauses during physical transport."));
            AddControl(panel, 5, RdsLocalization.Get("options.cooldown_after_cancellation_s", "Cooldown after cancellation (s)"), RdsLocalization.Get("options.added_to_the_initial_wait_before_retrying", "Added to the initial wait before retrying."));
            panel.AddChild(new PLabel { Text = string.Format(RdsLocalization.Get("options.rescue.minimum_retry", "Minimum retry wait: {0} s"), delay + retry), DynamicSize = true }.AddOnRealize(g => { rescueSummary = g.GetComponentInChildren<TMP_Text>(); Refresh(); }));
            panel.AddChild(new PLabel { Text = RdsLocalization.Get("options.development", "DEVELOPMENT") });
            AddButtonRow(panel, RdsLocalization.Get("options.instant_charge_in_debug", "Instant charge in Debug"), RdsLocalization.Get("options.off", "OFF"),
                () => instant = !instant, label => debugLabel = label);
            panel.AddChild(new PLabel { Text = RdsLocalization.Get("options.only_with_debug_ctrl_f4_active_sandbox_alone", "Only with Debug (Ctrl+F4) active.\nSandbox alone is not enough.\nNo electricity is consumed\nin instant mode.") });
            AddButtonRow(panel, RdsLocalization.Get("options.detailed_diagnostics", "Detailed diagnostics"), RdsLocalization.Get("options.off", "OFF"),
                () => verbose = !verbose, label => verboseLabel = label);
            panel.AddChild(new PLabel { Text = RdsLocalization.Get("options.detailed_logs_for_troubleshooting_leave_off_during_normal", "Detailed logs for troubleshooting.\nLeave off during normal play.\nErrors and important events are always logged."), DynamicSize = true });
            AddButtonRow(panel, RdsLocalization.Get("options.performance_diagnostics", "Performance diagnostics"), RdsLocalization.Get("options.off", "OFF"),
                () => performance = !performance, label => performanceLabel = label);
            panel.AddChild(new PLabel { Text = RdsLocalization.Get("options.performance_diagnostics_help", "Activity reports every 60 real seconds.\nSave and restart.\nLeave off for normal play."), DynamicSize = true });
            panel.AddChild(new PButton { Text = RdsLocalization.Get("options.restore_defaults", "Restore defaults"), OnClick = _ => { capacity = 5; input = 120; useful = 100; batteries = 2; reserve = 5; instant = verbose = performance = false; language = RdsLocalization.Auto; prefer = rescue = true; delay = 30; timeout = 180; retry = 60; Refresh(); } });
            panel.AddChild(new PLabel { Text = RdsLocalization.Get("options.global_settings_affect_all_colonies_save_and_restart", "Global settings affect all colonies.\nSave and restart to apply.") });
            if (parent.Columns == 0) parent.AddColumn(new GridColumnSpec(flex: 1.0f));
            parent.AddChild(panel, new GridComponentSpec(row, 0) { ColumnSpan = parent.Columns });
        }
        // Keep labels outside native buttons; initial text reserves room for the
        // longest displayed state rather than computing layout from "...".
        private void AddButtonRow(PPanel panel, string title, string widthText, System.Action action, System.Action<TMP_Text> realized)
        {
            var line = new PPanel { Direction = PeterHan.PLib.UI.PanelDirection.Horizontal, Spacing = 12, Alignment = TextAnchor.MiddleCenter };
            line.AddChild(new PLabel { Text = title });
            line.AddChild(new PButton { Text = widthText, OnClick = _ => { action(); Refresh(); } }.AddOnRealize(g =>
            {
                var label = g.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.alignment = TextAlignmentOptions.Center;
                    // Measure the actual font, including the future language label.
                    var layout = g.GetComponent<UnityEngine.UI.LayoutElement>() ?? g.AddComponent<UnityEngine.UI.LayoutElement>();
                    layout.minWidth = Mathf.Max(layout.minWidth, label.GetPreferredValues(widthText).x + 24f);
                }
                realized(label);
                Refresh();
            }));
            panel.AddChild(line);
        }

        private void AddControl(PPanel panel, int i, string title, string help)
        {
            panel.AddChild(new PLabel { Text = title });
            panel.AddChild(new PLabel { Text = help });
            var line = new PPanel { Direction = PeterHan.PLib.UI.PanelDirection.Horizontal, Spacing = 8, Alignment = TextAnchor.MiddleCenter };
            line.AddChild(new PSliderSingle { MinValue = i == 5 ? 0 : 1, MaxValue = 12000, InitialValue = 1, IntegersOnly = true, PreferredLength = 240,
                OnValueChanged = (_, v) => Change(i, Mathf.RoundToInt(v)) }.AddOnRealize(g => { bars[i] = g.GetComponent<KSlider>(); Refresh(); }));
            line.AddChild(new PTextField { Text = "1", MinWidth = 75, MaxLength = 5, Type = PTextField.FieldType.Integer,
                OnTextChanged = (_, text) => { if (int.TryParse(text, out int v)) Change(i, v); else Refresh(); } }.AddOnRealize(g => { fields[i] = g.GetComponentInChildren<TMP_InputField>(); Refresh(); }));
            panel.AddChild(line);
            panel.AddChild(new PLabel { Text = RangeText(i, 0, 12000), DynamicSize = true }.AddOnRealize(g => { captions[i] = g.GetComponentInChildren<TMP_Text>(); Refresh(); }));
        }
        private void Change(int index, int value)
        {
            if (updating) return;
            if (index == 0) capacity = value;
            else if (index == 1) input = value;
            else if (index == 2) useful = value;
            else if (index == 3) delay = value;
            else if (index == 4) timeout = value;
            else if (index == 5) retry = value;
            else if (index == 6) batteries = value;
            else reserve = value;
            Refresh();
        }
        private void Refresh()
        {
            if (updating) return;
            updating = true;
            try
            {
                capacity = Math.Max(1, Math.Min(100, capacity));
                input = Math.Max(1, Math.Min(capacity * 120, input));
                useful = Math.Max(1, Math.Min(input, useful));
                delay = Math.Max(10, Math.Min(120, delay));
                timeout = Math.Max(60, Math.Min(600, timeout));
                retry = Math.Max(0, Math.Min(300, retry));
                batteries = Math.Max(1, Math.Min(100, batteries));
                reserve = Math.Max(1, Math.Min(100, reserve));
                int[] values = { capacity, input, useful, delay, timeout, retry, batteries, reserve }, maxima = { 100, capacity * 120, input, 120, 600, 300, 100, 100 }, minima = { 1, 1, 1, 10, 60, 0, 1, 1 };
                for (int i = 0; i < 8; i++)
                {
                    if (bars[i] != null) { bars[i].minValue = minima[i]; bars[i].maxValue = Math.Max(minima[i] + 1, maxima[i]); bars[i].interactable = maxima[i] > minima[i] && (i < 3 || i >= 6 || rescue); bars[i].SetValueWithoutNotify(values[i]); }
                    if (fields[i] != null) { fields[i].interactable = i < 3 || i >= 6 || rescue; fields[i].SetTextWithoutNotify(values[i].ToString()); }
                    if (captions[i] != null) captions[i].text = RangeText(i, minima[i], maxima[i]);
                }
                if (summary != null)
                {
                    double per = useful / (double)capacity, draw = input / (double)capacity;
                    summary.text = string.Format(RdsLocalization.Get("options.balance.per_robot", "Per robot: {0} W / {1} W useful"), F(draw), F(per)) + "\n" +
                        string.Format(RdsLocalization.Get("options.balance.efficiency", "Efficiency: {0}%"), F(100.0 * useful / input)) + "\n" +
                        string.Format(RdsLocalization.Get("options.balance.loss", "Total loss: {0} W"), input-useful) + "\n" +
                        string.Format(RdsLocalization.Get("options.balance.consumption", "Consumption: 0 robots = 0 W;\n1 = {0} W; {1} = {2} W"), F(draw), capacity, input) + "\n" +
                        string.Format(RdsLocalization.Get("options.balance.full_charge", "120 kJ battery, empty to full:\n{0} cycles"), F(200/per)) + "\n" +
                        string.Format(RdsLocalization.Get("options.balance.partial_charge", "25% / 50% / 75%: {0} / {1} / {2} cycles"), F(50/per), F(100/per), F(150/per)) + "\n" +
                        string.Format(RdsLocalization.Get("options.balance.electric_energy", "Electric energy per full charge:\n{0} kJ"), F(120.0*input/useful)) + "\n" +
                        string.Format(RdsLocalization.Get("options.balance.reference_efficiency", "Reference efficiency: {0}%"), F(83.33));
                }
                if (preferLabel != null) preferLabel.text = (prefer ? RdsLocalization.Get("options.on", "ON") : RdsLocalization.Get("options.off", "OFF"));
                if (rescueLabel != null) rescueLabel.text = (rescue ? RdsLocalization.Get("options.on", "ON") : RdsLocalization.Get("options.off", "OFF"));
                if (rescueSummary != null) rescueSummary.text = string.Format(RdsLocalization.Get("options.rescue.minimum_retry", "Minimum retry wait: {0} s"), delay + retry);
                if (languageLabel != null) languageLabel.text = language == RdsLocalization.Auto ? RdsLocalization.Get("options.auto", "Auto") : RdsLocalization.PreferenceName(language);
                if (verboseLabel != null) verboseLabel.text = (verbose ? RdsLocalization.Get("options.on", "ON") : RdsLocalization.Get("options.off", "OFF"));
                if (performanceLabel != null) performanceLabel.text = (performance ? RdsLocalization.Get("options.on", "ON") : RdsLocalization.Get("options.off", "OFF"));
                if (debugLabel != null) debugLabel.text = (instant ? RdsLocalization.Get("options.on", "ON") : RdsLocalization.Get("options.off", "OFF"));
            }
            finally { updating = false; }
        }
        public void ReadFrom(object settings)
        {
            if (settings is GlobalOptions s) { capacity = s.Capacity; batteries = s.BatteriesPerRobot; reserve = s.ReserveCapacity; input = s.TotalInput; useful = s.TotalUseful; instant = s.DebugInstant; verbose = s.VerboseDiagnostics; performance = s.PerformanceDiagnostics; language = s.Language; prefer = s.PreferRechargeable; rescue = s.RescueEnabled; delay = s.RescueDelay; timeout = s.RescueTimeout; retry = s.RescueRetry; Refresh(); }
        }
        public bool WriteTo(object settings)
        {
            if (!(settings is GlobalOptions s)) return false;
            Refresh();
            bool changed = s.Capacity != capacity || s.BatteriesPerRobot != batteries || s.ReserveCapacity != reserve || s.TotalInput != input || s.TotalUseful != useful || s.DebugInstant != instant || s.VerboseDiagnostics != verbose || s.PerformanceDiagnostics != performance || s.Language != language || s.PreferRechargeable != prefer || s.RescueEnabled != rescue || s.RescueDelay != delay || s.RescueTimeout != timeout || s.RescueRetry != retry;
            s.Capacity = capacity; s.BatteriesPerRobot = batteries; s.ReserveCapacity = reserve; s.TotalInput = input; s.TotalUseful = useful; s.DebugInstant = instant; s.VerboseDiagnostics = verbose; s.PerformanceDiagnostics = performance; s.Language = language; s.PreferRechargeable = prefer; s.RescueEnabled = rescue; s.RescueDelay = delay; s.RescueTimeout = timeout; s.RescueRetry = retry; s.Normalize();
            return changed;
        }
    }
}
