# 从工程到成品

[English](README.en.md) · [项目首页](../README.md) · [测试矩阵](../Assets/Tidebreak/Tests/README.md)

## 环境

用 Unity Hub 安装 **6000.6.3f1** 和所需的 Windows、Mac（Mono）、Web 构建支持。项目根目录包含依赖清单和锁文件。首次打开需等待 Unity Package Manager 还原。美术和音频脚本是可选工具，工程已经包含运行所需的全部资源。

以下命令从仓库根目录运行。`Unity` 表示对应版本的编辑器可执行文件，可用其完整路径替换。在项目根目录创建 `Builds`。每步结束后检查退出码和日志，再启动下一步。同一项目只运行一个编辑器实例。

## 测试和导出

```sh
Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Builds/EditMode.xml -logFile Builds/EditMode.log
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults Builds/PlayMode.xml -logFile Builds/PlayMode.log
Unity -batchmode -nographics -projectPath . -buildTarget Win64 -executeMethod Tidebreak.Tools.Pipeline.Build -quit -logFile Builds/Windows.log
Unity -batchmode -nographics -projectPath . -buildTarget OSXUniversal -executeMethod Tidebreak.Tools.Pipeline.BuildMac -quit -logFile Builds/Mac.log
Unity -batchmode -nographics -projectPath . -buildTarget WebGL -executeMethod Tidebreak.Tools.Pipeline.BuildWeb -quit -logFile Builds/Web.log
```

[Pipeline.cs](../Assets/Tidebreak/Editor/Pipeline.cs) 固定入口场景和 URP 配置。默认输出依次为 `Builds/Windows/Tidebreak.exe`、`Builds/macOS/Tidebreak.app`、`Builds/Web`。设置环境变量 `TIDEBREAK_OUTPUT` 可指定当次目标路径。切换到相应的构建目标后，也可以使用编辑器里的 Tidebreak 菜单。

Mac 版同时包含 Intel 和 Apple 芯片代码。构建后写入局域网用途说明并刷新本地签名。打包检查架构、主要资源摘要和主程序执行权限。正式分发前还要用开发者身份签名并完成公证，参见 [Unity 的 macOS 分发说明](https://docs.unity3d.com/cn/2022.2/Manual/macos-building-notarization.html)。

## 生成便携包

使用 Python 3.10 或更高版本。`--out` 指向新目录或空目录。`--windows` 和 `--mac` 可以只传一个。网页构建用于给桌面房主附带浏览器客户端，必须保留未压缩的 Build 文件。

```sh
python Tools/package.py --windows Builds/Windows --mac Builds/macOS/Tidebreak.app --web Builds/Web --out Builds/Release
```

输出包含单文件离线网页、所选桌面平台的 ZIP、驾驶指南、字体许可和 `SHA256SUMS.txt`。Windows 还会保留可直接启动的目录。每个桌面包中的 `Web` 与可执行文件或 `.app` 同级。验证联机时使用[多进程脚本](../Assets/Tidebreak/Tests/README.md)。

只需导出网页时运行以下命令。

```sh
python Tools/web.py Builds/Web Builds/Windows/Web --offline Builds/Tidebreak-Offline.html
```

## 画面检查与预览片

用有图形设备的桌面版运行下列示例。`-tidecapture` 逐页渲染 PNG。`-tidebench` 接受 0 到 3，先预热再测量约 12 秒，每四帧读取一次图像。它衡量离屏渲染，屏幕刷新、桌面合成和显示端延迟需单独实测。

```sh
Builds/Windows/Tidebreak.exe -batchmode -tidecapture Builds/Views -screen-fullscreen 0 -screen-width 1440 -screen-height 900 -logFile Builds/Views.log
Builds/Windows/Tidebreak.exe -batchmode -tidecapture Builds/Water -tidewater 1 -screen-fullscreen 0 -screen-width 1440 -screen-height 900 -logFile Builds/Water.log
Builds/Windows/Tidebreak.exe -batchmode -tidebench 2 -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile Builds/Bench.log
Builds/Windows/Tidebreak.exe -tideprofile hdr -logFile Builds/Display.log
```

水面测试模拟停留、原地旋转 90 度和连续拖动，输出三片海域的对照片。离屏测试会暂时移除上限，日常游戏仍按屏幕刷新率限帧。最后一条命令使用桌面显示窗口，记录屏幕刷新率、目标上限、HDR 可用性、实际输出状态和色彩格式。它会切换游戏内的 HDR 两次，不保存偏好，不修改系统显示设置。可在 Windows 上追加 `-force-d3d11` 或 `-force-d3d12` 分别测试。多显卡设备可用 [Unity 的 `-force-device-index` 参数](https://docs.unity3d.com/6000.0/Documentation/Manual/PlayerCommandLineArguments.html)在本次进程选择渲染设备。以日志中的显卡型号和实际输出为准，设备编号在不同电脑上可能不同。系统状态通过 [DisplayConfigGetDeviceInfo](https://learn.microsoft.com/en-us/windows/desktop/api/winuser/nf-winuser-displayconfiggetdeviceinfo) 读取，旧版 Windows 不提供完整状态时显示 `--`。

预览片按每秒 60 帧录制 30 秒游戏画面。使用新的录制目录，1080p 原始帧约需 11.2 GB。混音和编码需要 NumPy 与带 H.264、AAC 编码器的 FFmpeg。

```sh
Builds/Windows/Tidebreak.exe -batchmode -tidefilm Builds/Film -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile Builds/Film.log
python Tools/preview.py Builds/Film Builds/Gameplay.mp4
```

录制命令增加 `-tideextras 1` 会生成 14 秒的机库与六秒回放短片。为它另选空目录和输出文件名。混音脚本会按实际帧数选择对应配乐。

## 按需重新生成素材

| 工具 | 依赖及输出 |
| --- | --- |
| [score.py](score.py) | NumPy，生成四首配乐和环境声、引擎、提示音等 WAV |
| [field.py](field.py) | NumPy 和 Pillow，生成无缝水面纹理 |
| [emblem.py](emblem.py) | Pillow，生成应用图标 |
| [letters.py](letters.py) | Pillow，扫描运行时代码生成 `Letters.png` 与 `Metrics.bytes` |

将 [Barlow Bold](https://github.com/google/fonts/tree/main/ofl/barlow)、[Barlow Condensed ExtraBold Italic](https://github.com/google/fonts/tree/main/ofl/barlowcondensed)、[Noto Sans SC](https://github.com/google/fonts/tree/main/ofl/notosanssc) 的 TTF 路径依次传入 `python Tools/letters.py`。最后一项使用可变字体。字形许可保存在 [ThirdParty](../ThirdParty)。
