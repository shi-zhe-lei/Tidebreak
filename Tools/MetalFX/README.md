# 破潮 1.8.1 · MetalFX 插件

[English](README.en.md) · [构建与打包](../README.md)

[原生插件](TideMetal.mm)在 macOS 上通过 Unity 的 Metal 接口访问当前命令缓冲区，按设备能力分别启用 MetalFX 空间超分、时域超分和帧插值。[游戏端](../../Assets/Tidebreak/Runtime/Art/MetalBridge.cs)仅在 Mac 独立版加载插件。缺少框架、类或设备支持时，对应功能回退。

## 输入与组合

- macOS 13 或更高版本的兼容设备可选择 **MetalFX 空间超分**（`Upscale=6`）或 **MetalFX 时域超分**（`Upscale=7`）。两者都接收宽高为输出三分之二的场景图像，仪表单独绘制。
- 空间超分只处理当前帧，保留独立抗锯齿。搭配 SSAA 时，场景先按输入宽高的 1.5 倍绘制，接近全尺寸，再缩回三分之二交给插件。时域超分使用历史信息、深度和运动矢量，接管抗锯齿并暂停插帧。
- 帧插值（`FrameGeneration=1`）需要兼容的 Mac 和 macOS 26 或更高版本。超分档位须为 0 或 6，有效上限至少为 60 FPS。仅在前台比赛和未暂停回放中插帧，保留独立抗锯齿。F3 区分基础与提交帧率。详见[组合检查](../../Assets/Tidebreak/Tests/README.md)。

## 本地构建

在仓库根目录运行，使用 Python 3.10 或更高版本。Windows 需要 Unity 6000.6.3f1 的 WebGL 构建支持和随编辑器提供的 Burst LLVM 21。脚本使用 Clang 生成中间代码，由 Darwin LLD 交叉链接，无需 Apple SDK。macOS 需要 Unity 和提供 `xcrun` 的 Xcode 命令行工具。

```sh
python Tools/MetalFX/build.py -o Assets/Plugins/macOS/TideMetal.dylib
python Tools/MetalFX/build.py --verify Assets/Plugins/macOS/TideMetal.dylib
```

若 Unity 安装在自定义目录，用 `--unity` 或 `UNITY_EDITOR_PATH` 指向编辑器。命令应在用于 Mac 构建的工程根目录执行。若在另一份工程中编译，请把已检查的库复制到构建工程的 `Assets/Plugins/macOS/`，文件名保持 `TideMetal.dylib`。

[BuildMac](../../Assets/Tidebreak/Editor/Pipeline.cs) 会自动配置插件，仅对 macOS 独立版启用，设为 `AnyCPU`，禁用编辑器加载，并在图形设备初始化时预加载。缺少该库时仍可构建，运行时保留其他缩放方式。库文件和导入设置只保存在本地。

## 检查范围

`--verify` 检查两个架构、八个导出符号、系统库依赖及临时签名的代码页。还可对构建后的 `.app/Contents/PlugIns/` 中的同名库执行检查。正式发行需要另行签名和公证。Mac 实机验证待完成。分别检查插件加载、空间与时域超分、插值和回退，尤其要核对快速转弯时的边缘、运动矢量和帧间隔。Windows 交叉构建无法验证这些运行时行为。
