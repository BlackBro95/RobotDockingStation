<div align="center">

<img src="../workshop/media/Flydo_Docking_Station_Thumbnail_v2%281%29.webp" width="680" alt="Flydo Docking Station">

# Flydo Docking Station (FDS)

**停靠、充电、维护、升级、救援。**

[![Steam Workshop](https://img.shields.io/badge/Steam-Workshop-171a21?style=for-the-badge&logo=steam)](https://steamcommunity.com/sharedfiles/filedetails/?id=3860185723) [![Release](https://img.shields.io/github/v/release/BlackBro95/FlydoDockingStation?style=for-the-badge)](https://github.com/BlackBro95/FlydoDockingStation/releases/latest)

![DLC](https://img.shields.io/badge/DLC-Bionic_Booster_Pack-blue) [![License](https://img.shields.io/badge/License-View-lightgrey)](../LICENSE.txt)

[English](../README.md) · [Português Brasileiro](README.pt-BR.md) · [Русский](README.ru.md) · [한국어](README.ko.md) · **简体中文**

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3860185723) · [Releases](https://github.com/BlackBro95/FlydoDockingStation/releases) · [Changelog](../CHANGELOG.md)

</div>

---

为飞寻机提供一个家。FDS 通过专用停靠站、电池物流、技术维护和机器人专业化扩展《缺氧》的自动化系统。原名 Robot Docking Station (RDS)。

## 1.0.3 更新内容

新名称、宣传素材和本地化更新。管理按钮采用原生菜单行为：任意小行星存在已建成的停靠站或存活的飞寻机时才启用。通过事件更新可用状态，无需额外轮询计时器。保留内部标识符。

## ECO 停靠

<div align="center">
<img src="../workshop/media/01%20charge%20and%20repair.gif" width="800" alt="ECO 停靠">
</div>

空闲飞寻机返回有空位的停靠站。停靠时暂停电池消耗；通电的停靠站将兼容充电电池充至设定上限。停电时暂停充电，但仍可停靠。停靠区与维护区独立，机队可使用多个停靠站。

## 电池物流

新增三种充电电池，包括密封型和高密度型。储备实际充满的电池，设置供应目标并优先使用充电电池。充电功率按需求共享；一次性电池不可充电。

## 技术维护

<div align="center">
<img src="../workshop/media/02%20how%20it%20works.gif" width="800" alt="技术维护">
</div>

合格复制人使用所需资源，在通电的适用维护区进行维修、安装或拆除模块、重置技能和拆解。拆解不可逆，材料回收量取决于完整度。6 × 4 停靠站具有动态控制台、液压机械臂以及 ECO 和维护特效。

## 成长与模块

<div align="center">
<img src="../workshop/media/03%20back%20in%20the%20air.gif" width="800" alt="成长与模块">
</div>

23 个等级和 23 项技能分为四个方向：工业（载货、工作速度和模块槽）；能源与移动（效率和飞行速度）；水下作业（具备所需升级时的防护、移动和水下工作）；支援与紧急救援（送医和窒息撤离）。结合技能与可安装模块，让每台机器人专业化。

## 机队管理

<div align="center">
<img src="../workshop/media/04%20whole%20fleet.gif" width="800" alt="机队管理">
</div>

查看档案、电池、完整度、经验、技能和模块。重命名机器人并使用原生镜头跟随定位。支持筛选、按模块排序、多选及跨小行星批量指令：休眠、唤醒、请求维修或拆解以及取消适用请求。打开菜单自动暂停，关闭时恢复之前的暂停状态。

## 紧急救援

资源和救援条件满足时，自动援助可恢复耗尽电量的飞寻机。专业升级提供额外紧急支援能力。

## 你的殖民地，你的规则

可设置停靠容量、能源消耗、充电效率和上限、电池储备及自动援助。部分全局设置可能需要重启。

## 性能

1.0.1 改善了机队、技能和模块管理的响应速度，优化存档重新加载之间的内存清理，减少常规日志，并提供可选性能、内存和存档完整性诊断。

## 安装与兼容性

需要《缺氧》和 The Bionic Booster Pack，最低构建版本 766861。在 Steam 订阅并在游戏中启用，或将编译好的发布包解压到本地模组目录。无需其他飞寻机模组。RDS 内部标识符不变；不保证与功能重叠的模组兼容。请备份存档并避免同时启用重复副本。

## 语言与贡献

内置五种语言，支持自动/手动选择和外部翻译覆盖。报告问题时请提供游戏构建版本、模组版本、启用的模组、复现步骤及相关 Player.log 内容。

[Translation guide](../TRANSLATING.md) · [Issues](https://github.com/BlackBro95/FlydoDockingStation/issues) · [Contributing](../CONTRIBUTING.md)

## 源码构建

Linux 构建需要 .NET SDK、游戏程序集和用于打包的 Python。

```bash
git clone https://github.com/BlackBro95/FlydoDockingStation.git
cd FlydoDockingStation
chmod +x build.sh
./build.sh "$HOME/.config/unity3d/Klei/Oxygen Not Included/mods"
python3 tools/package_dist.py
```

## 制作人员与许可

DOUGLASDFS — 作者和开发者。Peter Han — PLib 4.26.0（MIT）。《缺氧》归 Klei Entertainment 所有。项目许可允许个人使用和私人修改；再分发受保护材料需要授权。社区翻译适用单独条款。

[LICENSE](../LICENSE.txt) · [TRANSLATION LICENSE](../TRANSLATION_LICENSE.txt) · [THIRD-PARTY NOTICES](../THIRD_PARTY_NOTICES.txt)
