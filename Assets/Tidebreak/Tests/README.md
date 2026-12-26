# 验证《破潮》

[English](README.en.md) · [工程](../README.md) · [工具](../../../Tools/README.md)

Unity Test Runner 分两组运行。命令行示例在[构建说明](../../../Tools/README.md)。

- [EditMode](EditMode) 覆盖六条赛道、游戏时钟、不同渲染帧率下的轨迹、过门与跨栏、双人同步、剧情节奏、杯赛积分、计时影像和冲线回放。检查回放倒放与定位时成绩保持不变，联机时以本艇冲线时刻结束录像。房间测试包含座位、跳跃去重、旧包、掉线、快照与监听器释放。
- [PlayMode](PlayMode) 启动真实场景，检查相机、鼠标与触屏拖动方向、机库特写与座舱、暂停、四档画质、音频通道、剧情流程，以及回放暂停、切换视角与返回结算。需要图形设备。命令行测试使用独立的临时偏好设置。

[艇身检查](EditMode/AirframeChecks.cs) 遍历六套涂装、两档网格、舱盖、活动部件和数字面片，检查法线、三角形面积、边界、进水口对称性和顶点数。运行测试还遍历六条赛道的静态景物，检查可驾驶水道内有无景物顶点侵入。日志中的 `COAST` 行报告几何数量与侵入计数。高速行驶时的遮挡仍需复核实机画面。

## 多进程复核

构建桌面版，再在仓库根目录运行以下命令。脚本只在本机回环地址创建房间，启动独立的原生进程，并比对每名选手的结算顺序、时间、同步分数和最终模拟步。使用新的日志目录。

```sh
python Tools/room_test.py Builds/Windows/Tidebreak.exe --seats 6 --course 3 --heats 2 --logs Builds/CheckVs
python Tools/room_test.py Builds/Windows/Tidebreak.exe --relay --course 5 --logs Builds/CheckTeam
```

赛道参数 `--course` 从 0 到 5，以上分别使用雾湾船坞与霓虹环城。测试 Mac 时，把第一个参数替换为 `Builds/macOS/Tidebreak.app`。回环测试覆盖房主和客机之间的传输，不能验证物理网络或设备的系统权限。

## 出包前手动检查

1. 在两台实际设备上选择同一子网的网卡。邀请原生客机和浏览器客机，完成对战、合作与重赛，检查断线返回房间。
2. 在支持 HDR 的 Windows 和 Mac 设备上切换游戏 HDR，确认状态显示、白色文字和阳光反射。检查 SDR 回退。用 F3 观察性能。
3. 在 Intel 和 Apple 芯片 Mac 上解压完整包，检查首次启动、音频、Metal 渲染、局域网权限和浏览器加入。跨平台构建和包结构检查不能替代启动验证。
