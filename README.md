# Wilds Input Manager

**手柄自由改键 · 组合键绑定 · 集中模式左摇杆接管**

适用于《怪物猎人 荒野》和《凌越》的 Windows 手柄改键工具。把攻击换到肩键，菜单照旧翻页。常用的组合可以绑到一颗键上。按住集中时，也能为指定招式选择左摇杆起手方向和准星恢复时机。

14 种武器独立保存布局，装备后自动切换。游戏开着也能改，点「保存配置」后等管理器确认即可。

[**下载 Windows 版**](https://github.com/LelouchLan-yaya/WildsInputManager/releases/latest) · [中文使用说明](dist/使用说明.md) · [English quick start](dist/Quick-start.md) · [更新记录](https://github.com/LelouchLan-yaya/WildsInputManager/releases) · [开发日志与视频分镜](docs/Devlog-2026-12-12-13.md)

![手柄编辑主页，选中 R1 后在右侧查看并调整关联动作](docs/images/wilds.png)

## 0.17.0 新增手柄编辑

按一下手柄上的键，右侧就会列出它绑定的动作。点图中的按键可锁定选择，没接手柄也能用鼠标编辑。想按动作查找，切换到「动作列表」即可。

- **常用组合攻击**　点手柄下方的「设置快捷键」，例如用 L3 同时输入两种普通攻击。R1 和 L1 仍可单独使用。
- **自定义组合**　选择触发键，点「为 R1 添加组合键映射」等对应按钮。每条映射可用 1–3 键触发、同时输出 1–5 项，按武器和拔刀状态生效。可以选择是否保留原键功能。
- **一键诊断**　从右上角「?」检查游戏路径、框架、脚本和保存回执。

<details>
<summary>查看 Xbox 360 五键同时输入示例</summary>

![Xbox 360 原版布局示例，按下 LSB 同时输入 RB、Y、B、RT 和 LT](docs/images/combo.png)

示例展示可配置的输入数量。游戏根据当前状态判定出招。映射不会按顺序自动打连招。

</details>

## 先试一套布局

以 DualSense 的「新版」预设为例，按 **R1 / L1** 出普通攻击，**□** 回避，**×** 使用道具。长按 **SHARE** 打开快捷盘，按触摸板打开地图。菜单确认和取消保持原来的操作。

没有触摸板的手柄默认长按右侧面键开快捷盘。请按游戏内的快捷盘类型检查同键提示，也可以自己换入口。

| 想做什么 | 在哪里设置 |
| --- | --- |
| 只改拔刀后的输入 | 在「拔刀后」按动作选键。原版已经共用的按键会保留共用关系 |
| 切换武器时自动换键 | 先设置「通用」，再选武器，只改有差异的动作。支持全部 14 种武器 |
| 想用一颗键发动组合攻击 | 在手柄下方点「设置快捷键」，选触发键，决定是否保留原功能，再应用并保存 |
| 想按一颗键，同时输入三到五颗键 | 例如点图中的 R1，选「为 R1 添加组合键映射」，逐行选择输出，应用后保存 |
| 想知道某颗键控制什么 | 在「手柄编辑」按下实体键查看动作，点图中按键可锁定 |
| 保存后没有效果 | 在「游戏管理」运行「一键诊断」，检查当前游戏和脚本回执 |
| 两个攻击键按不齐 | 在「操作辅助」打开「优化组合键出招」。从 40 毫秒试起，单按觉得慢就调低 |
| 从奔跑滑到回避 | 开启「飞扑宽限」，收刀后背向怪物奔跑，保持方向滑到回避键。可从 120 毫秒试起 |
| 集中时用左摇杆调整起手方向 | 打开「出招方向修正」，勾选招式并调整准星恢复时机。默认关闭 |
| 分享整套布局 | 从右下角「配置库」另存为 JSON。可导入、改名或更换存放目录 |

<details>
<summary>查看《凌越》与铳枪增幅方向修正示例</summary>

![凌越的手柄布局和飞扑宽限](docs/images/ascendance.png)

![铳枪的 15 个增幅阶段可以逐项设置，实验功能默认关闭](docs/images/focus.png)

</details>

## 安装

**使用 0.17.1 构建时**　退出游戏和管理器，解压新版并运行其中的 EXE。选择「荒野」或「凌越」，点击主页下方的「更新脚本…」，核对游戏目录后点「更新脚本」。两款游戏分别检查。显示「脚本已安装」即可跳过。0.17.1 沿用 0.17.0 的两份脚本和内置框架。安装文件已包含在 EXE 中，无需联网。

需要 Windows x64、.NET Framework 4.8 和 Steam 版游戏。界面支持 15 种语言，提供五套手柄图标。仅修改手柄输入。

1. 在 [Releases](https://github.com/LelouchLan-yaya/WildsInputManager/releases/latest) 下载文件名以 **Unified.zip** 结尾的玩家包，解压后运行 `WildsInputManager.exe`。
2. 选手柄和游戏。游戏内图标选同一编号，先还原 Steam Input 和手柄软件里的按键交换。
3. 退出游戏，在「游戏管理」核对目录。已有可用的 REFramework 可以保留。缺少框架时，点「安装框架」，可勾选「同时安装或更新改键脚本」并确认安装非官方兼容版。
4. 按提示点「安装脚本」或「更新脚本」。只替换有差异的脚本，旧文件自动备份，已有配置保留。看到「脚本已安装」后选预设，勾选「启用改键」并保存。从 Steam 启动游戏。

快捷映射仅完成离线验证，建议先在训练场试用。详见[快捷映射与诊断](dist/使用说明.md#单键发动组合攻击)。

之后可以在游戏运行时修改配置。切回游戏，等管理器显示「游戏已应用配置」。管理器可随时关闭。点右上角 **?** 可重看教学。

## 兼容性与反馈

- 两款游戏的配置和招式记录分别保存。安装前请看[已测试版本与第三方说明](dist/Third-party.md)。程序未签名。
- 支持分别设置《凌越》的 204 个增幅阶段。其中 186 个标为「实验」，游戏可能忽略或覆盖转向请求。新增转向和飞扑宽限仅通过离线测试，默认关闭。详见[采集说明](docs/Turn-parameters.md)。
- [提交反馈](https://github.com/LelouchLan-yaya/WildsInputManager/issues) 时请附游戏版本、手柄型号、武器、原键和目标键，以及复现步骤。请遮住截图中的账户信息和私人路径。

## English

Remap controller actions for **Monster Hunter Wilds** and **Ascendance** while keeping menu navigation intact. Set a shared layout, override it per weapon and switch automatically when you equip a different weapon. Save changes while playing, adjust the two-button input window, or choose when Focus Mode regains control of your facing.

**New in 0.17.0** — Select any button in the Pad editor to see its actions. Set a shortcut for both standard attacks, or map one to three triggers to as many as five simultaneous inputs. Choose whether to keep the original input. Open Diagnostics under **?** to check your installation. The new shortcuts have passed offline tests for both games and still need in-game verification.

**For 0.17.1 builds**　Close the game and editor. Extract the new ZIP and run the new EXE. Select Wilds or Ascendance, click **Update scripts…** at the bottom of the main screen, check the game folder and click **Update scripts**. Repeat for the other game if needed. Skip this step if you see **Scripts installed**. Version 0.17.1 includes the same two scripts and optional framework as 0.17.0. Both are bundled in the EXE for offline setup. If REFramework is missing, **Install framework** offers to install both scripts at the same time. Script updates leave existing configurations and frameworks intact.

Dive grace and experimental turn stages are off by default and have only been tested offline.

[Download the Unified ZIP](https://github.com/LelouchLan-yaya/WildsInputManager/releases/latest) · [Installation and controls](dist/Quick-start.md) · [Compatibility](dist/Third-party.md)

## 开发与许可

[构建与测试](docs/Development.md) · [性能测试](dev/Performance.md) · [多语言术语](多语言术语.md) · [凌越增幅动作表](凌越增幅动作清单.csv)

本项目为非官方社区工具。原创代码采用 [MIT 许可](LICENSE)。REFramework 保留[上游许可](dist/LICENSE-REFramework.txt)。游戏图标、按键纹理、标志和截图中的游戏素材归各自权利人所有，详见[第三方说明](dist/Third-party.md)。
