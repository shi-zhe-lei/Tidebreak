# 破潮 · Unity 工程

[English](README.en.md) · [项目首页](../../README.md) · [构建](../../Tools/README.md) · [测试](Tests/README.md)

入口为 [Regatta.unity](Regatta.unity)。场景保存一个带 `Regatta` 的根对象及主相机。按 Play 后，脚本按选中的航线创建海面、岸线、艇、音轨和操作界面。直接打开空场景无法看到这些对象。

## 一帧怎样变成一场比赛

1. [Helm](Runtime/Interface/Helm.cs) 读鼠标、触摸、手柄与键盘，将操舵、油门、刹车、冲刺和跳跃交给 [Regatta](Runtime/Regatta.cs)。[Commands](Runtime/Commands.cs) 负责菜单、设置和比赛之间的切换。
2. [Course](Runtime/Core/Course.cs) 将闭合曲线重采样为按距离索引的航线。关卡逻辑直接使用航程、横向偏移与离水高度。[Race](Runtime/Core/Race.cs) 每秒推进 120 次并计算过门、碰撞、尾流、合作与名次。
3. [RegattaRun](Runtime/Core/RegattaRun.cs) 接收两次模拟之间的跳跃输入，维护倒计时和提示。单场的时间由模拟时钟决定。杯赛积分只在每站结束时写入一次。[Replay](Runtime/Core/Replay.cs) 保存本地计时挑战的最快影像。
4. [Art](Runtime/Art) 将航程映射到三维赛道。反射、浪花、艇身与岸线各自维护渲染资源。[Resources](Resources) 包含海面、天空、尾流和界面着色器、双语字形图集及音轨。
5. [Interface](Runtime/Interface) 负责界面绘制和命中测试。设置会在本机保存。F3 统计渲染帧，模拟频率独立固定。单人暂停会停住模型，联机菜单仍同步比赛。

## 冲线回放

[FinishReplay](Runtime/Core/FinishReplay.cs) 用固定大小的环形缓冲区保留全场艇的最近姿态。原生房主与单人比赛每秒采样 60 次，客机使用带有房主时间戳的快照。玩家本人冲线后立即保留画面。回放时插值到独立的艇对象，拖动进度、切换镜头与等待重赛都不会改写比赛结果或发送额外报文。

## 空白六秒

[Story](Runtime/Core/Story.cs) 为每个海域设置一段黄帆航道。艇贴近水面且玩家松开油门与冲刺，累计满约一秒时，[Radio](Runtime/Radio.cs) 压低环境声，播放线索。靠岸时有对应文字，漏听可继续。在结尾留下的节奏只存相对毫秒数，不调用麦克风。

## 局域网

- [Connection](Runtime/Connection.cs) 管理房间、加入链接与重赛。原生房主选定网卡后，[Harbour](Runtime/Net/Harbour.cs) 才创建监听器，提供限定的网页文件与 `/sync`。
- [Room](Runtime/Net/Room.cs) 在 Unity 主线程接收操作，按比赛编号和包序号过滤过期输入。每次跳跃独立编号。过线、名次与合作分数由房主计算。
- [Follower](Runtime/Net/Follower.cs) 在客机接收快照。若选手持续掉线，房主结束本场并返回房间。联机局不写入单人纪录。
- 更改报文时同步修改 `Wire.Version`、房主与客机的测试，并重新导出原生和网页客户端。仅在可信的同一 IPv4 子网内使用。

## 扩展内容

先在 [Core](Runtime/Core) 和 [测试](Tests/README.md) 中确定航道长度、互动位置与规则，再调整 [Raceway](Runtime/Art/Raceway.cs) 和 [Coast](Runtime/Art/Coast.cs) 的外观。新增中文字形后用 [letters.py](../../Tools/letters.py) 更新图集与度量文件。新增资源和对应的 `.meta` 必须一起提交。
