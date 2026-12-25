# Flydo Docking Station (FDS)
**Park. Recharge. Maintain. Upgrade. Rescue.**
Formerly Robot Docking Station (RDS). Give your Flydos a home in Oxygen Not Included.
## What's new in 1.0.3
- New name and promotional artwork.
- The fleet management button stays disabled until a completed dock or a living Flydo exists on any asteroid. Existing saves and internal IDs are preserved.
## Features
- ECO parking: idle Flydos return to a dock, suspend battery drain and recharge compatible batteries at powered docks.
- Configurable parking, charging, battery reserves and automatic assistance; three additional rechargeable battery models.
- Fleet profiles, camera following, sorting, collective commands and automatic pause in the fleet menu.
- Technical maintenance: repair, cartridges, skill reset and dismantling by qualified duplicants.
- 23 levels and 23 skills: industrial work, mobility, energy efficiency, aquatic operations and emergency rescue.
**Requires The Bionic Booster Pack.** Minimum build 766861. No other Flydo mod required. Compatibility with overlapping mods is not guaranteed. Back up your saves.

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3860185723) · [Developer documentation](README_DEVELOPMENT.md) · [Translation guide](TRANSLATING.md)

## Languages / Idiomas
- [en](workshop/descriptions/en.txt)
- [pt-BR](workshop/descriptions/pt-BR.txt)
- [ru](workshop/descriptions/ru.txt)
- [ko](workshop/descriptions/ko.txt)
- [zh-CN](workshop/descriptions/zh-CN.txt)

## Credits and license
DOUGLASDFS — author. PLib 4.26.0 by Peter Han (MIT). Oxygen Not Included belongs to Klei Entertainment. See [project license](LICENSE.txt), [translation license](TRANSLATION_LICENSE.txt) and [third-party notices](THIRD_PARTY_NOTICES.txt).

## Build
```sh
chmod +x build.sh
./build.sh "$HOME/.config/unity3d/Klei/Oxygen Not Included/mods"
python3 tools/package_dist.py
```
