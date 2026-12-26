# 破潮 · TIDEBREAK

[English](README.en.md) · [驾驶指南](Play.md) · [Unity 项目结构](Assets/Tidebreak/README.md) · [构建与打包](Tools/README.md)

![晴岬群岛的水翼艇与主菜单](Media/Dock.png)

首届环岛赛的录音缺了六秒。老计时员寄来一张便条。

> 别补。你去晴岬听听。

《破潮》是一款独立的水翼艇竞速游戏。你可以贴着浪尖穿门，在对手的尾流里充能，或者在黄帆旁边松开油门，听岛上的人怎么传话。

## 六条赛道，两座奖杯

首页按 **Tab** 或点右下角的[航海图](Media/Chart.png)，查看每条赛道的实景、弯道和挑战数。先选海域，再从左下角切到杯赛。经典杯两圈三站共 25.792 公里，远航杯共 53.508 公里。

| 杯赛 | 海域 | 单圈 | 沿途 |
| --- | --- | ---: | --- |
| 经典 | 晴岬群岛 | 3.254 km | 白色渔村、灯塔和跨海桥 |
| 经典 | 赤焰海峡 | 4.351 km | 夕阳下的岩柱和城市天际线 |
| 经典 | 极光冰港 | 5.291 km | 冰山、雪岸和极光 |
| 远航 | 雾湾船坞 | 6.404 km | 巨轮之间的吊装区、风机阵列和船厂 |
| 远航 | 千瀑峡谷 | 8.982 km | 瀑布水雾、石拱、茶山和缆车 |
| 远航 | 霓虹环城 | 11.368 km | 月轮湾、跨河列车和沿弯道延伸的灯廊 |

<p>
  <img src="Media/Docks.png" width="49%" alt="从两艘货轮之间发艇">
  <img src="Media/Jade.png" width="49%" alt="绕过岩壁驶向瀑布">
  <br>
  <img src="Media/Neon.png" width="49%" alt="霓虹环城起点旁的摩天轮">
  <img src="Media/Arcade.png" width="49%" alt="在灯廊里迎接高空门">
</p>

## 飞船机库

拖动艇身，近侧会跟着手指或鼠标转动。按 **↑ ↓** 或 **Tab** 依次查看全艇、座舱、翼面和推进器。六款涂装使用三种尾翼造型，驾驶性能相同。比赛时按 **C** 切到座舱，看驾驶员转动操纵盘，读出实时速度和剩余能量。

<p>
  <img src="Media/Cockpit.png" width="49%" alt="游隼号座舱和驾驶员">
  <img src="Media/Wing.png" width="49%" alt="翼面通风口、艇号与检修盖">
  <br>
  <img src="Media/Jets.png" width="49%" alt="反向旋转的双叶轮和分体尾翼">
  <img src="Media/Bridge.png" width="49%" alt="座舱视角下穿过霓虹环城">
</p>

可从工程[导出六套动画 GLB 和离线展厅](Tools/README.md#飞船模型与离线展厅)，检查艇底、隐藏舱盖或切换线框。

## 选一场比赛

| 玩法 | 目标 |
| --- | --- |
| 单场竞速 | 在五名电脑对手中抢到第一，跑完两圈 |
| 三站杯赛 | 从选中的海域出发，按三场积分排名 |
| 计时挑战 | 追赶自己在这条赛道留下的最佳影像 |
| 空白六秒 | 三站各一圈。即使错过声音也能继续，最后可留下六秒节奏 |
| 局域网对战 | 2–6 名真人同时出发，按过线时间排名 |
| 双人合作 | 两艇在四秒内穿过同一扇门计一次同步，共同完成本海域目标 |

竞速结算后按 **R**，从空中、艇侧和终点线重看自己的最后六秒。按空格定格，方向键前后移动四分之一秒，C 切到追尾镜头。

<p>
  <img src="Media/Ember.png" width="49%" alt="赤焰海峡的跃障">
  <img src="Media/Polar.png" width="49%" alt="极光冰港的夜间航线">
  <br>
  <img src="Media/Hangar.png" width="49%" alt="在机库转动水翼艇查看蓝鲸涂装">
  <img src="Media/Replay.png" width="49%" alt="从终点线回看冲线时刻">
</p>

## 跑第一场

在 Unity Hub 中打开仓库根目录，使用 **Unity 6000.6.3f1**，等待依赖还原。打开 [Regatta 场景](Assets/Tidebreak/Regatta.unity)，按 Play，再点“开始竞速”。已打包版本的启动方式见[驾驶指南](Play.md)。

A 和 D 操舵，W 加速，S 制动，Shift 冲刺，空格跳跃。按 C 切换追尾、艇首、远景和座舱。按 P 可在单人模式打开自动领航，体验场不计个人纪录。

F3 可以切换性能面板。四档画质会调整渲染比例、反射分辨率、采样和浪花密度。模拟始终按 120 Hz 推进。桌面版默认根据窗口所在屏幕的实际刷新率设定帧率上限，可选更低的帧率或垂直同步。Windows 和 Mac 版会检查 [HDR 显示输出](https://docs.unity3d.com/cn/6000.0/Manual/urp/post-processing/hdr-output.html)的可用性。浏览器使用 SDR。

## 目标平台

| 目标 | 玩法和限制 |
| --- | --- |
| Windows x64 | 优先使用 Direct3D 12，可回退到 Direct3D 11。可创建或加入局域网房间 |
| macOS 12 及以上 | Metal，Intel x64 和 Apple 芯片双架构，可创建或加入房间。对外分发仍需开发者签名与公证 |
| WebGL 2 | 桌面浏览器可离线单玩。打开桌面房主分享的完整网址加入联机，帧率由浏览器管理 |

新赛道联机请使用 1.1.0 或更新版本。旧版客户端可参加前三条经典赛道。局域网使用所选 IPv4 网卡上的 HTTP 直连。房主控制比赛模拟，客户端只提交操作。房间只监听创建时选定的地址，使用 TCP 37691–37700 中首个可用端口。请使用可信的同一子网，不做路由器端口转发。关闭房间即停止监听。

## 交付与资源

仓库包含 Unity 工程、可复用素材、测试、制作脚本和双语文档。构建产物存放在仓库之外或被忽略的 `Builds/`。要创建带有网页加入功能的桌面包，请按[构建说明](Tools/README.md)同时导出 Web 版。

海域、艇身和浪花由程序生成。配乐和音效由 [score.py](Tools/score.py) 生成。字形来自 Barlow、Barlow Condensed 与 Noto Sans SC，许可见 [Barlow](ThirdParty/Barlow-OFL.txt) 和 [Noto Sans SC](ThirdParty/NotoSansSC-OFL.txt)。素材已随工程提供，打开工程时无需重新生成。
