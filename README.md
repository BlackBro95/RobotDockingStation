<div align="center">

<img src="workshop/media/Flydo_Docking_Station_Thumbnail_v2%281%29.webp" width="680" alt="Flydo Docking Station">

# Flydo Docking Station (FDS)

**Park. Recharge. Maintain. Upgrade. Rescue.**

[![Steam Workshop](https://img.shields.io/badge/Steam-Workshop-171a21?style=for-the-badge&logo=steam)](https://steamcommunity.com/sharedfiles/filedetails/?id=3860185723) [![Release](https://img.shields.io/github/v/release/BlackBro95/FlydoDockingStation?style=for-the-badge)](https://github.com/BlackBro95/FlydoDockingStation/releases/latest)

![DLC](https://img.shields.io/badge/DLC-Bionic_Booster_Pack-blue) [![License](https://img.shields.io/badge/License-View-lightgrey)](LICENSE.txt)

**English** · [Português Brasileiro](docs/README.pt-BR.md) · [Русский](docs/README.ru.md) · [한국어](docs/README.ko.md) · [简体中文](docs/README.zh-CN.md)

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3860185723) · [Releases](https://github.com/BlackBro95/FlydoDockingStation/releases) · [Changelog](CHANGELOG.md)

</div>

---

Give your Flydos a place to call home. FDS expands automation in Oxygen Not Included with a dedicated docking station, battery logistics, technical services and robot specialization. Formerly Robot Docking Station (RDS).

## What’s new in 1.0.3

New name and promotional artwork; updated localization. The fleet management button follows native menu behavior: it is disabled until a completed dock or living Flydo exists on any asteroid. Availability updates through events without an additional polling timer. Internal identifiers are preserved.

## ECO docking

<div align="center">
<img src="workshop/media/01%20charge%20and%20repair.gif" width="800" alt="ECO docking">
</div>

Idle Flydos return to a dock with a free slot. Parked robots suspend battery drain; powered docks recharge compatible rechargeable batteries up to a configurable limit. During a blackout charging pauses, while ECO parking remains available. Parking and maintenance areas are independent. Multiple docks can serve the fleet.

## Battery logistics

Three additional rechargeable power bank models include sealed and high-density alternatives. Maintain physical reserves of charged batteries, configure supply targets and prefer rechargeable batteries. Charging power is shared according to demand; disposable batteries cannot be recharged.

## Technical maintenance

<div align="center">
<img src="workshop/media/02%20how%20it%20works.gif" width="800" alt="Technical maintenance">
</div>

Qualified duplicants repair robots, install or remove cartridges, reset skills and dismantle robots in a suitable powered maintenance bay using the required resources. Dismantling is permanent; material recovery depends on integrity. The 6 × 4 station features animated consoles, a hydraulic arm and ECO/service effects.

## Progression and cartridges

<div align="center">
<img src="workshop/media/03%20back%20in%20the%20air.gif" width="800" alt="Progression and cartridges">
</div>

23 levels and 23 skills across four branches: industrial work (cargo, work speed and cartridge slots); energy and mobility (efficiency and flight speed); aquatic operations (protection, movement and underwater work with required upgrades); support and emergency operations (hospital transport and suffocation evacuation). Combine skills and installable cartridges to specialize each robot.

## Fleet management

<div align="center">
<img src="workshop/media/04%20whole%20fleet.gif" width="800" alt="Fleet management">
</div>

View profiles, battery status, integrity, experience, skills and cartridges. Rename and locate robots with native camera following. Filter, sort by cartridge, select multiple robots and issue collective commands across asteroids: hibernate, wake, request repairs or dismantling, and cancel applicable requests. The menu pauses the game and restores its previous pause state on closing.

## Emergency rescue

Automatic assistance can recover powerless Flydos when resources and rescue conditions permit. Specialized upgrades enable additional emergency support.

## Your colony, your rules

Configure parking capacity, energy consumption, charging efficiency and limits, battery reserves and automatic assistance. Some global settings may require a restart.

## Performance

Improvements introduced in 1.0.1 include more responsive fleet, skill and cartridge management, memory cleanup between save reloads, reduced routine logging and optional performance, memory and save-integrity diagnostics.

## Installation and compatibility

Requires Oxygen Not Included and The Bionic Booster Pack; minimum build 766861. Subscribe on Steam and enable the mod in the game, or extract the compiled release into the local mods directory. No other Flydo mod is required. Previous internal RDS identifiers remain unchanged; compatibility with overlapping mods is not guaranteed. Back up saves and avoid enabling duplicate copies.

## Languages and contributions

Five languages are included, with automatic/manual selection and external translation overrides. Report issues with game build, mod version, active mods, reproduction steps and relevant Player.log excerpts.

[Translation guide](TRANSLATING.md) · [Issues](https://github.com/BlackBro95/FlydoDockingStation/issues) · [Contributing](CONTRIBUTING.md)

## Building from source

Linux build requires the .NET SDK, game assemblies and Python for packaging.

```bash
git clone https://github.com/BlackBro95/FlydoDockingStation.git
cd FlydoDockingStation
chmod +x build.sh
./build.sh "$HOME/.config/unity3d/Klei/Oxygen Not Included/mods"
python3 tools/package_dist.py
```

## Credits and licensing

DOUGLASDFS — creator and developer. Peter Han — PLib 4.26.0 (MIT). Oxygen Not Included belongs to Klei Entertainment. Personal use and private modifications are permitted under the project license; redistribution of protected material requires permission. Community translation terms are separate.

[LICENSE](LICENSE.txt) · [TRANSLATION LICENSE](TRANSLATION_LICENSE.txt) · [THIRD-PARTY NOTICES](THIRD_PARTY_NOTICES.txt)
