# 破潮 1.8.3 · MetalFX 插件

[English](README.en.md) · [构建与打包](../README.md)

[原生插件](TideMetal.mm)在 macOS 上通过 Unity 的 Metal 接口访问当前命令缓冲区，按设备能力分别启用 MetalFX 空间超分、时域超分和帧插值。[游戏端](../../Assets/Tidebreak/Runtime/Art/MetalBridge.cs)仅在 Mac 独立版加载插件。缺少框架、类或设备支持时，对应功能回退。

## 输入与组合

- macOS 13 或更高版本的兼容设备可选择 **MetalFX 空间超分**（`Upscale=6`）或 **MetalFX 时域超分**（`Upscale=7`）。两者都接收宽高为输出三分之二的场景图像，仪表单独绘制。
- 空间超分只处理当前帧，保留独立抗锯齿。搭配 SSAA 时，场景先按输入宽高的 1.5 倍绘制，接近全尺寸，再缩回三分之二交给插件。时域超分使用历史信息、深度和运动矢量，接管抗锯齿并暂停插帧。
- 帧插值（`FrameGeneration=1`）需要兼容的 Mac 和 macOS 26 或更高版本。超分档位须为 0 或 6，有效上限至少为 60 FPS。仅在前台比赛和未暂停回放中插帧，保留独立抗锯齿。F3 区分基础与提交帧率。详见[组合检查](../../Assets/Tidebreak/Tests/README.md)。

## 时域负载

- 1.8.3 让时域重建尺寸与窗口尺寸分开。自动按[画质档位](../../Graphics.md#metalfx-与渲染比例)选定尺寸，手动可恢复到 100%。插件始终按实际重建尺寸换算运动矢量。只有重建目标或模式改变时需要更换呈现资源。调整无关画质选项时只重置历史。
- 同一时域帧中如有输入纹理需要临时复制，颜色、深度和运动共用一个复制编码器。输出的复制仍在重建完成后执行。首次成功时，`TIDEBREAK_METALFX_TEMPORAL` 记录输入与输出尺寸、三种输入的复制标记、`inputEncoders` 和 `outputCopy`。兼容的输入直接使用原纹理。
- 已有连续有效画面时，跳过额外的放大预填。首帧、切镜、缺少输入或提交被拒时使用普通缩放。异步失败时可保留上一张有效画面，随后回退。SDR 呈现允许直接写入最终目标，URP 仍可按需分配中间纹理。HDR 保留显示转换。

## 失败与重试

1.8.2 将 Unity 交付的纹理与效果实际要求逐项比较。尺寸、格式、设备或采样数不匹配时返回对应阶段。用途不足或输出未使用私有存储时，插件按需创建同尺寸私有纹理，在 Unity 当前命令缓冲区内复制。相同规格复用，兼容时直接传入。切换模式或改变分辨率会释放之前的资源。

`TBMetalFault` 返回某个功能首次失败的阶段。空间、插帧、时域对应的功能位依次为 1、2、32。仅在明确重新选择时调用 `TBMetalRetry` 清理该项并拒绝旧序号的回调。暂时缺少命令缓冲区时保留普通画面，连续三次失败后报告 M02。缺少深度或运动信息的容错期为三个渲染帧。

| 编号 | 检查点 |
| --- | --- |
| M01–M04、M19 | 设备、命令缓冲区、帧请求、参数或纹理所属设备 |
| M05–M09 | 输入、输出、上一帧、深度和运动纹理 |
| M10–M11 | 配置描述符或创建效果 |
| M12–M15 | 创建和复制输入或输出的临时纹理 |
| M16–M18 | 绑定参数、编码或渲染回调异常 |
| M50–M57 | Unity 场景、抗锯齿输出、颜色、历史、中间帧、深度、运动或转换着色器 |
| M58–M63 | 缺少深度、运动或整个采集步骤，准备请求、排队或读取纹理指针失败 |

[效果说明](../../Assets/Tidebreak/Runtime/Interface/EffectGuide.cs)中的 **复制诊断信息** 只在对应功能报错时可用。`TBMetalDetails` 尝试读取当前功能在内存中保留的首条原生故障摘要。发生争用时返回空，界面仍可复制系统、显卡、分辨率、模式和编号。无需读取整份日志。日志标记为 `TIDEBREAK_METALFX` 和 `TIDEBREAK_METALFX_FAULT`。

## 本地构建

在仓库根目录运行，使用 Python 3.10 或更高版本。Windows 需要 Unity 6000.6.3f1 的 WebGL 构建支持和随编辑器提供的 Burst LLVM 21。脚本使用 Clang 生成中间代码，由 Darwin LLD 交叉链接，无需 Apple SDK。macOS 需要 Unity 和提供 `xcrun` 的 Xcode 命令行工具。

```sh
python Tools/MetalFX/build.py -o Assets/Plugins/macOS/TideMetal.dylib
python Tools/MetalFX/build.py --verify Assets/Plugins/macOS/TideMetal.dylib
```

若 Unity 安装在自定义目录，用 `--unity` 或 `UNITY_EDITOR_PATH` 指向编辑器。命令应在用于 Mac 构建的工程根目录执行。若在另一份工程中编译，请把已检查的库复制到构建工程的 `Assets/Plugins/macOS/`，文件名保持 `TideMetal.dylib`。

[BuildMac](../../Assets/Tidebreak/Editor/Pipeline.cs) 会自动配置插件，仅对 macOS 独立版启用，设为 `AnyCPU`，禁用编辑器加载，并在图形设备初始化时预加载。缺少该库时仍可构建，运行时保留其他缩放方式。库文件和导入设置只保存在本地。

## 检查范围

`--verify` 检查两个架构、11 个导出符号、系统库依赖及临时签名的代码页。还可对构建后的 `.app/Contents/PlugIns/` 中的同名库执行检查。正式发行需要另行签名和公证。Mac 实机验证待完成。分别检查插件加载、空间与时域超分、插值和回退，尤其要核对快速转弯时的边缘、运动矢量和帧间隔。Windows 交叉构建无法验证这些运行时行为。
