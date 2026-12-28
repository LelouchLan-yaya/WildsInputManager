# Wilds Input Manager

**手柄自由改键 · 组合键绑定 · 集中模式左摇杆接管**

适用于《怪物猎人 荒野》和《凌越》的 Windows 手柄改键工具。把攻击换到肩键，菜单照旧翻页。常用的组合可以绑到一颗键上。开集中时默认瞄哪打哪，也能给指定招式改用左摇杆选方向。

14 种武器独立保存布局，装备后自动切换。游戏开着也能改，点「保存配置」后等管理器确认即可。

[**下载 Windows 稳定版**](https://github.com/LelouchLan-yaya/WildsInputManager/releases/latest) · [中文使用说明](dist/使用说明.md) · [English quick start](dist/Quick-start.md) · [更新记录](https://github.com/LelouchLan-yaya/WildsInputManager/releases) · [开发日志与视频分镜](docs/Devlog-2026-12-12-13.md)

![手柄编辑主页，选中 R1 后在右侧查看并调整关联动作](docs/images/wilds.png)

## [0.23.0 预发布版 1 · 下载与更新说明](https://github.com/LelouchLan-yaya/WildsInputManager/releases/tag/v0.23.0-preview.1)

按 ○／B 冲刺会切换道具时，打开「操作辅助 → 快捷盘操作 → 道具栏与快捷盘切页」，选择「解除道具右切」或给「下一件道具」指定其他按键，应用后保存。默认沿用游戏。盘内改键需要配套的 0.23.0 主脚本。菜单确认、取消和关盘时的直接操作保留原行为。

「手柄编辑 → 输入来源」可以查看实际按键，手动选择 Steam Controller、XInput 或系统提供的其他来源。Steam Controller（2026）建议选择类型 1 图标，保留 Steam Input 的标准手柄布局。硬件兼容性待真机验证。详见[中文说明](dist/使用说明.md)和[英文说明](dist/Quick-start.md)。最新正式版不包含这些预览功能。

## 按住连用与键鼠操作

在「操作辅助」里单独勾选需要的项目，保持「启用改键」开启，点「保存配置」。三项默认都关闭，旧配置也一样。

- **普通攻击**　拔刀后按住普通攻击 1 或 2，游戏允许时继续出招。特殊攻击或防御键按住时暂停。蓄力和派生手感可能改变，建议先在训练场试一项。
- **使用道具**　如果道具键会先收刀，继续按住，收刀后会尝试使用当前道具。看到使用动作就松手，长按可能连续消耗道具。
- **采集 / 剥取**　收刀后按住采集键走近素材。仅重试采集动作，不连续确认对话或操作设施。

松手即停止重试。开快捷盘、骑乘鹭鹰龙或游戏封锁输入时暂停。游戏仍决定何时接受动作，已开始的动作不会取消。此功能借鉴《世界》的 Better Input Detection，独立实现，无需安装原插件。两款游戏均已通过离线模拟，实际响应时机仍需实机确认。

**用鼠标也能接管集中吗？** 可以。保留游戏里的键鼠绑定，打开「出招方向修正」，勾选想接管的招式并保存。开集中，用鼠标瞄准，出招时按住 WASD 选方向。松开方向键或到达设定的交还时机后，方向交回准星。若改过移动键，用你实际的移动键。手柄图和快捷映射只改手柄。按住连用读取游戏合并后的动作输入，键鼠也可试用。

## 手柄编辑

按一下手柄上的键，右侧就会列出它绑定的动作。点图中的按键可锁定选择，没接手柄也能用鼠标编辑。想按动作查找，切换到「动作列表」即可。

- **常用组合攻击**　点手柄下方的「设置快捷键」，例如用 L3 同时输入两种普通攻击。两颗普通攻击键仍可单独使用。
- **自定义组合**　选择触发键，点「为 R1 添加组合键映射」等对应按钮。每条映射可用 1–3 键触发、同时输出 1–5 项，按武器和拔刀状态生效。可以选择是否保留原键功能。
- **一键诊断**　从右上角「?」检查游戏路径、框架、脚本和保存回执。

<details>
<summary>查看 Xbox 360 五键同时输入示例</summary>

![Xbox 360 原版布局示例，按下 LSB 同时输入 RB、Y、B、RT 和 LT](docs/images/combo.png)

示例展示可配置的输入数量。游戏根据当前状态判定出招。映射不会按顺序自动打连招。

</details>

## 先试一套布局

选择「使用案例」试试这套布局。DualSense 上，**R1 / △** 为两种普通攻击，**L1** 冲刺，**×** 回避，**□** 使用道具。按 **↑** 召唤鹭鹰龙，单击 **SHARE** 打开快捷盘，再按一次关闭，按触摸板打开地图。菜单确认和取消保持原来的操作。

Xbox 和 Switch Pro 用 **↑** 召唤鹭鹰龙，**LB / L** 冲刺。短按 **View / Back / −** 打开或关闭快捷盘，长按 1 秒打开地图。打开「操作辅助 → 快捷盘操作」可把地图长按时间调到 0.5–1.5 秒。已有配置和自定义预设保持原样。

打开「操作辅助 → 快捷盘操作」即可查看当前按键的用法。需要换键时，先核对箭头两边的变化，再点「使用推荐按键」。长按时间保持不变。点「应用」并保存。快捷盘入口避开了十字键和四个面键。四种盘内布局与右摇杆选取仍需实机确认。

| 想做什么 | 在哪里设置 |
| --- | --- |
| 只改拔刀后的输入 | 在「拔刀后」按动作选键。原版已经共用的按键会保留共用关系 |
| 切换武器时自动换键 | 先设置「通用」，再选武器，只改有差异的动作。支持全部 14 种武器 |
| 想用一颗键发动组合攻击 | 在手柄下方点「设置快捷键」，选触发键，决定是否保留原功能，再应用并保存 |
| 想按一颗键，同时输入三到五颗键 | 例如点图中的 R1，选「为 R1 添加组合键映射」，逐行选择输出，应用后保存 |
| 想知道某颗键控制什么 | 在「手柄编辑」按下实体键查看动作，点图中按键可锁定 |
| 保存后没有效果 | 在「游戏管理」运行「一键诊断」，检查当前游戏和脚本回执 |
| 两个攻击键按不齐 | 在「操作辅助」打开「优化组合键出招」。从 40 毫秒试起，单按觉得慢就调低 |
| 从奔跑滑到回避 | 「飞扑宽限」短暂延续手柄冲刺输入，已在《凌越》实机观察到效果。可在「操作辅助」中勾选「记录飞扑测试（本地）」做对照 |
| 集中时用左摇杆调整起手方向 | 打开「出招方向修正」，勾选招式，选择用摇杆控制多久。默认关闭 |
| 分享整套布局 | 从右下角「配置库」另存为 JSON。可导入、改名或更换存放目录 |

<details>
<summary>查看《凌越》手柄布局与出招方向示例</summary>

![凌越的手柄布局和飞扑宽限](docs/images/ascendance.png)

![勾选特殊纳刀并选择前半招，其他招式仍按准星方向出招](docs/images/focus.png)

</details>

## 0.20.3 出招方向修正

「出招方向修正」默认打开「推荐接管」。点击「更多招式」自行选择其他战斗招式。新方案默认不勾选，推荐不代表已经验证接管收益。[查看分析口径](docs/Turn-parameters.md)

### 改键提示

**原版同键动作**　手柄图在动作名下方标出原版按键。改一项后，点底部「查看」可挑选其他动作。以原版 R1 为例，冲刺、集中弱点攻击和增幅发动动作会互相推荐。已改过的项目、两项增幅纳刀操作和其他场景的操作默认不勾选。确认前可查看新增冲突。点「只改刚才那项」或忽略提示即可单独改键。通用修改保留已有武器覆盖。

**《凌越》的两个增幅输入**　原版 R1 对应「增幅发动动作」（键盘 Z），同时按 L3 + R3 对应「增幅发动」（键盘 G）。双摇杆放在同一行，两个键都能改。内置「使用案例」把前者改到 L1（Xbox 为 LB，Switch 为 L），普通攻击 1 留在 R1（RB、R），双摇杆保持原样。

**保留旧布局**　在「动作列表 → 增幅」查看实际按键。若普通攻击 1 和增幅发动动作都在 R1，冲刺和集中弱点攻击都在 L1，点「将『增幅发动动作』改为 L1」，再保存配置。若只想改盾斧，请先在「武器配置」选择盾斧。进训练场后，在剑模式按住 R2，分别核对变形斩和增幅的提示与实际输入。新布局的游戏内图标仍待实测。

**优化组合键出招**　先试 40 毫秒。两次普通攻击输入相隔很短且第一键仍按住时，尝试让游戏在同一帧识别两键。按住格挡或集中弱点攻击时跳过等待。单按仍可能延迟，新逻辑只通过了离线测试。

## 安装

**[0.22.0 预发布版](https://github.com/LelouchLan-yaya/WildsInputManager/releases/tag/v0.22.0-preview.1)**　新增组合键开盘、单动作解绑、同键轻按回避与长按冲刺、独立背键学习。直接读取 Edge 或 HID 时需保持管理器运行。镜像按键无法单独区分，支持键盘映射的手柄可用 F13–F24。详见[使用说明](dist/使用说明.md)。预览功能已完成离线模拟，待实机验证。

**升级至 0.23.0 预发布版时**　请先退出游戏和管理器，解压新版并运行其中的 EXE。选择「荒野」或「凌越」，点击主页下方的「更新脚本…」，核对游戏目录后点「更新脚本」。两款游戏分别检查。显示「脚本已安装」即可跳过。从 0.19.x 升级也要更新主脚本。可在「操作辅助」勾选「记录组合键测试（本地）」，分别在关闭优化、40 和 85 毫秒下测试。测完取消勾选并保存。从 0.20.0 至 0.20.2 升级也请更新方向脚本。按住连用需要 0.21.0 主脚本，内置框架保持不变。安装文件已包含在 EXE 中，无需联网。

需要 Windows x64、.NET Framework 4.8 和 Steam 版游戏。界面支持 15 种语言，提供五套手柄图标。手柄改键与键鼠绑定相互独立。

1. 从 [稳定版](https://github.com/LelouchLan-yaya/WildsInputManager/releases/latest) 或 [0.23.0 预发布版](https://github.com/LelouchLan-yaya/WildsInputManager/releases/tag/v0.23.0-preview.1) 下载文件名以 **Unified.zip** 结尾的玩家包，解压后运行 `WildsInputManager.exe`。
2. 选手柄和游戏。游戏内图标选同一编号，先还原 Steam Input 和手柄软件里的按键交换。
3. 退出游戏，在「游戏管理」核对目录。已有可用的 REFramework 可以保留。缺少框架时，点「安装框架」，可勾选「同时安装或更新改键脚本」并确认安装非官方兼容版。
4. 按提示点「安装脚本」或「更新脚本」。只替换有差异的脚本，旧文件自动备份，已有配置保留。看到「脚本已安装」后选预设，勾选「启用改键」并保存。从 Steam 启动游戏。

快捷映射仅完成离线验证，建议先在训练场试用。详见[快捷映射与诊断](dist/使用说明.md#单键发动组合攻击)。

之后可以在游戏运行时修改配置。切回游戏，等管理器显示「游戏已应用配置」。使用 Edge 或 HID 独立背键时，保持管理器运行，可最小化。点右上角 **?** 可试改按键、查看冲突，或直接练习长按冲刺。

## 兼容性与反馈

- 两款游戏的配置和招式记录分别保存。安装前请看[已测试版本与第三方说明](dist/Third-party.md)。程序未签名。
- 《凌越》单独提供可选的增幅招式。各版本只显示本版有依据的阶段，不从旧训练记录扩充动作列表。
- [提交反馈](https://github.com/LelouchLan-yaya/WildsInputManager/issues) 时请附游戏版本、手柄型号、武器、原键和目标键，以及复现步骤。请遮住截图中的账户信息和私人路径。

## English

Remap controller actions for **Monster Hunter Wilds** and **Ascendance** while keeping menu navigation intact. Set a shared layout, override it per weapon and switch automatically when you equip a different weapon. Save changes while playing, adjust the two-button input window, or choose when Focus Mode regains control of your facing.

## [0.23.0 preview 1 · Download and release notes](https://github.com/LelouchLan-yaya/WildsInputManager/releases/tag/v0.23.0-preview.1)

**Does sprinting with Circle / B scroll through items?** Open **Input assists → Radial menu controls → Item bar & radial pages**. Choose **Unbind next item** or assign another button, then apply and save. Update the main script to 0.23.0 for each game you use. The in-game prompt may still show the original button.

**Is your controller missing in the editor?** Try **Input source** in the controller editor. Steam Controller (2026) support is experimental and awaits hardware verification. Use Type 1 icons and a standard Steam Input gamepad layout. See the [quick start](dist/Quick-start.md) for setup and test coverage.

## Hold to repeat and mouse controls

Open **Input assists**, choose individual actions, leave **Enable remapping** on and click **Save layout**. All three options start off, including on existing layouts.

- **Standard attack** — With your weapon drawn, hold either normal attack to keep trying as the game allows. Holding special attack or guard suspends this. Try it in training first, as it may affect charged moves and follow-ups.
- **Use item** — If pressing the item button sheathes your weapon, keep holding it to use the selected item once sheathed. Release when use starts to avoid consuming more items.
- **Gather / carve** — With your weapon sheathed, hold gather as you approach materials. This does not repeat dialogue confirmation or facility actions.

Release to stop retrying. Retries pause while riding a Seikret, using the radial menu or when inputs are sealed. The game decides when actions are available. No animation cancels. Inspired by Better Input Detection for World, implemented independently. No World plugin needed. Tested in offline simulations for both games. In-game timing still needs confirmation.

**Playing with mouse and keyboard?** Keep your in-game bindings. Open **Directional Control**, select moves and save. Aim with the mouse in Focus Mode and hold WASD as you start a selected move to steer it. Release movement or reach your chosen handoff point to return control to the reticle. If you rebound movement, use those keys instead. Pad remapping and shortcuts are controller-only. Hold to repeat uses merged action inputs and can also be tried with mouse and keyboard.

**New in 0.17.0** — Select any button in the Pad editor to see its actions. Set a shortcut for both standard attacks, or map one to three triggers to as many as five simultaneous inputs. Choose whether to keep the original input. Open Diagnostics under **?** to check your installation. The new shortcuts have passed offline tests for both games and still need in-game verification.

**Actions with the same default button**　The controller view shows the original button under each action. After a change, review the suggestion at the bottom. Sprint, Focus Strike and Boost action are suggested together if still on their default button. Other contexts and customized bindings start unchecked. Review new conflicts before confirming or dismiss the suggestion to keep just your edit. Common edits preserve weapon overrides.

**Ascendance Boost controls**　The original R1 input is **Boost action** (keyboard Z). Press L3 + R3 together to **Activate Boost** (keyboard G). Edit the two stick buttons on the same row. The built-in example moves Boost action to L1 (Xbox LB, Switch L), keeps Attack 1 on R1 (RB, R) and preserves the two stick buttons.

**Keep your existing layout**　Under **Boost**, if Attack 1 and Boost action share R1 while Sprint and Focus Strike share L1, choose **Set Boost action to L1** and save. Select Charge Blade first to limit this edit to one weapon. In training, hold R2 in sword mode and compare the two prompts with the moves on R1 and L1. The in-game icons still need verification.

**Combo input buffer**　Start at 40 ms. The script tries to deliver both attacks on the same frame when their presses overlap within the window. Holding Guard or Focus Strike skips the wait. Single attacks may still be delayed. These changes have offline coverage only.

**[0.22.0 prerelease](https://github.com/LelouchLan-yaya/WildsInputManager/releases/tag/v0.22.0-preview.1)** — Radial menu chords, individual unbinding, tap to evade / hold to dash, and paddle learning. Direct Edge and HID inputs require the editor to stay open. Mirrored inputs need an independent hardware assignment such as F13–F24. See the [quick start](dist/Quick-start.md). Tested offline, awaiting in-game verification.

**Upgrading to the 0.23.0 preview**　Close the game and editor. Extract the new ZIP and run the new EXE. Select Wilds or Ascendance, click **Update scripts…** at the bottom of the main screen, check the game folder and click **Update scripts**. Repeat for the other game if needed. Skip this step if you see **Scripts installed**. The attack-pair recorder requires the 0.20.0 main Lua script. Update it even if you already use 0.19.x. Dive grace still supports up to 500 ms. Update the direction script when upgrading from 0.20.0 through 0.20.2. Hold to repeat requires the 0.21.0 main script and the optional framework is unchanged. If REFramework is missing, **Install framework** offers to install both scripts at the same time. Script updates leave existing configurations and frameworks intact.

In Focus, attacks normally follow the reticle. Select **Recommended** or **More moves**, check the moves you want and choose how long stick input takes priority. Suggestions are optional. Individual moves still need in-game verification. Training logging is available under **Diagnostics**.

[Download the stable Unified ZIP](https://github.com/LelouchLan-yaya/WildsInputManager/releases/latest) · [Installation and controls](dist/Quick-start.md) · [Compatibility](dist/Third-party.md)

## 开发与许可

[构建与测试](docs/Development.md) · [性能测试](dev/Performance.md) · [多语言术语](多语言术语.md) · [凌越增幅动作表](凌越增幅动作清单.csv)

本项目为非官方社区工具。原创代码采用 [MIT 许可](LICENSE)。REFramework 保留[上游许可](dist/LICENSE-REFramework.txt)。游戏图标、按键纹理、标志和截图中的游戏素材归各自权利人所有，详见[第三方说明](dist/Third-party.md)。
