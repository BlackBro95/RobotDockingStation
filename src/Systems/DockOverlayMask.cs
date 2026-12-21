using System.Collections.Generic;
using UnityEngine;

namespace RobotDockingStation
{
    // Infrared/disease overlays represent physical entities, not decorative FX.
    // Mask only our graphics-only controllers, without stopping their clocks,
    // changing their tint/temperature, or touching any other building.
    internal sealed class DockOverlayMask : MonoBehaviour
    {
        private KBatchedAnimController display;
        private readonly HashSet<KAnimHashedString> masked = new HashSet<KAnimHashedString>();
        private bool suppressed;
        private bool warned;

        internal static bool IsDiagnostic =>
            OverlayScreen.Instance != null && IsDiagnosticMode(OverlayScreen.Instance.GetMode());

        internal static bool IsDiagnosticMode(HashedString mode) =>
            mode == OverlayModes.Temperature.ID || mode == OverlayModes.Disease.ID;

        internal static void Attach(KBatchedAnimController controller)
        {
            if (controller == null) return;
            var mask = controller.gameObject.AddComponent<DockOverlayMask>();
            mask.display = controller;
            mask.Apply(IsDiagnostic);
        }

        internal void Apply(bool hide)
        {
            if (display == null || !display.HasBatchInstanceData || suppressed == hide) return;
            try
            {
                if (hide)
                {
                    masked.Clear();
                    // Each RDS auxiliary controller uses exactly one canonical build.
                    var build = display.curBuild;
                    if (build == null) return;
                    foreach (var symbol in build.symbols)
                        if (display.GetSymbolVisiblity(symbol.hash)) masked.Add(symbol.hash);
                    suppressed = true;
                    display.BatchSetSymbolsVisiblity(masked, false);
                }
                else
                {
                    display.BatchSetSymbolsVisiblity(masked, true);
                    masked.Clear();
                    suppressed = false;
                }
            }
            catch (System.Exception e)
            {
                // Do not let optional rendering change a chore or the overlay itself.
                if (!warned)
                {
                    warned = true;
                    Debug.LogWarning("[RobotDockingStation] DockOverlay mask fallback: " + e.Message);
                }
            }
        }
    }
}
