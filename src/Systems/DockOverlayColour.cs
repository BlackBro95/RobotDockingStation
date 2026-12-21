using UnityEngine;

namespace RobotDockingStation
{
    // A structural visual child should use the physical entity's overlay colour,
    // not the default white of an unattached graphics-only controller.
    internal sealed class DockOverlayColour : MonoBehaviour
    {
        private KBatchedAnimController source, display;
        private Color previous, applied;
        private bool active, ownsColour, reported;
        internal static void Attach(KBatchedAnimController source, KBatchedAnimController display)
        {
            if (source == null || display == null || source == display) return;
            var link = display.gameObject.AddComponent<DockOverlayColour>();
            link.source = source;
            link.display = display;
            source.OnOverlayColourChanged += link.SourceChanged;
            link.Apply(DockOverlayMask.IsDiagnostic);
        }

        internal void Apply(bool enabled)
        {
            if (active == enabled) return;
            active = enabled;
            try
            {
                if (display == null || !display.HasBatchInstanceData) return;
                if (enabled)
                {
                    previous = display.OverlayColour;
                    Synchronize();
                }
                else if (ownsColour)
                {
                    if (display.OverlayColour == applied) display.OverlayColour = previous;
                    ownsColour = false;
                }
            }
            catch (System.Exception error) { Warn(error); }
        }

        private void SourceChanged(Color32 colour)
        {
            if (!active) return;
            try { Synchronize(); }
            catch (System.Exception error) { Warn(error); }
        }

        private void Synchronize()
        {
            if (source == null || display == null || !source.HasBatchInstanceData || !display.HasBatchInstanceData) return;
            applied = source.OverlayColour;
            display.OverlayColour = applied;
            ownsColour = true;
        }

        private void Warn(System.Exception error)
        {
            if (reported) return;
            reported = true;
            Debug.LogWarning("[RobotDockingStation] DockOverlay colour link fallback: " + error.Message);
        }

        private void OnDestroy()
        {
            if (!ReferenceEquals(source, null)) source.OnOverlayColourChanged -= SourceChanged;
            source = null;
            display = null;
        }
    }
}
