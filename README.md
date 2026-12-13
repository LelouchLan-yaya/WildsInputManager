# Wilds Input Manager

**把攻击换到肩键，菜单依然照常操作。**

《怪物猎人 荒野》与《凌越》的 Windows 手柄改键工具。可以给太刀和双剑各存一套布局，换武器时自动切换。游戏开着也能改，点「保存配置」后等管理器确认即可。

[**下载 Windows 版**](https://github.com/LelouchLan-yaya/WildsInputManager/releases/latest) · [中文使用说明](dist/使用说明.md) · [English quick start](dist/Quick-start.md) · [更新记录](https://github.com/LelouchLan-yaya/WildsInputManager/releases)

![荒野的 DualSense 新版布局，普通攻击换到 R1 与 L1，回避换到方框](docs/images/wilds.png)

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

**升级到 0.17.0**时，请先退出游戏和管理器，替换 EXE，再到「游戏管理」为每款游戏更新两份 Lua 脚本。原配置与可用的 REFramework 可以保留。

需要 Windows x64、.NET Framework 4.8 和 Steam 版游戏。界面支持 15 种语言，提供五套手柄图标。仅修改手柄输入。

1. 在 [Releases](https://github.com/LelouchLan-yaya/WildsInputManager/releases/latest) 下载文件名以 **Unified.zip** 结尾的玩家包，解压后运行 `WildsInputManager.exe`。
2. 选手柄和游戏。游戏内图标选同一编号，先还原 Steam Input 和手柄软件里的按键交换。
3. 退出游戏，打开「游戏管理」核对目录。可保留正在正常工作的 REFramework，也可以选择安装随包提供的非官方兼容版。
4. 点「安装或更新脚本」，选预设，勾选「启用改键」并保存。从 Steam 启动游戏。

快捷映射仅完成离线验证，建议先在训练场试用。详见[快捷映射与诊断](dist/使用说明.md#单键发动组合攻击)。

之后可以在游戏运行时修改配置。切回游戏，等管理器显示「游戏已应用配置」。管理器可随时关闭。点右上角 **?** 可重看教学。

## 兼容性与反馈

- 两款游戏的配置和招式记录分别保存。安装前请看[已测试版本与第三方说明](dist/Third-party.md)。程序未签名。
- 0.16.2 支持分别设置《凌越》的 204 个增幅阶段。其中 186 个标为「实验」，游戏可能忽略或覆盖转向请求。新增转向和飞扑宽限仅通过离线测试，默认关闭。详见[采集说明](docs/Turn-parameters.md)。
- [提交反馈](https://github.com/LelouchLan-yaya/WildsInputManager/issues) 时请附游戏版本、手柄型号、武器、原键和目标键，以及复现步骤。请遮住截图中的账户信息和私人路径。

## English

Remap controller actions for **Monster Hunter Wilds** and **Ascendance** while keeping menu navigation intact. Set a shared layout, override it per weapon and switch automatically when you equip a different weapon. Save changes while playing, adjust the two-button input window, or choose when Focus Mode regains control of your facing.

Upgrading to 0.17.0? Close the game and editor, replace the EXE and update both Lua scripts for each game. Dive grace and experimental turn stages are off by default and have only been tested offline.

[Download the Unified ZIP](https://github.com/LelouchLan-yaya/WildsInputManager/releases/latest) · [Installation and controls](dist/Quick-start.md) · [Compatibility](dist/Third-party.md)

## 开发与许可

[构建与测试](docs/Development.md) · [性能测试](dev/Performance.md) · [多语言术语](多语言术语.md) · [凌越增幅动作表](凌越增幅动作清单.csv)

本项目为非官方社区工具。原创代码采用 [MIT 许可](LICENSE)。REFramework 保留[上游许可](dist/LICENSE-REFramework.txt)。游戏图标、按键纹理、标志和截图中的游戏素材归各自权利人所有，详见[第三方说明](dist/Third-party.md)。
