# 约翰路线：从选择到首次出航

## 当前真实功能与边界

用户选择约翰纵向路线。主会话实现游戏；既有逆向会话按缺口回传原件静态证据。固定原件只读，不执行原EXE/BIOS/驱动、不读存档、不读被拒绝的外部cache。不提交推送、不升级引擎。

正常菜单→约翰详情→现代命名review/confirm→`OriginalJohnCityPlayer.Begin`现已接通。不可变`NewGameRequest`保留slot/姓名，仍为`Uninitialized`，因为完整运行属性/剧情初始化未完成。其他槽位不能借用约翰地图；工程`VoyageModel`不是原港口。

- 约翰slot0/fleet0/port0，普通地图0、tile family0。源viewport(42,54)，人物(54,68)，ZA设施3入口(54,67)。不是把选人LocationIndex当实际位置。
- 640×480四平面源合成：24²图块视口，屏幕(96,48)，16²图块，原背景和色表2，四块带共用mask的人物精灵。色表DAC换算不是nibble*17。
- 方向键通过现代输入适配器执行单步；源双格地形判定；按实际入口坐标检测facility slot。时间步长0.14s、固定人物C80朝向仍为适配器，不声称原动画/CPU时序。
- 滚屏已按6958..69D2恢复：成功步后局部坐标严格<4/>18，朝对应方向时视口仅加减1，到0/72不再滚动。侧向绕行未完成。
- 原CHAR记录6的8路人基线已绘制，源偏移减1400h、四块A0h、4plane data128B+common mask32B、后四人先画。正常流程现以同一菜单/初始化RNG接6269 active动态更新（见末节18）；首入港条件覆盖依赖rank/32B记录、完整动画/side-slide尚未完成，不冒充完整人口引擎。
- 6172接触→原NPC对话框→Enter/Esc/0关闭→恢复实际保存像素已接Player。目前接触1固定MESSAGE282、接触6固定港0 MESSAGE26B；其他分支依赖未接状态/参数，明确记录pending，不默认补造。原接触计数入城10、讲话后0，不按对象分别计数。对话期间不移动，空格不关闭。
- `JohnCityDialogue`按64FB/7358/7779源规则画框：DATA1零基record14原图元，主框(128,200)288x128，保存含阴影(128,200)296x132，内部7，文字(144,216)原C0/B7、16全字/行、24行距；DS三组阴影位型。关闭复制保存矩形而非重刷地图。当前瞬时恢复，原条件分片恢复/延时和等待指示闪烁尚未实现。
- 14条无参数原MESSAGE及134原字形，`JohnCityMessages`保留原码/1.PAT位图，不转Big5/Unicode、不猜字。16px宽/14行高，首字9677/1.PAT9B88黄金字模独立锁定。尚不声称完整ASCII/ESC/参数宏引擎。

## 资源与复现命令

- `tools/Export-OriginalPorts.py`：101×96²地图、7族、CHIP_NO/12入口。`OriginalPortBank`身份锁定不可变读取。
- `tools/Render-JohnStartingCity.py`：静态源合成及walking bank。
- `tools/Export-JohnCityNpcs.py`：固定CHAR rec6、MESSAGE、1.PAT；NPC SHA `d90a27857e3d7f4fbd20b609613b8d0f95e027252a84d26ebbabf907525f0783`；消息bank SHA `047d111f19adbb9c9c6332afddfff35c7588d9bb4937eb5304eb19722b147b30`。
- `Assets/StreamingAssets/OriginalCity`为可携带资源，不依赖原件目录。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-JohnCityWalking.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-JohnCityPeople.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-JohnCityMessages.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-JohnCityDialogue.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Prototype.ps1 -Stage Build
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-JohnCityPlayer.ps1
```

最新直接验证信号：
- Walking exit0：347201检查，9183成功/817拒绝，373次滚屏；初始307200indices精确。
- People exit0：47112检查，96²×5时段接触、8源偏移、1024精灵像素独立mask oracle、FF对象不绘。
- Messages exit0：14原码记录、209字/46816独立原字形像素、换行/折行、不可变与损坏拒绝。首次临时检查误期望12字，源26B实际13字；修正计数后通过，未改生产解码。
- Dialogue exit0：1751712独立边框/阴影/框外/恢复像素；Enter/Esc/0接受、空格/NUL拒绝；首字原位图golden精确。初次Add-Type因旧编译器不支持`??throw` exit1，改等价显式null检查后通过。
- Build exit0：163engine/517model/487771city，含对话实际接线团结编译通过。
- `Test-JohnCityPlayer.ps1`最新exit0：正常命名进城→移动→沿源地形22步接触NPC1开MESSAGE282，人物不移动；37689变化像素全部在296x132内；Esc后307200GPU RGB完整恢复。现已扩为8张新截图/日志新鲜度与5个PASS标记必需，不接纳旧文件。方法驱动，不冒充原生OS输入/原版硬件实测。截图`Builds/JohnCityDialogueValidation/john-npc-dialogue-player.png`。
- `Builds/JohnCityPeopleValidation/player.log`：真实现代Player正常命名确认进带路人城市、移动54,68→54,67/识别facility3，初始/移动各307200 GPU RGB精确、exit0。比较器复用合成器，因此另有独立sprite-mask测试，不把GPU一致当原件运行证明。
- 无路人静态baseline逐像素回归保留；Player期望随新增路人层更新，并增加路人必须实际改变像素的断言。
- 修复主角蒙版底图错误：使用已绘VRAM，不拿原地形覆盖先画路人。C# Player1024独立像素断言，574透明像素必须保留前一层；PS5尝试短/全限定泛型数组delegate均exit1类型解析失败，按两次上限停止该机制，将相同独立断言移至C#验证器执行，原PS回归保留、不降低期望。

## 未完成，不能称为完整可玩城市

运行人物信息、完整原始初始化、后续设施推进事件、常规设施内部菜单/买卖/造修船、其他路人对话状态与参数/条件布置、原等待指示/条件渐进恢复、完整移动侧探/动画、首次离港及后续任务/结局均未完成。当前不是完整约翰生涯；首次直访交易所拦截剧情已正常接通，见下。

原NPC开框实际在64FB，56EE仅打印，已按回传更正实现。

## 交易所组件已实现，正常开局门控未跳过

`tools/Export-JohnTradeScreen.py`已源身份校验提取GRAPH6的136x112像素、MENU6原38B及8原字形，bank SHA `05e7d0919413a8b7d474dc57280f8d9c0b4ef7d6519fed7f70df88d51035520f`。`JohnTradeScreen.cs`实现8DFD底纹单色mode1、GRAPH6位置104,56、MENU6原框480,144/96x120、原4空格排字、独立菜单104x124保存恢复、Esc/0取消、四业务分派ID返回；实际交易业务仍不实现。

`Test-JohnTradeScreen.ps1` exit0/2457600独立源图/底纹/框外/恢复像素；`Test-JohnTradePlayer.ps1` exit0/307200actualGPU RGB精确/新截图`Builds/JohnTradeScreenValidation/conditional-trade-screen.png`。**这是显式eligibleShipCount=1的组件诊断，不是John初始状态**：欢迎语/光标/灰项mode0407尚未接。eligible0当前明确拒绝并恢复，不冒充可用。normal frontend没有自动跳过剧情进入该诊断。Build exit0；没有以侧车对版式的主观意见覆盖源坐标/4空格/底纹。

门控包`john-trade-initial-gates-04`已回，确认：模板CA4=FF、time24、CD6bit0=0、DE6/D5C=0、q首word0、关系q+6=100、十条船flags全部0。但不能把模板当自由输入时真实运行态；公共5481先命中SNR0@306并调用解释器，John55C2匹配SNR1@77B条件体；在前置事件未改bit0时，A7/A8/A9/AA等待后F8令返回0、F2结束，禁止进入交易所普通handler。正常开局不能默认放行，亦不能把模板shipCount0称原版开局实际无船。

## 已实现正常城市首次直访交易所剧情（event05/06已消费）

`Export-JohnFirstTradeEvent.py`独立校验MAIN初始DS与DATA1rec15全部32117B一致、公共和John脚本原字节；SNR1.MES按**BE32**而非MESSAGE的BE16目录读A7..AC。bank SHA `95a9953b0a5ee1ab9ba0997b03429b3f3ece711232873f8ff33ecbad39a32dbb`。`JohnFirstTradeEvent.cs`只覆盖明确初态路径，不是完整SNRVM/运行初始化。

- 公共SNR0 file306→432/F2的33条源指令实际执行，返回1、没有文本/等待/RNG/F8；只清公共flag16并写V9..V15/V29，John CD6bit0不写。独立最终11word字面值/65536状态写入边界检查通过。首次测试exit1为92比较源与间接目标方向写反，实际29步；改生产比较方向后33步和最终状态通过，未降低期望。
- `BeginJohn/CompleteWait`按源C000/C8/C7执行A7,A8,A9,AA四等待；AD条件跳到F2，F8返回0维持，AB/AC不输出、普通252F9不调用。C7完成是现代输入适配器原Enter/Esc/0，Esc只推进等待，不取消整段。
- `JohnFirstStoryWindow.cs`使用**SNR专用slot0窗口**而非NPC框：主框(240,48)240x128、无阴影/无保存；原rec14图元；文字(256,56)、208x112、0/7、24行距、13全字绘后cursor>56换行；重复C000仅清文字，F2仅清文字后由外层重绘城市。没有添加独立头像/姓名标题；左侧GRAPH6本来就是设施原图。
- `$s`取实际选择请求的surname；默认法雷爾用源字段12C3六原码字节，编辑的其他姓氏按已授权现代命名例外保留文本元素并用现代OS字形叠绘，不硬编码替回默认；不冒充自定义名为原字库。
- `Export-JohnStoryGlyphs.py`锁定24B窗口模板、A7展开26B黄金原码和52原字形，fontbank SHA `20f2559b91b29bbb3af28f9a13a6d9a76fb3d4438b5fe9eee613dc0389d52302`。`Test-JohnFirstStoryWindow.ps1` exit0/1144448源字形/框外无阴影/文本清除像素、四等待位置(352,80/104)、现代改名占位。
- **正常Player已接通**：成功走到slot0(41,59)后，按1B79D先Y+1到(41,60)、绘设施基底/GRAPH6→公共33步→John四文本/四C7→返回0→源城市重绘。`JohnFirstTradeValidation`沿可走源地图步行而非瞬移，要求A7/A8/A9/AA四张实际帧、空格不推进、Esc只推进、四次后无普通菜单、回城位置41,60，307200GPU RGB与门外帧精确相同。
- 最新`Test-Prototype.ps1 -Stage Build`exit0；`Test-JohnFirstTradeEvent.ps1`exit0；`Test-JohnFirstStoryWindow.ps1`exit0；`Test-JohnCityPlayer.ps1`exit0/8fresh截图/5requiredPASS。截图`Builds/JohnCityDialogueValidation/john-first-trade-a7.png`至`aa.png`及`return.png`。方法驱动，不是原OS键盘/原DOS硬件认证。原等待闪烁/条件渐进恢复尚未实现。

## slot7首段已接入正常Player（event07已消费）

- 真实入口slot7(69,49)，无交易所时段门限，源Y+1返回(69,50)。`JohnSlot7Event`限定执行file160..295，消息16..36共33个C7；前置ACflag0已限定既定初态。窗口槽/头像均沿源指令；F9在第28次等待后授船，FB45和CD6bit0只在第33次后发生，F8/F2return0，正常设施handler不调用。
- `Export-JohnSlot7Event.py`源身份/模板/33条顺序核对exit0，bank SHA `38728c8a5a7a3db8b5293a48d409ee683667a164e5c759391a5f6cee09c5ff45`。`Test-JohnSlot7Event.ps1`exit0/33等待时点/精确船9B+30B+22B/伴随69/65536业务写范围；新船flags严格20，不改为交易合格10。首次测试exit1发现rec15 John+2D=FF与已证正常城市00不同，生产显式设置此限定前提；不是声称全部初始化完成。另PS数组表达式解析错误修正括号，未降低断言。
- `Export-JohnSlot7Ui.py`固定GRAPH13、KAO0/18/31、241原字模/两个模板，bank SHA `f2f9daee7c6865a4eceb78080db4a77482d7b2fb30c20c011043ba492da16bd9`。`JohnSlot7Window`实现slot1/2原312x144框/64x80头像/208x112文字，先清旧活动文本、既存槽不重复保存，首次槽2再槽1压栈，结束反序恢复；无NPC阴影。$n/$s使用实际请求，默认原码、自定义OS字形例外。全部33原页打印/宏/字库/边界与307200保存恢复检查exit0。
- `OriginalJohnCityPlayer`正常入口已接，事件对象保留本会话状态，重入不能重放初访或重置船/同伴/flag。后态slot7和交易所分支明确pending，不默认放行；当前不是完整共享SNR运行态，公共框架管理写/全部人物初始化仍待扩充。
- **实际Player**：正常菜单命名→NPC→交易所→源可行路线42步进slot7→33张真实页→授船入队→返回69,50。`Test-Prototype.ps1 -Stage Build`exit0；强化`Test-JohnCityPlayer.ps1`exit0/**42fresh截图/6requiredPASS**；逐帧状态时点/空格拒绝/Enter与Esc推进/回城307200GPU RGB/重入65536状态保留断言。截图`Builds/JohnCityDialogueValidation/john-slot7-16.png`..`36.png`及`return.png`。
- 首次实际Playerexit1 `Slot7 city RGB restore 30848`：测试误以为返回画面等于进门前，实际进门一步按原<4滚屏，源Y+1不回滚viewport。保留生产规则，用独立walking实例复制进门前位置/视口、实际Move/MoveBelowFacility，再源合成全屏比较；修正期望并增加视口一致断言后exit0，不改产品迎合错误截图期望。GPU比较复用已独立测试的合成器，不冒充原DOS运行。
- 侧车检查33页中的33截图：两个头像框、下框文字可读且无裁切；上框正文为空符合C0先清旧活动正文。外侧信息栏数值仍未实现，不能称完整游戏。

## event08重访已实现并真实Player验证

07后flag01/bit5=0，再入slot7实际仅九条源指令：AD00成功、AC05成功、C001/CC0006/C80000/C7、FE0262/F8/F2；不走消息01..15/flag1，无菜单/授船/入队/业务状态写，不把船20改10。

`Export-JohnSlot7Revisit.py`固定原件核对九指令/唯一51B正文/KAO6目录613/780/35A0，输出22原字模+头像+原文，bank SHA `105d99f9dca6c77f0f89e4e40fd21e82c584ea057ac8ff1a5c5c9fe16febdc86`，exit0。窗口槽1保存恢复、portrait6，$n沿Player实际GivenName，默认原码和自定义三文本元素检查/307200背景恢复exit0。

正常Player现重访显示唯一消息0000、一次C7后回69,50，Esc推进/Space拒绝/第二次advance拒绝；slot7持久业务状态65536B与07完成后相同，flag01/船20保留（不是声称原框架64KB管理字段完全不变）。`Test-Prototype.ps1 -Stage Build`exit0，强化`Test-JohnCityPlayer.ps1`exit0/**44fresh截图/7requiredPASS**；重访回城307200GPU源合成一致。新图`john-slot7-revisit-00.png`、`john-slot7-revisit-return.png`。方法驱动，不是原生OS输入认证。

## event09已消费接代码；真实Player验收阻塞，不能称完成

`Export-JohnSlot1Event09.py`静态提取GRAPH7/KAO97,98/23原消息40..56和字模/235B正文，bank SHA `614eafc97a2f1f5350a3b9ee0bf022156e38dfb6720aca81d036047e29e7fb55`。`JohnSlot1Event09`从保留07业务state推进，不重新造模板；D5C=1，4D等待后钱+1000封顶600000000，52后C4恢复全部窗再开53，最后byte2BED/2C00=100、CD6=21、wordCDE=2C00，F8/F2return0。船20/同伴69不改。`OriginalJohnCityPlayer`正常slot1入口54,34已接；现城市固定time24符合原<12或>=24门限（未实现动态时钟），返回54,35；后态1/7分支明确pending而不猜放行。$n/$s保留当前命名。

独立`Test-JohnSlot1Event09.ps1`exit0：23原序列/钱时点/上限/C4时点/最终V0及65536写范围。代理超时后主审查补了其遗漏的wordCDE持久写；测试同步新增该源断言与允许范围，并未抹掉失败。全部23源页实际字模/头像打印及中途C4一次/307200背景完整恢复的Add-Type检查exit0。正式`Test-Prototype.ps1 -Stage Build`多次exit0（163engine/517model/487771city）。

**尚未通过event09实际Player**：`Test-JohnCityPlayer.ps1`两次exit1，都在先前正常命名初始GPU比较失败 `JOHN_HANDOFF_FAILED GPU mismatch count=959`，尚未走到event09。第二次只新增失败截图保存、不改断言；`Builds/JohnCityDialogueValidation/failed-initial-gpu.png`侧车发现右下新增现代`Not for release`水印，疑似959差异来源，未以像素坐标独立证实。按两次上限停止同一机制，不屏蔽区域/换oracle来凑PASS；旧44图不能算本次event09证据。图像路由仅侧车观察，主未声称亲见。

已取得补包`event09-money-refresh-ui-only`（实际Session.ask_result completed）：钱刷新E6→8894→869F两遍，源ASCII格式`%5d\n%5u`；上行(40,360)余数money%10000，下行(40,400)商money/10000，宽5空格、不补零，0/7不透明8x16字形覆写；无额外清除矩形。**数字来自F000:FA6E BIOS ROM、每行重复两遍；已授权固定原件没有该ROM字模证据，不能用PAT或系统数字冒充。当前加钱状态立即改变，但精确钱UI刷新未实现，生产日志明确pending。** slot1音频请求13也未实现，未伪造替代音效。

钱UI最终补包已消费为`JohnMoneyDisplay.cs`：严格上余下商/宽5空格，两条40x16不透明带，不清中间24行，8B ROM行逐行复制两遍；必须提供字模，不自动替代。`Test-JohnMoneyDisplay.ps1`exit0/四格式边界/307200独立像素/缺字模拒绝且不部分绘制，synthetic fixture仅验证布局非原ROM证据。首次测试Add-Type动态程序集Location为空exit1，改源码同单元编译后exit0。正式Build exit0。尚未接实际钱像素（真实ROM缺口不变）。水印排查：Assets C#未找到该字符串或水印代码，PrototypeBuild.cs使用BuildOptions.None而非Development；官方开发者社区检索有授权水印相关说明，但未擅改许可/时间/二进制或屏蔽水印，尚需用户检查团结授权状态。

## 独立event09 Player纹理层已跑通，不替代全屏失败

`JohnEvent09TextureValidation.cs`和`tools/Test-JohnEvent09TexturePlayer.ps1`新增独立模式，正常菜单命名后沿源地图75步经过07→09，不注入完成状态。23剧情页/共26帧，每帧CPU纹理和GPU RenderTexture回读的307200RGB全等；每页与结束检查全部65536业务字节；钱4D后即时V0=1000亦已补按源写入，最终V0=2C00。消息53的C4负对照故意不关窗产生43242不同像素，且必须与实际纹理不符，验证对中途C4敏感。初次Buildexit1因当前未装JsonUtility模块，改普通文本结果、不引入包后Buildexit0。模型测试exit0，纹理Player两次exit0，结果`Builds/JohnEvent09TextureValidation/result.txt`，23页纹理图及initial/return屏幕图保留。

**两个结论分开**：纹理层PASS，严格最终屏幕层FAIL（initial959/return959差异，无排除区域），既有`Test-JohnCityPlayer`未修改为放行；不能称event09完整视觉验收完成。GPU纹理oracle复用源合成器，不是原DOS实测。原钱ROM字模/音频13仍pending。下一`john-after-flag5-slot7-10`已实际Session accepted/running且ask_result仍running，限定flag21后重入slot7真实路径到return；session-only监督`cron-1a2378fc4e4-5`回包继续实际实施。旧09监督已删。用户要求持续实施，不因局部字体/水印问题停掉可继续的剧情链。

## event10已正常接通并连续Player纹理验证

`Export-JohnEvent10.py`固定原件读取并校验007D完整五字节条件（F7仅目标低字节）、17原消息01..11/KAO19/tail，bank SHA `53b6da589d32b60a6aa5c86df7cc80332e3eac33cc92f0ea9e1d0ada2feb710e`。`JohnEvent10`持有上次业务state副本，入口D5C两字节清0、V1取本次时间，17wait后V0=2E57/byte2E57=34/CD6=23，返回0；钱1000、船20不动。时间>66明确拒绝尚未核129分支；正常城市当前clock适配仍24，未冒充完整时钟。窗口源1/2和portrait19，名字用实际选择请求。

`Test-JohnEvent10.ps1`exit0/时间0,24,66及67拒绝/17页槽头像时点/65536写范围。17源页字模与两窗307200恢复独立检查exit0。正式Buildexit0。`Test-JohnEvent09TexturePlayer.ps1`现强制event10 PASS及17fresh帧：正常命名07→09→10连续106源步，44帧全307200CPU+GPU纹理精确，每页65536state；10新增17页/18帧，最后回69,50。新图`Builds/JohnEvent09TextureValidation/event10-01-texture.png`..`11-texture.png`及`return-texture.png`。屏幕仍严格FAIL959，不屏蔽、不宣称全屏通过；钱ROM字模/音频缺口不变。尚未实现10之后slot7/slot1的正常后态，明确pending不重播。

## event11已接代码，真实步行卡在未实现的NPC动态更新

`Export-JohnEvent11.py`原件静态核GRAPH8/slot7三提示13..15/slot2正文80..83/FA船名84，bank SHA `67cb267fc22e55dcb6d17dea0d327f1ea1d2439838c96f1572d55a5b67f1f5bb`。`JohnEvent11.cs`从flag23真实后态推进：slot7三提示不写业务，slot2四次C7后FA将船20→10、detailowner80→0、John duty1、port6AA3=FF、原船名84含NUL拷前13B、fleet2E9E=6、候选538/53A=0/69、flag2B。不增加第5条屏幕消息/等待，不声称已可离港。

`JohnSlot7Window`新增混合槽0支持：槽2保存、槽0无保存且无头像，结束先清槽0正文、再恢复槽2；槽0边框保留供外层重绘。独立原四页字模和44928槽2恢复像素/23296槽0正文清除像素检查exit0；PS首次字典UInt16和Int32 key不等导致null，改测试键类型后相同期望通过。`Test-JohnEvent11.ps1`exit0/三提示65536无写/四C7时点/22B船名/FA全部业务范围/12,24,59允许11,60拒绝。正式Buildexit0。

**实际连续Player目前exit1 `No source walk route`**：已过event10和slot7三提示，源静态baseline NPC i2=(79,64)挡住slot2入口及门前79,65；当前NPC尚不随机行走。不得把隐藏NPC/移位/瞬移或放宽碰撞当修复。12调查已收到并消费：低counter仍有二次碰撞/侧滑，普通求解尾6269更新NPC；对话提前return不更新，不可借冷却穿人。UI/FA组件PASS不是正常slot2入门证明。严格屏幕FAIL959/ROM钱字模/audio13缺口保持。

### NPC动态规则已落模型，正常随机状态仍在核对

新增`JohnNpcWalkingRule`及`JohnSourceRandom`，`JohnCityPeople.AdvanceActive`不再只具备基线常量：白天按源顺序对可见后四人各耗rand2，再逐个更新前四人，碰撞排除self并检查主角±1，合法候选通过调用方提供的6116地形谓词后才写位置。没有默认随机种子，也没有把合成测试流接入正常Player。夜间拒绝冒充尚未接好的8B3B重布置。

主直接只读固定MAIN切片并objdump，补核6372→63B1：rand3非0不是整个人物skip，仍检测原坐标并提交候选朝向或失败rand3转向；先前候选组件提前return的错误已修正，加严两条无位移朝向/碰撞耗数断言。4DC4为LCG高15位取余，bound0不耗状态。源LCG为`state=state*41C64E6D+3039 (mod2^32)`。静态切片在`Builds/NpcStatic`，从未执行原二进制。

`Test-JohnNpcWalkingRule.ps1`exit0/四方向/12碰撞转向/条件rand4/不位移仍转向；`Test-JohnSourceRandom.ps1`exit0/500状态与有界余数+500零界不耗；`Test-JohnNpcScheduler.ps1`exit0/后四先耗数、真实源地图允许i2候选79,65、主角79,66确实阻止此步并额外耗rand3。以上使用显式合成流，**不是原开局轨迹或正常入门证明**。原`Test-JohnCityPeople.ps1`47112断言原样保留通过，仅增加候选规则编译依赖；正式Build exit0/163engine+517model+87IDs+487771city。

13现已实际取回并继续验证：ask_result报告`target turn completed without an answer`，主改用Session.read取回361完整结论（50+5+2静态控制exit0），没有把路由失败当无证据。将其完整四NPC独立oracle加入`Test-JohnNpcScheduler.ps1`：显式假设state1A、玩家79,67、view67,54，只有i2到79,65，末LCG state E9A67872，exit0。这不是正常seed，也没有用1A解锁正常入口。

### 14/15已消费：启动初态0与真正新游戏随机消费者

14源21断言闭合：CRT 33F7..3401明确清DS[BAF2,C2F0)，BD88..BD8B因此在post-CRT为0；不是镜像越界补零。启动seed不再未知，未知缩小为后续共享消费者覆盖/本次输入轮询。此前定时检查未实际调用Session就报10061属于误报，不作为阻塞证据；旧14watch已删。

新增`JohnRandomTimeline`单一共享owner，`AtPostCrt`确初始化0，无回城/进设施reset，遇未覆盖消费者明确标失同步并拒绝伪造推进。`JohnNewGameRandomization`按1695C/16854实现：先rand101写John12D9；98条7B发现物D=7F8C+7*i的+6全部置80，重抽清50唯一80位；再重抽仍有80且+4<90者10条，写+4=90+j与目标T[80+j]+12h（T=8248+20*k），重抽拒绝照耗，不固定61次。主已独立只读MAIN静态反汇编核整个循环与5CCE/5CDE表基址。

`Test-JohnNewGameRandomization.ps1`exit0，直接固定MAIN SHA验证后读源98原记录，独立HashSet/List+64位取模oracle，四显式入口0/1/26/FFFFFFFF共262144个DS字节完全比较：耗流分别91/85/92/86，state0条件末state7F4C0C87，与15独立结论一致。跨后续消费者owner不重建；失同步拒绝；CRT0首次draw3039。以上是显式入口的初始化消费者验证，不是完整16949/正常城市入口同步证明。源正常记录是此循环前提，任意伪造DS可能像原循环一样无足够合格项而不结束，不把它当通用数据API。

15补证13D80菜单每轮rand100后读输入，无输入回环照耗。因此本来不存在与输入时机无关的唯一开局state。已落实`PollMenuInput`单轮先耗后读/丢弃随机结果，7次空输入与Enter次序测试exit0；不把现代每帧硬套成原CPU轮询频率，也未凭假设seed接正常Player。正式Build在加入CRTowner/初始化循环后exit0/163+517+87ID+487771。

16现已完整取回（22源静态断言exit0），确定正常主菜单/John选择/确认均经142CD→13DF0→13D80，随机值纯丢弃；外层每poll耗一次，鼠标hold内层及键盘排队列不耗，原循环无固定timer/vsync门限。允许现代以本次逻辑poll消费，不需要恢复历史DOS等待次数。

**已接正常前端，而非仅独立组件：**`SeaPrototype`进程级static共享covered-input owner从已证CRT0起，主菜单/选人/确认空输入也消费；渲染OnGUI及现代命名不额外消费，不按mousehold帧数补draw。`JohnInputRandomValidation`实际Player方法驱动导航24帧，逐帧核drawcount与独立LCG状态，确认取消回选人不重置、现代命名无draw；`Test-JohnInputRandomPlayer.ps1`两轮均exit0，正式Build exit0/163+517+87IDs+487771。此结果是已覆盖输入owner内源一致，不是原CPU频率/native输入或全CRT helper无RNG证明。**没有把这一覆盖不全的模式状态传给正常NPC并冒称源城市入口同步。**

`JohnSlot7Event`新增接收并复制initializedState的入口，避免后续再从模板抹去初始化；`Test-JohnInitializedCareer.ps1`exit0，把显式输入初始化结果真正串07→09→10→11FA，四阶段各核发现物686B、10目标和John随机字段持续保留，调用方改输入不影响事件，shared RNG91draw保持。它仍是模型链，不冒称真实步行已进slot2。

### 17已消费：成功CRT/资源同步闭包无额外LCG

17两包直接内联已收到，35静态断言PASS：正常合法CRT环境/成功分配、成功open/read/seek/close、160F1及1752C→17258传递直接闭包没有LCG调用/seed写。已具体核init表不可达、资源descriptor与解码/音频buffer owner不覆盖BD88；363E/36C8间接指针解为INT桥，不能继续称未知业务回调。外部DOS/显示/EMS/鼠标/音频INT按接口合同保留，不扩展执行驱动/BIOS。环境检查确有读时钟但未seed，不用现代时间播种。此前cron未实际Session调用而报告10061无证据，不能当17阻塞理由。

正常输入owner本轮修正mouse release：新增`JohnMenuInputPoll`明确OuterPoll/HeldInner状态，进入hold的click耗一次，四次held及release均不额外耗，下一外层poll才再耗。已接SeaPrototype，Build exit0及实际`Test-JohnInputRandomPlayer.ps1`24帧exit0。`Test-JohnMenuInputPoll.ps1`exit0末state A70427DF；首次exit1源于PS十六进制常量有符号比较，改uint64同值断言后通过，不削弱期望。

`JohnCityWalking.TerrainAllows`抽出共用6116两脚底格谓词供NPC接入，不改变Move语义，原`Test-JohnCityWalking.ps1`347201断言/373滚屏exit0。`Test-JohnCrtRandomBoundary.ps1`独立固定MAIN SHA/MZ入口/原REP STOSB字节/2046字节清零含BD88及镜像末BAF1核对exit0；首验证器把XOR33C0错录SUB2BC0，读源纠正后通过，没有改原件。

补加原记录独立golden至`Test-JohnNewGameRandomization.ps1`：入口0的D/T两SHA及十目标顺序完全一致，四入口全DS回归exit0。`Test-JohnInitializedCareer.ps1`新增实际共享owner连续三poll→完整初始化，独立18工作中已产出的纯表达式golden验证：3poll入stateA70427DF、John99、初始化92draw/总95、末D1D2EA23、D/T两SHA完全一致，exit0；这会抓住初始化偷偷重seed0或漏poll，不是原DOS运行证据。最终当前Build再次exit0/163+517+87IDs+487771。

旧失败后台`slot7-ui-resources`是历史worktree启动故障，未产生本轮变更，已关闭身份不再重试；当前UI资源使用之前已验证的主实现。

### 18已消费并实际接线：正常Player走通slot2与11FA

18已完成：56静态断言及11交接控制exit0；菜单绘图/头像/信息/确认/异步鼠标及拖动无额外LCG或seed覆盖，完整正常菜单生命周期只有已知13D93 rand100。现代命名继续隔离为授权例外；外部INT按接口合同不追驱动，不冒充原CPU/native输入或原版执行证据。已删除过期18监督`cron-1a237d55f72-1`，不再待18。

主同轮实际实现：SeaPrototype进程static CareerRandom直接交OriginalJohnCityPlayer，不重建/不选seed；加载时从原模板运行1695C/16854真实初始化消费者；存下初始化后的DS交slot7，然后07→09→10→11保留发现物/目标/John字段。普通行走（包括未移动的blocked tail）调用6269 active更新，共享原owner/6116地形；对话early-return不调用更新。完整16949/world init未补齐，NewGameRequest仍Uninitialized；RNG owner未伪称与所有行政DS字段同步。暂无完整66BE侧向探路，不允许穿过NPC或放松地形，failure瞬态draw/全动画仍partial。

连续验证器改为每个真实普通步后重新BFS规划当前NPC碰撞，目标暂不可达则走合法可达邻格让真实更新获得空间，不teleport/隐藏NPC/指定方便seed。独立从初始化入口跑同一受独立golden覆盖的消费者，核65536初始DS；每步核共享RNG末态，纹理与每页业务断言保留。首次Build exit1 CS0136局部n遮蔽，改路径局部名后Build exit0。首次动态Player真实到船厂但exit1 Source walking position：旧验证器只识别slot1/7的source回场Y+1，slot2遗漏；据源已有入场规则改成三个设施均**精确断言**入口X/Y+1，不跳过位置检查，重跑通过。一次组合命令误用PS语法传bash exit2，未执行构建；改&&保留失败退出码后执行。

最新最终回归命令均exit0：
- Test-Prototype.ps1 -Stage Build：163engine、517model/87IDs、487771city及团结实际编译/产物。
- Test-JohnInputRandomPlayer.ps1：24真实Update帧，method-driven输入owner/取消不reset/现代命名不draw；该旧专用日志的helper pending文字是历史范围保守声明，18静态闭包另见上文，不当原版native运行证明。
- Test-JohnEvent09TexturePlayer.ps1：实际正常菜单→命名→初始化→**135真实合法行走步**→07/09/10/11；**52帧×307200 RGB CPU/GPU**，每剧情页65536业务字节、C4负控43242差异像素；11FA船20→10、Johncaptain1、shipname84、fleet6、flag2B、回79,65，未加第五页/等待。第二次独立完整重跑相同通过。目录Builds/JohnEvent09TextureValidation有新鲜截图/log。
- Test-JohnInitializedCareer.ps1：四事件初始化686B/10目标/John字段持续+clone、3poll总95draw末D1D2EA23及两个独立SHA通过。
- Test-JohnNpcScheduler.ps1：原图候选/玩家阻挡/后排rand2先于前排/时段拒绝通过。

**全屏严格检查仍FAIL：initial959、return959 RGB像素差**。纹理exit0不是全屏PASS；现有严格gate未mask/改区/降要求。屏幕疑似团结Not for release标记仍未处理，不能以模型或纹理冒充全屏1:1。未完成普通交易/造修船/首次离港/任务结局/ROM钱字模/audio13。

### 19已消费：普通cardinal侧探已接正常行走

后续19重新请求实际accepted/running并完成，两包静态伪码/81项源规则断言已内联消费，不再待权限。主独立只读固定MAIN核SHA16392e53…，核6770 terrain call、67AF/6860两边distance20比较、6A4B→6269、1B772 rand3及1B79D ff06ba0c原字节；未执行原件。新增JohnCardinalSolver并接JohnCityWalking.SolveCardinal→正常TryCityStep：local guard跳common tail；初碰撞满counter10直接对话/清counter；地形成功才第二碰撞；双侧1..19从旧位置扫描，BASE失败break、TIP失败continue、TIP出world0..94即break；两侧都扫、平手选负侧，最终仅横侧一步，双失败还原但仍滚动和执行6269。返回bool现在是source AX admission，不是实际位移。Legacy Move保留供独立路径/地形oracle，不拿它冒充side-slide。

NPC更新仍在设施Y+1之前，以提交后的入口位置判定NPC对玩家碰撞，不因NPC更新后靠近而撤销已提交步。新识别1B772的rand(3)已在已覆盖设施0/1/2/7的6269之后、Y+1之前接同一owner；这是随机消耗顺序恢复，未冒称其rand+2选择的入场动画/营业判定均已完成。其他设施营业拒绝、完整朝向精灵/动画/原尾端输入与VRAM时序仍partial。Player6076扫描允许y94并读row95；NPC6116候选<94规则未放宽。

逐文件验证：新solver编译exit0；Test-JohnCardinalSolver.ps1 exit0核四方向平手、distance1/19/20只侧移一格、41/77 terrain调用次数、第二6172、真实±1邻域距2、talk early return、local guard零contact/terrain、双失败仍滚屏。Test-JohnCityWalking.ps1仅补新编译依赖，原347201断言/373滚屏未删未改并exit0。每次production编辑均正式Build exit0；最终Build163engine/517model/87ID/487771cityexit0。

Test-JohnEvent09TexturePlayer.ps1实际重跑exit0：仍135合法步/52帧×307200CPU+GPU、每页65536状态、11FA船20→10/captain1/flag2B/return79,65通过；每步RNG oracle新增源1B772 Next3，原像素/状态/位置断言不弱化。该路线是合法直行回归，不把它称为实际Player覆盖全部侧滑边界；侧滑边界由上述纯规则golden单独证明。严格全屏仍initial959/return959 FAIL。旧19监督已删除；此前scheduled turn未调Session却报告10061，不能当实际网络失败证据，本次使用已收到内联证据直接编码验证，无网络阻塞。

后续已补实际Player侧滑接入证明：在11FA完成后真实合法走3步寻找原地图墙边，不改NPC/坐标/seed，输入上(0,-1)被地形阻挡后实际向右(1,0)侧移。独立旧Move以侧向一格核坐标/滚屏，再核完整307200 CPU纹理、共享RNG末态及65536业务字节不变；日志必需PASS JOHN_SIDE_SLIDE_PLAYER，否则脚本失败。正式Build与扩展Player两轮exit0，52帧旧GPU断言保持，walkSteps138；不把此单案例称所有边界实际覆盖。原side规则/Walking347201/NPC scheduler/InitializedCareer/TradeScreen2457600回归本轮均exit0。

用户明确要求连续推进、减少小步汇报。下一REA20已actual accepted/running（john-post11-trade-departure-20），限定11FA后正常贸易所故事准入/真实菜单取消闭环/交易及首次离港前置；不force eligible1。已读现有贸易UI/模态恢复与持久状态接线点，等源证据直接接正常入口，不把独立诊断冒充经营完成。

开场完整自然播放及原离线WAV保留，真实OS skip仍未完成，不以模型代替交付。简体与稳定文本ID仍为目标，繁体原字形是中间实现。

### 20已消费：11FA后正常交易所欢迎/菜单/取消接通

20三包静态证据已收到，不再等待逆向：正常trade取消27断言、当前slot3剧情阻挡25断言、原价首货购买24断言均为原件只读静态/表达式验证，不是原版执行。REA会话当前idle；本轮focus工作流因provider空可见输出blocked，实际代码与测试由主会话独立完成，不将workflow状态当验证。

`JohnFirstTradeEvent`新增当前65536B状态克隆及AC/AD源分支，2B路径77B→798→79C→7AD直接return1，无A7-AA/AB-AC重播、无C7/RNG。flag1仍必须显示AB/AC并阻止业务。新增`JohnTradeEntry`从实际07/09/10/11持久状态读q关系、前10船flags10资格并写538候选，不force eligible1。检查发现旧adapter DS尚留rec15的CAE=FF，不能误当port255；当前实际地图明确port0，正常入场将这个scratch owner设为0再查真实港0nation关系。q>=1000的MESSAGE0001、关系<50歧视和eligible0灰项仍明确拒绝，不猜实现。

`Export-JohnTradeWelcome.py`固定MESSAGE.DAT SHA及原BE16目录0000/file7FC，原10B串ae84986e9452ab368139；五个原1.PAT字形形成172B便携bank，SHA `034effc040e28efd76426a1b5123458ba1c0113cbf2a44e9257b10bfa4da2edc`。第一次导出exit1为旧字体helper只支持CJK页；根据既有MAIN145DA映射补8139→slot10后exit0，不安装字体/替换字形。普通8F03窗口(240,8)240x128、文字(256,16)、C0/B7，与SNR0的y48不同，无独立C7，直接接MENU6。

正常11FA后真实走回41,59即开欢迎/菜单；移动与剧情输入被模态阻止。每个真实普通menu外poll沿同一career RNG Next100，held inner与release零draw；Esc/0保存菜单恢复后由外层重画真实城市，保留回场41,60，不触发callback或额外6269。原1B772已消耗的Next3现在保留为duration=2+draw，**仅此新接正常trade取消**在返回时应用535/time，24→26/27/28；旧故事入口及完整世界时钟仍未恢复，不伪称全时钟完成。四交易callbacks/选择光标仍pending，Enter明确不伪造交易；此闭环不是完整可操作经营菜单。

逐文件测试与最终信号：
- Test-JohnFirstTradeEvent.ps1 exit0：保留旧33公共指令/初访四页/完整写边界，并新增flag1和43源条件。
- Test-JohnTradeScreen.ps1 exit0：旧2457600独立像素/4dispatch/取消/灰项拒绝未弱化。
- Test-JohnTradeEntry.ps1 exit0：真实07→09→10→11状态、三个duration、196605取消不变字节、四种未覆盖分支拒绝、1120欢迎字形像素与窗口外不触碰。初次case1错误放行捕获上述CAE=FF误读，修生产owner后通过，未改断言。
- 两次正式Test-Prototype.ps1 -Stage Build exit0：163engine/517model/87IDs/487771city及团结真实编译/产物。
- Test-JohnEvent09TexturePlayer.ps1 exit0：同一正常命名生涯、**215普通合法行走步、54帧×307200 CPU/GPU RGB**。既有52帧、早期slot1 Y+1、真实阻挡侧滑、11FA和逐页65536状态均保留；新增正常交易所menu/return两帧、真实eligible1、held/release、3次实际外poll、duration2/time26、全65536入场/取消状态断言。方法驱动不是原生OS输入，也不是原版运行。新截图normal-trade-menu-texture.png、normal-trade-return-texture.png；严格全屏仍initial959/return959 FAIL，没有mask/排除。

普通原价购买的价格/容量80/数量/钱货/市场/独立48x16日志证据已保存，未接生产交易；No进入讨价而非取消，不能偷换；当前船无crew/供应且John bit2未解，不能直接离港。造修船/后续剧情/结局、源菜单光标、ROM钱字形/audio13和简体化仍未完成。

### 20后续：真正port slot3剧情阻挡已接Player

20最终ask返回failed/target turn completed without an answer，不代表已送达三包无效；主独立静态验证SNR1 table000305A4、602..615原脚本、1B772 rand3及slot3 jumpwordB8C0，固定source hashes，提取GRAPH9+SNR0088/0089+字形bank SHA `eed22cb969760787923b56963edc85a87759695bab069ad6f7f5593ac02d71e2`，未执行原件。`JohnPortBlock`仅接受当前flag2B：公共matcher、清D5C、0088slot0→0089slot2/portrait0两等待，末尾return0，保留Johnflag/钱货/船/crew，不进native MENU9，不设CAE=FF；外层同owner1B772耗时+2..4。`JohnSlot7Window.LoadPortBlock`复用已验证KAO0和mixed slot0clear/slot2save-restore。

正常11FA后真实走port入口54,67，回54,68；Esc逐页推进，不取消整段。状态owner选择支持trade→port→trade再访，下一普通设施拿上一实际DS而非丢回旧event11。原clock仍部分，只新接trade/port返回推进；旧剧情时钟与完整世界循环未声称实现。

验证：逐文件正式Build exit0（163engine/517model/87ID/487771city）；Test-JohnPortBlock.ps1 exit0，15time/draw组合包括无营业门限/byte wrap，1966065DS比较，4未覆盖flag拒绝，44928slot2restore+23296slot0clear像素。PS5首次脚本exit1是UTF8无BOM中文被ANSI误读，改用相同Unicode码点构造姓名，不改期望后通过。扩展Player初次exit1为oracle复用tradeScreen却未关闭其保存菜单，补oracle正常Cancel（生产原已取消）后Build+Player exit0，未排除断言。

最新连续Player **237真实普通步、57帧×307200 CPU/GPU**：原54帧全部保留，新增port0088/0089/return三帧，逐页65536DS、无额外RNG、两EscC7/无第三等待、flag2B/crew0/time28/return54,68，日志必需PASS JOHN_PORT_BLOCK_PLAYER与截图新鲜度。严格全屏仍959/959 FAIL不变。

针对真正买入UI尚缺精确日志六word来源、menu cursor及grid/ship/numeric控件，先前bounded REA21 `john-trade-buy-widgets-log-21` Session.ask permission denied未启动。用户本次明确继续后，新请求 `john-trade-buy-widgets-log-21-authorized` **actual accepted/started/running**，不是复用被拒请求绕权限；固定原件只读/不执行原件、脚本/存档/cache限制保留。

### 21推进：原价购买算术先独立验证，不伪装runtime成交

主新增`JohnPostedPurchase`纯函数：真实DS读取商品可用门槛/20entry特权/组阈值、源LOW16 MUL后DIV报价、signed供给占舱/容量80、flag10及空槽/空间选船gate、max数量、first-empty-or-same、DWORD扣款/货量ADD、LOW16成本两级市场clamp。`Prepare`仅返回不可变输入的proposal克隆，不发布到正常城市，不跳过独立48x16日志，也没有把No讨价当取消。

`Test-JohnPostedPurchase.ps1` exit0：正常07/09/10/11状态首货0B报价36/容量80/max27；qty1 money964；qty0与qty1共131072完整DS比较，firstempty优先/同货ADD/必须空槽/第20条特权/signed除10/MUL低字截断/市场成本低字验证；补256组阈值、可用性等号与拒绝、6类非法状态、数量边界、DWORD借位/容量限额/市场双clamp。read-only复核未发现源20contract偏差，但不将模型pass称实际可买。

正式Build exit0（163engine/517model/87IDs/487771city），旧连续Player237步57帧及port两页全307200CPU/GPU/逐页65536DS重跑exit0，strictscreen959/959仍FAIL。21执行中一次approval_list实际返回10061，下一Session.read成功且可见源只读工作继续；不能将单次网络失败当整体阻塞。

### 21实际接入：MENU6选择与独立日志初始化

REA21授权ask现已 **completed**，不是仍在后台运行。已消费六包：`rea21-log-six-fields-init-scroll-20261203`、`rea21-menu6-cursor-xor-input-poll-20261203`、`rea21-firstgoods-grid-shiptable4-20261203`、`rea21-buy-intro-message-selector-correction-20261203`、`rea21-firstgoods-price-yesno-quantity-controls-20261203`、`rea21-shiptable4-tile-sequence-final-boundary-20261203`。143项只读静态/纯规则断言是逆向会话报告，不冒充本游戏测试。

正常MENU6现调用显式`BeginSelection`，默认row0；source13278 style0覆盖半开physical[488,568)×[160+24*j,176+24*j)，仅palette index XOR7，保留高bit；不是现代RGB反色、箭头或outline。源1E/8上、1F/2下，0/3循环；1C/6及1D/4在单列不动。正常Update已映射方向/数字键；每个真实outer poll仍同ownerNext100，held/release不额外抽。Enter记录实际选项但callback仍pending，不伪造交易；Esc/0恢复保存菜单并按原duration回城。原无光标条件合成API/2457600像素测试保留，不用改旧期望遮盖变化。

`JohnTradeLog.BeginNewGame`按16990..169B1逐byte初始化独立768B **全FF**，正常初始化后持有同一owner，不在设施入场重建。append源六word依次date=LOW16((12*DS532+DS533)*31+DS534)、good、priceHigh、type000C、priceLow、quantity；+C..F不写。首wordFFFF选首空，满表旧1..47整16B移到0..46，再写末条前12B并保留原末条尾4B。该model尚未发布任何正常购买，亦未声明所有其它日志生产者已完整接入。

验证均exit0：`Test-JohnTradeLog.ps1`3840完整heap byte断言（768FF初始化/两次append/六word独立raw golden/首FFFF/满表47条移动/尾4B/datewrap/clone）；新`Test-JohnTradeMenuCursor.ps1` **4608000**独立palette像素/11方向循环/高bit/Esc0/选择返回；原TradeScreen2457600像素仍通过。正式Tuanjie Build exit0，163engine/517model/87IDs/487771city通过。

最新真实连续Player **237步、60帧×307200 CPU+GPU** exit0：保留此前57帧并新增三帧source row3→0→1，row0及方向帧由独立矩形XOR oracle检查，逐页65536DS，实际正常career log768FF，普通menu9outer polls同RNGowner，port仍flag2B/crew0/time28。`Test-JohnEvent09TexturePlayer.ps1`增加60帧计数、三张新鲜截图及cursor/log必需标记；不是削弱门禁。严格screen仍initial959/return959 **FAIL**，不排除像素。

### 21已获得但尚待实现的买入控件合同

- 当前真实24441=0，开场必须 **MESSAGE02FB**（20项初FF、event10首项22h，nation0无23h），不是02FA。正常grid共 **10项**：9普通+localgood16；不能只画9项。GRAPH22/physical104,176；首行hit[128,256)×[208,224)，双列步176/行步24。所有价格数字仍需要真实ROM ASCII字模，不能用PAT/系统字体替代。
- 首货0B/36，市场52评语MESSAGE19；roster选char69/KAO31，话者窗physical160,232/312×144，face176,248/64×80，text248,248。评语wait0LCG；之后top MSG96(goodname,price)直入47FC，无额外C7。
- 价格YesNo原GRAPH0、144×56，origin由真实mouse physicalX/logicalY决定、max496/344；只有(639,399)sentinel才由源文字cursor算位置，无鼠标返回0,0不是sentinel。按钮48×20 XOR7；每outerpoll100。Yes(index0)入原价；No/index1及Esc/0 **入讨价**，不能伪装取消。讨价不在本包范围。
- AX84是type4可恢复船表，不是MESSAGE84。保存physical416,152/224×200，背景十行但实际仅一candidate；row hit[424,616)×[184,200)，name/free格式%15s %5d。title原MENU2F variable项4，physical448,156。shiptable158D3每outerpoll100，EscFFFF恢复，不改钱货。tile清单已在末包闭合，source C86 mode0/常规1B×8，特殊3BA0/3C20为2B×16；不能以贸易菜单框代替。
- 选船后MSG9直接592A，不再wait。numeric默认physical504,288/136×152（GRAPH1），显示physical552,312/%9ld；键布局789*?456/>123-,0=+及Enter。初value0，数字1+Enter合法；Esc不是取消/确认；越界重新输入且value0，不夹max。该数字poll无rand100，qty0合法无交易。确认正数后立即log/扣款/入舱，无第二次yesno，返回grid。

下一实现缺口是这些UI资源/真实ASCII字模和正常callback/原子DS+log发布；当前只有纯购买proposal，不声称完整买入、招募补给、出海或整条生涯完成。原件/BIOS/驱动仍禁止执行，不擅取ROM或采用替代字库。

### 21后续：钱货与日志不可变原子快照

收到同六包的延迟跨会话投递不触发重复逆向。继续实现`JohnPostedPurchaseSnapshot`：私有DS64K和独立768B日志均构造时克隆，getter只给克隆；正数量先完成DS proposal，再在日志克隆append，二者均成功才返回一个新快照引用。外部只发布该单一引用；抛异常不会出现新钱货/旧日志或旧钱货/新日志的半成交。quantity0返回同一快照，不追加；该快照仍是纯内存模型，**未接正常UI，不把已验证模型当作真实成交**。

新`Test-JohnPostedPurchaseSnapshot.ps1` exit0：**199680完整byte比较**，包含成功后的新DS/日志与旧owner不变、在二者已staged后内部故障注入抛错仍不发布、qty0/非法数量拒绝、构造/getter别名隔离及两次顺序买入money928/cargo2/旧日志保留。初次PowerShell内联compile命令exit1为Bash展开`$null`导致`ExpectedValueExpression`，命令未编译；改用single-quoted PS表达式后compile exit0，后续正式Build也exit0。未改失败断言。

`JohnPostedPurchase.HasPricePrivilege/IntroMessage`显式消费21更正，以当前真实20entry/nation读取计算，而非写死普通case。161个原状态/8nation×20entry断言exit0：普通02FB、真实特权02FA；原131072DS/价格/市场边界测试保持通过。此处只是消息选择规则，UI仍未显示该intro。

该阶段正式Build exit0（163engine/517model/87IDs/487771city）；当时真实连续Player237步60帧CPU/GPU307200全量检查exit0，strictscreen959/959仍FAIL。后续进展如下；历史数字不是最新覆盖范围。

### 21后续：正常购买开场与有边界的原控件

正常MENU6 buy0回调已接`JohnBuyEntry`/`DrawBuyIntro`：实际第一船队eligibility与ShipGate/money判定，不强制eligible；普通02FB、特权02FA原位图。147AB只接受Enter/Esc/0一次，Space不推进、无generic rand100。真实连续Player现为**259步/62帧**，包括port88/89后步行回trade→buy0→02FB→Esc完成wait；65536DS+768FF日志均不变，选择仅一次Next100。`Test-JohnEvent09TexturePlayer.ps1` exit0，逐帧307200 CPU/GPU比较；严格screen959/959仍独立FAIL。当前正常入口停在明确GoodsPending，**不是已经显示商品列表或成交**。

- `JohnPostedPurchase`按原244AF/244D3 **signed IMUL word**、3722 signed32除法，然后LOW16 MUL/unsigned DIV10修正价格。静态原件只读objdump闭合：60000代表-5536，×102/100截向零=-5646，LOW16(×12)=63320，/10=6332；旧测试1350是错误unsigned-base期望，依据指令更正，不保留错误算法使旧断言过关。row9为实际localgood16，ext+18 base38、market52，price45；market>=90不供货。原131072DS/256group/161intro断言保留exit0，新增local边界通过。
- `JohnGoodsGrid`真实10项(0B,0C,0E,0F,15,18,19,29,2C,10十六进制)，display/source row分离、克隆DS、128×16 hit范围。`Test-JohnGoodsGrid.ps1` exit0：10项/10矩形/**80方向边界case**、过滤映射与别名隔离。只验证当前10项keyboard；不同数量导航明确拒绝，未猜奇数过滤规则。
- `Export-JohnGoodsGrid.py`静态解码GRAPH22(368×152)、当前10原名、MESSAGE3..5/header/原中文位图；57432B SHA `34e9c6a2d492f6621639094d2f7ba1e47a5faed114058e6ef07365fb0044eb50`。非当前name含未闭合2.PAT页，不顺带猜解。`JohnGoodsScreen`实现原frame/GRAPH/headerC6C0/商品名与价格/MSG5 local参数/XOR7，缺真实ROM ASCII provider在改VRAM**之前**拒绝。`Test-JohnGoodsScreen.ps1` exit0：**921600 palette比较**（含两个全屏无写拒绝、全屏独立oracle）；ASCII用明确synthetic fixture，仅测试算法，未接正常Player、不冒充原ROM。
- `JohnQuantityInput`按5597/592A直按键支路：初0、Enter唯一提交、Esc/NUL/Space忽略、0+Enter合法、超max/负数重新0而非clamp；?=max、>=clear、逗号反号，源先比较×10>=99999990再添加末digit。五个calculator运算符明确拒绝未闭合支路。`Test-JohnQuantityInput.ps1` exit0：**81数量0..80**、2次range重入、正负上限/5operator拒绝，无RNG/经济写入。
- `Export-JohnQuantityScreen.py`静态GRAPH1(136×152)20680B SHA `38f5e9a7c77ceae424130c60459e68e703ccb9bdd80384c695232cf18600853d`。`JohnQuantityScreen`固定defaultorigin、19键hit、%9ld字模provider/slider。静态21E90右mask含endX、endY-startY循环含0，闭合fill双端inclusive。`Test-JohnQuantityScreen.ps1` exit0：**1843200 palette比较/76矩形角/4outside/5signed-range case**；仍仅synthetic ASCII算法测试，无真实ROM/正常UI认证。
- `JohnShipTableFrame`原type4 frame-only：224×200十行背景、19组C86 tiles/单candidate inclusive scrollbar629..634×193..334、保存恢复；**主会话复核纠正REA21底角Y311为304**：15203/1526D的CX=8，15210/1527B SUB CX，不是widthDX=1；112+200-8=304。若用311会写出保存窗口。`Test-JohnShipTableFrame.ps1` exit0：**614400 fullframe palette比较**、nested save拒绝/恢复/下边界不越界。该frame测试不覆盖title/ship row，后续screen组件如下。
- `Export-JohnShipTableText.py`405B SHA `b9e38d2a71f045212bc4326ffbbff7534c638dbd2f0d04d7c25deae2851297ae`：MENU2F变长NUL item4 title、SNR1MES84原12B船名/12原PAT字模。`JohnShipTableScreen`真实唯一candidate读538word映射、title448,156、船名/空舱80的%15s %5d+3space、row192×16 XOR7；Enter选择/返回真实ship，Esc/0取消，均restore整窗；未覆盖名/多candidate/缺ROM拒绝。`Test-JohnShipTableScreen.ps1` exit0：**1536000palette+65536DS比较**、五种导航不退出、三种完成恢复；仅synthetic ASCII，尚未正常Player接线。测试初编译缺动态assembly引用后改成同一Add-Type源集合；下一失败因测试错误调用四参数constructor为一参数，按真实签名修正后exit0，未改生产门槛/断言。

新增`Test-JohnPostedBuyControls.ps1` exit0（**纯模型联动，不是正常UI**）：通过实际grid down×4/right选第10local16，price45/max22；输入23+Enter越界重0，再1+Enter→snapshot原子返回，**66304 DS+log byte比较**验证money955/货舱local1/完整六word日志且旧owner不变；再买普通0B→money919/两个独立货槽/旧日志保留。无money/资格硬改、无强行通关。

本阶段最后正式Build exit0（163engine/517model/87IDs/487771city），最新真实62帧Player仍exit0/strictscreenFAIL，原子snapshot回归199680 byte断言exit0。仅一次创建shiptable工作树worker，宿主因committedHEAD解析失败自动连发多次失败；已关闭该身份，未使用shared写fallback、未依赖任何worker改动。focus运行`flow-1796301839183-13116-5` worker空回复blocked，不能当实现/验证凭据。

GRAPH0 YesNo导出尝试按纪律停止：新临时`python tools/Export-JohnPriceChoice.py`以现有decoder dictionary第一次exit1 `copy from unwritten graphics group`；阅读decoder明确choices另有packed后仅变encoding，第二次exit1 `unconsumed graphics bytes`。未弱化full-stream校验、未第三次试变体，撤回该未验证新exporter（未生成资源/未接生产）。现有GRAPH22/GRAPH1资源均独立成功、未受影响；GRAPH0入口/编码或bank边界需先取得更具体source证据，不能把decode失败冒充有效图。

独立read-only widget review指出TABLE能返回无空位/无空间candidate；主会话用原244FD..24539逐指令复核后判定这是**未接caller**，不是renderer应新增过滤：2451B取TABLE index，24524映射538，24531调用24340、CMP3/JNE24511再开TABLE。不能把源先返回再重选改成TABLE不显示。24340本身不检查detail bit80；现模型Maximum额外拒绝该bit仍是保守未覆盖状态，不声称该非当前case为source精确规则。当前真实DS bit80clear，不受影响。正常controller后续必须接这条重选循环，不能直把TABLE返回当合法成交。review身份已关闭，无后台成交任务。

### 21后续：post-Yes caller独立验证

关闭的shiptable worker延迟失败消息已核对AgentList为空，不重试工作树、不创建commit。继续读到工作区已存在的`JohnPostedBuyController.cs`，未覆盖该既有文件；Add-Type compile exit0后新增独立`Test-JohnPostedBuyController.ps1`。该纯模型从明确价格Yes之后开始，TABLE返回rawindex0→538word映射→24340门槛不等3则保留ShipTable并递增RechooseCount；FFFF和quantity0返回同一个snapshot。正数仅在DS+log均stage成功后发布单一新引用，失败可在原quantity确认状态以Enter重试，不接收其他数字。

`Test-JohnPostedBuyController.ps1` exit0：真实07..11→trade entry fixture、local16price45/max22、23越界重0再1Enter、两种无空间/无空槽返回TABLE、FFFFcancel/zero同owner、AFTERbothstaged故障注入后原owner/stage不变、retryEnter只追加1条日志、**66304旧DS+log byte比较**。正式Build与gitdiffcheck exit0。纯模型caller已覆盖，不再笼统称“caller完全没实现”；**正常Player没有调用该controller，价格YesNo/ROM阻点未解决，仍不声称正常成交**。focus`flow-1796303051399-13116-6`同样worker空回复blocked，不是这些main测试的依据。

### 22：GRAPH0真实消费边界与原价YesNo控件

新REA ask`john-graph0-boundary22`完成两包静态证据，主会话独立验证后恢复编码，不重复旧两次失败变体：源5B52 near回绕实际到**img00FCC**，非10FCC；FCC选择E48 packed且8A62=0，不读16B dictionary。5A91仅读目录起点0104；原BCC按36四像素组×56行完成立即返回，不比较下一目录0759。此次逻辑消费**[0104,0691)1421B**，不是磁盘I/O只读1421B（callback预读16KiB）。记录剩余**[0691,0759)200B非零opaque residual**，用途未知、不称额外图/bank、不丢弃。

`tools/Export-JohnPriceChoice22.py` exit0：固定GRAPH SHA重验；精确消费段SHA `14036d7ca098795b90ce69b97cc7c9cb710dd1d307f8a766228497b7c5638105`，200B尾SHA `693190e4f68632c1653e37af9458240064c6ee259f6bcb2eddd631c0294d3630`；现有decoder对**精确已证span**仍要求全消费，不改通用decoder断言。独立640stride像素模型逐组重叠copy校验**56逐行端点/859token(558literal301copy)/2016group/8064像素**，与原group模型逐byte相等。输出像素SHA `78fffeec4ae8e53a64a2f80e08afe913f3154780486c85935ec94778f0e2b1f8`；bank同时保留**完整1621B原记录+8064解码像素+两个span长度**，9701B SHA `d1dd5280639e3dcd0c75f927cea0d27e7565fa0f10571053b596a298dc6da440`。没有执行原件/修改原数据或伪造尾部解释。

`JohnPriceChoice`原GRAPH0无需ASCII provider：1469C mouse>40/>32偏移、仅精确(639,399)sentinel按文字cursor定位、unsignedmin496/344，原图按X/8截断*8对齐，buttons按原未对齐X的两块48×20 XOR7；左右切换，上下不动，Enter索引0才是PostedPriceYes。**No/Enter索引1/Esc/0统一HagglingPending，不伪装取消**；完成restore原144×56保存区域。generic菜单rand100仍由未来caller负责，控件不自行抽随机。初PS compile出现Math.Min ushort/int重载歧义（命令exit0但Add-Type确实报错，不能算通过），显式int转换后Stop模式compile exit0。

`tools/Test-JohnPriceChoice.ps1` exit0：**6451200 fullframe palette比较**、7组mouse/sentinel/非8对齐placement、原8064pixel/双button移动与全窗恢复/Space拒绝/上下保持/Yes与NoEsc0分支/重复完成拒绝。正式Build exit0（163engine/517model/87ID/487771city）。该控件未接正常Player，REA22数据golden不是原执行或严格全屏PASS。focus`flow-1796304023753-13116-7`worker空回复blocked，main测试才是实施凭据。

`Test-JohnPostedBuyController.ps1`扩展同次Add-Type加入真实GRAPH0选择：先验证No/Esc0只能HagglingPending，Yes0才进入既有postYes模型；后续TABLE/数量/原子发布/故障重试66304byte断言完整保留，exit0。不是新正常UI线路。

另补无ASCII依赖的当前市场评语：`Export-JohnMarketComment.py`静态MESSAGE19精确raw`9f719ab5a6a3ab8593aa93898134`、已核验portable KAO31、7原PAT字形，bank5356B SHA `98f464f6c9a22adaaee28da14f65e34732a75f45dcdaa331e1a9d32cd65409ee`。`JohnMarketComment`当前market41..60/speaker69分支，原窗physical160,232/312×144、portrait176,248/64×80、text248,248；147AB Enter/Esc/0一次restore，Space无效，不抽RNG；未覆盖其他市场/roster明确拒绝，不假定完整9076。`Test-JohnMarketComment.ps1` exit0：**614400 fullframe palette比较**、原portrait/glyph/frame/restore、3拒绝分支、EnterEsc0/Space。

新增显式fixture `JohnPriceWidgetsValidation`/`Test-JohnPriceWidgetsPlayer.ps1`，正式Build后真实Windows Player exit0：**5张fresh texture**（market19/restore/GRAPH0 Yes/No/restore），每张**307200 CPU+GPU byte-color比较**，两次全307200 canvas恢复断言；无syntheticASCII/no资格或钱货fixture硬改。GPU是纹理CopyTexture/readback，不是OS截图或正常career入口，**不取代既有strictscreen959FAIL**，不声称这5帧经过了商品/报价正常flow。

### source23：实际roster而非默认69；ASCII证据边界

REA23原包已返回（原ask_result曾failed但read见最终结果，后续只转发原证据成功，不重复调查）。Main独立固定MAIN SHA及8处opcode断言exit0：9010 `selected=FF`，priority `[4,3,5,2,6]` 外循环，每轮重扫 `DS[2E1B,2E39)` **30项**，`12B6+50*u8person+2E` 职务，首个优先匹配；全无匹配最后非FF，全空FF。初始call69并不建立默认值，后续portrait `<120` 检查不倒灌selector。新增`JohnTradeSpeaker`；`Test-JohnTradeSpeaker.ps1` exit0，真实07..11保留DS选择69、65536未写、5职务/同级首人/最后非FF/30项界/200索引不误筛；真实DS经`OpenFromRoster`至现有市场19窗并Enter恢复307200字节，DS未写。空roster在绘图前拒绝，不画假69；其他人物portrait未扩展。

`Export-JohnPostedQuote.py`/`JohnPostedQuote`仅补MESSAGE96原raw `%s...%d...` 格式化，当前good11原名、11个正signed-word价格边界、4未闭合范围拒绝/输出clone/hashguard测试exit0。bank499B SHA `b3f08aad1906d3cb60b723d167fd8d39d54ed40cca09031b74d014580a05a219`；这不是价格渲染或正常交易。

ASCII正常renderer链49BD→46E0→47FC→0B8C，静态B9B/BA0原指令证实读 **F000:FA6E+8*char**，四word/8bytes，每行翻倍；不走PAT句柄。原ROM具体bytes仍未知，不能用常见IBM字模或GRAPH按钮裁字冒充。需要原环境对应space/minus/十digit的96bytes及可核查来源/映射/摘要；未读取外部ROM/BIOS/缓存或执行原件。源23并未穷尽证明游戏目录绝无偶然副本。focus8仍worker空response，不能作验收证据。

### source24：10项报价与跨阶段纯控制组合

新增`Export-JohnPostedQuoteCatalog.py`：固定MESSAGE96与MAIN名称指针表0728+2*commodity，真实port0十种(11,12,14,15,21,24,25,41,44,16)；bank1213B SHA `7e2dd561b5c8bfd736715de309c9b871c2257a78b8cdce362327a6f46fe13bf6`。`JohnPostedQuote`保留旧正价API，新增原AX word的`FormatGoodWord`，source24B8B/42D2/42D7/42DC确认 `%d` signed16，8000→-32768，FFFF→-1，0000→0。Main独立MAIN SHA+10opcode核验exit0。`Test-JohnPostedQuoteCatalog.ps1`使用独立旧GoodsBank名称oracle，10真实货名/真实价格**322字节**全比较exit0；`Test-JohnQuoteSignedWord.ps1`全**65536**原word与独立符号幅值oracle通过。该测试初次exit1因PS5不识别`[ushort]`，改标准`[UInt16]`后exit0，没有改期望。

`JohnPostedQuoteCursor`只算原字节布局，不造glyph：8F03初始32,16/left32/right56，ASCII宽1、双字节宽2，先画再X增加、严格>56才换行；0A在已left不增Y，其他情况增继承8A1E且候选Y>400不增。调用者必须给真实继承lineStep，不默认24冒充状态。`Test-JohnPostedQuoteCursor.ps1` **450布局**（10good×9signedword×5step）、边界56/57/left LF/noop/Y400全部exit0。

`JohnBuyFlow`纯控制组合（不是正常Player渲染）：goods→真实DS roster/市场评语wait→报价YesNo结果→原TABLE mapping/重选→quantity→单snapshot+log发布→重建goods。No/Esc0仍HagglingPending，数字Esc忽略，grid取消和TABLEFFFF/quantity0合法无交易；无RNG偷偷抽取，也无资格/钱货硬改。QuoteBytes克隆，不允许外部破坏quote。`Test-JohnBuyFlow.ps1`exit0：真实07..11 DS/10goods/local16price45/max22/23重0、两笔money955→919+独立cargo/log、零量和取消sameowner、staged fault/retry只append一次、**66304旧owner字节**、6market边界/quoteclone。数量和TABLE独立控件已有原件像素断言，不把这个模型测试称实际正常UI成交。商品重入cursor是否每次0正在source25单独查证，不以模型初值证明原行为。

原资源字体调查继续：目录有PAT中文资源，但已核ASCII分支不走PAT；资源里有无副本/启动是否覆盖F000仍未穷尽，不能断言资源绝无字模。source24只核launcher至部分子程序，用户提出“系统默认字体”与直接ROM读取相容，但尚不能指定版本。**范围事故已向用户披露**：REA24误读KOUKAI2.DAT后发现存档性质风险，停止且未哈希，不使用/转发其内容；后续明确禁止该文件及疑似save，只用白名单原资源。Main仅对该文件做了文件大小stat（未读内容）；不冒称整个24完全遵守禁读存档。source25正在只读OPEN/FMDRV/KOUKAI2启动字体闭包/HDAT.PUT实际消费者，不执行原件或读取外部ROM。

### source25：启动路径/HDAT与重入资格修正

25仅白名单原文件，未读/哈希KOUKAI2.DAT或任何疑似save。OPEN helperD80/D83同样DS=F000（源）→目的游戏buffer，D8C加FA6E，没有把F000作为目的；已核INT10现场为调色板/文字输出，FMDRV安装INT66现场无已证明字体替换。KOUKAI2模式12h的外部BIOS副作用未闭合，不能判具体ROM版本，也不宣称完整CFG已证无覆盖。HDAT.PUT31624B真实BE20加载→DS[03EE]:0图形buffer，BDxx按偏移选块；不支持把HDAT前缀认ASCII字模。Main独立MAIN SHA+7opcode、OPEN两处opcode核对exit0。证据更符合沿用机器ROM默认ASCII，但不是“DOS文件里已找到字模”，资源副本/外部BIOS未知仍保留。

商品重入已证：24ABF调用14524时BL=01，14539 test BL bit1清，1453F每次写A160=0，因此鼠标输入之前键盘初选0正确；不过船表取消/quantity0/成交后**不是无条件重开goods**：24BC9重新call24399，再允许时jmp24917（重绘保留局部list），不是重跑2487A初建list。新增`JohnBuyEntry.ReentryBlockMessage`共享原24399 OR-gates/money0，原196608DS intro测试exit0；`JohnBuyFlow`返回先复核，钱用光保留已提交DS+log并停MESSAGE1C pending，不伪装继续买。测试增加money36→0/message1C；local market89+买21跨90时保留已成交snapshot，**ReentryPending**明确拒绝重新过滤掉已列特产；原24917复用list的跨阈值后续报价/交易尚待接，不把pending当原版最终行为。模型常规两笔/故障原子回归仍exit0。

后续收到24/25迟到包后继续实施（没有重复确认或重开该调查）：新增`john-market-variants.bytes`574B SHA `64252bdf14918de7ac8cd52054d7413e3030d6e32323ed27c284aa9fb692a7a1`，固定MESSAGE17/18/19全部原字形。`JohnMarketComment.LoadMarketVariants/OpenMarketFromRoster`三市场分支复用已证窗/真实DS人物选择；不以默认69替代选择，其他肖像仍拒绝。`Test-JohnMarketVariants.ps1`exit0：7阈值/3message/每glyph bit/**2150400恢复像素**/65536DS未写/Space忽略/Esc继续。旧614400像素与roster测试仍exit0。

新增`JohnPostedQuoteScreen`消费完整10good报价bank、真实PAT与DATA1 ordinary8F03框，复用cursor布局；ASCII provider全数解析校验并clone后才stage绘图/发布canvas，缺失或长度不对在VRAM修改前拒绝。保持普通框physical240,8、文字256,16，与已证welcome/intro相同，不套SNR的40px偏移。`Test-JohnPostedQuoteScreen.ps1`exit0：**921600 fullframe palette**，word36/8000/FFFF与独立框/逐bit oracle、2缺ROM拒绝。ASCII仅明确synthetic test，未作为生产字库、未接正常Player。source26的有界retained-list后续Session请求被permission denied，未换通道重试，未开始调查；因此跨local90的ReentryPending保持。

纯控制代码只读复核后补异常所有权：nested posted controller已发布经济snapshot时，外层`JohnBuyFlow`必须在任何可能失败的重入计算前同步该单一DS+log引用，并进入ReentryPending；新增`ResumeReentry`只重试资格/商品重入，不重跑数量或append。`Test-JohnBuyFlow.ps1`新增AFTER_PUBLICATION_BEFORE_REENTRY故障注入exit0：公有snapshot已money964/单条good11 log，拒绝重复Enter，恢复重入后同一引用/不追加；原AFTER_BOTH_STAGED发布前故障仍保留旧owner。构造器另核真实JohnBuyEntry资格，初始零钱/无eligible负控通过，空catalog明确拒绝。不能将review提出的“必须十项”误作原资格：partial列表可取消/报价，键盘多方向仍由GoodsGrid明确拒绝未覆盖count。初Add-Type exit1因未赋值internal fault字段warning-as-error，改internal property；随后十项过度guard使market100负控exit1，纠正生产guard（未弱化测试）后原测试与新增断言exit0。

新增`JohnBuyPresentation`将此前独立goods/市场/报价/GRAPH0实物控件串起来，不再只有各自Open测试：实际5方向输入到第10项local16，Enter→真实DS roster选择/市场原窗，147AB Esc→restore→MESSAGE96原框与报价→cursor定位GRAPH0；左右/Enter给NoHaggling或YesShipTable，不跳过船表/数量。不暗抽RNG，明确`GenericPollRequired`只有Goods/PriceChoice为true，MarketWait为false；12个必需ROM字符在构造时完整clone/冻结，缺provider拒绝，未给正常Player装入synthetic字体。`Test-JohnBuyPresentation.ps1`最终exit0：**12次完整frame/3686400 palette字节**与各独立原件控件组合结果比较、5导航键/Space拒绝/Esc继续/取消恢复/Yes停船表/No进讨价、66304经济字节不变。初测试输出count0不能作像素验收：新count断言发现PowerShell `Compare`内置alias盖住自定义function；改唯一`AssertPresentationPixels`名后计数12且全部逐pixel确实执行，未削弱期望或误称早先count0为pass。此测试ASCII仍明确synthetic ONLY，组件组合不是正常Player实际成交或全屏认证。

继续将presentation接到TABLE/数量/成交后画面：`ContinuePostedControls`在Yes之后独立下一render边界开原船表，不把同一个Yes Enter再次当船选择；TABLE restore后把唯一候选rawIndex0或FFFF交controller，gate重选仍回船表。MAIN独立hash与24539/2459F原码确认 **MESSAGE9→8F03→直接592A**，不加C7或第二次YesNo。新`Export-JohnQuantityPrompt.py`/bank172B SHA `0ee6fd9522a995d0e33beb13cb875e9978e301ddf428455aebe6410c9fe79366`；`JohnPostedQuoteScreen.LoadQuantityPrompt/DrawQuantityPrompt`原5PATglyph/noASCII。`Test-JohnQuantityPrompt.ps1`1120glyphbits+框外不变exit0。`JohnQuantityScreen.DrawValue`只接只读value/max而不暴露可修改input，旧1843200像素回归exit0。

presentation的TABLE后绘MESSAGE9并save numeric underlay，quantity digit/slider原画面随输入更新，Enter提交单snapshot后restore并重画goods；数字Esc忽略、0Enter和TABLEEsc sameowner重绘，No仍讨价不误取消。GenericPollRequired增加**可见TABLE**，quantity/wait仍false。联测暴露ShipTableScreen原先把PAT低字节69/52/37错当独立ASCII预取（严格12字provider拒绝）；修正为按双字节token跳过trail，不扩大字模授权。旧船表1536000像素+65536DS回归与集成均exit0。

`Test-JohnBuyPresentation.ps1`最新exit0：**16次整frame/4915200 palette字节**，真实07..11状态→goods/市场/报价/GRAPH0/原TABLE/MESSAGE9/quantity1/成交回goods；两笔完整组件操作money1000→964→919、cargo11+16、两条独立log；船表Esc/quantity0 retain sameowner、源RNGphase合同、旧snapshot66304字节不变。ASCII仍synthetic fixture，不将组件全链操作冒称正常Player实测或原ROM像素已证。早期独立12帧是历史范围，最新16帧覆盖新增4个TABLE/qty/提交画面。正式monitor `work-001a23c7b60ec-3d2`已completed **exit0**：Build163engine/517model/87IDs/487771city+新presentation16frame重跑exit0；实际正常Player259步62帧、每307200CPU+GPU/65536DS/768log均PASS。严格OSscreen仍initial959/return959 **FAIL**，C4negative43242保留；正常Player仍在GoodsPending，不把fixture成交冒称正常career。

继续修复组件发布后异常的画面所有权：`Flow.QuantityKey`已提交但`BeforeReentry`抛错时，presentation用finally在阶段离开Quantity后恢复/释放numeric underlay，不再留着已确认数字框误导再次Enter；新增`presentation.ResumeReentry`只重试重入+goods绘制、不提交经济。联测`AFTER_PUBLISH_RENDER_FAULT`确实抛出、完整307200 underlay逐像素恢复、重复Enter拒绝、money964/单log持有已提交owner；清故障后Resume再307200像素goods相同owner。原16帧4915200之外新增2帧614400比较，未改旧期望。随后正式Build、BuyFlow、BuyPresentation、实际Player62帧、gitdiffcheck串联命令exit0；严格screen959/959FAIL仍如实保留。仅synthetic测试组件，不是normalcareer成交。

上述阶段的未完成边界为历史记录；以下用户新授权与新实测覆盖购买接线部分，不追认旧fixture为正常Player。

### Windows默认ASCII兼容替代获授权，正常Player购买成交接线

用户明确授权：**“实在找不到rom ascii，就用windows默认吧”**。因此在原ROM具体字节未找到的情况下，生产只对所需12个ASCII字符启用Windows默认字形兼容替代；不是ROM逆向发现、不混称1:1原ROM。原PAT中文、GRAPH图形/按钮不换。禁止读取外部BIOS/执行原件/读save等边界不变。

`Export-WindowsAsciiFallback.ps1`使用实际Windows `System.Drawing.SystemFonts.DefaultFont`；本机返回**宋体9pt**（不是自行选Consolas/IBM/DOSbox）。SingleBitPerPixelGridFit黑白栅格按字元measure区域覆盖采样到8×8，沿用现有8×16倍行输出合同。`windows-ascii-fallback.bytes`117B SHA `4b35ce63cfbc1fff42abdce7d31424ddd123097ad202c7210914e7b55ea31077`，JSON保留fontfamily/size/采样/provenance及`originalRom=false`。`JohnWindowsAsciiFallback`hash锁定/clone/只允许space、minus、0..9；`Test-WindowsAsciiFallback.ps1`exit0，11个非空且不同、space空、clone、坏bank/未知字元拒绝、明确非ROM均通过。此bank是获授权的实际Windows字模栅格，不是测试中的synthetic pattern；方法参数历史命名verifiedRom并不赋予fallback原ROM身份。

`OriginalJohnCityPlayer`正常02FB/147AB后现在打开真实购买presentation，正常Update直键数字在Quantity阶段优先于菜单方向/0cancel，GenericPoll只用于goods/price/table。Yes下一render边界开原TABLE；quantity确认在finally把**同一不可变DS+log owner**公布给career，即使其后重绘抛错也不丢已提交经济；TradeLogState/Slot7State/Money读取该owner，回MENU6再退出只合并源时间byte535，不复制旧DS盖回钱/货。再次进交易所从这个owner+旧log建新entry，不重建FF。补port OnGUI的slot7Window分支，修复测试日志中原有port StoryOpen误访问null storyWindow，未屏蔽GUI/未豁免screen gate。

最新正式Build exit0（163engine/517model/87IDs/487771city），`Test-JohnEvent09TexturePlayer.ps1`真实Windows Player **exit0/260walkingsteps/77帧，每307200CPU+GPU**：正常John07..11→港口→交易所→十项商品→实际roster69市场原话→MESSAGE96/GRAPH0Yes→TABLE→MESSAGE9/directquantity1Enter→money1000→964、cargo11qty1、单条log→MENU6→city；真实退出再进入交易所，第二笔local16qty1→money919、两种cargo/两条独立log保留。每阶段65536DS+768log与模型逐byte，7个复访新frame也逐pixel；截图均fresh。原62帧基础新增首笔8帧+真实复访7帧=77。测试第一次exit1因为新增goods阶段在capture yield期间真实Update继续空poll100，原oracle漏算；改按**仅generic阶段**记录的实际外poll数量独立推进同一LCG，wait/numeric若发生空poll则断言失败，没有冻结RNG/换seed/隐藏空poll。

组件只读review另指出Maximum拒绝可发生在TABLE已restore之后，生产finally在Flow仍ShipTable时立即重开，异常照抛，不假装quantity成功；新增保守bit80负fixture验证307200 TABLE完整还原、pollable/同owner/仍可Esc。原所有购买组件、发布后fault/Resume、Windows字模测试均exit0。

### 成交后钱数实绘与跨窗口保留

静态主复核MAIN同hash，原246B7 farcall8894；8894在889A/889E两次call869F，对应两持久页。869F不是单纯money函数，还画日时/status/港口等；本次只接已闭合money子集8787..87C3，**不声称完整信息栏刷新**。DS8BC8实际`%5d\n%5u\0`（初脚本猜第二项%d断言exit1，按真实`2535640a25357500`纠正验证），8BA2控制fg0/bg7；低10000余数firstsigned结果仍0..9999，高商unsigned支持60000。源869F末888B还明确lineStep24，但初次进入其余调用时序仍未完整闭合，不能据此虚称所有text状态完整。

presentation在**正数提交改变immutableowner后**restore数字窗并用`JohnMoneyDisplay`绘40,360与40,400两个40×16 band，24row间隙不擦；同步goodsUnderlay避免Esc回MENU6恢复旧钱。qty0/TABLEcancel sameowner不触发money repaint。即使发布后重入异常，已提交964仍绘而不回旧数字框。正常Player还把这两个已公布钱数band保存在city baseUnderlay，并在真实复访facility图被重画后恢复，故城市行走/窗口恢复不会把964擦回初始图。新增city期望曾先失败`buy-return-city-texture CPU texture mismatch`exit1，证实旧实现确实丢money画面；修正生产持久underlay后原命令Build+实际77帧exit0，未降低任何逐pixel期望。

`Test-JohnBuyPresentation.ps1 -WindowsDefault`现用实际获授权字模跑原有全链与异常测试（默认模式仍synthetic独立回归），两模式均exit0；新增渲染quantity28>max27→0restart/307200pixels、未闭合operator42明确异常且307200canvas不变/0Enter sameowner。money独立4formatcase/307200px/two band+间隙测试exit0。新增成交后实际money在goods、MENU6、city和复访画面的原77帧307200CPU+GPU比较全pass，经济DS/log仍919/两cargo/两log；严格screen959/959FAIL原样保留。

另在授权原件内静态抽取246C2..24879讨价函数与24BA3分支以备继续；现仅分析、未猜实现/未把No当取消，未通过被拒source26的替代通道请求。旧ship-table21关闭identity的重复HEAD失败通知属滞后事件，AgentList已空，不重启worker/不创建commit满足它。

### 场景音乐证据进入可验证路由模型（尚无新音频播放）

收到另会话场景音乐静态packet后，主会话重新读取固定MAIN并验证同SHA、9670/171B0/8609/1B3B6/1B786/1B8A4的代码，而非直接信任外来结论。`Export-SceneMusicRouting.py`10段原码断言+DS8C20实际24B映射通过，导出45B `scene-music-routing.bytes` SHA `030526f417f0cd8f0c03f0786acba33361228f16009dfd79524d2dee9bda4e46`。特别纠正packet中“局部13B表”可歧义：13个culture值实际由**1B3BD..1B3EA指令写入栈locals**，不是DS/文件13B可直接读取的静态table。

新增纯`OriginalSceneMusic`：标题logical3/driver18；六主角海上logical4..9分别driver2/3/4/7/6/5；城CAE<100按ext+21 culture13项映射logical10..14，CAE>=100 logical15；facility真实slot1→19/driver20、slot5→18/driver16，其余slot只继承不请求；return CAE=FF不强切城曲。`Plan`只描述原9670请求决策，外部必须给实际driverPlaying；initword3E4=0 no-op、CA4bit4关闭先记录/defer（源在validID判断之前）、正在播放同ID且8C1F0不重启，否则描述stop command2参数14h与mapped resource/start，不把14h当曲号20。模型不读写DS、不自行播放/生成WAV/运行原驱动，不冒称全部菜单/personsheet间接调用闭包已证明不切曲。

`Test-SceneMusicRouting.ps1`exit0：24driverIDs/6sea/1300port×culture/156其它citycontext/12facilities/**2304request组合**/65536DS不变/init-disabled-invalid guard。尚未把这些逻辑ID接音频输出；D2各曲寄存器timeline/offline OPL/WAV仍需逐曲证据与验证，保持已批准音频链，不拿MIDI/录音/runtime合成替代。未借此绕过John原剧情出港阻挡。

另主会话对D2.MML27866B SHA `dbf29098e4b5c0e3130a8ce367465b20e8d370247b565e4c0752148078403dae`与5个resource目录重算验证，`Test-SceneMusicDirectory.py`exit0：driver18/2/11/16/20共25relativepointer（0保持absent，不错误+entry）与packet绝对offset逐项相等，报告仅写Builds/SceneMusicStatic/directory-audit.json。FMDRV runtime2A2..2D8独立objdump确认AL-1、MUL10、LES资源base、entry地址保存在DX、非0相对pointer加DX。不是听音/曲名鉴定，也未证明全部score opcode可由已有opening-only时间线模型处理。新增C#正式Build163/517/487771city+音乐2304case+gitdiffcheck exit0。

继续复用已验FMDRV结构walker而不冒进生成音频：`Trace-SceneMusicStructure.py`验证D2/FMDRV原SHA、21handler表/b92dispatch/2A2选曲opcode，以MAIN映射最大ID22所触达目录的下一个非空stream起点作**工程读取上界**（不是asset真实长度/全资源目录规模结论），对driver18/2/11/16/20走到第一FF。最终19条非空melodicstream、1783note-token，逐channel count：18=[46,27,36,47]、2=[113,77,76,38]、11=[88,40,89,190]、16=[192,117,109,absent]、20=[144,141,153,60]。五曲第五percussion均null，未套melodic parser到打击乐。19条各删除终止FF的truncation负控都必须拒绝；controls限定实见F0/F2/F4/F8/FE/FF，所有patch相对target列表精确断言并导出原22B metadata/hash，但不把metadata当音色/包络执行证明。原`OpeningMusicStructure.py`自测65922assertions exit0；新五曲结构审计exit0，输出Builds/SceneMusicStatic/structure-audit.json。尚未验证曲目entry tempo/IRQ/volume/repeat/patch state、OPL或PCM，所以**不是新BGM已可听**，不复用opening专有初始化冒称1:1音频。

后续`Trace-SceneMusicTiming.py`进一步独立验证FMDRV select-entry310原码`B078 E8E604 F8`（AL120/call7FB），因此初始tempo120不再只是opening假设。仅在明确zero phase/pending、channel remaining1、enabled/nonbusy/zero execution cost、逐channel第一FF停止这些条件下复用时间线模型，五曲×BIOS countdown1..16=80scenario，304个channel schedule逐event与独立累计duration（0视作256）oracle相同。`OpeningMusicTiming.py`243213assertions、新audit以及postYes controller全exit0。输出timing-audit.json，**不是实际场景入口phase/重复/音色/寄存器/PCM证明**，未接音频。

迟到widget-review报告已对当前`JohnPostedBuyController.CompleteShipTable`与本地原码244FD..24539重新核验：24511 TABLE→24524映射538→24531 call24340→24534 CMP3→24537 JNE24511，gate确在renderer返回之后。故不接受把ShipGate提前塞进TABLErenderer的建议；bit80仍为Maximum保守unsupported guard，不宣称原24340检查。既有2次gate rechoose/取消/atomic publish测试exit0，未因迟到报告改写原行为。

### 讨价入口的有界零报价返回（正常Player，非成交讨价）

沿用此前已保存的246C2入口结论：MESSAGE6→592A(max=posted)，返回0走246BC原买入reentry，不把PriceNo/Esc偷换成直接取消。新资源`john-haggling-prompt.bytes`300B SHA`e6e6d45122d5bac0a60823d52758802c683b442e3079ad195888c2b1f83f5107`，MESSAGE6原18B `9677a69c81319532a1e3a6a3948a934d8138`/9PATglyph；原MESSAGE/PAT身份和导出roundtrip断言通过。JohnBuyFlow新增HagglingOffer输入所有权，JohnBuyPresentation在独立下一渲染边界绘原MESSAGE6/数字窗，正常城市入口已接线；同一Esc不再被复用为数字取消，direct input不抽generic RNG。

只闭合**报价0返回goods/不动经济**：Esc/Space/NUL忽略、37超过max36时Enter重开0、负数同样重开；正报价Enter在确认前明确NotSupported，保持数字/画面/DS+log，仍可`>`清零再Enter返回，绝不编折扣、商人回复或成交。此有界子路径未实现角色skill/floor/mid正报价判断、讨价对话/随机/同意价格购买，不称整段246C2闭合。

新增Prompt测试2016glyphbits/307200clone/corruptbank拒绝、Offer模型66304DS+log不变、WindowsASCII渲染6帧1843200像素/正报价拒绝画面不变全exit0。正式Build exit0：163engine/517model/87IDs/487771city；真实WindowsPlayer沿原07..11→步行→交易继续验证PriceEsc→MESSAGE6→37/max36→Enter重开0→Enter返回goods，**新增7帧、总84帧/260步**，每帧307200CPU+GPU/全65536DS+768log/sharedRNG。随后原两笔实际购买仍1000→964→919/cargo11+16/独立两日志通过，脚本要求7张新offer截图与PASS marker。strictOSscreen仍959/959 FAIL，不混为Texture通过。

本次focus workflow子执行读取讨价静态切片遭`permission denied: ask unavailable (non-interactive): not pre-approved`，命令未启动；主会话没有换壳重放被拒读取，未声称workflow已核实新的正报价分支。上面的有界入口取此前已有结论与现有模型/真实Player验证，不是DOS执行证明。后续正报价原码闭合仍待可用证据/合法读取路径。

收到海航/海战/时间首包后，已新增`OriginalGameTime`、`OriginalSeaHeading`、`OriginalBattleDispatch`有界纯模型，并加入正式`Test-Prototype.ps1`每个Stage的独立进程测试。最终分别283935/2370(+32rawAX)/2776(+63完整scheduler/7跨block中断/65536DSreset)测试通过；回传原码的18branch/18mutation及400个SBB余数独立核验发现首包判闰归纳反转，已按CMP DX,1/SBB AX,AX/INC AX修正末项为%400!=0，来源会话也书面承认原结论错误（未新增读取），非Gregorian修复，团结正式Build及原John84帧/260步回归exit0。具体规则、packet来源、未独立复核原码范围及未接正常海上Player边界见[ORIGINAL_TIME_SEA_BATTLE.md](ORIGINAL_TIME_SEA_BATTLE.md)。没有借此放行原SNR88/89门或宣称全日模拟/战斗伤害完成。

**仍未完成**：原ROM字形复原（现在不是购买接线阻塞）、完整text状态lineStep来源（adapter明确沿用24）、正报价讨价/skill/floor/回复/成交、变更local90后的retained-list价格、鼠标/计算器operators、其它贸易/造修船/补给招募/合法离港/结局/fullinit/简体。严格OSscreen仍initial959/return959 **FAIL**，C4negative43242保留，texture84帧PASS绝不替代该验收。购入链已在获授权WindowsASCII兼容模式下正常Player实测，不等于整条约翰生涯或1:1字形已完成。
