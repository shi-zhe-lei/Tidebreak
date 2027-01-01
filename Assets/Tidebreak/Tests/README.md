# 验证《破潮》

[English](README.en.md) · [工程](../README.md) · [工具](../../../Tools/README.md)

Unity Test Runner 分两组运行。命令行示例在[构建说明](../../../Tools/README.md)。

- [EditMode](EditMode) 覆盖六条赛道、游戏时钟、不同渲染帧率下的轨迹、过门与跨栏、多队同步、剧情节奏、杯赛积分、计时影像和冲线回放。检查回放倒放与定位时成绩保持不变，联机时以本艇冲线时刻结束录像。房间测试包含座位、跳跃去重、旧包、掉线、快照与监听器释放。
- [方位测试](EditMode/BearingChecks.cs) 检查后方箭头的左右方向、距离单位切换、短时遮挡、同侧计数和不同屏幕的布局。[视线测试](EditMode/SightlineChecks.cs) 覆盖墙面遮挡、桥洞通视和细小构件过滤。
- [房间发现测试](EditMode/DiscoveryChecks.cs) 检查广播地址、公告过滤、列表去重、过期回收和房间码变更。用实际回环套接字确认满员、开赛或关房后撤下公告，重新空出席位后可再次发现。
- [PlayMode](PlayMode) 启动真实场景，检查相机、鼠标与触屏拖动方向、机库特写与座舱、暂停、四档画质、音频通道、剧情流程，以及回放暂停、切换视角与返回结算。需要图形设备。命令行测试使用独立的临时偏好设置。取消加入应释放已占的席位。加上 `-batchmode` 可运行另两项仅限回环的联机测试，分别验证鼠标点击房间后进入对应海域，以及仅邀请、同网可见与关房时的公告行为。

如需重新生成[标记样张](../../../Media/Bearings.png)，将环境变量 `TIDEBREAK_SAMPLE_HUD` 设为工作目录内未使用的 PNG 输出路径，运行 EditMode 测试时保留图形设备。测试只绘制仪表网格，不进入比赛。完成后清除该环境变量。

[艇身检查](EditMode/AirframeChecks.cs) 遍历六套涂装、两档网格、舱盖、活动部件和数字面片，检查法线、三角形面积、边界、进水口对称性和顶点数。运行测试还遍历六条赛道的静态景物，检查可驾驶水道内有无景物顶点侵入。日志中的 `COAST` 行报告几何数量与侵入计数。高速行驶时的遮挡仍需复核实机画面。

## 1.7.0 高级画质

在独立桌面版中使用 `-batchmode -tidegraphics 1 -tidecapture <输出目录>`，可让游戏实际切换各项画质、遍历四档预设、恢复默认值并截取比赛画面。这个检查使用临时偏好，不写入用户的设置。

[画质选项检查](EditMode/GraphicsOptionsChecks.cs)覆盖平台默认值、旧存档、切换预设、键盘导航和动态分辨率的降档与恢复。[画面检查](EditMode/GraphicsChecks.cs)验证着色器导入和高级设置点击区域。

启用图形设备运行 EditMode。将 `TIDEBREAK_SAMPLE_GRAPHICS` 设为完整的 PNG 输出路径，可离屏导出六条赛道和高级设置样张。另可将 `TIDEBREAK_SAMPLE_BOAT` 设为另一条 PNG 路径，用[艇身材质检查](EditMode/BoatFinishChecks.cs)对比同一机位下的全艇、推进器和导流槽。导出后清除相应变量。

- 逐项检查 **设置 → 高级** 的 13 个开关。用点击和方向键加确认分别操作，切换画质后核对黄点和手动选择，恢复预设后核对所有项目。
- 在同一赛道分别切换浅水通透、浪花和海面倒影，观察岸边与艇身附近。用[艇体检查](EditMode/AirframeChecks.cs)复核近景部件的显示距离和复用。
- 在目标设备上用 F3 对照 `SCREEN`、`RENDER` 和帧时间，动态分辨率调整时检查仪表文字。Mac 的实际帧率需在 Mac 上测量。

## 1.6.5 触屏驾驶

[手势和布局检查](EditMode/TouchDriveChecks.cs)覆盖触点归属、滑杆分区、转向和跳跃手势。[模拟触屏检查](EditMode/TouchInputChecks.cs)使用隔离的输入设备测试多指操作、快速滑动和取消。

要导出中英文横竖屏样张，将 `TIDEBREAK_SAMPLE_TOUCH` 设为完整的 PNG 输出路径，启用图形设备，在 EditMode 中运行[触屏界面检查](EditMode/TouchDeckChecks.cs)。完成后清除此变量。

在多点触控设备上，分别试按右侧滑杆的上、中、下三区，再从中段上推冲刺、下拉制动、滑回中段前进、松手巡航。另一根手指在滑杆外左右拖动，检查转向幅度。转弯时向上划，确认每次只触发一次跳跃，手指回落或重新按住后可以再次上划。

## 1.6.4 浪花与尾迹

[轨迹检查](EditMode/WakePathChecks.cs)覆盖不同帧率下的采样、暂停、转弯、离水和回放跳转。要导出[场景样张](EditMode/WakeSceneChecks.cs)，将 `TIDEBREAK_SAMPLE_WAKE` 设为本机 PNG 文件的完整路径，启用图形设备运行 EditMode 测试，完成后清除变量。指定文件保存直行画面，同目录下的 `.next.png`、`.turn.png` 和 `.night.png` 分别保存下一帧、转弯和夜间双艇。样张由编辑器离屏渲染，实机表现需另行验证。

## 1.6.3 机库艇号

[艇号检查](EditMode/GarageNumberChecks.cs)覆盖六款涂装、深浅两种背景和小屏、2560 × 1600、4K 三类显示尺寸。要对比新旧字形，请将 `TIDEBREAK_SAMPLE_DIGITS` 设为 PNG 输出路径，启用图形设备运行 EditMode 测试，完成后清除该变量。样张按 2560 × 1600 的显示比例局部渲染，请以 100% 查看。

## 1.6.2 局域网入口

[入口检查](EditMode/LanMenuChecks.cs) 覆盖建房和加入两个入口。[流程检查](PlayMode/FlowChecks.cs) 核对返回路径和重新进入时的角色选择。要导出[角色选择示意](../../../Media/Lan.png)，请在启用图形设备的 EditMode 检查前将 `TIDEBREAK_SAMPLE_LAN` 设为目标 PNG 路径，结束后清除该变量。

手动复核时，用方向键选择角色、按 Enter 确认，再从每个子页返回。检查只有加入页显示附近房间并接收粘贴的网址。浏览器打开完整邀请网址应自动连接。

## 1.6.1 全屏切换

EditMode 覆盖[全屏尺寸与窗口恢复](EditMode/FullscreenChecks.cs)，以及[同宽高比放大时的水面反射尺寸与画质上限](EditMode/ReflectionSizeChecks.cs)。以下步骤供桌面版实机复核。

在 1920 × 1080 的桌面上，把窗口缩到约 800 × 600，选择 **高** 画质并关闭动态分辨率，回到首页并打开 F3 详细面板。按 F11，等画面稳定后检查 `SCREEN` 是否为 1920 × 1080、`RENDER` 是否仍为 100%，右上角问号图标的外圈应保持正圆。再次按 F11，检查同一屏幕上窗口是否恢复到切换前大小。

## 1.6.0 双艇组队

- [编队测试](EditMode/TeamRoomChecks.cs) 检查补齐队友、整队填充、真人换位后的输入归属、掉线补位、三队快照、重赛和返回准备区。重点覆盖中间留空一整列以及同为真人的两个位置互换。另用本机回环 HTTP 让客机加入房间、换到 B 队、驾驶、接收分队成绩并返回准备区。
- [比赛测试](EditMode/TeamRaceChecks.cs) 检查每圈各队独立的四秒同步窗口、组内奖励、达标优先、同分排序，以及人机与电脑队的跟随和完赛。
- [方位测试](EditMode/BearingChecks.cs) 让六个位置依次作为本艇，检查四艘较近的对手同侧出现时仍可单独识别队友。空出 B 队后核对 C 队保留原座号。
- [准备区检查](EditMode/CrewLobbyChecks.cs) 遍历 243 种有效阵容，在六张地图模拟两支人机队与一支纯电脑队比赛。可导出[准备区示意](../../../Media/Crews.png)和结算示意。在带图形设备的 EditMode 检查前将 `TIDEBREAK_SAMPLE_CREWS` 设为输出路径，例如 `Crews.png`。同目录另存 `Crews.results.png`。结束后清除变量。示意图只用于检查界面，跨设备加入和实机操作需要另外验证。

## 1.5.0 单人幽灵艇

[界面检查](EditMode/GhostHudChecks.cs) 测试横竖屏下的时差显示、赛事选择和暂停开关、驾驶页第八行以及隐藏状态。将 `TIDEBREAK_SAMPLE_GHOST` 设为未使用的 PNG 输出路径，在保留图形设备的情况下运行 EditMode，可导出[赛事选择样张](../../../Media/Ghost.png)。样张使用航海图作背景。完成后清除该变量。

[存档检查](EditMode/GhostRecordChecks.cs) 使用内存存档核对默认开关、旧版计时轨迹、单场和杯赛共享、不同赛道隔离、缺失或损坏轨迹的补录，以及不足 0.1 秒的最后一段。未完赛、使用自动领航、剧情和房间比赛都不能改写单人轨迹。

[示范艇检查](EditMode/ReferenceGhostChecks.cs) 在六条赛道上按计时挑战规则跑两圈。模型使用标准油门、过门与起跳操作，不主动冲刺。检查完赛、碰撞、速度区间、跨圈航程、压缩和加载，并拒绝赛道错配、时间异常和损坏的数据。[显示检查](EditMode/GhostVisualChecks.cs) 覆盖模式限制、倒计时、冲线、帧间插值、跨圈重合、追尾与艇首视角的淡出，以及材质透明度参数。

重新生成示范轨迹时请按以下顺序操作。

1. 在仓库外选择已有的临时目录，给编辑器进程设置环境变量 `TIDEBREAK_EXPORT_GHOST`，值为该目录中尚未使用的完整文件路径，例如 `ReferenceGhost.bytes` 的绝对路径。测试会写入这个文件。
2. 按[构建说明](../../../Tools/README.md)运行 EditMode，包含 `ReferenceGhostChecks`。首次导出会直接回读临时文件。检查测试结果和六条 `REFERENCE_GHOST` 日志。
3. 测试成功后，将文件复制到仓库内的 `Assets/Tidebreak/Resources/ReferenceGhost.bytes`，保留原有 `.meta`。清除环境变量，重新启动批处理编辑器并再跑一次 EditMode，确认能从打包所用的资源加载。

本轮验证范围不含启动新版游戏或进入 PlayMode。实际驾驶时的淡出效果、手柄操作和设备存档仍需实机复核。复核时可切换单场、杯赛和计时挑战，检查两组开关是否分别保存，以及使用自动领航后旧轨迹是否保持不变。

## 1.4.0 海域特色

1.4.0 的验证范围不含游戏启动或 PlayMode。下面的实机和多进程步骤供后续复核，旧版结果不能证明本版通过。

- [界面检查](EditMode/VenueHudChecks.cs) 覆盖横竖屏和触控区。将 `TIDEBREAK_SAMPLE_VENUES` 指向新的 PNG 路径，保留图形设备运行 EditMode 即可导出[提示样张](../../../Media/Venues.png)。图中使用航海图背景和示例进度。完成后清除此变量。
- [赛道对照测试](EditMode/CourseChallengeChecks.cs) 按[区段规则](../Runtime/Core/CourseChallenge.cs)检查分段冲刺、冰镜中断、亮灯侧过线、彩虹高度和连续命中两盏灯。跨圈后同一区段应能再获一枚，全场最多八枚。用相同输入比较开关前后的航程、能量与冲线时间。
- [场景检查](EditMode/VenueArtChecks.cs) 核对网格规模、灯带高度、引航灯所在的岸侧和连灯位置。
- [房间测试](EditMode/RoomChecks.cs) 覆盖房主开关、初始海域、客机接收进度、重赛清零和异常快照。
- 实机复核时确认航海图按海域显示单场最佳，自动领航不刷新最佳。联机时仅关闭客机显示，检查房主的规则和其他艇的进度保持不变。

## 多进程复核

以下命令会启动桌面版。构建完成后，在仓库根目录运行，并使用新的日志目录。脚本只在本机回环地址创建房间，每个真人席位启动一个原生进程，电脑艇由房主模拟。逐场核对阵容、每艇冲线顺序与时间、各队同步数和最终模拟步。组队用例要求所有队都达到该海域的同步目标。

```sh
python Tools/room_test.py Builds/Windows/Tidebreak.exe --discover --course 0 --logs Builds/FindVs
python Tools/room_test.py Builds/Windows/Tidebreak.exe --discover --relay --course 5 --logs Builds/FindTeam
python Tools/room_test.py Builds/Windows/Tidebreak.exe --seats 6 --course 3 --heats 2 --logs Builds/CheckVs
python Tools/room_test.py Builds/Windows/Tidebreak.exe --seats 6 --bots 4 --relay --heats 2 --course 5 --logs Builds/CheckTeam
```

`--seats` 是含电脑在内的总艇数，取值 2–6。`--bots` 默认 0，电脑席位排在真人之后，至少留一名真人做房主。`--relay` 只支持 2、4 或 6 艘艇。`--discover` 通过 UDP 公告找房，要求恰好两个真人席位。省略它则使用邀请网址。最后一条命令只启两个进程，检查一队真人和两队电脑连续跑两场。`--course` 取值 0 到 5。测试 Mac 时，把第一个参数替换为 `Builds/macOS/Tidebreak.app`。

回环测试使用本机单播。跨设备的子网广播、网络隔离和系统权限需要单独验证。

## 出包前手动检查

切换四种镜头，在横屏和窄屏留意后方来艇的左右方向。打开详细 F3 面板和触屏滑杆，检查方位标记与仪表的间距。切换智能、全部和关闭，核对同侧多艇的计数及可见艇标。合作时隔弯比较队友直线距离与沿赛道差距。

1. 两台桌面设备分别选择 **我是房主** 和 **加入房间**，使用同一子网的网卡。检查建房页配置期间没有新房间，创建同网可见的房间后列表自动更新，刷新后不重复，点击可加入。观察满员、开赛与关房后列表是否更新。房主意外退出后条目应在约 3.2 秒内消失。
2. 确认仅邀请房间不出现在列表中。分别测试同版桌面客户端和房主提供的网页，每次只加入一名客人。将客人换到 C 队，补齐队友并留空 B 队，核对双方仪表、结算和回放中的座号，以及小地图上队友的青色标记。重赛应保留阵容，调整阵容后再加入 B 队电脑，检查三队排名及断线返回准备区。
3. 在支持 HDR 的 Windows 和 Mac 设备上切换游戏 HDR，确认状态显示、白色文字和阳光反射。检查 SDR 回退。用 F3 观察性能。
4. 在 Intel 和 Apple 芯片 Mac 上解压完整包，检查首次启动、音频、Metal 渲染、局域网权限和浏览器加入。跨平台构建和包结构检查不能替代启动验证。
