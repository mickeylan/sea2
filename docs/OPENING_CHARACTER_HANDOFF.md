# 开场连续播放实现记录（自然播放已接通，非1:1最终验收）

## 当前可运行范围

Windows 团结2022.3.62t19，**正常启动已播放12个callback到结尾，再进入菜单**：

```
Builds/Windows/Sea2.exe
```

从标志、标题、时代介绍、全部人物与过渡介绍连续播放至末尾文字、恢复及淡出，随后启用现有菜单。
总48934 IRQ条件时钟约167.982秒，同一DSP启动，同一原寄存器时间线渲染WAV，无段间重启；完整8063155 PCM帧，没有片段截断。
原版1.PAT繁体文字先完成；简体转换后置，未取消。
15个稳定ID的资源已随StreamingAssets/Opening打包，不依赖Builds诊断导出目录；声音用途清单与诊断试听导出分离。callback编号不能直接当人物编号。仍缺原版Enter/Space提前跳过时的真实音乐清理路径、原CRT呈现/条件时钟/OPL音色最终核验及简体。
不能把本页像素测试当成原版实际运行1:1证据。

## 源代码核对修正

只读静态OPEN代码，file=MZ偏移已加200，未执行原程序、未读存档。

- cb3最后push的live[bp-14+2si]是x（VGA字节），先push的DI是y（扫描行）。旧交接把轴写反。
- `32e`成功路径`37b pushcs / 37c call318`，每次有效绘制重设GC写模式0，不能因先前A10模式2清屏而断言后续仍模式2。
- `5ce` mode3表项指向file54d，GC[3]=10是逻辑OR，不是位平移。源四平面逐个与目标OR。
- cb3 preload在6404比较si<5：五张32x32小图，不是七张。七是轨迹数量。
- cb3 live数组从DS8f6初始化，不是所有五数组清零；其余四组previous坐标数组清零。
- `2c5e`仅清planes0..2；`2caf`仅清plane3。
- `53a9`：每plane四次2a43遮罩替换，再完整复制；先plane0、plane1、plane2，最后plane3完整复制。单plane遮罩必须清除选中的源零位，不能套用2975非零透明语义。
- cb4有25/12/4帧三个循环，随后一次终帧，不是还有第四个未知动画循环。
- cb4 `2af3`源偏移3720或6e40加phase，恰为168x168四平面原字节流；选源phase→目标plane3，而非普通全色sprite贴图。

## 资源与条件时序

| 段 | 模型 | 时长 | 事件 | timeline SHA256 |
|---|---|---:|---:|---|
| cb3 | OriginalOpeningCharacter | 2492 IRQ | 126 | cb1d4a6552278653f4e3264c6d7dc736aa916293c3d12784b871a89a692753b1 |
| cb4 | OriginalOpeningCharacterOne | 3230 IRQ | 147 | e6688ab156ec4bf1994d07f38a871bad5a3f0fbf1aeee74ed315afa31d3e11d2 |
| cb5 | OriginalOpeningCharacterTwo | 3373 IRQ | 132 | 45febcd49bc97d17aa8b3b2d216174aecf88c9643d83c6eab8369d7a685d0077 |
| cb6 | OriginalOpeningCharacterThree | 3744 IRQ | 150 | 58fc100abd7b1fcf67bb589352ff0b5dc21dce991900018aab732290a9bdc630 |
| cb7 | OriginalOpeningCharacterFour | 3413 IRQ | 162 | 7eeb834134dfad360337ee487bd1a8853af64ca86706cc092e32cac419cf9eb9 |
| cb8 | OriginalOpeningSceneEight | 2900 IRQ | 132 | 5b50ecda133818ef5f08a50838bf5a885949f346e7984fc4d223aa4cf158574e |
| cb9 | OriginalOpeningSceneNine | 2403 IRQ | 76 | 2d269c1981e5ef1788e21e4a85097923df322cc7384e38def600dc79e31ed789 |
| cb10 | OriginalOpeningSceneTen | 5219 IRQ | 150 | 83d6978c6e1130c546cbb26618c97ed5940b295c1a921b9f403fcd3fcbaab75c |
| cb11+条件清理/内部停音 | OriginalOpeningSceneEleven | 7188 IRQ | 120 | f6b86fbe65ade34ed1aa56b3f00c1fa31fbd6fc87056829dbec3cf6e1a6337bb |

cb3使用record3/page0；cb4使用record4/page1；cb5使用record5/page2。record13预载文本缓冲不代替真实1.PAT原字形。
原始raw y+40仅内存语义，不证明原CRT可见原点/比例。

## 本轮实际验证

```
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-OpeningReveal.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Prototype.ps1 -Stage Build
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-OpeningCharacterPlayer.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-OpeningCharacterOnePlayer.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Prototype.ps1 -Stage Smoke
```

- reveal：退出0，38断言，16四plane reveal、3shift、erase、mode3OR、16单plane全缓冲oracle。
- 两次人物集成Build均退出0，原163/517/487771断言通过。
- cb3实际Player退出0，17464 IRQ，四张新截图，每张307200个source VRAM index及RGB完全一致，无忽略mask。
- cb4实际Player退出0，20694 IRQ，四张新截图，同样4x307200 source VRAM及RGB完全一致。
- 独立Python oracle从固定OPEN表、1.PAT字节和picture bank解码绘制；不是以C#输出生成expected。
- 实际音频回调有样本与非零值，测试要求各大于100000；不是扬声器录音。
- 普通Smoke退出0，有PASS marker与27张新截图，正常前端未被opt-in诊断改成默认入口。
- sidecar观察第二人物末帧有卡特琳娜图像和名字正文，无明显边缘裁切；这是旁路视觉观察，不是主模型看过像素，也不证明原版等价。

## cb5 新增验证

`tools/Test-OpeningCharacterTwoPlayer.ps1`退出0：连续24067 IRQ，4张新图，每张307200 source VRAM及RGB完全一致，原1.PAT名字正文，26帧移动和两次逐plane转场、90帧人物展示，同一WAV真实非零mixer。Stage Build退出0，原163/517/487771断言通过。扩展的Python oracle同时回归cb3/cb4旧图仍通过。

cb5源DS972/9a6/9da各26项，源slot96x96，phase<4选pic1否则pic2，phase%4选源plane，写目标plane3。终帧pic0在xbyte7/y232；pic3转场11/48/58bytes/280rows；pic4转场23/64/15bytes/120rows；page2正文42bytesx176行于36/64；48x16小动画在26/112。所有均由本地源小范围静态核对。

## cb6..8 新增验证

实际命令：`tools/Test-OpeningCharacterThreePlayer.ps1`、`tools/Test-OpeningCharacterFourPlayer.ps1`、`tools/Test-OpeningSceneEightPlayer.ps1`（均以PowerShell执行）。各退出0，四张新图，每图307200 source VRAM及RGB完全一致，无忽略mask。最新cb8集成再跑一次也退出0。最新Stage Build退出0及163/517/487771原断言通过。

- cb6 record6/page3：19帧DSa0e/a34/a5a，56x64 selectedplane→plane3；25帧A(2abs((si>>2)-1)+1)固定58/176；终帧及背景/portrait/page3原字形。
- cb7 record7/page4：25帧固定48/16、31帧DSa80/abe/afc；136x136 selectedplane→plane3；终帧18/232。此段背景464x296，不可照抄280行；portrait104x128在20/48；page4在36/64，38bytesx240rows；小动画25/88。
- cb8 record8/page5：42帧，DSb3a八项slot；三组64x64在42/96、45/176、53/88，逐组错开8帧且退出时只擦低三plane。背景464x280；page5原正文在6/176，40bytesx64rows。三组小动画周期50/60/55，各自相位0/40/52，尺寸48x16/48x24/48x16。不因callback编号而称之第六人物。
- cb8首次集成测试退出1：Python oracle `assert y+row<textHeight`。原因是oracle沿用人物name+36正文行，而源5fca..5fe2对page5/6/8/9正文明确归零；C#实现已有这个规则。只修正独立oracle该源规则，未改生产代码/高度/忽略像素。修后四张图全缓冲精确；完整集成重跑退出0。

## cb9 历史权限阻塞（已由用户重新授权解除）

`tools/Export-OpeningScene9Timeline.py`只读项目内已存静态code，SHA固定13eed0d7...，核对7d9c的DS:b4a寻址、16帧上限与40帧正文上限，导出76events/2403IRQ/4272bytes，SHA `e11f419c222bf21d9d65b2f8bbba735b926614f6216e30857369b8d0c59fa641`。命令`python tools/Export-OpeningScene9Timeline.py`退出0，16动画事件/8正文reveal/12单plane遮罩事件断言通过。此为时序资源，**没有cb9实际Player完成声明**。

导出首次退出1：anchor函数把hex字符串字符数当byte数，切片8bytes对比4bytes；改为先bytes.fromhex再取长度后退出0，源锚点期望未降低。

本轮native focus工作流`flow-1796067400176-25576-5`返回原件核对被宿主拒绝：`permission denied: ask unavailable (non-interactive): not pre-approved`，命令未启动、无进程退出码。工作流虽记completed，仅其流程结束，**不是cb9实现完成**。没有换Bash/Session/代理重试原件读取。

用户重新明确选择“授权只读并继续”后，才恢复固定原件静态读取。仍未执行原程序、读取存档或修改原件。DS:b4a16word已核实为`f0 f1 f2 f2 02 13 24 23 22 32 41 30 20 20 10 00`；每个为16bit小端word，非16byte。原件SHA仍固定。现导出包括32byte原表，4304bytes，SHA见表，替代上面历史时序-only版本。

## cb9..11 与正常启动最新验证

```
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-OpeningSceneNinePlayer.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-OpeningSceneTenPlayer.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-OpeningSceneElevenPlayer.ps1
python tools/Export-OpeningRuntimeAssets.py
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-OpeningPortablePlayer.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Prototype.ps1 -Stage Smoke
```

以上均退出0。cb9/cb10/cb11各4张新截图，每张307200 sourceVRAM及RGB全匹配，无忽略mask。cb11完整集成重跑退出0。cb11实际Player要求原WAV全部8063155帧、非loop、到内部停音点后AudioSource不再播放。没有把原版launcher自然寿命当成已证实。

- cb9 record9/page6：16帧，两组72x40/80x48，由DSb4a低/高nibble选择，f不绘制；不是猜测循环。背景464x280/11,48；正文320x104/36,128，40次A3展示后A60退出。
- cb10 record10背景、record3五小图：8帧DSb6a/b7a/b8a后32帧固定42/136，mode3 OR并擦旧低三plane。背景转场后先2bfe保存6/64/304x200，page7文字在该区；90帧及小动画后逐plane恢复该保存区，再显示record10pic4于38/72/160x144。不是把预载record11/12当此时已显示。
- cb11开始record11pic0于0/100/640x200；32个奇数帧用原source字节offset `(si&fe)*2`、rowStep128向左移动，不能套用其他段rowStep160。外plane3上下填充；b1f填7写全部四plane而非保留3；末尾page9逆字形，先保存4/180/576x40，再16/180/376x40文字及恢复。保留原repeat-disable47006、fade40触发48536、foreground cleanup48921、条件driver-stop48934的音乐控制时间线。
- cb10纯模型第一次测试退出1 `OR sprite bounds.`：helper接受pixel width32，不是VGA byte width4；修正调用单位，全部150事件5219IRQ重跑退出0，实际Player像素全匹配。
- cb11第一次集成退出1因独立oracle误以为page9名字为空；原件确证名字是8130，且slot1全部28byte为0。改为精确813000+空glyph双断言，不改生产渲染或忽略像素；四图全匹配，完整集成再次退出0。
- **便携正常启动实测**：仅复制Windows构建到`Builds/PortableOpeningValidation/Windows`，父目录没有OriginalUiEvidence或OpeningAudio。15资源逐SHA通过；无诊断播放flag，实际等待168秒，12callback→完整WAV停止→SeaPrototype启用；新menu.png通过86016菜单框像素及2048行带像素，字体/整个菜单不宣称原版等价。
- 最终Stage Build退出0及163/517/487771断言；普通Stage Smoke退出0/PASS/27张新截图。已有测试参数绕过正常开场以保持前端测试边界。
- sidecar观察末尾两行繁体文字清晰、无明显裁切/乱码；主模型未见像素，这只是旁路观察，不是原版运行1:1证据。

## Enter/Space 跳过清理：新增证据（尚未接入Player）

- `tools/OpeningSkipTiming.py` 源锚点回归退出0：53810断言、15锚点/3函数体/17调用及32处变异拒绝。新增8982源锚点确认其只有CB far-return，不再把此调用副作用列为未知；其余teardown仍保留条件限制。限定输入已在真实helper poll得到AL=13/32；不把Escape-only helper当任意键跳过。
- `tools/Render-OpeningSkipWav.py` 新增显式快照→保留乐曲历史→AH2(20)→43次原驱动stop写入→YM3812 WAV诊断链路。固定只读OPEN/FMDRV，直接从原字节重新解析四声部并核对事件摘要，不依赖历史JSON事件列表；没有PCM复制/音量渐隐/补静音。产物只在Builds，不修改生产资源或默认Player。
- `python tools/Render-OpeningSkipWav.py` 退出0：IRQ3000请求，3395内部停音；559436帧，跳过前988652 PCM字节与已交付完整WAV一致。
- `python tools/Render-OpeningSkipWav.py --irq 17000 --countdown 60 --phase 117 --output Builds/OpeningSkipValidation/irq17000` 退出0：继承F1待计数60，17394内部停音；2866143帧，跳过前5602386 PCM字节一致。条件前台清理到17675，第二次AH2请求在内部停音之后：记录为未被本次driver模拟消费，不能伪称两请求都执行或音乐等到画面黑才停止。
- 两组均核对43次最终停音写入、完整native PCM确定性重放、末4096 native采样全零、完整自然播放WAV SHA不变。manifest与WAV位于`Builds/OpeningSkipValidation/irq3000`及`irq17000`。
- `Assets/Scripts/OriginalOpeningSkipCleanup.cs` 新增纯C#显式poll清理模型，复用原`OpeningCountdown`；保留初始F1 word/phase，逐palette步骤至黑，分开前台完成与两次AH2控制事件。不会控制AudioSource、接OS键或宣称driver停音。`powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-OpeningSkipCleanup.ps1` 退出0/13671断言；独立逐IRQ oracle覆盖6helper×256AL、palette各步、待计数溢出、双控制/不可变快照/拒绝倒退。首次测试编译退出1为夹具局部变量`actual`作用域错误；改用局部`copied`后重跑，未改期待值。
- 运行时接点只读审查：现有视觉timeline缺少helper/poll身份和共享F1快照，不能在Unity下一帧随意拿视觉事件当原版poll。下一步需保留有序的控制/poll sidecar与输入取得/释放边界；不得回退到任意键立即切断固定WAV。
- 有序控制sidecar已扩展至整个cb0：`python tools/Export-OpeningPollSlice.py` 及加`--cb0`均退出0，后续补齐cb1..4源锚点后共225处变异拒绝。52a2前750IRQ为242有序记录/16个Escape-only区间；整个cb0为919记录/51个Escape-only区间/4225IRQ。记录根callsite、helper调用序号、请求、F1/phase/palette及不读输入的palette等待；每一条状态以独立逐IRQ oracle核对。源51f5确证cb0接受AL27，不接受Enter/Space；552c虽使用Enter/Space helper5131，但cb0没有调用它，不能把第一段改成空格也能跳。2e57源b40dcd21cb是DOS磁盘reset，不是键盘flush，已与3a56键盘drain和5059输入release分别记录；这些调用真实耗时仍未测。产物`Builds/OriginalUiEvidence/opening-poll-slice-{52a2,cb0}.json`，尚无Player读取；后续条目记载cb9..11扩展结果，不等同运行时按键接入。
- `python tools/Export-OpeningPollSlice.py --cb1-entry` 退出0：928有序状态至4245IRQ，额外保留cb1的F1清零、A4及5861/586b两次510d调用。首个Enter/Space poll在4225IRQ/F1=4/phase0/black；4245IRQ倒数0仍先poll后zero-test；第二次调用没有release/flush，倒数0也有一次poll，不能把它删成无操作。全928条状态独立逐IRQ核对。
- `python tools/Export-OpeningPollSlice.py --cb1-scroll` 退出0：至绝对6959IRQ（cb1局部2734），1597有序状态/159轮询区间，完整106卷轴帧及180次366分组palette步骤。前90帧510d入口F1=5，末16帧在此前4f0d内部A1/W消耗pendingA5后F1=0，但仍执行Enter/Space poll；不得把末16帧错误标为完全无输入检查。每条记录的F1/phase/palette由独立逐IRQ oracle验证。
- `python tools/Export-OpeningPollSlice.py --cb1` 退出0：cb0+完整cb1至8319IRQ/1887有序状态/201轮询区间/107源变异拒绝。cb1实际返回5cf2，5cf3..6079是独立字形helper，不应追加执行。尾段510d、516d身份源认证；最后516d仅改变palette的15步各追加A4后轮询，最后未改变step只做内部A1/W不poll。1887条F1/phase/palette状态独立逐IRQ验证，所有旧范围回归通过。
- `Render-OpeningSkipWav.py --cb1-poll-index N` 新增从新鲜源认证sidecar选择真实poll的路径，不信任历史JSON快照；0..149有效，-1/150拒绝。实际N=0/100/149各退出0，IRQ4225/6756/8294→driver stop4623/7154/8690；WAV761781/1178832/1431933帧。每组跳过前PCM与完整WAV精确一致、43次stop写入及native重放一致、末4096native采样为0。N149确证使用516d而非硬编码510d；产物`Builds/OpeningSkipValidation/source-poll{0,100,149}`。仍不是实际OS按键或任意位置的Player跳过。
- 首个真实源poll的音乐条件组合：`python tools/Render-OpeningSkipWav.py --irq 4225 --palette 306 --countdown 4 --phase 0 --output Builds/OpeningSkipValidation/first-real-enter-poll` 退出0，前台4255结束，两次AH2在4225/4255，第二次继承phase2/progress1（不重置）。driver4623内部停音；761781帧WAV，跳过前1392354 PCM字节精确一致、43原stop写入及native重放通过。C#同快照终点4255和双AH2单独编译断言通过。这个快照已由源sidecar定位，但仍不是OS按键运行验收。
- 本次新增C#模型后的完整Stage Build退出0（163/517/487771断言+构建标记）；Stage Smoke退出0/PASS/27新截图。不把这些前端回归当作实际跳过测试。随后`Test-OpeningPortablePlayer.ps1`再次实际全程运行168秒退出0：15SHA资源、无Builds外链、完整音乐停止、菜单启用、新菜单框86016像素0差异/行带2048通过；不包含字体全图认证。
- 控制sidecar继续覆盖时代文字与前两个人物介绍：`--cb2`2626有序状态/331poll/14972IRQ；`--cb3`3467/479/17464IRQ；`--cb4`4504/659/20694IRQ。全部退出0，225源锚点变异拒绝，每条共享F1/phase/palette独立逐IRQ核对。保留cb2文字reveal的16次5131（不是无prep的510d）；每次53a9过渡是12次5131+3次510d，共15个请求/16counts。cb4的552c额外15次5131，25/12/4循环后固定最后一次仍独立；palette消耗F1后6465/66ed/6891/6ab7的零F1 poll未删。53a9真实ret5529（带4字节参数清理），不是552b。
- `Test-OpeningSkipCleanup.ps1`再次退出0：原13671断言保留，新增`Export-OpeningSkipSnapshots.py`由新鲜源生成cb1..4全608个真实poll入口/1216EnterSpace快照，C#与Python逐组核对前台终点、最终F1/phase、双AH2时点和黑palette；原cb1的300快照计数另外保留。首次新增调用测试退出1：MSYS Python把Windows绝对路径误作相对路径，`can't open file ...E:\\...`；只改为仓库相对脚本路径，原期望未改，重跑通过。不涵盖poll区间内部每个IRQ或OS输入。
- 新增`Render-OpeningSkipWav.py --cb4-poll-index 166 --output Builds/OpeningSkipValidation/source-5131-poll166`退出0：首次真实5131（cb2文字reveal）入口9279IRQ/F1=4/phase0，driver9676停止，1594401帧WAV，3057912跳过前PCM字节精确一致/43stop写入/native重放/最终4096native零一致。-1/608索引及cb1、cb4双scope冲突共3例拒绝。原`--cb1-poll-index`路径保留；仍仅poll入口fixture，没有推广为任意时刻WAV供应。
- `Export-OpeningPollSlice.py --through N`已进一步覆盖N=5/6/7/8：5481/6530/7627/8502有序状态，824/1007/1202/1367轮询区间，24067/27811/31224/34124IRQ，各退出0。所有请求/调色板目标/控制callsite直接验证固定源字节；新增cb6动态A公式`2*abs((SI>>2)-1)+1`及4706 abs函数、19/25循环等锚点，最新共340处源变异拒绝；8502状态全部独立逐IRQ oracle通过。cb5/6/7各2次53a9，cb8仅1次，不能套用双transition模板。cb8、cb4、cb1最终回归退出0；C#1216源快照回归仍通过。此步结束时cb9..11输入sidecar尚未实现；后续已继续补齐，见下条。临时误提交含no-op的MultiEdit被原子拒绝，无文件变化；改为单一真实Edit后验证通过。
- 后续`--through 9/10/11`均退出0：9073/10152/11069有序状态，1456/1653/1768轮询区间，36527/41746/48921IRQ；最新452源变异拒绝，11069状态独立逐IRQ核对。最终48921是前台清理终点，不是driver48934或可听chip release；保留47006 repeat-disable、48536 AH2(40)、48921 AH2(20)，48536之后只有non-input palette等待，没有伪造poll。首次完整验证退出1`ValueError: source call4fe7`，检查源确证4fe2只经4fe7调用4fbc，实际palette在4fce、extra在4fc7；修正错误嵌套site后重跑退出0，未改时间期望。
- `Export-OpeningSkipSnapshots.py`和`Test-OpeningSkipCleanup.ps1`扩到cb1..11全1717个Enter/Space poll入口、3434快照，退出0；原13671断言与cb1的300/cb1..4的1216计数保留。每组C#实际模型与新鲜Python源oracle比较前台终点/F1/phase/双AH2/黑palette。cb0的51个Escape-only区间在sidecar中保留，但这3434组不计Escape。
- 发现并修正实际Player缺陷：cb1首F246 palette误在local3680更新，源5ce2先排空A7后首变色应在3714。总终点4094相同，旧终点像素测试无法识别提前34IRQ；Player改为3714+stage*25，16步与源sidecar逐一核对。新增诊断独立检查每帧stage且必须实际经过A7等待/首fade两窗口；旧表达式在3680..3713全部34IRQ均会被拒绝。`docs/OPENING_CB1_HANDOFF.md`旧描述同步更正。首轮修正后Stage Build退出0、实际连续cb0+cb1/6新截图测试退出0；新增窗口断言后的第二轮Build+Player（work-001a231b68b68-152）已退出0：实际日志`CB1_A7_WAIT irq=3681 paletteStage=0`、`CB1_FIRST_FADE irq=3719 paletteStage=1`，最终8319IRQ/oneDSP/2754560mixerSamples/2313500nonzero及6新图源RGB核对通过。Stage Static再次退出0/163+517+487771断言；本次Smoke回归work-001a231b5a918-151退出0（首次修正构建，新增诊断窗口前）。自然完整WAV/15资源未改；未把6张图宣称为每个中间IRQ的截图认证。
- 下一轮focus `flow-1796130808249-5764-1`超时blocked，留下的修改已人工审查/测试，不据此宣称workflow成功。`Export-OpeningPollSlice.py --through11`新增S2OPPOL1二进制全字段projection，11069记录/1328324字节/SHA`5a120a6c705ba51c0cb47947787038c5d60e5fda3550d278a4f06376e96aa708`，每字段roundtrip退出0。`Assets/Scripts/OpeningPollSidecar.cs`SHA锁定读取、immutable、保留helper/同IRQ顺序、需指定beginOrder定位区间；不会在non-input gap选择邻居poll。`Test-OpeningPollSidecar.ps1`退出0/654640断言：1768区间含44零时长，43420逐IRQ快照，所有48923IRQ的候选与独立线性oracle比较一致；4245有3个候选，48536保留order10950最后poll END且F1=0，在同IRQ fade40之前，48537起没有poll。首测exit1因新测试误把Esc传给旧EnterSpace-only清理；第二测exit1因新测试误认48536无候选。源/数据确证后分别更正scope与inclusive END期望，读组件未改，不删候选、不降断言。
- 静态复核51c5/51fa/5232确证三个Esc helper在AL27也调用同一50e4，现Python `accepts_cleanup`及C# `Accepts`补齐Esc。保留`accepts_enter_space`原查询范围、Esc helper对EnterSpace拒绝；原任意AL测试扩展为新源行为，不是把失败静默改成PASS。Python timing退出0/53813断言/20calls/35mutations；C#原13671断言及全3485源快照（原3434EnterSpace+51Escape）退出0，原300/1216/3434计数均另外保留。新sidecar测试再次654640断言通过。此时原片头Esc模型不再刻意缺省，但未接OS键。
- `Render-OpeningSkipWav.py --source-poll-index N --poll-irq IRQ`新增全1768源区间内部/端点快照，保留先前源music controls（包括repeatOFF）。实际Esc index50/IRQ4000→driver4395，724215帧，1318204前缀PCM字节精确；最终index1767/IRQ48536（order10950/F1=0，先于fade40）→driver48934，8063139帧，15995150前缀PCM字节精确，继承47006repeatOFF不重置。两组43stop写入/native重放/末4096native零通过。4无效索引/区间IRQ拒绝；原cb1/cb4参数保留。最早Esc index0/IRQ10首次命令exit1，既有`inspect_wav`拒绝`nonzero>SAMPLE_RATE`不足的极短可听样本；未降低反空音门，也未宣称该fixture合格，输出不推广，短音验收策略仍需另行源证据设计。
- 新poll组件初次团结Stage Build work-001a231c5a60b-158退出0；Esc扩展后最终Build+Smoke work-001a231cb21b0-159已退出0（163/517/487771静态断言、Build标记/产物及Smoke PASS/27新截图门）。生产15资源/WAV未改，二进制sidecar仍在Builds/OriginalUiEvidence诊断路径，未假称已经随包接入Player。
- 后续增加`Assets/Scripts/OpeningPollCursor.cs`条件有序解释器：整IRQ推进时持续区间先poll再END/F1-zero test；同IRQ按源记录顺序处理每个helper，含零F1入口；拒绝的AL消耗而不自动带到别的helper，接受后不再执行后续记录。它不模拟OS读取/释放，opaque drain/release仅交给显式record visitor，也不把IRQ截断冒充同IRQ视觉事件截断。`tools/Test-OpeningPollCursor.ps1`退出0/10500135断言，完整11069记录/43420poll调用在1、17、48922IRQ三种批量下与独立区间顺序oracle一致；全1768入口可精确截断；IRQ10/4000/4245全部候选/48536最后END验证，以及拒绝输入不得延迟进入别的helper、越界/停止后不得重放通过。新源文件先Add-Type编译+无输入11069记录回放退出0，再新增专测。团结Stage Build work-001a231d9a9c9-15d退出0。focus flow-1796132321461-5764-2在worker空响应后blocked，不能称workflow完成；本节是主会话本地实现结果。未改Player、生产15资源/自然WAV；实际批量视觉Advance尚无同IRQ源order映射，不能直接把这个解释器挂上就宣称可用。
- 增加`OpeningSkipSession.cs`把有序源流→接受poll→原清理连接：接受前保留源音乐repeat/fade，接受后不再推进自然callback；双AH2只在各自IRQ发出一次，palette逐IRQ从接受快照生成，前台完成不等于driver stop；callback失败要求丢弃session。`Test-OpeningSkipSession.ps1`退出0/86833851断言，全部1768区间BEGIN/END共3536组，逐cleanup IRQ与已独立验证模型比较、Enter/Space/Escape、先前音乐控制/不提前送第二AH2/停止后不重放/不可变palette均通过；自然流11069记录与3音乐控制不变。组件先编译/初态验证退出0，再写专测。团结Build+Smoke work-001a231e0966e-162退出0。
- 增加`OpeningScrollOrder.cs`仅为cb1的106滚动复合帧建立输入截断围栏，不包括初始图/后半尾段。frame<90取第二58c9 palette record，后16帧取58d4；从5875 A5/58af绘制到palette完成之间没有poll，围栏是输入原子边界而非绘制指令实际record order。`Test-OpeningScrollOrder.ps1`退出0/755439断言：旧107事件timeline SHA不变、106帧全IRQ/48palette精确匹配、全部3536输入端点源顺序一致。IRQ4245前两个helper接受应不画frame0，第三个frame0自身poll接受应已画frame0，这个差别不能用IRQ-only Advance表达。先独立Add-Type/106围栏重建验证，再写专测。仍未挂Player，cb0及cb1尾段/cb2..11视觉顺序映射未补齐。focus flow-1796132877590-5764-3为空响应blocked，以上均为主会话实际实现/命令测试，非workflow成功。
- 用户要求继续代码后，新增`OpeningCb1TailOrder.cs`补齐cb1尾段59输入原子围栏：第二标题1、左移5、左标题+侧图1、图标18、结束图1、palette33。主会话直接静态核对5936绘图→593d输入、59ac移位→59b3输入、5a3c侧图→5a81输入、5c9d结束图/preload→5ce2输入，未执行原件。helper-entry围栏仅用于输入原子分组，不能称为绘图指令的record order。`Test-OpeningCb1TailOrder.ps1`退出0/208765断言：59步旧独立时间常量、26实际绘制操作全buffer与已有模型序列一致、所有3536poll端点源顺序一致；6959IRQ前一个scroll-END不应画第二标题、随后593d自身poll应已画。团结Build+Smoke work-001a231f264c6-16c退出0。
- 新增`OpeningCb1Visuals.cs`实际raw绘制visitor，把初始图、106scroll帧、整尾段及每个源palette record接到`OpeningSkipSession`的有序record visitor；接受后session停止visitor，所以不会画同IRQ后续帧。边界按57d2 timer-reset/5cf2callback-return而非IRQ范围，避免同IRQ下一callback状态混入；输入raw/ending与输出均复制。它是纯C#raw组件，不是新Player入口；cb0、cb2..11尚未接这种source-order绘制。`Test-OpeningCb1Visuals.ps1`退出0/1109断言：107完整raw源hash，4245/6959/7369/7905/7939/8294各候选的session→renderer→cleanup连接、48palette、停止后raw不变/全黑cleanup、不可变输出。raw比较使用独立受测模型操作与已证源hash，不是原版执行截图；未宣称声音或实际键已通过。focus flow-1796133925581-5764-4空响应blocked，主会话独立完成上述代码/验证，未动自然Player/生产15资源/WAV。
- cb2源有序组件`OpeningCb2Visuals.cs`由focus flow-1796134658135-5764-5留下，worker编译被权限拒绝，workflow completed不等于行为验证。用户再次继续后主会话Add-Type实际编译退出0，并新增`Test-OpeningCb2Visuals.ps1`。首测exit1误写不存在字体路径opening-text-bank.bytes，按真实文件改opening-text.bytes；第二次exit1 assertion105352真实暴露旧cb2时间线palette错误，不是新组件raw错误。绝未删除/降低逐IRQ断言。
- 静态objdump固定6249..6257确证：6242画图后先6249→510d排空A12，再6254→516d开始P126；旧`Export-OpeningEraPageTimeline.py`遗漏该W，首palette在local2150而不是2208，提前58IRQ，总结束6653却相同。生产export补W并锁两处源CALL及图片2150/首palette2208断言；重新导出109event/6653IRQ/6120B SHA`15ff03c1c7d413414117381f87f72187d8b6a95090839c1e129a769ea56ed81f`（旧41cf...只为历史记录）。`OriginalOpeningEraPage.cs`身份锁同步；修改的是生产代码/时间线，不是把测试期望改成PASS。新测试随后exit0/351528断言：6654IRQ全raw buffer和48palette逐一与独立源poll流一致，cb2共260输入端点session→renderer→cleanup通过。生产15stableID重新导出byte-exact，总19688907B不变，原自然WAV SHA未改。构建+实际EraPagePlayer work-001a232051cd0-172已退出0：14972IRQ/3fresh checkpoints/onecontinuousWAV/128000源中央VRAM像素含23040原字形像素、3×307200RGB精确。该Player测试不单独覆盖每个58IRQ窗口；窗口保证来自6654逐IRQ实际C#模型对源流断言，不称原版运行证据。cb1Visuals1109和SkipSession86833851断言再次退出0。
- 新增`OpeningIntroVisuals.cs`组合cb1→cb2实际raw visitor：到6081源record时才构造cb2并继承cb1最终raw，拒绝漏record/重放/不同trace对象替换；cb0最终raw由调用方提供，cb3以后明确不渲染。`Test-OpeningIntroVisuals.ps1`退出0/202289断言：与分别已受测visitor逐helper/palette/poll/return全raw+48palette对比、跨段raw继承、最后cb1 END8314接受不进入cb2/第一cb2 BEGIN8319接受已进入cb2、cleanup后不再推进、输入拷贝/record身份。首测exit1 assertion202279是新测试错误假设8319有两个候选；读取sidecar确证8319只有cb2 poll1889，cb1末pollEND8314后是无输入palette等待至8319。明确断言8315无poll、8319唯一poll，按真实8314和8319两端测试，不凭空加轮询；生产router未改。focus flow-1796135826471-5764-6 worker因权限拒绝无改动，main实际编译和测试成功；workflow completed不是验证证据。仍无Player/OS/audiohook；自然Player及15生产资源未改。
- **仍未完成**：这些是显式给定poll/palette/F1的条件fixture，不是实际按键或任意时刻跳过。输入取得/释放/防抖、运行时真实poll接点与状态、任意位置离线WAV尾段供应、opaque teardown真实耗时/副作用仍待接通核验。不能把这些固定WAV直接切入冒充任意时刻原版清理。

## 未闭合

先验证/实现原Enter、Space中途清理（不能伪造WAV音量渐隐代替驱动寄存器清理）、控制点与原CRT显示呈现；简体后置但未取消。当前可正常启动完整自然播放，不再只是Builds资源外链的片段诊断。菜单、人物选择后原始初始化及港口/海面仍按总目标继续，不宣称现有工程世界是原版初始化。
