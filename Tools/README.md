# 从工程到成品

[English](README.en.md) · [项目首页](../README.md) · [测试矩阵](../Assets/Tidebreak/Tests/README.md)

## 构建 Android ARM64

用桌面构建模拟横屏左右两侧的打孔区域。保持分辨率相同，分别保存两套截图。录屏和截图需要图形设备。

```powershell
& .\Builds\Windows\Tidebreak.exe -batchmode -screen-fullscreen 0 -screen-width 2670 -screen-height 1200 -tidetouch phone -tideinset left -tidecapture captures/phone-left -logFile Builds/PhoneLeft.log | Out-Host
& .\Builds\Windows\Tidebreak.exe -batchmode -screen-fullscreen 0 -screen-width 2670 -screen-height 1200 -tidetouch phone -tideinset right -tidecapture captures/phone-right -logFile Builds/PhoneRight.log | Out-Host
```

日志出现 `TIDEBREAK_TOUCH Complete` 后，对照菜单、昵称输入以及 `race`（自动给油）、`buttons`（手动按键）、`classic`（经典滑杆）。背景应铺满屏幕，按键与可点击范围应一起避开打孔。对照雾湾船坞的 `map-sector`、`map-fps` 和 `map-detail`，检查左上角的名次、地图、路段和帧率面板是否各自清晰可见。平板可去掉 `-tideinset` 及其参数，改用 `-screen-width 1280 -screen-height 960 -tidecapture captures/tablet -tidetouch tablet`。还需在真机复核横屏翻转、打孔遮挡和多点触控。

Android 构建编号以游戏版本编号乘 10 再加一位 APK 修订号，1.13.0 修订 7 为 `10130007`。横屏采用 `sensorLandscape`，开启 `renderOutsideSafeArea` 让背景延伸到安全区以外。关闭 Vulkan 预旋转，让系统合成器统一处理方向。自绘界面直接输出裁剪空间坐标，保留对 Unity 预旋转目标的条件处理。触点和安全区都使用屏幕原始坐标。

把环境变量 `AAPT` 设为 Android SDK 构建工具中 `aapt` 的完整路径。运行 `python Tools/android.py --check <apk> --aapt <aapt路径>` 可额外核对横屏方向和桌面图标。检查覆盖帆船前景、海面背景、主题图标的单色帆船和 66 dp 安全圆。图标通过时输出 `Launcher OK`。

安装与项目编辑器配套的 Android Build Support、SDK 36、NDK 和 JDK。将 `UNITY` 设为编辑器可执行文件路径。在仓库根目录运行下面的命令。副本目录必须是工程外的新目录。编辑器只在副本内切换构建目标，副本不含桌面显卡扩展包、Mac 插件和 MetalFX 输入着色器。

```powershell
python Tools/android.py --stage ../TidebreakAndroid
$env:TIDEBREAK_OUTPUT = (Join-Path (Resolve-Path ..) 'Tidebreak-Android-arm64.apk')
& $env:UNITY -batchmode -nographics -quit -buildTarget Android -projectPath (Resolve-Path ../TidebreakAndroid) -executeMethod Tidebreak.Tools.Pipeline.BuildAndroid -logFile android-build.log | Out-Host
if ($LASTEXITCODE) { throw 'Android build failed' }
python Tools/android.py --check $env:TIDEBREAK_OUTPUT --aapt $env:AAPT
Remove-Item Env:TIDEBREAK_OUTPUT
```

[android.py](android.py) 检查 APK 的 CRC、架构、程序集元数据和联机版本。再用 SDK 的 `apksigner verify --verbose`、`zipalign -c -P 16 4` 和 `aapt dump badging` 分别检查签名、对齐及系统要求，并在 `badging` 输出中核对 `versionCode='10130007'`。默认签名仅供本地安装，分发前请配置自己的发布签名。打包时给 [package.py](package.py) 增加 `--android <apk>`，它会复制 APK 并将其加入校验清单。

给 Windows 截图命令加 `-tidemaster 1`，检查赛事选择、杯赛、单场、杯赛首站和本机组队房间。加 `-tidetouch phone` 或 `-tidetouch tablet` 可模拟触屏布局。成功时日志含 `TIDEBREAK_MASTER Complete`。

Windows 截图命令加 `-tideimpact 1` 可检查碰撞前、相碰、减弱动态与烟雾消散。加 `-tideabout 1` 可核对版本入口、双语关于页与版本不同提示。 核对个人开发者署名 **Gary_6Stones**。在保留旧档的 Windows 测试账户上正常启动，按[升级检查](../Assets/Tidebreak/Tests/README.md#修订-5-复核步骤)核对迁移。批处理模式跳过迁移。

## 环境

用 Unity Hub 安装 **6000.6.3f1** 和所需的 Windows、Mac（Mono）、Web 构建支持。项目根目录包含依赖清单和锁文件。首次打开需等待 Unity Package Manager 还原。美术和音频脚本是可选工具，工程已经包含运行所需的全部资源。

以下命令从仓库根目录运行。`Unity` 表示对应版本的编辑器可执行文件，可用其完整路径替换。在项目根目录创建 `Builds`。每步结束后检查退出码和日志，再启动下一步。同一项目只运行一个编辑器实例。

## 为 Mac 构建 MetalFX 插件

从 1.8.1 起，需要 MetalFX 的 Mac 版本请先在项目根目录运行以下命令，再执行 `BuildMac`。将 `UNITY_EDITOR_PATH` 指向对应版本的 Unity 编辑器，也可向第一条命令传入 `--unity` 和路径。Windows 需要该版本 Unity 的 WebGL 支持和 Burst LLVM 21，macOS 需要 Xcode 命令行工具。

```sh
python Tools/MetalFX/build.py --output Assets/Plugins/macOS/TideMetal.dylib
python Tools/MetalFX/build.py --verify Assets/Plugins/macOS/TideMetal.dylib
```

[构建脚本](MetalFX/build.py) 生成含 arm64 和 x86_64 的本地动态库。`--verify` 只做文件检查。库缺失时，[构建入口](../Assets/Tidebreak/Editor/Pipeline.cs) 会提示并保留常规缩放。插件的临时签名不能代替应用发布签名与公证。支持的设备还需 macOS 13 或更高版本才能使用[空间或时域超分](MetalFX/README.md)，插帧需 macOS 26 或更高版本。Mac 实机验证待完成。

## 测试和导出

下面的命令把 Unity 作业线程数限制为 2。PlayMode 需要图形设备。联机脚本只为真人席位启动进程，每个进程使用 480×270 的窗口和 1 个作业线程，在 Windows 上以低于正常的优先级运行。电脑艇由房主模拟。日常复核可用两个进程覆盖六艘艇。

```sh
Unity -batchmode -job-worker-count 2 -nographics -projectPath . -runTests -testPlatform EditMode -testResults Builds/EditMode.xml -logFile Builds/EditMode.log
Unity -batchmode -job-worker-count 2 -projectPath . -runTests -testPlatform PlayMode -testResults Builds/PlayMode.xml -logFile Builds/PlayMode.log
Unity -batchmode -job-worker-count 2 -nographics -projectPath . -buildTarget Win64 -executeMethod Tidebreak.Tools.Pipeline.Build -quit -logFile Builds/Windows.log
Unity -batchmode -job-worker-count 2 -nographics -projectPath . -buildTarget OSXUniversal -executeMethod Tidebreak.Tools.Pipeline.BuildMac -quit -logFile Builds/Mac.log
Unity -batchmode -job-worker-count 2 -nographics -projectPath . -buildTarget WebGL -executeMethod Tidebreak.Tools.Pipeline.BuildWeb -quit -logFile Builds/Web.log
```

[Pipeline.cs](../Assets/Tidebreak/Editor/Pipeline.cs) 固定入口场景和 URP 配置。默认输出依次为 `Builds/Windows/Tidebreak.exe`、`Builds/macOS/Tidebreak.app`、`Builds/Web`。设置环境变量 `TIDEBREAK_OUTPUT` 可指定当次目标路径。切换到相应的构建目标后，也可以使用编辑器里的 Tidebreak 菜单。

Mac 版同时包含 Intel 和 Apple 芯片代码。构建后写入局域网用途说明并刷新本地签名。打包检查架构、主要资源摘要和主程序执行权限。正式分发前还要用开发者身份签名并完成公证，参见 [Unity 的 macOS 分发说明](https://docs.unity3d.com/cn/2022.2/Manual/macos-building-notarization.html)。

## 生成便携包

使用 Python 3.10 或更高版本。`--out` 指向新目录或空目录。`--windows` 和 `--mac` 可以只传一个。网页构建用于给桌面房主附带浏览器客户端，必须保留未压缩的 Build 文件。

```sh
python Tools/package.py --windows Builds/Windows --mac Builds/macOS/Tidebreak.app --web Builds/Web --out Builds/Release
```

输出包含单文件离线网页、所选桌面平台的 ZIP、可选 APK、驾驶指南、字体许可和 `SHA256SUMS.txt`。每个桌面包中的 `Web` 与可执行文件或 `.app` 同级。四端请同步构建。1.13.0 使用联机协议 v6。点主菜单版本号或打开 **设置 → 关于** 查看版本。参赛、观战、手机配对均要求完整版本号一致。附近房间标出「版本不同」时，请更新两端。浏览器请从更新过的电脑房主重新打开邀请。

以下[回环联机示例](../Assets/Tidebreak/Tests/README.md)会启动两个桌面进程，检查两场三队比赛。

```sh
python Tools/room_test.py Builds/Windows/Tidebreak.exe --seats 6 --bots 4 --relay --heats 2 --logs Builds/CheckCrews
```

`--seats` 是包含电脑的总艇数，范围为 2–6。`--bots` 默认 0，电脑填在真人之后，至少保留一名真人房主。`--relay` 仅接受 2、4、6 艘艇。默认通过邀请地址直连。附加 `--discover` 后会通过 UDP 公告找房，要求恰好两个真人席位。

[组队离场测试](relay_drop_test.py)会启动房主和一名留在比赛的客机，在六艇组队赛中检查电脑能否原位接管另一名离场玩家。第一轮主动离开，第二轮停止通信等待超时。每次指定尚不存在的日志目录。

```powershell
python Tools/relay_drop_test.py Builds/Windows/Tidebreak.exe --logs Builds/RelayLeave
python Tools/relay_drop_test.py Builds/Windows/Tidebreak.exe --logs Builds/RelayTimeout --timeout
```

只需导出网页时运行以下命令。

```sh
python Tools/web.py Builds/Web Builds/Windows/Web --offline Builds/Tidebreak-Offline.html
```

## 画面检查与预览片

1.8.3 可用 `-batchmode -tidegraphics 1` 检查 61 项菜单和恢复预设。离屏测试会绕过 MetalFX 的实际显示路径。在兼容 Mac 上启动桌面版并附加 `-tideprofile 2 -tidecap 60 -tidefx Upscale=6,FrameGeneration=1`，保持窗口在前台。分别改用 `-tidefx Upscale=6,Antialias=7,FrameGeneration=1` 检查空间超分配 SSAA 和插帧，改用 `-tidefx Upscale=7,FrameGeneration=1` 检查时域超分是否接管抗锯齿并暂停插帧，再用 `-tidefx Upscale=0,FrameGeneration=1` 检查单独插帧。命令行指定的是期望档位，请按[实机测试步骤](../Assets/Tidebreak/Tests/README.md)核对能力日志和 F3，分别记录基础与提交帧率。

验证 1.8.3 的时域负载时，保持画质、赛道、天气和窗口尺寸相同。用 `-tideprofile 1 -tidecap 60 -tidefx Upscale=7,Scale=0,FrameGeneration=0` 测试均衡自动档，再将 `Scale=0` 改成 `Scale=1` 对照全尺寸重建。检查 [MetalFX 首帧日志](MetalFX/README.md#时域负载)和 F3。请比较实际帧时间和低帧情况，避免仅从像素变化推算性能。

Mac 桌面验证请勿附加 `-batchmode`。`-tidecap` 只设置该次运行的目标帧率，插帧条件仍以游戏的有效上限为准。检查 `TIDEBREAK_METALFX` 中的设备能力，再用 `TIDEBREAK_PRESENT` 的 `mode`、`fg`、`baseSample` 和 `submitted` 核对实际模式、是否插帧、基础帧率采样和提交帧率。如出现 `TIDEBREAK_PROFILE_UNAVAILABLE`，表示未取得有效桌面图像，请勿将该次记录作为显示帧率。

档位 0–4 对应流畅、均衡、高、极致和电影。先跑电影原档，再用 `-tidefx` 覆盖单项。逗号连接的名称取自 [Effect 枚举](../Assets/Tidebreak/Runtime/Interface/GraphicsOptions.cs)。下例将动态湿润调高、喷口热浪调低。基准测试默认关闭动态分辨率，显式加入 `Adaptive=1` 可开启。`-tideseconds` 在离屏基准中接受 12 到 120 秒。手动设置有条件依赖，检查 F3 和设置页提示，记录显卡型号、图形 API、内部渲染比例、目标帧率及实际生效模式。设备差异见[图形说明](../Graphics.md)。

```sh
Builds/Windows/Tidebreak.exe -batchmode -tidebench 4 -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile Builds/Cinema.log
Builds/Windows/Tidebreak.exe -batchmode -tidebench 4 -tidefx "Wet=3,Heat=1" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile Builds/Wet.log
```

桌面版执行 `Builds/Windows/Tidebreak.exe -batchmode -tidephoto 1 -logFile Builds/Photo.log` 可验证机库静帧。此命令用长边 384 像素、每像素 2 样本拍摄并写出文件。检查日志中的 `TIDEBREAK_PHOTO verified`，用 `-tidephoto full` 检查完整尺寸，另用 F9 检查取消。

可[离屏导出多条赛道与高级设置样张](../Assets/Tidebreak/Tests/README.md)。将 `TIDEBREAK_SAMPLE_GRAPHICS` 设为完整的 PNG 输出路径，启用图形设备运行 EditMode，完成后清除变量。对比固定比例时请先选择 **恢复全部预设**，再关闭动态分辨率，并记录 F3 中的 `SCREEN` 和 `RENDER`。

从 1.6.5 起，可在编辑器中[导出触屏驾驶样张](../Assets/Tidebreak/Tests/README.md)。当前默认自动给油，在左半屏横拖转向，右手操作刹车、冲刺和跳跃。要复核 1.6.5 的竖向滑杆，先在 **设置 → 驾驶 → 触控布局** 选择 **经典滑杆**。三种布局都要在多点触控设备上检查同时转向和跳跃。

1.6.4 可在编辑器中[导出尾迹样张](../Assets/Tidebreak/Tests/README.md)，对比相邻两帧的浪花，检查转弯和夜间双艇的尾迹。

用有图形设备的桌面版运行下列示例。`-tidecapture` 逐页渲染 PNG。`-tidebench` 接受 0 到 4，先预热再测量约 12 秒，每四帧读取一次图像。它衡量离屏渲染，屏幕刷新、桌面合成和显示端延迟需单独实测。

```sh
Builds/Windows/Tidebreak.exe -batchmode -tidecapture Builds/Views -screen-fullscreen 0 -screen-width 1440 -screen-height 900 -logFile Builds/Views.log
Builds/Windows/Tidebreak.exe -batchmode -tidecapture Builds/Water -tidewater 1 -screen-fullscreen 0 -screen-width 1440 -screen-height 900 -logFile Builds/Water.log
Builds/Windows/Tidebreak.exe -batchmode -tidebench 2 -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile Builds/Bench.log
Builds/Windows/Tidebreak.exe -tideprofile hdr -logFile Builds/Display.log
```

水面测试模拟停留、原地旋转 90 度和连续拖动，输出六片海域的对照片。离屏测试会暂时移除上限，日常游戏仍按屏幕刷新率限帧。最后一条命令使用桌面显示窗口，记录屏幕刷新率、目标上限、HDR 可用性、实际输出状态和色彩格式。它会切换游戏内的 HDR 两次，不保存偏好，不修改系统显示设置。可在 Windows 上追加 `-force-d3d11` 或 `-force-d3d12` 分别测试。多显卡设备可用 [Unity 的 `-force-device-index` 参数](https://docs.unity3d.com/6000.0/Documentation/Manual/PlayerCommandLineArguments.html)在本次进程选择渲染设备。以日志中的显卡型号和实际输出为准，设备编号在不同电脑上可能不同。系统状态通过 [DisplayConfigGetDeviceInfo](https://learn.microsoft.com/en-us/windows/desktop/api/winuser/nf-winuser-displayconfiggetdeviceinfo) 读取，旧版 Windows 不提供完整状态时显示 `--`。

预览片按每秒 60 帧录制 30 秒游戏画面。使用新的录制目录，1080p 原始帧约需 11.2 GB。混音和编码需要 NumPy 与带 H.264、AAC 编码器的 FFmpeg。

```sh
Builds/Windows/Tidebreak.exe -batchmode -tidefilm Builds/Film -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile Builds/Film.log
python Tools/preview.py Builds/Film Builds/Gameplay.mp4
```

为每次录制另选空目录和文件名。`-tideextras 1` 录制 14 秒的机库与冲线回放，`-tideextras 2` 录制 30 秒的远航杯，`-tideextras 3` 录制 14 秒的飞船特写与座舱。混音脚本按录制的提示轨选择对应配乐。

用两个开启图形的桌面批处理进程测试观战，传入可执行文件或 Mac 应用和一个尚不存在的日志目录。保留同级 `Web` 文件夹。命令只在本机回环测试。用 `--course 0` 至 `5` 选择赛道，省略 `--portrait` 可测横屏。

```sh
python Tools/watch_test.py "Build/Tidebreak.exe" --logs Logs/watch-ice --course 2 --portrait
```

房主先用五艘电脑艇补满双艇组队房间，观众从独立的观战端口进入。脚本验证六种机位、切艇、跟随头名和退出，并保留日志和截图。分享页截图包含本次测试链接，请留在本机。

在桌面构建的截图命令后加 `-tideshare 8`，保留 `-batchmode` 和图形设备，确保同级有配套的 `Web` 目录。服务仅绑定回环地址，保留 8 秒供下载校验，再用模拟手机检查配对、设置、预览与返回比赛。日志中查找 `TIDEBREAK_SHARE Complete`。在仓库根目录运行 `node Tools/mobile_preview_test.cjs`，使用 Node.js 18 或更新版本检查画布取帧、取消和后台暂停。真机扫码与浏览器兼容性需另测。

用 Node.js 单独检查网页布局、编码重试和离开通知。最后一条命令用于带 WebGL 2 和 WebKitGTK MiniBrowser 的 Linux 环境，传入本机对应的可执行文件。它用回环测试页检查真实的同源请求头、横竖屏 JPEG 和断开消息。Node 模拟和 Linux 引擎都不能代替 Apple 设备实测。

```sh
node Tools/webkit_test.cjs
node Tools/mobile_preview_test.cjs
node Tools/leave_test.cjs
xvfb-run -a python3 Tools/webkit_frames.py /path/to/MiniBrowser
```

验证 1.13.0 的[手机配对](../Play.md#手机单机与电脑预览)时，核对双方同意后再交换设置。依次在电脑调整画质、视角和静音，再恢复整套配置。检查手机自动应用并同步结果，过程中无需手机再次确认。单独检查预览开关，并从手机断开，确认手机仍能单机游玩。

在截图命令后追加 `-tidecraft 1` 查看六套涂装、特写和四种驾驶视角，追加 `-tidevista 1` 检查远航杯，或用 `-tidevista classic` 检查重绘后的赤焰海峡和极光冰港。用 `-tidevista all` 覆盖全部六站。该命令逐站采集从发艇到冲线回放的画面，遇到未完赛或撞障会报错。使用 `-tidecourse 0` 到 `-tidecourse 5` 选择起始赛道或单条性能测试的场地。用 2∶1 画幅执行 `-tidecapture Builds/Cards -tidecards 1` 重新渲染六张无界面实景图。将 `-tidecards 1` 改为 `-tidecards survey` 还会每站多输出四张地标近景，便于检查水岸交界和远景轮廓。确认 `Coasts.png` 中没有倒计时或仪表，再将变更的 512 × 256 图块写入 Resources 下的同名图集，整张图集保留 1024 × 768，导入时关闭二次幂缩放并保留多级纹理。

## 飞船模型与离线展厅

在有 NumPy 的 Python 环境中运行。下面使用 PowerShell，进入项目根目录后设置 `$Unity` 为编辑器可执行文件。每次选择新的输出目录和文件名。

```powershell
$env:TIDEBREAK_MODELS = Join-Path $PWD 'Builds/RigSamples'
& $Unity -batchmode -job-worker-count 2 -nographics -projectPath . -buildTarget Win64 -executeMethod Tidebreak.ModelExport.Dump -quit -logFile Builds/Rigs.log
python Tools/models.py Builds/RigSamples Builds/Models
python Tools/showroom.py Builds/Models Builds/Tidebreak-Showroom.html
python Tools/check_models.py Builds/Models Builds/Tidebreak-Showroom.html
```

等编辑器退出且日志包含六条 `TIDEBREAK_MODEL` 记录后，再执行 Python 命令。[ModelExport](../Assets/Tidebreak/Runtime/Art/ModelExport.cs) 采样真实艇壳、座舱和运动部件。[models.py](models.py) 转成米制、Y 轴向上的 glTF 2.0，艇首指向 −Z。每个文件包含一次循环操舵与双涡轮反转动画。按键操控、海面反射和动态仪表由游戏驱动。GLB 采用标准材质近似游戏涂层，仪表保留停泊状态。

[showroom.py](showroom.py) 把六套 GLB 压缩并嵌入[展厅页面](showroom.html)。用支持 WebGL 2 和 DecompressionStream 的浏览器打开生成的 HTML。左右键或数字 1–6 选艇，上下键切特写，拖动、滚轮或双指缩放，双击复位。可关舱盖、暂停机构动画或显示线框。生成的页面离线运行，无需本地服务器。[check_models.py](check_models.py) 检查网格边界、退化面、法线、动画首尾、叶轮方向与舵面对称性，并逐个对比页面和独立模型的二进制数据。

## 按需重新生成素材

| 工具 | 依赖及输出 |
| --- | --- |
| [score.py](score.py) | NumPy，生成七首配乐和环境声、引擎、提示音等 WAV |
| [field.py](field.py) | NumPy 和 Pillow，生成无缝水面纹理 |
| [emblem.py](emblem.py) | Pillow，生成应用图标 |
| [laminate.py](laminate.py) | Python 标准库，生成 `Laminate.png`, `LaminateDetail.png`, `LaminateMask.png`, `SprayFilm.png` |
| [letters.py](letters.py) | Pillow，扫描运行时代码生成 `Letters.png` 与 `Metrics.bytes` |

将 [Barlow Bold](https://github.com/google/fonts/tree/main/ofl/barlow)、[Barlow Condensed ExtraBold Italic](https://github.com/google/fonts/tree/main/ofl/barlowcondensed)、[Noto Sans SC](https://github.com/google/fonts/tree/main/ofl/notosanssc) 的 TTF 路径依次传入 `python Tools/letters.py`。最后一项使用可变字体。字形许可保存在 [ThirdParty](../ThirdParty)。

1.6.3 的 `Letters.png` 保持 2048 × 2048，Alpha 通道存放普通字形，R 通道存放机库专用的数字 0–9。两套斜体数字都用 Barlow Condensed ExtraBold Italic，普通数字每 em 120 像素，机库数字每 em 800 像素。请同步更新 `Metrics.bytes`，其中 `face 3` 对应机库数字。
