# 构建与测试

在 Windows x64 上，从仓库根目录使用 PowerShell 7 和 .NET Framework 4.8 构建。Lua 模拟测试使用带有 Lua 5.4 的 Python lupa 包。

手柄图由 dev/RenderPads.cs 离线绘制，和交互层共用 src/PadLayout.cs 的按键坐标。修改外形或坐标后，先运行 .\dev\render_pads.ps1 生成两套主题共十张 PNG，再构建管理器。日常构建直接使用仓库里的 PNG。界面基准测试也会检查五款手柄在两种主题、两种窗口宽度下的按键中心命中情况。

```powershell
python dev/compile_stages.py --check
& .\src\build.ps1
$checks = Join-Path $PWD ("dev\checks-" + [guid]::NewGuid().ToString("N"))
& .\dist\WildsInputManager.exe --test $checks | Out-Null
if ($LASTEXITCODE) { throw "UI test failed" }
& .\dist\WildsInputManager.exe --proof "$checks-proof" | Out-Null
if ($LASTEXITCODE) { throw "DPI test failed" }
& .\dev\test_fonts.ps1
python -X utf8 dev/test.py $checks
python -X utf8 dev/test_direction.py
& .\dev\bench_ui.ps1
```

- 构建脚本把两份 Lua、界面、字体设置、动作表和可选的框架压缩包嵌入 EXE。脚本路径和字节内容影响安装状态检查。
- 测试在新目录中使用模拟的游戏目录。测试生成的 JSON 只用于回归检查，避免复制到实际游戏目录。
- 字体检查覆盖 15 种语言。性能脚本测量界面线程的同步工作，详见[测试记录](../dev/Performance.md)。
- [荒野](../荒野起手转向动作表.csv)和[凌越](../凌越起手转向动作表.csv)分别使用独立动作表。实测角度和连段参数含义不同。
- `src/REFramework01240.gz` 是第三方二进制依赖。构建时只嵌入资源，不执行安装。来源、校验值和适配范围见[第三方说明](../dist/Third-party.md)。

## 0.16.1

复用按键分类和文字渲染结果，长列表按可见范围加载。保留字体三倍采样、阴影和导虫动效。脚本与 0.16.0 相同。

## 0.16.2

编辑 src/StageTurns.json 后运行 python dev/compile_stages.py，再构建程序。该工具按游戏和动作槽位生成 Lua 选择表。附带的两份 CSV 保存了完整的读取结果，见[参数说明](Turn-parameters.md)。新增功能尚未逐招验证。

## 0.17.0

手柄示意图和快捷映射在 src/Studio.cs，后台状态采样在 src/PadMonitor.cs，诊断在 src/Diagnostics.cs。旧配置可省略 routes。每条映射含 title、on、keep、scope、phase、input 和 output。input 为 1–3 个物理键，output 为 1–5 个动作名或带 @ 前缀的物理键。scope 使用 all 或游戏武器编号 wp00 至 wp13，phase 使用 drawn、free 或 both。不要将界面排序后的下标直接写成武器编号。

回归检查覆盖两种游戏、五种手柄布局、独立组合攻击、按键替换、按下与释放、规则优先级、配置热更新和菜单保护。模拟测试不代表实机已确认。首次实测建议选择拔刀后的左摇杆按下，先单独验证两次普通攻击，再检查映射的按下、持续和释放，最后检查快捷盘、菜单与换武器。

## 0.17.1

安装状态按当前游戏目录中的两份 Lua 与 EXE 内嵌资源逐字节比较。脚本与可选框架沿用 0.17.0。脚本更新不改已有配置。缺少框架时可在确认后同时安装两项。运行 --test 可在模拟目录检查新装、缺件、版本差异、保留编辑、备份、失败回滚及两款游戏隔离。字体检查覆盖脚本更新和框架联装界面。

## 0.22.0 preview

- `src/ExtraInputs.cs` uses passive Windows Raw Input only while learning or when a saved layout enables direct controller routes. No keyboard hook. DualSense Edge uses the full 64-byte USB or 78-byte Bluetooth report. See [SDL's button definitions](https://github.com/libsdl-org/SDL/blob/main/src/joystick/hidapi/SDL_hidapi_ps5.c#L1218-L1226). Other devices use HID usage page 9. F13–F24 are polled by [REFramework](https://cursey.github.io/reframework-book/api/reframework.html) in the game.
- The active game receives only configured codes, press counts, edition, revision and a packet ID via `reframework/data/WildsInputManager.paddles.json`. This transient file is excluded from the profile picker. A held signal is refreshed every 100 ms. The script expires a stale state after 350 ms. No gamepad polling file is read unless a direct controller route is enabled. USB/Bluetooth parsing, carryover on focus loss, short pulses, mismatched revision, and timeout are covered by offline tests.
- `NONE` uses a cloned empty GUID array. Confirm/cache checks and rollback protect untouched rows. The tap/hold helper uses the native action context for crouch vs evade and suppresses the sprint carry window while active. Check controller behavior, assist interactions and unbound icons in the training area before release.

## 0.23.0 preview

- The optional `itemBar` object is shared across weapons within one game profile. Omitted actions inherit the game's settings. The eight entries are item left/right, ammo or coating up/down and four radial pages. `NONE` removes a single operation inside the open radial menu. Always check the configured radial type in the game. Type 1 examples do not describe every layout.
- For item left/right unbinding, filter the HUD slider callback only for the requested slot, open slider, active gamepad and live action. Other changes use the current UI input update and the matching page hold actions. Do not edit UI definitions or rebuild their caches. If the method signature or a required source is missing, check `barError` in the receipt. A successful `itemBar` receipt confirms the plan loaded. It does not certify the outcome of a move or change HUD artwork.
- The Wilds in-game check used an isolated right-step filter. The player confirmed right blocked, left functional and normal menu Back after closing. The integrated release and Ascendance still need in-game checks. Verify both sprint/open orders, other radial layouts, held buttons, item redirects, ammunition and pages, then test closing the wheel, keyboard and menu navigation. The automated tests in `dev/test.py` use simulated game objects.
- The controller editor can choose a single input source automatically or pin one. This local preference does not change the game's device or saved bindings. Standard button reports are read asynchronously through shared read-only HID handles, without changing the controller mode. Synthetic packets exercise Steam IDs, masks, length checks and expiration. Confirm Steam Controller (2026) input on hardware before claiming compatibility. Test the controller awake, after sleep, and with Steam Input providing XInput at the same time.
- Format references for the report reader are [SDL's Triton driver](https://github.com/libsdl-org/SDL/blob/main/src/joystick/hidapi/SDL_hidapi_steam_triton.c) and [Steam HID structures](https://github.com/libsdl-org/SDL/blob/main/src/joystick/hidapi/steam/controller_structs.h).
