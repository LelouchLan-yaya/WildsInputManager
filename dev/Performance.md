# 管理器界面性能 · 0.16.1

在同一台 Windows 电脑上依次运行旧版、新版、新版、旧版。每轮均从新的进程、空白测试目录开始。简体中文，1160 × 820，100% 缩放。测试开始时游戏处于运行状态。每个版本分别运行两次，单轮结果见下方。后台负载、硬件、字体和 DPI 都会影响结果。

## 计时范围

- 计时覆盖 C# 事件处理和 WPF 界面树的同步测量、排列与更新。首屏从构造管理器前开始计时。未包含启动进程、发现真实游戏目录、显示器呈现、游戏热加载和手柄延迟。
- “首次”是该轮第一次执行此项的耗时。其他列取每轮中位数的平均值。首屏每轮只测一次。倍率用未四舍五入的前后平均值计算。单位均为毫秒。
- 分类依次切换拔刀后、鹭鹰龙、移动、常用，共 12 次。「全部」测 5 次，第一轮从常用打开，后续回到常用再进全部。改键各测 11 次，切换武器配置 12 次。教学连续翻阅 19 次。打开面板 5 次，展开高级筛选 3 次。切换语言与游戏各 6 次。窗口缩放往返 10 次。
- 第一次访问需要建立控件和绘制文字。重复切换可直接复用已有页面，界面线程用时可能短于一帧。此处倍率只适用于表中操作。

| 操作 | 0.16.0 首次 | 0.16.1 首次 | 0.16.0 中位 | 0.16.1 中位 | 加速比 |
|---|---:|---:|---:|---:|---:|
| 初始化到首屏布局 | 1253.95 | 1078.05 | 1253.95 | 1078.05 | 1.2× |
| 常用、拔刀后、鹭鹰龙、移动之间切换 | 199.28 | 55.02 | 228.37 | 0.53 | 435.0× |
| 常用页改键 | 45.12 | 19.52 | 40.63 | 1.07 | 38.0× |
| 常用与全部往返 | 1539.07 | 130.76 | 1655.54 | 0.85 | 1936.3× |
| 全部页改键 | 35.47 | 3.75 | 51.10 | 2.38 | 21.5× |
| 切换武器配置 | 44.77 | 0.40 | 8.04 | 1.16 | 6.9× |
| 打开教学 | 208.34 | 103.16 | 179.31 | 50.13 | 3.6× |
| 连续翻阅教学 | 86.62 | 34.79 | 115.45 | 37.36 | 3.1× |
| 打开并关闭武器面板 | 113.44 | 86.75 | 109.98 | 34.92 | 3.1× |
| 打开并关闭出招方向修正 | 489.11 | 248.19 | 405.07 | 61.09 | 6.6× |
| 打开方向修正、展开高级筛选、关闭 | 1938.70 | 194.08 | 1938.95 | 109.16 | 17.8× |
| 切换简体中文与英文 | 596.65 | 373.38 | 554.03 | 65.16 | 8.5× |
| 切换荒野与凌越 | 621.06 | 265.21 | 573.59 | 75.56 | 7.6× |
| 调整窗口大小后复原 | 579.63 | 135.36 | 581.49 | 8.30 | 70.0× |

完整流程结束并强制垃圾回收后，托管内存均值从 13.8 增至 18.1 MiB，进程私有内存均值从 105.5 降至 100.1 MiB。这是结束时的快照，不代表峰值。字形位图缓存有 12 MiB 及 1024 项双重上限，测量结果最多 3072 项。切换语言、游戏或设备后清理按键页。

## 复测

在源码根目录运行 `& .\dev\bench_ui.ps1`。脚本编译独立测试入口，在 dev 下新建临时目录并输出 times.txt。复测 0.16.0 时，将本版的 dev/UiBench.cs 和 dev/bench_ui.ps1 复制到旧版源码的 dev 目录，再运行同一命令。制作发行版使用 src/build.ps1，测试入口不随程序启动。

## 每轮原始输出

old 为 0.16.0，new 为 0.16.1。gen0 为该项运行期间第 0 代垃圾回收次数。

```text
[old1]
constructor 686.5 first layout 1251.6 dpi 1.0
tabs             first   195.93 median   229.95 peak   316.23 gen0   22
edit             first    41.71 median    41.71 peak    50.90 gen0    3
all              first  1547.20 median  1780.14 peak  1833.51 gen0   64
edit-all         first    36.76 median    57.61 peak    87.72 gen0    4
profile          first    44.08 median     7.28 peak    44.08 gen0    1
guide-open       first   213.27 median   192.43 peak   213.27 gen0    7
guide-next       first    99.50 median   121.22 peak   196.97 gen0   12
weapons          first   127.57 median   120.50 peak   127.57 gen0    5
turns            first   479.64 median   437.81 peak   479.64 gen0   14
turns-all        first  2073.38 median  2073.38 peak  2104.39 gen0   52
language         first   628.97 median   583.30 peak   630.04 gen0   26
game             first   648.66 median   606.74 peak   648.66 gen0   32
resize           first   640.29 median   638.96 peak   660.36 gen0   43
conflicts x300 45.84 ms, count=0
managed 13.8 MiB, private 106.9 MiB
[new1]
constructor 712.9 first layout 1061.0 dpi 1.0
tabs             first    62.77 median     0.49 peak    91.03 gen0    3
edit             first    18.04 median     1.39 peak    18.04 gen0    0
all              first   140.57 median     0.87 peak   140.57 gen0    2
edit-all         first     3.22 median     2.08 peak     3.47 gen0    0
profile          first     0.36 median     1.24 peak    15.04 gen0    1
guide-open       first    99.59 median    50.69 peak    99.59 gen0    2
guide-next       first    28.86 median    37.12 peak    61.60 gen0   12
weapons          first    88.86 median    35.04 peak    88.86 gen0    2
turns            first   240.13 median    69.62 peak   240.13 gen0    4
turns-all        first   187.99 median   115.50 peak   187.99 gen0    2
language         first   356.37 median    63.56 peak   356.37 gen0    6
game             first   268.91 median    76.95 peak   268.91 gen0    7
resize           first   131.00 median     8.87 peak   131.00 gen0    4
conflicts x300 36.02 ms, count=0
managed 18.1 MiB, private 99.8 MiB
[new2]
constructor 751.1 first layout 1095.1 dpi 1.0
tabs             first    47.26 median     0.56 peak   113.04 gen0    3
edit             first    21.00 median     0.75 peak    21.00 gen0    0
all              first   120.95 median     0.84 peak   120.95 gen0    2
edit-all         first     4.29 median     2.68 peak     5.20 gen0    0
profile          first     0.43 median     1.08 peak    18.89 gen0    1
guide-open       first   106.72 median    49.57 peak   106.72 gen0    2
guide-next       first    40.72 median    37.60 peak    57.66 gen0   12
weapons          first    84.64 median    34.81 peak    84.64 gen0    2
turns            first   256.25 median    52.55 peak   256.25 gen0    4
turns-all        first   200.17 median   102.82 peak   200.17 gen0    2
language         first   390.39 median    66.75 peak   390.39 gen0    6
game             first   261.51 median    74.17 peak   261.51 gen0    7
resize           first   139.71 median     7.74 peak   139.71 gen0    4
conflicts x300 44.29 ms, count=0
managed 18.1 MiB, private 100.3 MiB
[old2]
constructor 716.4 first layout 1256.3 dpi 1.0
tabs             first   202.64 median   226.79 peak   304.64 gen0   22
edit             first    48.52 median    39.54 peak    52.01 gen0    3
all              first  1530.93 median  1530.93 peak  1791.30 gen0   64
edit-all         first    34.19 median    44.59 peak    68.78 gen0    4
profile          first    45.46 median     8.80 peak    45.46 gen0    1
guide-open       first   203.42 median   166.18 peak   203.42 gen0    7
guide-next       first    73.74 median   109.68 peak   156.50 gen0   12
weapons          first    99.30 median    99.46 peak   112.19 gen0    5
turns            first   498.57 median   372.33 peak   498.57 gen0   14
turns-all        first  1804.03 median  1804.53 peak  1826.99 gen0   52
language         first   564.34 median   524.76 peak   564.34 gen0   26
game             first   593.45 median   540.43 peak   593.45 gen0   32
resize           first   518.97 median   524.02 peak   559.17 gen0   43
conflicts x300 41.85 ms, count=0
managed 13.8 MiB, private 104.0 MiB
```

## 0.17.0 手柄编辑窗口

本地预览版在 1160 × 820、100% 缩放下运行一次 dev/bench_ui.ps1。表内为毫秒。模拟状态传入正式界面使用的去重与高亮逻辑，覆盖事件处理和同步布局，不包含驱动轮询、GPU 合成、游戏输入或屏幕显示延迟。

| 操作 | 次数 | 首次 | 中位数 | 峰值 |
|---|---:|---:|---:|---:|
| 构建当前手柄的矢量图 | 1 | 8.92 | 8.92 | 8.92 |
| 打开、布局并关闭编辑窗口 | 5 | 76.85 | 14.23 | 76.85 |
| 重复发送空闲状态 | 120 | 0.04 | < 0.01 | 0.04 |
| 按下两键与松开交替 | 100 | 2.43 | 0.02 | 2.43 |

首次进入仍有创建控件的开销。窗口关闭时停止手柄轮询。后台驱动读取和界面事件分离，按键状态未变时跳过重绘。动作映射只在游戏重建配置时编译，同一次游戏输入合并中共用的触发键只检测一次。

## 手柄主页

在离线 WPF 布局测试中，100 次高亮状态切换的界面线程耗时中位数为 0.04 毫秒，最高 17.68 毫秒。50 次右侧按键详情切换中位数为 2.68 毫秒。手柄图与列表往返切换首次 67.17 毫秒，5 次中位数为 6.91 毫秒。

上述计时包含同步布局。高亮与详情分开计时，未计入设备轮询、详情跟随等待的 75 毫秒或显卡呈现时间。使用同一次测试的两套主题、五款手柄和 940、1160 两种窗口宽度，308 个可编辑按键中心均通过 WPF 可视树命中检查。
