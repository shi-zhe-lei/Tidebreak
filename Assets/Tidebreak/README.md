# 破潮 · Unity 工程

[English](README.en.md) · [项目首页](../../README.md) · [构建](../../Tools/README.md) · [测试](Tests/README.md)

入口为 [Regatta.unity](Regatta.unity)。场景保存一个带 `Regatta` 的根对象及主相机。按 Play 后，脚本按选中的航线创建海面、岸线、艇、音轨和操作界面。直接打开空场景无法看到这些对象。

## 大师驾驶

[大师电脑](Runtime/Core/MasterPilot.cs) 在物理步开始时读取赛道弯度、下一道门、艇的状态和前方交通，输出与玩家相同的转向、油门、跳跃和冲刺指令。五个对手按席位采用不同入弯和留能策略。[比赛](Runtime/Core/Race.cs) 让大师使用玩家的动力系数，沿用原来的碰撞和充能规则。[组队](Runtime/Core/TeamRace.cs) 共用队友等候与同步过门逻辑。

房主掌握所有电脑输入。[联机](Runtime/Net/Room.cs) 和[观战](Runtime/Net/WatchSnapshot.cs) 保持 v6 的旧难度范围。大师编码为高手加可选标志 `master`。接收端拒绝标志与基础难度不符的组合，并锁定已开始比赛的难度。

## Android 与联机版本

[触屏识别](Runtime/Interface/TouchMetrics.cs) 按安卓窗口短边的密度无关像素选择布局。网页使用 [浏览器桥接](Runtime/MobilePreview.jslib) 提供的触控能力和视口尺寸，包括使用桌面标识的 iPad。短边达到 600 时采用平板布局。窗口尺寸变化时复核。[菜单](Runtime/Interface/TouchMenus.cs) 与 [驾驶控制](Runtime/Interface/TouchDrive.cs) 共用安全区坐标。菜单优先处理直接命中，再把邻近空白分给小按钮，列表和相邻控件可以指定精确边界。

[AndroidExport](Editor/AndroidExport.cs) 生成 ARM64 IL2CPP 包，使用移动渲染配置、横屏、帧节奏控制和中等级别的代码裁剪。[清单处理](Editor/AndroidManifest.cs) 加入局域网权限。[移动默认值](Runtime/Art/AndroidGraphics.cs) 与桌面渲染路径分开，不改变比赛时钟。碰撞外观的两个旧编号保留作存档兼容，不再参与菜单遍历或手机配置覆盖。

1.13.0 的 Android 修订 7（`versionCode 10130007`）允许场景与背景铺满打孔屏。[Canvas2D](Runtime/Interface/Canvas2D.cs) 让按钮、仪表与触点共用安全区。翻转横屏时，画面延伸到开孔一侧，操作区随安全边距移动。横屏触控的[比赛小地图](Runtime/Interface/Instruments.cs)在名次下方，帧率面板接在地图下方。方位标记和转向图示避开两者，触摸起点仍决定转向。

游戏由个人开发者 **Gary_6Stones** 开发。Windows 正常启动时，[旧档导入](Runtime/Interface/LegacyPrefs.cs)从旧发布者的本机存档复制缺少的设置、手机备份、个人成绩和幽灵轨迹，保留旧档及新版已有值。编辑器和批处理跳过迁移。

[Room](Runtime/Net/Room.cs) 的 `Wire.Release` 是构建和联机版本。发现、入场、观战及手机配对都要核对完整版本。观战快照 v2 和比赛状态同步受撞方向及时间，避免不同观众看到不同阶段的烟雾。

## 一帧怎样变成一场比赛

1. [Helm](Runtime/Interface/Helm.cs) 读鼠标、触摸、手柄与键盘，将操舵、油门、刹车、冲刺和跳跃交给 [Regatta](Runtime/Regatta.cs)。[Commands](Runtime/Commands.cs) 负责菜单、设置和比赛之间的切换。
2. [Course](Runtime/Core/Course.cs) 将闭合曲线重采样为按距离索引的航线。关卡逻辑直接使用航程、横向偏移与离水高度。[Race](Runtime/Core/Race.cs) 每秒推进 120 次并计算过门、碰撞、尾流、合作与名次。
3. [RegattaRun](Runtime/Core/RegattaRun.cs) 接收两次模拟之间的跳跃输入，维护倒计时和提示。单场的时间由模拟时钟决定。杯赛积分只在每站结束时写入一次。[Replay](Runtime/Core/Replay.cs) 压缩和插值单人轨迹。
4. [Art](Runtime/Art) 将航程映射到三维赛道。反射、浪花、艇身与岸线各自维护渲染资源。[Resources](Resources) 包含海面、天空、尾流和界面着色器、双语字形图集及音轨。
5. [Interface](Runtime/Interface) 负责界面绘制和命中测试。设置会在本机保存。F3 统计渲染帧，模拟频率独立固定。单人暂停会停住模型，联机菜单仍同步比赛。

各平台共用[比赛仪表](Runtime/Interface/Instruments.cs)。顶部中央显示速度和能量，右侧按累计航程占全程的比例从下向上标出进度，分圈线、剧情黄帆和幽灵艇使用同一刻度。观战读取选中艇的数据，最后六秒回放读取当前回放时刻的记录，底部时间轴只表示片段时间。联机协议保持不变。

触屏默认 **自动给油**。在左半屏横拖转向，右手按刹车、冲刺或跳跃，松开刹车恢复给油。**设置 → 驾驶 → 触控布局** 还可选 **手动按键**，用左侧箭头转向，右手从油门滑向其他动作。

1.6.5 的[滑杆手势](Runtime/Interface/TouchDrive.cs)保留为 **经典滑杆**。右侧滑杆上、中、下分别对应冲刺、前进和制动，滑杆外横拖转向、上划跳跃。两根手指可以同时操作。

## 窗口与渲染

自 1.6.3 起，[机库](Runtime/Interface/Panels.cs)左上角的艇号使用专用字形（`face 3`）。[界面着色器](Resources/Overlay.shader) 从同一张图集的 R 通道读取这些数字，从 Alpha 通道读取普通文字，两者仍在同一批次绘制。艇号位置和字距、F3 性能面板、HDR 和渲染比例均不变。

[DesktopWindow](Runtime/Interface/DesktopWindow.cs) 统一处理 F11、首页和设置的全屏请求。无边框全屏采用窗口所在屏幕的当前桌面像素尺寸。系统切换后若尺寸不符，游戏会重新校正。在同一屏幕退出时尽量恢复原窗口大小。网页由 [WebGL 画布](../../Tools/web.html) 自动适配，设备像素比上限为 1.5。

[Horizon](Runtime/Art/Horizon.cs) 按实际窗口尺寸更新平面倒影。1.8.0 的五档基础渲染比例依次为 70%、87%、100%、115%、125%。手动比例、动态分辨率、超采样或超分辨率会改变最终比例。

### 1.8.3 高级画质

[第四页](Runtime/Interface/AdvancedPanel.cs)按显示、光影、海面、尾流、艇身、大气、镜头和环境组织 63 项可调选项（安卓为 62 项）。上下选项目，左右改值，`[` 和 `]` 换组。[GraphicsOptions](Runtime/Interface/GraphicsOptions.cs) 保留 1.7.0 前 13 项的掩码，优先读取 `GraphicsLevels`。数组项 0 表示跟随平台与预设，1 表示显式选择第零档，其余值为档位加一。新增编号只能追加到 `Effect.Count` 前，并同步维护上限、默认值、分组和双语标签。恢复全部预设会清空整张覆盖表及旧位掩码。

[岸景阴影](Runtime/Art/CoastalShadows.cs)收集添加赛道设施之前已合并的固定网格，通过光照方向上的包围盒保留画外投影物。光照空间的 4 × 4 分区只更新移动后新进入的行列，换场、光向或尺寸变化时失效。[投影材质](Resources/ShoreShadow.shader)保存最靠近太阳的表面。[接收端](Shaders/CoastalShadows.hlsl)按接收面斜率校正采样，限制实时采样在本级图块内，再对近远阴影做一次混合。

编号 61 至 64 依次为远景、缓存、倒影阴影和平滑过渡。距离编号 0 至 3 保持原意。[手机配置](Runtime/Interface/MobileProfile.cs)继续读取 M1，只有选用扩展距离或手动指定新增开关时才写入 M2。旧客户端无法导入 M2。

1.8.0 的 60 项编号保持不变。`Sky` 和 `Weather` 仅在菜单中移至大气组。`Effect.FrameGeneration` 追加在编号 60，默认关闭，显式开启对应 `GraphicsLevels[60] = 2`。`Effect.Upscale` 档位 6 和 7 分别选择 MetalFX 空间和时域超分，在 `GraphicsLevels[13]` 中分别保存为 7 和 8。

1.8.3 的时域超分由 [TemporalOutput](Runtime/Interface/GraphicsOptions.cs) 按屏幕和预设计算重建尺寸。用户也可以在「时域输出」手动覆盖，沿用 `Effect.Scale`，不新增存档字段。场景的颜色、深度与运动纹理都保持在重建尺寸的三分之二宽高。相机和仪表仍铺满窗口。F3 分别报告场景绘制比例和重建比例，二者均以窗口宽度为基准。[检查不同预设](../../Graphics.md#metalfx-与渲染比例)

从 1.8.2 起，玩家手动重新选择 MetalFX 模式会清除该项故障，保留其他功能的状态。切换预设不会触发反复重试。时域超分与插帧在深度或运动信息短暂缺失时显示真实画面，连续四个渲染帧未就绪才回退。故障编号见[插件说明](../../Tools/MetalFX/README.md)。

[MetalBridge](Runtime/Art/MetalBridge.cs) 只在 Mac 独立播放器中加载 `TideMetal`，分别查询空间超分、时域超分和插帧能力。缺少插件或某项运行失败时，保留设置并停用不可用的功能。[MetalPresentation](Runtime/Art/MetalPresentation.cs) 将场景和仪表分开绘制，在 Unity 的提交循环中交替送出中间帧与真实帧。插帧需超分档为 0 或 6、有效上限至少 60 FPS，且前台窗口正在比赛或播放回放。F3 分列基础和提交帧率。Mac 实机验证尚未完成。

默认启用原生仪表。Mac 和 Web 默认启用动态分辨率，Windows 可手动开启。`ResolutionBudget` 参考内部像素预算和一段时间内的平均帧耗时，持续超时会降低比例，连续四个稳定窗口后逐步恢复。自动目标取 60 FPS 与有效上限的较低值。手动目标支持 30、45、60、90、120 和跟随当前上限，均受实际帧率上限约束。SSAA、FSR 2、DLSS、DLAA、MetalFX 超分和满足启用条件的插帧都会暂停动态分辨率。

[原生仪表](Runtime/Interface/InstrumentsPass.cs)在场景处理后单独绘制，HDR 输出时按纸白和屏幕色域转换。MetalFX 固定缩放比例并单独绘制原生仪表。空间超分和插帧保留独立抗锯齿。两种超分均接收宽高为输出三分之二的输入。空间超分配 SSAA 时先按输入宽高的 1.5 倍绘制，再缩回输入尺寸。时域超分使用历史画面、深度和运动矢量，接管抗锯齿并暂停插帧，保留原设置。

[设备选择](Runtime/Art/GraphicsSupport.cs) 将保存的偏好与实际生效模式分开。FSR 1 为单帧空间放大，STP 使用时域信息并接管抗锯齿。MSAA 按实际采样能力降档，无法运行所选超分时回落到普通缩放。SSAO 和简化地平线遮蔽使用屏幕深度，SSR 与 SSGI 依赖屏幕可见信息，离屏内容和被遮挡的物体会缺失。平台功能状态、驱动条件与降级细节以[图形说明](../../Graphics.md)为准。

[天气](Runtime/Art/Atmosphere.cs) 为六个海域提供四段循环。每段保持 32 秒，再用 13 秒过渡。风向与累计漂移供海面细浪、近雨、云层和云影共用。体积云使用 5、8、12 步沿视线积分，[空间雾和光束](Shaders/Atmosphere.hlsl)各用 2、4、6 步，行进至可见表面为止。开启主灯阴影后光束还会查询阴影图。闪电可单独关闭，机库和减弱动态模式均禁止闪光。

[环境探针](Runtime/Art/HarbourProbe.cs) 分次采集六个方向，完整后才交换立方体纹理。采集相机排除海面和仪表，粗糙反射取较低分辨率的 mip，水面半球由当前海色补足。Web 或无法跨纹理类型复制的设备只用天空与海色补光。关闭时释放采集相机及纹理。

[近景部件](Runtime/Art/ServiceDetail.cs)按涂装缓存为独立网格。打开艇体细节后，相机会在靠近时显示导流槽边框、翼面连杆与尾喷箍环，拉远后再隐藏。精细材质开关独立控制[艇身表面](Resources/Lacquer.shader)。

[海面着色器](Resources/Sea.shader)可分别控制波纹与焦散、浅水通透、浪花和倒影。桌面版的浅水通透、岸边泡沫或折射会请求主相机深度纹理。折射还需不透明场景颜色。单独启用浪尖泡沫不会请求深度。网页版以近似值表现浅水，并由材质增强高光，省去全屏泛光处理。

[机库静帧](Runtime/Art/HangarPhoto.cs) 在主线程冻结当前机位和可见的 `Lacquer`、`Glaze` 网格。后台构造包围盒层次结构，在 CPU 上追踪最多四次反弹，并写出 RGB8 PNG。艇身用顶点色和材质编号，海面与天空为简化环境。按 F9 取消时由后台在采样批次内检查取消请求。

## 单人幽灵艇

所有平台的新玩家及从旧版升级的玩家，单场和杯赛默认显示幽灵艇。两种玩法共用[显示偏好](Runtime/Interface/Preferences.cs)，手动关闭后会记住。计时挑战继续使用原来的独立开关。

[GhostRecords](Runtime/Core/GhostRecords.cs) 按赛道分开保存最快成绩和最快有效轨迹。计时挑战沿用 `tb.ghost.v1.`，单场和杯赛共用 `tb.ghost.race.v1.`。成绩与轨迹键都包含赛道编号。1.9.0 给零起始编号 1、2 追加 `.r2`，避免将旧路线的成绩或轨迹套到新赛道。另加 `.time` 保存轨迹的精确冲线时间。读取旧档时会尝试匹配原成绩。只有时间、没有可用轨迹的旧存档，可以在下一次手动完赛后补录轨迹，同时保留更快的历史成绩。关闭显示不影响录制。

[RegattaRun](Runtime/Core/RegattaRun.cs) 在开赛时先取个人轨迹，缺失或损坏时用 [ReferenceGhost](Runtime/Core/ReferenceGhost.cs) 读取 `Resources/ReferenceGhost.bytes` 中对应赛道的示范艇。每行依次是赛道编号、单圈米数、两圈用时和 Base64 数据，用 `|` 分隔。示范轨迹由 [EditMode 测试](Tests/README.md#150-单人幽灵艇) 预录，运行时只解码当前赛道。不适用的轨迹返回空值，比赛仍可继续。

[Replay](Runtime/Core/Replay.cs) 以 10 Hz 记录累计航程、横向偏移、高度和舵量。按时间插值得到位置，按累计航程二分查找对应时间，跨圈时保持连续，最后一段使用精确冲线时间。[幽灵艇仪表](Runtime/Interface/GhostHud.cs) 用本艇当前用时减去影像到达同一航程的用时，负数表示领先，正数表示落后。[Flotilla](Runtime/Art/Flotilla.cs) 使用独立的[半透明材质](Resources/Ghost.shader)，按镜头视线、当前艇和对手位置调整透明度。幽灵艇不加入选手数组，不参与碰撞、尾流、方位提示或排名。联机、故事和冲线回放跳过幽灵艇。

## 海域特色

[CourseChallenge](Runtime/Core/CourseChallenge.cs) 按航程定义五个海域的挑战区段。[Race](Runtime/Core/Race.cs) 每步完成物理计算后，按过线时刻插值采样横移或高度。追日累计区内冲刺距离，冰镜要求连续平稳滑行，引航和飞虹检查区段末端，连灯检查连续命中的灯位。[VenueArt](Runtime/Art/VenueArt.cs) 用同一组区段生成岸灯和水面标记。

`Pilot.Stamps` 的低四位对应首圈，高四位对应次圈。`ChallengeFill` 表示当前区段进度，范围为 0–1。两者独立于动力、能量和计时。晴岬群岛与故事航线不启用挑战。[Preferences](Runtime/Interface/Preferences.cs) 按海域保存单场最佳枚数。使用过自动领航或结算时本机已关闭海域特色的场次不刷新最佳。

## 方位提示

[Bearings](Runtime/Interface/Bearings.cs) 以本艇为原点，用镜头朝向在水平面上的投影确定箭头方位，用两艇的三维位置计算直线距离。智能模式按屏幕四边分组，优先显示最近的对手和该方向其余对手数。距离相近时保留原标记，减少闪烁。仅 `Race.IsAlly` 对应的队友独立显示青色标记。合作提醒使用累计航程差，两种距离在弯道处可能相差很大。

[Sightline](Runtime/Art/Sightline.cs) 在生成岸景时对近水面的大块静态三角面分区。检查镜头到目标的视线时，先排除不相交的包围盒，再检测三角面。[Flotilla](Runtime/Art/Flotilla.cs) 对座舱盖和靠近镜头一侧的艇身各取一点，两点都被岸景或其他艇身遮挡时才算挡住。抽样可能漏掉细小构件和浪花。

## 冲线回放

[FinishReplay](Runtime/Core/FinishReplay.cs) 用固定大小的环形缓冲区保留全场艇的最近姿态。原生房主与单人比赛每秒采样 60 次，客机使用带有房主时间戳的快照。玩家本人冲线后立即保留画面。回放时插值到独立的艇对象，拖动进度、切换镜头与等待重赛都不会改写比赛结果或发送额外报文。

## 船体与海域

从 1.6.4 起，[WakePath](Runtime/Art/WakePath.cs) 以 48 Hz 记录每艘艇最近的触水位置。离水时停止生成新尾迹，大幅跳转回放时会清空旧轨迹，继续播放后重新生成，避免跨段连线。[Wake](Runtime/Art/Wake.cs) 根据速度和两侧浸水深度调节水沫。[浪花着色器](Resources/Spray.shader) 分别处理水雾、水滴和引擎辉光。已有尾迹随[海面](Resources/Sea.shader)起伏、逐渐消散。主菜单、比赛和回放共用这套效果。机库停泊状态、操控、尾流充能与联机规则不变。

[Airframe](Runtime/Art/Airframe.cs) 用连续剖面生成艇壳，叠加[舱内结构](Runtime/Art/Cockpit.cs)、[翼面](Runtime/Art/Wing.cs)、[进水口和龙骨](Runtime/Art/Keel.cs)与[喷泵](Runtime/Art/JetDrive.cs)。本机的 [FlightRig](Runtime/Art/FlightRig.cs) 按涂装缓存艇壳，按时间和比赛数据驱动叶轮、驾驶员、仪表和活动翼面。座舱镜头隐藏驾驶员头部。对手与幽灵艇沿用同一组剖面，减少细节和独立活动部件。形状差异不参与碰撞判定。

[Atlas](Runtime/Interface/Atlas.cs) 使用实际赛道样条、里程和挑战数。选择第 1–3 条赛道进入经典杯，选择第 4–6 条进入远航杯。每组按选中站点循环三站。远航杯每个海域拥有独立的分段地名和音乐。[Port](Runtime/Art/Port.cs)、[Gorge](Runtime/Art/Gorge.cs) 和 [City](Runtime/Art/City.cs) 生成岸线模型，[Transit](Runtime/Art/Transit.cs) 负责沿路径移动的设施。静态景物按空间分组。更换海域时释放上一组网格和材质。

### 1.10.0 六站沿岸场景

- 联机协议 v6 在分配席位前核验游戏版本、协议号和赛道数。房主计算电脑玩家输入、比赛计时与组队牵引。

[岸线](Runtime/Art/Shoreline.cs)在上传静态网格前提取平均水面交线。批次包围盒排除全干、全淹和过远景物。赛道家具、活动艇和浮标不进入岸线。开启岸边泡沫或浅水通透时，[海面](Runtime/Art/Horizon.cs)把交线合成一张带渐变的 R8 贴图，最长边 1,536 像素，换场或两项关闭时释放。两项都关时保留交线，便于比赛途中打开。[水面着色器](Resources/Sea.shader)按世界坐标读取贴图，叠加浅滩和随波浪变化的碎沫。不支持 R8 时保留原有水面效果。这是沿岸距离的近似值，不能用于测深或碰撞。

### 1.9.0 经典杯重绘

[赤焰海峡](Runtime/Art/Ember.cs) 按全长比例放置输能桥、旋转日轮与熔瀑。[极光冰港](Runtime/Art/Polar.cs) 沿航线采样冰洞内外壁，用三处拱顶位置确定入口、天窗与出口。地标先预留空间，再放置外围岩柱、冰架和漂冰。[表面材质](Resources/Surface.shader) 使用世界坐标连续绘制岩层与冰纹，熔岩沿崖壁流动。[蒸汽](Resources/Mist.shader) 使用比赛时钟，回看时跟随进度。

[航线](Runtime/Core/Course.cs) 同时驱动小地图、计分门、艇位和镜头。两站各有四处[海域挑战](Runtime/Core/CourseChallenge.cs)，都从普通门后 32 米处开始，关闭后不改变路线。横屏小地图按圈内距离显示路段名。每次调整路线后都应重录示范艇，并检查本地成绩键、联机版本和两圈的同步门上限。

## 空白六秒

[Story](Runtime/Core/Story.cs) 为经典杯的每个海域设置一段黄帆航道。艇贴近水面且玩家松开油门与冲刺，累计满约一秒时，[Radio](Runtime/Radio.cs) 压低环境声，播放线索。靠岸时有对应文字，漏听可继续。在结尾留下的节奏只存相对毫秒数，不调用麦克风。

## 连接结束与网页适配

[退出消息](Runtime/Net/Departure.cs)只发送当前会话的退出指令。手机、参赛者和观众点击离开时直接发送，网页另由[退出脚本](Runtime/Departure.jslib)在 `pagehide` 尝试补发。短暂失焦只暂停传图。服务端会暂存已离开的会话标识，防止迟到的请求重新占位。

- 关闭服务时，[局域网监听器](Runtime/Net/Harbour.cs)停止接收游戏操作。存在活跃连接时，最多再保留 1.25 秒回答结束消息。正常退出应用时主线程继续处理事件，最多等 1.65 秒。超时仍能清理异常断线。
- 新观众先发兼容请求，再根据服务端的 `presence` 标志启用独立身份。分享页按会话计数。旧观众保持匿名。
- [网页模板](../../Tools/web.html)按可见区域和安全边距布局。触控 Apple 设备的 `?m` 单机入口会在创建 WebGL 上下文时保留帧缓冲，耗用额外显存。实际编码和上传仍需配对并开启预览。上传保留同源请求头，来源地址不带邀请参数。

## 多视角观战

[观战流程](Runtime/Spectating.cs)管理电脑分享、独立观众和提前完赛后的留场观战。独立观众没有驾驶席，观看时使用独立的目标和机位，不写驾驶视角偏好或成绩。

- [发布端](Runtime/Net/WatchServer.cs)复用局域网服务的网页文件，用独立端口和口令提供只读的 `/watch`。比赛状态有变化时最多每秒编码 20 次，多个观众复用同一份数据。无人请求时降到每秒最多一次，开赛、暂停和结束等状态切换即时更新。
- [协议](Runtime/Net/WatchSnapshot.cs)区分场次、赛道布局和艇队。[接收端](Runtime/Net/WatchFeed.cs)每次只发送一个请求，校验数据再更新本地比赛。换场重建，短暂失联时停止外推。
- [机位](Runtime/Art/SpectatorCamera.cs)在观众端计算。[面板](Runtime/Interface/WatchPanel.cs)提供横竖屏操作、候场和成绩。提前冲线的参赛者复用已有比赛连接。

## 手机单机

- [服务页面](Runtime/MobileShare.cs)在点开启前不监听。退出时恢复声音、场景、帧率与后台策略。页面静止时保留上一帧，前台每秒检查 12 次输入，后台 2 次。场景仍留在内存。
- [Harbour](Runtime/Net/Harbour.cs) 在所选 IPv4 网卡的 37691–37700 中选择一个 TCP 端口。从同级 `Web` 目录流式提供网页与四个构建文件，不开比赛房间、发现广播或比赛同步。二维码使用 [LocalQr](Runtime/Interface/LocalQr.cs) 本地生成。
- [PhonePeer](Runtime/Net/PhonePeer.cs) 只接受本地 `/?m` 入口。手机同意配对，电脑核对配对码并允许后才交换[配置](Runtime/Interface/MobileProfile.cs)。[MobileChannel](Runtime/Net/MobileChannel.cs) 只维护一台手机，15 秒无心跳后释放。电脑有三个备份槽位。从 1.12.1 起，手机在配对期间自动应用电脑发来的整套恢复或画质、视角、静音调整，并同步结果。手机可主动断开。
- [预览](Runtime/MobilePreview.jslib) 仅在配对并开启预览后从游戏画布取帧，限制为 480 像素长边、每秒 4 帧、每张 JPEG 128 KiB。一次只发一张。预览只在内存里更新，断开时释放。明文 HTTP 仅适合可信局域网。

## 局域网

- [Connection](Runtime/Connection.cs) 管理找房、创建、加入与重赛。手动打开局域网时先选择角色。桌面版仅在 **加入房间** 页监听 UDP 37690、接收所选 IPv4 子网的公告并允许粘贴网址。切换网卡会重建监听，离开该页即停止接收。**我是房主** 页只配置房间，创建同网可见的房间后才开始广播。两页均可返回角色选择。在浏览器打开参赛邀请时，首次可选择昵称，已有有效选择则自动加入。
- [Discovery](Runtime/Net/Discovery.cs) 让同网可见的房主每隔约 0.8 秒向所选子网广播房间码、端口、赛道、玩法、已占席位和电脑数。满员、开赛或关房时撤下公告。仅邀请房间不广播。客机被动接收，校验版本和字段，用报文源地址生成加入网址。按地址和端口合并重复公告，最多列出 48 个房间，3.2 秒未收到更新就移除。
- [Harbour](Runtime/Net/Harbour.cs) 在房主所选地址上使用 TCP 37691–37700 中首个可用端口，提供限定的网页文件与 `/sync`。房间发现与 HTTP 直连相互独立，广播受阻时仍可尝试邀请网址。
- 联机协议 v6 在分配席位前核验游戏版本、协议号和赛道数。房主计算电脑玩家输入、比赛计时与组队牵引。
- 在局域网入口、建房或加入前点 **联机昵称**，也可以按 **F2**。保存后，[昵称](Runtime/Core/LanNickname.cs)只存在当前设备或当前浏览器站点。留空保存后使用席位号。房主在版本核验通过后绑定[显示名](Runtime/Core/PilotNames.cs)。换位时名字跟随选手，开赛后保留原始名单。发现广播、邀请链接、手机备份与离开消息均不含昵称。
- [Follower](Runtime/Net/Follower.cs) 校验快照中的阵容、队伍计数和赛道范围，同一场内禁止更改席位与规则。个人对战中，参赛者离开或超时会让其他人返回准备区。重赛沿用阵容和海域特色，清空本场进度。客机即使隐藏标记也会收到印记更新。联机局不写入单人纪录。
- 双艇组队从倒计时起，客机主动离开或超过 16 秒无响应时，房主保留原艇、队伍和同步数。未冲线的艇由 [AI](Runtime/Core/TeamRace.cs) 原位接管。比赛与观战快照通过 `StandIn` 和 `standIn` 标明代驾，原参赛席位掩码不变。已冲线的艇保留成绩。直接重赛保留代驾艇，选择 **调整阵容** 则释放临时席位，重新配齐队伍后才能出发。房主关闭房间仍会结束联机。
- 冲线后，房主为每位真人客机生成终局响应，再开放重赛和调整阵容，最长等待 1.5 秒。协议不另行确认对方是否已收到响应。
- 变更报文时更新双端测试，遇到不兼容改动时递增 `Wire.Version`，重新导出原生和网页客户端。仅在可信的同一 IPv4 子网内使用。

### 席位与同步

[准备区](Runtime/Interface/CrewLobby.cs) 固定六个座位，房主占第一位。[SeatGrid](Runtime/Core/SeatGrid.cs) 的 `Filled` 和 `Bots` 分别是占用和电脑位掩码。模拟仅为已占用的艇分配连续编号。界面用 `Grid.Slot(id)` 还原座号，用 `Grid.Team(id)` 还原 A、B、C 队。即使 B 队整列为空，C 队仍显示 C。房主可在准备区换位和补电脑，组队时先补落单队友，再次填充才启用空列。

[TeamRace](Runtime/Core/TeamRace.cs) 使用连续的 `TeamOf(id)` 索引 `TeamLinks`，`MateOf(id)` 只定位同队另一艇。每队每圈的每扇门单独计时，按穿门瞬间插值。间隔不超过四秒，两艇获得同步奖励。电脑按队友的航程差调整速度。同步目标为 `6 + 2 × Track.Id`。达标队先按第二艘艇冲线时间排名，未达标队先比同步次数再比全队用时，完全相同则按原队号排序。

## 扩展内容

先在 [Core](Runtime/Core) 和 [测试](Tests/README.md) 中确定航道长度、互动位置与规则，再调整 [Raceway](Runtime/Art/Raceway.cs) 和 [Coast](Runtime/Art/Coast.cs) 的外观。新增中文字形后用 [letters.py](../../Tools/letters.py) 更新图集与度量文件。新增资源和对应的 `.meta` 必须一起提交。
