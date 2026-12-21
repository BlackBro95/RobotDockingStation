using TUNING;
using UnityEngine;

namespace RobotDockingStation
{
    public sealed class DockingStationConfig : IBuildingConfig
    {
        public const string ID = "RobotDockingStation";

        // The Flydo and its portable batteries belong to the Bionic Booster Pack.
        public override string[] GetRequiredDlcIds() => DlcManager.DLC3;

        public override BuildingDef CreateBuildingDef()
        {
            // First original graphic prototype. Fall back to the old footprint if the asset is missing.
            const string original = "rds_robot_dock_kanim";
            bool hasOriginal = Assets.GetAnim(original) != null;
            Debug.Log("[RobotDockingStation] DockVisual asset=" + (hasOriginal ? original : "fallback") +
                " dimensions=" + (hasOriginal ? "6x4" : "2x2"));
            var def = BuildingTemplates.CreateBuildingDef(ID, hasOriginal ? 6 : 2, hasOriginal ? 4 : 2,
                hasOriginal ? original : "sweep_bot_base_station_kanim", 30, 30f,
                new float[] { 800f }, MATERIALS.REFINED_METALS, 1600f,
                BuildLocationRule.OnFloor, noise: NOISE_POLLUTION.NONE,
                decor: BUILDINGS.DECOR.PENALTY.TIER1);
            def.AudioCategory = "Metal";
            def.Floodable = false;
            def.ViewMode = OverlayModes.Power.ID;
            def.RequiresPowerInput = true;
            def.EnergyConsumptionWhenActive = 0f;
            def.SelfHeatKilowattsWhenActive = 0f;
            def.ExhaustKilowattsWhenActive = 0f;
            def.AddSearchTerms(STRINGS.SEARCH_TERMS.ROBOT);
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            var reserve = go.AddOrGet<Storage>();
            reserve.storageID = BatteryReserve.ReserveId;
            reserve.capacityKg = 1f; // transport budget, not a slot count
            reserve.storageFilters = new System.Collections.Generic.List<Tag> { GameTags.ChargedPortableBattery };
            reserve.showInUI = true;
            reserve.showDescriptor = false;
            reserve.showCapacityStatusItem = false;
            reserve.showCapacityAsMainStatus = false;
            reserve.allowItemRemoval = false; // reserved stock, not a public battery source
            reserve.fetchCategory = Storage.FetchCategory.Building;
            reserve.SetDefaultStoredItemModifiers(Storage.StandardSealedStorage);
            var filter = go.AddOrGet<TreeFilterable>();
            filter.storageToFilterTag = reserve.storageID;
            filter.dropIncorrectOnFilterChange = false;
            filter.autoSelectStoredOnLoad = false;
            filter.filterByStorageCategoriesOnSpawn = false;
            filter.preventAutoAddOnDiscovery = true;
            filter.tintOnNoFiltersSet = false;
            filter.copySettingsEnabled = false;
            Prioritizable.AddRef(go);
            var delivery = go.AddOrGet<ManualDeliveryKG>();
            delivery.SetStorage(reserve);
            delivery.RequestedItemTag = GameTags.ChargedPortableBattery;
            delivery.ForbiddenTags = new[] { ReserveBatteryEligibility.NotEligible };
            delivery.capacity = 0f;
            delivery.refillMass = 0f;
            delivery.MinimumMass = 1f;
            delivery.FillToCapacity = false;
            delivery.allowPause = false;
            delivery.ShowStatusItem = false;
            delivery.operationalRequirement = Operational.State.None;
            delivery.choreTypeIDHash = Db.Get().ChoreTypes.PowerFetch.IdHash;
            delivery.handlePrioritizable = false;

            // Temporary maintenance staging, independent of private batteries.
            var boosters = go.AddComponent<Storage>();
            boosters.storageID = DockBoosterStorage.Id;
            boosters.capacityKg = 1f; // recalculated from actual prefab unit masses on spawn
            boosters.storageFilters = new System.Collections.Generic.List<Tag>(BoosterInstallation.Supported);
            boosters.showInUI = false;
            boosters.showDescriptor = false;
            boosters.showCapacityStatusItem = false;
            boosters.showCapacityAsMainStatus = false;
            boosters.allowItemRemoval = false;
            boosters.allowUIItemRemoval = false;
            boosters.fetchCategory = Storage.FetchCategory.Building;
            boosters.SetDefaultStoredItemModifiers(Storage.StandardSealedStorage);
            // Same native delivery mechanism as the battery reserve, with explicit storage binding.
            var boosterDelivery = go.AddComponent<ManualDeliveryKG>();
            boosterDelivery.SetStorage(boosters);
            boosterDelivery.RequestedItemTag = BoosterInstallation.Supported[0];
            boosterDelivery.capacity = 0f;
            boosterDelivery.refillMass = 0f;
            boosterDelivery.MinimumMass = 1f;
            boosterDelivery.FillToCapacity = false;
            boosterDelivery.allowPause = false;
            boosterDelivery.ShowStatusItem = true;
            boosterDelivery.operationalRequirement = Operational.State.None;
            // Normal supply chore; retain the proven delivery and storage mechanism.
            boosterDelivery.choreTypeIDHash = Db.Get().ChoreTypes.Fetch.IdHash;
            boosterDelivery.handlePrioritizable = false;

        }
        public override void DoPostConfigureComplete(GameObject go) { go.AddOrGet<DockingStation>(); go.AddOrGet<EcoCharging>(); go.AddOrGet<BatteryReserve>(); go.AddOrGet<BatteryReplacement>(); go.AddOrGet<DockBatteryPolicy>(); go.AddOrGet<CopyBuildingSettings>(); go.AddOrGet<BoosterServiceWorkable>(); go.AddOrGet<DockBoosterStorage>(); go.AddOrGet<MaintenanceVisual>(); }
    }
}
