# cb1视觉交接核验（内部工作记录，非完整开场验收）

目标仍为完整开场连续动画与WAV，含时代、人物介绍。单段不作用户交付。

## 证据边界

- 来源：逆向会话主动交接，并对照本库 `Builds/OriginalUiEvidence/opening-control-static-disassembly.txt` 1893..2062行。
- 原件固定身份与解码见 `tools/Extract-OriginalOpening.py`。不执行原件、BIOS，不读存档。
- cb1首106帧模型已核验。`2cec`只写planes0..2、保留plane3，源步长268B；raw y+40不冒充已验证扫描原点。

## 已对照的后续操作（58e1..5a18）

1. `58e6 A4`，`58f7 subpicture6`，`5914`解到[52]。
2. `5936 5ce`从[52]不透明贴：x5/y120/w69 VGA字节/h128。`593d W`。
3. `5940..594b`向216调色板逐步收敛。
4. `5952 A60`；`5963 subpicture7`，`5980`解到[54]，`5984 W`。
5. `5989..59ba`五次A4；2d5e参数x0/y120/w74/h128；每次之后W。三色平面原地左移的细节需继续核验完整2d5e，不能依据名称补出末列处理。
6. `59c1 A56`；`59e7 5ce`从当前[52]贴x0/y120/w69/h128。此时[52]仍为picture6。
7. `59fb subpicture8`，`5a18`才解到[52]；后续5a3c贴新picture8。

特别注意：逆向交接把59e7和5a3c合称picture8两处贴图，这会改变源缓冲生命周期。必须按调用顺序区分picture6与picture8，已反馈逆向会话。

## 已实现的后续范围

- `2d5e`源段0分支：每行w−1字节向左移动一字节，保留末列及plane3；cb1五次移动584px而非592px。
- `5a93..5b23`五帧移动图标，`5b29..5bb6`十三帧固定位置动画；后者si=1..13、图标slot=si&3。每帧恢复picture8，再画两个32×32图标。mode4由四源plane的OR建立写掩码，源index0保留目标，非零源替换四plane。
- `5c03/5c1b`只填充plane3的raw行0..139及340..479，低三plane不变。
- `5c2b..5c9d`固定OPGRAPH偏移0x6f7fd、长度0x3594，经已有1713静态解码得到640×128低三plane图像，写入raw(0,160)。导出 `tools/Export-OpeningCb1Ending.py`；assetSHA `1487d207a0f3c385a73428c6e9b578a14a76ef0edfa17f51550fd8dc987ce8e2`。
- 更正：`5ce2→510d`先把pending A7于cb1局部3680..3714排空，`5ced→516d`才进入F246。首次palette变化在3714，随后3739起每25IRQ一步，共15次改变；最终未改变步骤4089..4094仍做内部T1。原先“3680首次变化并吸收A7”的描述错误：总终点虽同为4094，第一步palette提前34IRQ。Player条件已改为`3714+endingPaletteStage*25`，16步逐一与新鲜源sidecar断言一致；本项时序证据仍基于零CPU/I/O模型，不是原程序实际执行。

## 连续播放集成与验证

`Builds/Windows/Sea2.exe -sea2OpeningContinuous` 把已核验logo/署名序列与cb1接入同一个DSP时钟、同一个条件WAV clip，只调度一次播放。当前在全局8319IRQ（约28.56秒）工程截断，**不是原版自然结束，不是完整开场**。普通启动未改为此诊断模式；资源仍在Builds诊断目录，尚非可分发生产组织。

- `tools/Test-OpeningEraScroll.ps1`：64456断言，原107帧及尾段、18图标帧、ending全缓冲oracle，损坏asset写入前拒绝。
- `tools/Test-OpeningContinuousPlayer.ps1`：真实Windows Player退出0、8319IRQ、6张新截图；终帧307200个RGB像素完全匹配原包静态解码oracle。单次记录2754560个mixer样本、2313500个非零样本；这是音频回调信号，**不是扬声器录音**。
- `tools/Test-OpeningCb1TailPixels.py --ending/--icons`：早期诊断终态也完整匹配，无mask。

## 正在推进cb2及剩余介绍

`OriginalOpeningReveal.cs`已实现并验证源`2975..2a3f`旋转掩码显现，以及`2d5e`非零源段的低三plane滚动插列；`Test-OpeningReveal.ps1`以独立four-plane byte oracle验证16显现状态与3个源offset的全屏滚动结果。

`2d5e`跨段分支是旧VRAM每行左拷w−1字节、末列插入源段的三个连续字节、源行起点加160，**不能把160B步长推断为1280px宽图**。源布局仍需逐调用验证。

尚缺cb2实际时代文字的字形加载/缓冲排版（4181/5df1）与后续cb3..11人物介绍、转场及结束。不臆造文本，不把原Unicode映射数量或现有1.PAT局部提取器当作已实现2.PAT字库。完整开场+背景WAV仍未达到验收。
