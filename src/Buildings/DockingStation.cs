using System.Collections.Generic;
using KSerialization;
using UnityEngine;

namespace RobotDockingStation
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class DockingStation : KMonoBehaviour, IIntSliderControl
    {
        internal static readonly List<DockingStation> All = new List<DockingStation>();
        internal readonly HashSet<IdleStates.Instance> Reservations = new HashSet<IdleStates.Instance>();
        private DockBoosterStorage boosterService;
        internal DockBoosterStorage BoosterService => boosterService;
        internal bool HasMaintenancePower => boosterService != null && boosterService.HasServicePower;
        internal int Cell => Grid.PosToCell(this);
        internal int Target => Grid.CellAbove(Grid.CellAbove(Cell));

        internal const string SliderTitle = "STRINGS.UI.UISIDESCREENS.ROBOTDOCKINGSTATION_ECO.TITLE";
        internal const string SliderTooltip = "STRINGS.UI.UISIDESCREENS.ROBOTDOCKINGSTATION_ECO.TOOLTIP";
        [Serialize]
        private int chargeLimitPercent = 100;

        internal int ChargeLimitPercent => chargeLimitPercent < 10 ? 100 : Mathf.Clamp(chargeLimitPercent, 10, 100);
        public string SliderTitleKey => SliderTitle;
        public string SliderUnits => "%";
        public int SliderDecimalPlaces(int index) => 0;
        public float GetSliderMin(int index) => 10f;
        public float GetSliderMax(int index) => 100f;
        public float GetSliderValue(int index) => ChargeLimitPercent;
        public string GetSliderTooltipKey(int index) => SliderTooltip;
        public string GetSliderTooltip(int index) => Strings.Get(SliderTooltip).ToString();
        public void SetSliderValue(float value, int index)
        {
            chargeLimitPercent = Mathf.Clamp(Mathf.RoundToInt(value / 5f) * 5, 10, 100);
        }

        private static readonly System.Action<object, object> CopyHandler =
            (context, data) => ((DockingStation)context).CopyFrom(data);

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            Subscribe((int)GameHashes.CopySettings, CopyHandler, this);
        }

        private void CopyFrom(object data)
        {
            var source = data as GameObject;
            if (source == null) return;
            var other = source.GetComponent<DockingStation>();
            if (other != null)
            {
                chargeLimitPercent = other.ChargeLimitPercent;
                var ownSupply = GetComponent<BatteryReplacement>();
                var sourceSupply = source.GetComponent<BatteryReplacement>();
                if (ownSupply != null && sourceSupply != null)
                    ownSupply.SetPreventive(sourceSupply.PreventiveEnabled);
                var ownReserve = GetComponent<BatteryReserve>();
                var sourceReserve = source.GetComponent<BatteryReserve>();
                if (ownReserve != null && sourceReserve != null)
                    {
                    ownReserve.SetEnabled(sourceReserve.ReserveEnabled);
                }
            }
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            boosterService = GetComponent<DockBoosterStorage>();
            All.Add(this);
            FleetMenu.RefreshAvailability();
        }

        protected override void OnCleanUp()
        {
            All.Remove(this);
            FleetMenu.RefreshAvailability();
            Parking.ForgetStation(this);
            Reservations.Clear();
            base.OnCleanUp();
        }
    }
}
