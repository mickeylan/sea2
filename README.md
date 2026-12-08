# Sea2 · 一港一海 Windows 原型

使用 **团结 2022.3.62t19（1.11.2）**，初期仅 Windows x64。用户已改用团结；Hub 自行升级后，本项目使用现已安装的 t19，不再调用旧 Unity 2019 或 t5，不主动安装/升级引擎。

默认简体中文，原版默认姓名和简介仅做繁简转换，不改写剧情；用户可按最新要求手工输入自定义姓名。稳定文本ID支持翻译与中文回退；繁体原文、简体文本和来源分开保留。不执行原游戏，不访问实际原版存档。

## 直接试玩

运行 **`Builds/Windows/Sea2.exe`**。复制到别处时，必须带上整个 `Builds/Windows` 目录，不能只复制EXE。

现已能实际播放**无声、非完整的开场片段预览**，需显式启动：

```powershell
.\Builds\Windows\Sea2.exe -sea2OpeningPreview
```

包含KOEI标志与PRESENTS、制作署名、系列署名三段原图及淡入淡出；R重播、Esc关闭（工程操作，不冒充原版跳过）。约14.5秒为标称PIT频率换算的工程预览，不是原机实测时长；仅呈现条件文件色表下的显存布局，显示起点/CRT比例未验收。**仍无背景音乐，不是完整开场，不自动衔接菜单或原版开局**。普通双击EXE仍直接进入现有菜单。

**已生成并交付实际WAV**：`Builds/OpeningAudio/opening-firstpass-conditional-ym3812.wav`，68.780354秒、48kHz/16位/单声道；包括原谱四通道全部858个首遍音符token，在第一次FF处理前停止，不添加假结尾。另有14.060917秒短段。使用固定版本BSD3 YMFM的YM3812模型，原音色/调制寄存器不换MIDI或替代录音；全段重复合成逐样本一致、去掉全部key-on严格静音、无削波，FFmpeg独立解码样本一致。入口条件、名义时钟与零I/O成本仍是显式假设，不宣称原机音频1:1或完整循环生命周期验收，**尚未接入团结，Player仍无声**。复现：`python tools/Render-OpeningWav.py --first-pass`（使用已有g++，不安装）。

**试听后的续奏版（仍非完整开场）**：用户反馈旋律正确，但68.78秒只是一部分。现另交付 `Builds/OpeningAudio/opening-one-repeat-conditional-ym3812.wav`，121.364542秒（2分01秒），按原FF→FE分支保留驱动/调制状态和同一YM3812连续合成一轮，不复制PCM、不重置芯片、不替换音色。第二次FF前停止；这是原FE段重演，不冒称解出新的隐藏段落或整曲完成。OPEN后续关闭循环和请求淡出的调用已定位，当时未恢复这些调用的全场景时刻；现有下述条件场景版接续。旧试听版不动；全段5825498帧、削波0，重复合成与FFmpeg解码逐样本一致、移除全部key-on严格静音。复现：`python tools/Render-OpeningWav.py --one-repeat`；独立源/事件核对：`python tools/Trace-OpeningMusicRepeat.py`。尚未接入Player。

**新增场景控制收尾版（条件还原，不是原机录音）**：`Builds/OpeningAudio/opening-scene-lifetime-conditional-ym3812.wav`，**167.982396秒（2分47.98秒）**、48kHz/PCM16/单声道、8063155帧、16126354B，SHA256 `aa5070a99366caf5c614ba80a5c6b6c478fb47bebf48dfffd64c9235527a840b`。十二回调共享倒计时/调色板的无输入、零CPU/I/O耗时模型得到关闭循环IRQ47006、请求淡出40在48536、清理请求20在48921；AH2保留衰减历史，原833/6AE/6F0停音在48934，保留同一芯片合成释放至严格零，仅去掉末尾精确零样本，不做PCM淡出/补静音/复制拼接。全37550谱面及控制请求（另59启动请求），旧121秒的26552请求全相等；重复合成逐字节一致、去掉全部触发严格零、削波0、FFmpeg全8063155样本解码一致。**OPEN退出在48921，退出后无额外外控直到挂起淡出完成仍是条件，尚未核实launcher完整衔接；入口快照/名义时钟/同IRQ零写入成本也未达到原机1:1验收。Player仍未接音乐。** 复现：`python tools/Render-OpeningSceneWav.py`；纯模型：`python tools/OpeningSceneTiming.py`、`python tools/OpeningMusicLifetime.py`。原件仅静态定点读取，不执行DOS/BIOS，不读存档，不安装。

- 正常启动显示原版四项菜单文字、解码边框、原行位置/字距与选中条。简体字暂用系统字体，窗口外仍为工程背景，不宣称完整1:1。上下键选择、Enter进入，或用鼠标。
- “开始新航海”打开原版地图与六肖像：GRAPH2 record1＋KAO0..5原坐标静态合成，640×400逻辑画布整数倍点采样；1280×800时2×。点击肖像进入资料页，Esc返回；方向键切换时显示按原指令恢复的四层选中轮廓（NORMAL静态色板索引4），Enter进入资料；实际键鼠尚未重验。资料页已接入原样式1窗口、原肖像及测得坐标；技能按原字库独立转写并保持六槽绑定，简体字暂用系统字体；确认问句/原是非图已接入有界键盘布局，取名已改为手工输入，完整开局待补，不宣称整套1:1或动态色板完成。
- 资料窗口为原坐标(240,32)、368×240，肖像64×80放在(256,48)；姓名/年龄/数值/简介按测得文本格位显示，简介首行20字、后续21字；技能在44列/Y128依槽显示交涉、炮术、炮术、地图制作、测量、会计（不是职业名，不附加“家”）。年龄/技能及七项属性标签已按原C6→绘字平面链恢复NORMAL静态色板6，数值/技能值仍黑色；F5/F1效果未猜填。入口indent32/right73已核对，但完整间接字形回调及独立标签配对尚未闭合；数值仍为模板快照，不当作最终开局值。
- 资料页Enter或“查看原版确认（条件布局）”显示“可以了吗？”与解码的原“是／否”图；否/Esc回选人，是打开手工取名。名字/姓氏默认预填，每项最多6个Unicode文字元素，留空保留当前值；确认后再核对完整姓名，取消恢复本次编辑前姓名并回选人。姓名仅在本次运行中保留，不自动进入港口，不改模板/数值或存档。动态指示与原鼠标定位分支待恢复。独立“进入技术验证港口（非原版开局）”仍只通往旧测试地图，**不是完整原版新游戏初始化**。读档、环境设定会显示尚未实现；结束游戏有确认。
- 港口/海上可用Esc或左上按钮返回菜单；确认框中Esc仅取消，不退出当前区域。
- 方向键 / WASD：四方向格步移动。
- R或按钮：在测试码头相邻一格内免费补满补给。
- E或按钮：请求出航/返港；Enter确认，Esc取消。确认框期间不能移动。
- 黄色小人为玩家，蓝色标记为测试码头，红色人物周围3×3格为动态占位；建筑和港内南侧海水不可通行。
- 出航后初始位于(48,50)，向北一格到(48,49)即可请求返港。
- 补给初始0，上限100；出航扣1，海上每12次成功移动推进原型一天并扣1。耗尽仍可返港，避免软锁。
- 取消不扣补给或切换区域；返港保留补给、天数及日内步数。重置按钮恢复初始状态；不保存游戏状态。

## 当前验证结果

|检查|实际信号|
|---|---|
|纯C#通用内核|`tools/Test-Engine.ps1`：163项断言，退出码0；不引用Unity/航海业务|
|纯C#文本/模型|`tools/Test-Model.ps1`：517项断言、87个检查ID，退出码0；包含手工姓名默认/留空/校验/复核快照/取消/单次确认与模板隔离，非原版键盘模拟|
|可选原文字码核对（历史技能检查点）|`Test-Model.ps1 -ResearchGlyphMap <交接JSON>`：当时806项断言、23条旧字码文本逐字一致；只证明与派生映射一致，菜单/新增技能/确认不在该映射覆盖范围，本确认切片未重跑可选映射|
|原版港口局部规则|`tools/Test-OriginalCity.ps1`：487771项断言，退出码0；另对101份研究派生地图核对911525个安全样本与清单一致，不是独立原程序验证|
|团结导入与场景创建|`Prepare`退出码0，生成`Assets/Scenes/Prototype.unity`与PASS标记|
|编辑器内模型自检|27项断言及PASS标记|
|Windows x64构建|`Build`退出码0，BuildReport为Succeeded，生成`Builds/Windows/Sea2.exe`|
|真实Windows Player自动冒烟|`Prepare/Build/Smoke`均退出码0，最新显式无声开场预览Build Succeeded bytes97365215；27张新截图，新增手工姓名编辑/复核/确认，断言会话内提交、重入预填、取消回滚、其他槽/模板隔离及不初始化世界；不是OS键鼠或原生中文IME验收|
|静态选人资源解码|肖像53、色板8206、背景5803项自测exit0；背景增加独立packed入口，record1仍39589条命令精确消费；两种入口不混用、不填0放宽回引用|
|选人截图逐像素核对|`tools/Test-SelectionPixels.py --all-selections`：exit0，六种选中状态各1024000个RGB像素与源图＋指令推导轮廓2×展开一致，差异0；检查器14项自测含错槽/改坏像素反例，不排除任何像素|
|主菜单静态切片核对|`tools/Test-MenuPixels.py`：exit0，排除字体带后86016个框/底图像素完全一致，另2048个行带像素正确；3项自测含改坏像素拒绝，不验证系统字形或完整原版场景|
|人物资料静态切片|`Extract-OriginalDetails.py`32项自测、5段原件体哈希；`Test-DetailsPixels.py`16项自测，五页各209408、地图制作页207360个资源像素精确2×一致（各含全部20480肖像像素）；明确排除OS文字带，并检查六页14个技能格有墨迹、120个标签格有准确RGB(243,162,97)且无黑色墨迹|
|资料标签前景链|`Trace-OriginalTextStyle.py`65561项自测、10处原件锚点/近跳转表/MZ重定位回调核对；只恢复NORMAL条件静态前景，不把F参数当字号/阴影|
|原确认切片|`Trace-OriginalConfirmation.py`286项自测、五原件身份/9体哈希/18锚点/10近调用目标exit0；原提示“可以了嗎？”→“可以了吗？”，192×48框、144×56原是非图；record0正确packed流消费1421字节，另200字节尾部保留未分类；只接入哨兵键盘定位分支，不宣称全鼠标/取名完成|
|确认截图核对|`Test-ConfirmationPixels.py`13项自测与实图exit0；六页各819200个RGB像素零差异，含全部32256选择图像素，仅排除OS问句带；每页5字格有黑墨但不证明系统字形身份|
|原取名键盘静态证据（历史，不复刻输入方式）|`Trace-OriginalRename.py`54项自测、5原件身份/12体SHA/18锚点/9近调用/4重定位远调用exit0；原说明框320×96、原流LF及C2/C0、名字/姓氏双字段和6项原键盘菜单已核对；输入/阴影/候选页等未闭合；用户随后明确允许手工文本输入，已单独接入现代输入框，不冒充原键盘或添加随机改名|
|原版技能独立解码|`Extract-OriginalSkills.py`247项自测；MAIN/1.PAT哈希、3段体哈希、5串12字形及6槽绑定核对；人工看字形转写，非自动Unicode解码|
|开场资源静态提取（仅下列三段已接显式预览）|`Extract-OriginalOpening.py`1594自测及提取exit0；2原件身份/14体SHA/11控制锚点/12重定位回调/15直接加载核对；14块内107子图严格消费；原29659字节尾部经后续系列署名切片分类2227字节，余27432字节未分类。图集灰度/排版人为，仅首KOEI图提供条件NORMAL目标色；回调不等于逐块轮播，完整时序/音乐未实现|
|KOEI位置/计数模型（已接显式预览）|`Trace-OriginalOpeningLogo.py`33047自测及3原件/21段OPEN体/5段FMDRV体/6锚点/11近调用exit0；纯C# `Test-Opening.ps1`4820断言、751个IRQ边界exit0。逻辑(216,96,208,112)与VRAM偏移10907分开，显示起点仍未知；52a2的理想预算152请求计数/750IRQ，不是全场景耗时或固定60帧。团结Prepare/Build/Smoke回归exit0，仅接显式无声预览，未改变正常启动|
|标志/署名/淡出前缀模型（已接显式预览）|`Trace-OriginalOpeningDisplay.py`307217自测及2原件/24代码体/6锚点/39近调用exit0；`Test-OpeningPresentation.ps1`8597断言/1711个IRQ边界exit0。保留KOEI标志，追加原208×24署名，348请求计数/理想1710IRQ后清屏；640×480仅显存地址范围，显示模式/起点仍未知，不是原机画面或整个开场验收|
|启动模式请求/第二制作署名卡（已接显式预览）|`Trace-OriginalOpeningStartup.py`12自测及2固定原件/4启动器体/8锚点/5COM分支/14变异拒绝exit0，确认KOUKAI2在子程序前请求BIOS12h，不证明后续CRTC状态。`Trace-OriginalOpeningCredit.py`307264自测/3原件11OPEN体5驱动体11调用3锚点exit0；`Test-OpeningCredit.ps1`4188断言/816IRQ边界exit0，制作署名AN EIJI FUKUZAWA PRODUCTION、400×24，条件文件色表下167请求计数/理想815IRQ。署名已接显式无声预览，不是正常完整开场|
|系列署名卡（已接显式预览，不是游戏标题）|`Trace-OriginalOpeningSeries.py`647436自测及3原件/16OPEN体/5驱动体/15调用exit0；两段尾部资源以独立三平面入口严格解码，组合为from its / RÉKOEITION SERIES。`Test-OpeningSeries.ps1`8550断言/1701IRQ边界/13次完整索引快照exit0；条件文件色表下348请求计数/理想1700IRQ，含快速淡出、清屏后等待。Windows由团结渲染，不调用BIOS或执行原DOS程序|
|实际无声部分开场Player|`Export-OpeningPreview.py`重新审计固定原件并导出61368B/6字段，SHA a3a4b1d2726f3878454d21edc30386c91645b0880c0bed3fd217ded69c81fcd3；`Test-OpeningPreview.ps1 -Player`16943序列断言/4226IRQ边界exit0，实际Player退出0、5张新图、实时达到4225IRQ/863请求；同帧同步抓图/完整写PNG，普通菜单Start在此模式禁用；不含完整回调入口准备/音频/解码成本|
|无声预览截图全视口核对|`Test-OpeningPreviewPixels.py --directory Builds/OpeningPreviewValidation/20261129-160714-035`exit0，5图各307200RGB全像素零差，无排除带；6项检查器自测含错边界/空白反例。两张先前Player图视觉复核报告文字完整、工程说明在原图之外；不证明原机画面、原生输入或音频|
|开场音乐请求静态绑定（未播放）|`Trace-OpeningAudioRequest.py`exit0；OPEN选择0在启音/状态条件下请求**已安装内嵌数据的第1项，不是D2.MML曲目1**。此前D2首项仅作独立格式比较，不再暗示它与开场配对；随后AH4/AL1写5d6，其FF结束重启分支已局部核对，完整回调/循环/音色/OPL未完成|
|OPEN内嵌音乐/四通道结构（不发声）|`Trace-OpeningEmbeddedMusic.py`exit0，3固定原件身份、2OPEN体/20驱动体、MZ重定位/基址参数/21处理表核对；OPEN安装重定位091a:0002，原文件93a2目录0390/0687/0b70/0d23/0，与D2不同。4路首遍分别239/301/147/171音符token，共1185事件，独立线性核对边界/参数/时值复用，10个共享音色引用对齐22字节网格；`OpeningMusicStructure.py`65922自测exit0，覆盖分派/截断/计数循环/FE标记/FF条件后继。不转换MIDI、不宣称已解码音色/时间或听到音乐|
|音乐IRQ/首遍计数模型（不发声）|`OpeningMusicTiming.py`243213自测exit0；`Trace-OpeningMusicTiming.py`在重读固定原件/内嵌结构审计后核对8段计时代码体、8调用、4锚点，16种BIOS链入口余数均以独立累计时值＋整数上取整公式核对。条件零排队/相位0、驱动启用非忙、无重入及控制写入时，四路FE在tick1153、首FF在tick4897；理想20036或20037IRQ。不是秒数/原机实测；音色与OPL输出仍未接入|
|F4音色安装寄存器切片（不发声）|`OpeningMusicPatch.py`273432项自测exit0；`Trace-OpeningMusicPatch.py`重跑固定原件/内嵌审计后核对9代码体、26调用、3锚点、6通道算子槽；10个实际引用的22B视图、1440个显式条件快照与84个F4引用核对，11个解码反例通过。恢复清通道→11个音色字节写入→即时音量/缓存/标志，按条件输出17～19条有序寄存器请求；不是完整音色调制或实际声音，Player仍无声|
|音高/键开关局部模型（WAV前置，未发声）|`OpeningMusicPitch.py`215578项自测exit0；`Trace-OpeningMusicPitch.py`在固定原件/内嵌审计后核对7体、8调用、3锚点和12项原频率字；606种移调总值独立算术核对。858音符token中142个gate0跳过音高（含16个F4前token），其余716个按明确通道移调0条件核对；192组局部状态不当作全曲执行，8个源变异拒绝。WAV已选但未生成，完整调制/合成待补|
|软件调制波形单步（WAV前置，不是PCM）|`OpeningMusicWave.py`1049041项自测exit0；`Trace-OpeningMusicWave.py`9体/8调用/4锚点/5处理表、30000组独立标量核对（含2134个两边一致的除零条件）、10源变异拒绝exit0。恢复5种16位控制值波形、共享seed和输出/存储差别，10引用视图的120步明确合成样例非原曲事件。纠正旧解释：5d2=0仍跳120c更新调制，不是副处理直接返回；计时审计已扩完整体/明确排除状态副作用。WAV尚未生成|
|单通道调制组合（WAV前置，不发声）|`OpeningMusicModulation.py`351382自测exit0；`Trace-OpeningMusicModulation.py`5体/6调用/4锚点/16深度字、20000音高输入（含2个一致溢出）＋20000音量输入/6源变异拒绝exit0。接起1110延迟状态、波形及音高/音量有序寄存器请求；5个启用视图共2560步合成持续音，非原曲事件。单通道边界之外的副处理由下条接续；完整主副时序/OPL合成仍缺，未生成WAV|
|条件六通道副处理/滑音（不发声）|`OpeningMusicSecondary.py`524571自测exit0；来源审计7体/6调用/3锚点/13深度字＋21控制表，20000滑音输入/9源变异拒绝exit0。恢复固定调用顺序、共享seed、末尾globaltick递增及aux40直接FAC→103d，非零淡出拒绝；实际四路首遍各1个F8、无F7。两组512次六通道合成服务非原曲时序，仍无WAV|
|条件主副队列短段（不是WAV）|`OpeningMusicStream.py`68241自测exit0（保留原68239并增加首遍边界拒绝）；来源审计11体/9调用/5锚点/11源变异拒绝、20000即时F0算术核对、16种BIOS入口的独立服务顺序/事件时刻核对exit0。默认4096 IRQ、198原谱事件、1522请求（382主/1140副），F0保留包络计数、主副共享最新缓存；显式入口条件，不是实际原机状态或可听音乐|
|离线WAV转换（接续上列早期未发声切片，最新）|`Render-OpeningWav.py --first-pass`exit0，原谱1181个非FF事件/14221寄存器请求，20036 IRQ前4896主/4226副服务，独立时间/排队顺序全核对。实际WAV 3301457帧/6602958B/3100224非零样本/峰6360/削波0，重放完全一致、消音反例严格0；FFmpeg解码逐字节一致。68.78秒首遍不执行FF，不宣称原机入口/模拟滤波器/全生命周期或Player已接音频|
|1280×800新图目视检查|地图制作/炮术在技能下、与魅力分离；年龄/数值分开，肖像完整、控件/说明不溢出；不是原版运行截图验收|
|选人轮廓原件核对|`Extract-OriginalSelectionCursor.py`：13项自测、8段机器码体哈希、6条坐标记录；75×91透明层仅1264个索引4轮廓像素，非设计替代图|

此前1000×625真实键鼠已目视核对菜单、读档待实现提示、鼠标选中康迪及Esc返回；**港海输入链未通过**。本次添加显式开启的输入日志和逐步状态断言后，实机仍在首个前台窗口检查处退出1：`Cannot focus test player`，没有继续盲试。`-TraceSelfTest`退出0：17个检查点正例通过，4个缺失/错误/旧状态/未知检查点反例被拒绝；这仅验证检查器，不代表真实键鼠通过。详见 [docs/QA_INTERACTION.md](docs/QA_INTERACTION.md)。

早先启动错选的C盘Unity 2019时出现许可证失败；那是旧尝试，不是当前团结编辑器的阻塞。升级期间t5目录暂缺程序，之后已找到并成功使用t19。

## 从工程启动与复验

实际编辑器：

```text
D:\Program Files\Tuanjie Hub\editor\2022.3.62t19\Editor\Tuanjie.exe
```

用它打开本项目，打开 `Assets/Scenes/Prototype.unity`，点击Play。菜单 **Sea2 → Prepare Windows Prototype** 可创建缺失的场景并设置2D/窗口参数，不覆盖已存在的场景；**Sea2 → Build Windows x64** 构建本地试玩版（非Development，避免调试水印遮挡UI，不代表正式发行）。

在项目根目录执行：

```powershell
# 不启动团结：内核163项 + 模型/文本509项 + 原版港口局部规则487771项
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Prototype.ps1 -Stage Static

# 启动团结，实际编译并创建场景/基础配置
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Prototype.ps1 -Stage Prepare

# 启动团结，自检并构建Windows x64
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Prototype.ps1 -Stage Build

# 运行实际Player，自动往返与截图，需要可用图形桌面
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Prototype.ps1 -Stage Smoke

# 检查新选人截图与嵌入的原版静态资源，非原游戏执行验证
python tools/Test-SelectionPixels.py --self-test
python tools/Test-SelectionPixels.py --all-selections
python tools/Test-DetailsPixels.py --self-test
python tools/Test-DetailsPixels.py

# 可选：独立只读解码原件技能；只写本工程Builds，不执行原版、不读实际存档
python tools/Extract-OriginalSkills.py --self-test
python tools/Extract-OriginalSkills.py
python tools/Trace-OriginalTextStyle.py --self-test
python tools/Trace-OriginalTextStyle.py

# 原人物确认提示/框/是非图/条件布局；只读原件，不代表完整确认取名完成
python tools/Trace-OriginalConfirmation.py --self-test
python tools/Trace-OriginalConfirmation.py
python tools/Test-ConfirmationPixels.py --self-test
python tools/Test-ConfirmationPixels.py

# 下一取名入口的静态证据；只读五个固定原件，不执行原版/读存档，不改Player
python tools/Trace-OriginalRename.py --self-test
python tools/Trace-OriginalRename.py

# 开场资源静态解码：仅读固定OPEN/OPGRAPH，只写Builds；不是动画播放器
python tools/Extract-OriginalOpening.py --self-test
python tools/Extract-OriginalOpening.py

# KOEI位置/驱动比例/52a2模型：先独立审计3个固定原件，再测试C#/清单一致性
# PS测试本身不认证原件；需上述来源审计。不是开场Player/原机运行验收。
python tools/Trace-OriginalOpeningLogo.py --self-test
python tools/Trace-OriginalOpeningLogo.py
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Opening.ps1

# 同回调追加署名/理想计数淡出/清屏；显式预览接入见下，先运行来源审计
python tools/Trace-OriginalOpeningDisplay.py --self-test
python tools/Trace-OriginalOpeningDisplay.py
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-OpeningPresentation.ps1

# 启动器明确请求BIOS12h；后续继承模式/CRTC状态仍未知
python tools/Trace-OriginalOpeningStartup.py --self-test
python tools/Trace-OriginalOpeningStartup.py

# 下一制作署名卡：DSf6文件表/NORMAL条件，淡入/淡出不同于上一标志
python tools/Trace-OriginalOpeningCredit.py --self-test
python tools/Trace-OriginalOpeningCredit.py
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-OpeningCredit.ps1

# 系列署名卡：独立三平面尾部资源/52a2/快速淡出/清屏后等待，不是游戏标题
python tools/Trace-OriginalOpeningSeries.py --self-test
python tools/Trace-OriginalOpeningSeries.py
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-OpeningSeries.ps1

# 三段条件原图资源+显式无声Player；不是完整开场/原机秒数/音频
python tools/Export-OpeningPreview.py
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-OpeningPreview.ps1 -Player
python tools/Test-OpeningPreviewPixels.py --self-test
# 将目录替换为上一个Player检查实际输出的新目录
python tools/Test-OpeningPreviewPixels.py --directory Builds/OpeningPreviewValidation/20261129-160714-035
# 静态核对OPEN内嵌音乐/请求绑定；不是D2曲目1，不运行驱动/不播放声音
python tools/OpeningMusicStructure.py
python tools/Trace-OpeningEmbeddedMusic.py
python tools/Trace-OpeningAudioRequest.py
# 真实驱动计数规则的条件模型；不发声、不认证原机绝对播放时长
python tools/OpeningMusicTiming.py
python tools/Trace-OpeningMusicTiming.py
# F4安装瞬间的寄存器/局部状态；不调用硬件，不合成/播放音频
python tools/OpeningMusicPatch.py
python tools/Trace-OpeningMusicPatch.py
# WAV离线渲染前置：音高/键开关局部模型，不生成声音或WAV
python tools/OpeningMusicPitch.py
python tools/Trace-OpeningMusicPitch.py
# 软件调制控制值单步，不是OPL发声波形/完整调度/PCM或WAV
python tools/OpeningMusicWave.py
python tools/Trace-OpeningMusicWave.py

# 仅测试逐步状态检查器：不启动Player、不发送键鼠
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Interaction.ps1 -TraceSelfTest

# 可选逐字核对交接的23条字码文本；仅读取派生JSON，不运行逆向脚本
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Model.ps1 -ResearchGlyphMap 'E:\mickeylan\ai\rea\.cache\dhh2\ch-glyph-map.json'

# 可选只读核对101张研究派生地图；不运行研究脚本，不读原版实际存档
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-OriginalCity.ps1 -ResearchDirectory 'E:\mickeylan\ai\rea\.cache\dhh2'

# 真实OS键鼠，临时使用游戏前台窗口，请勿同时操作桌面；当前焦点阻塞尚未解除
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Interaction.ps1 -Width 1000 -Height 625
```

- 冒烟截图：`Builds/Validation/{title,characters,selection0..5,character0..5,character-confirm0..5,manual-name,manual-name-review,manual-name-saved,harbor,confirmation,sea,returned}.png`（27张，模型驱动）。
- 日志：`Logs/tuanjie-prepare.log`、`Logs/tuanjie-build.log`、`Logs/player-smoke.log`。
- 每次输入复验单独保存在`Builds/Interaction-宽x高/UTC时间/`，不覆盖之前现场；仅该脚本启动的Player以`-sea2InputTrace`显式开启状态/输入诊断，普通启动不记录。
- `-Editor '自定义路径/Tuanjie.exe'` 可指定同版本编辑器，脚本拒绝其他版本；旧参数名`-Unity`仅保留为别名。
- `Builds`、`Logs`、`Library`等生成目录被Git忽略；仓库尚无提交，源码与资源.meta已保留。

## 可复用2D内核

按用户新增目标，已提取 `Assets/Sea2Engine/Runtime` 为独立 `Sea2.Engine` 程序集：矩形网格、四方向移动、地形/动态占位查询、按步时钟及镜头边界数学。程序集实际引用仅mscorlib、System，可脱离团结编译；航海原型已复用，补给/入港/天数语义留在游戏层。

这是游戏内核第一层，不是完整替代Unity/团结的渲染引擎；不引入新框架。API、依赖边界和非航海示例见 [docs/ENGINE_CORE.md](docs/ENGINE_CORE.md)。

## 证据与未实现范围

[docs/PROTOTYPE_SCOPE.md](docs/PROTOTYPE_SCOPE.md)记录原版报告的静态事实、阶段进展和未知项。菜单依据`sf-startup-findings.md`；六人资料依据`ch-characters-findings.md`与对应结构化输出，康迪字形经用户确认。人物姓名、简介、七项属性标签与数值、姓名分隔符的来源与核对方式见 [docs/ORIGINAL_CHARACTERS.md](docs/ORIGINAL_CHARACTERS.md)：繁体转写采用交接字码映射，源分隔符`・`与简体显示`·`分开保存；**撤回七个标签与属性字节“已代码级几何闭合”的交接声明**：此前 ESC 字母映射及无条件换行假设不能支撑标签布局，配对仍待核实；保留七字节模板数值、数值打印公式与原文字码。六张肖像的 `KAO.LZW` 记录0..5、`GRAPH2.DAT` record1地图和源表NORMAL条件静态色板已接入Player；选人轮廓、菜单框/行几何和资料窗口/肖像已恢复静态切片；动态色板、完整显示/CRT比例、菜单外围背景、原版简体点阵字形及完整确认取名仍未闭合，见 [docs/ORIGINAL_UI_EXTRACTION.md](docs/ORIGINAL_UI_EXTRACTION.md)。当前港海地图、码头命名、单一补给、日长度、碰撞几何与靠岸距离仍为**技术原型，不是原版规则还原**。本轮逆向已完成交接，但开场、音乐和完整初始化仍有未闭合项，不编造、不声称已复刻。

新增`OriginalCity.cs`已封装原版地形采样、十二入口精确匹配、槽3海上入港落点、普通八条占位初始化与已接受单步后的视口补偿。**尚未接入运行地图**；它不包含完整行走/绕行、动态占位门控、设施准入，也不凭未知调色板换上假颜色。构造器和边界拒绝是工程安全契约，不冒充原引擎的异常输入行为。

暂不实现：交易/经济、跨船供给、探索、风流、其他舰队、炮战、船间肉搏、船长对决、存档。后续战斗必须区分船体、船员与船长的损失对象；未知公式不得冒充已还原。
