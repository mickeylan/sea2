# 原时间／海航／海战：有界实现与未闭合边界

## 证据来源与权限

本轮消费来自逆向会话default（project esmbktf32zbkl2hqbiwixqshfwcbudp6l6n6w7t2n5ye3mv5gl7a）的跨会话首包：声明只读固定MAIN.EXE，SHA16392e537eff22374047f4a6b59917741faaef411cb4a658f065a38e1e9b4806，55静态断言PASS/FAIL0/exit0。它是来源报告，不是本主会话重新执行的原码断言或DOS运行证明。

主会话本轮未重新读取原件或存档。focus11子执行未收到这份内联packet，外部目录读取遭权限拒绝；没有绕过该拒绝。请求来源会话返回已有原码锚的两次ask均rejected_busy、没有交付任务；随后search连接拒绝。随后来源会话空闲后成功返回已有原码锚（ask session-msg-25728f2107644725d974fce5ef72c3081816fadc0d314fef365e9449e01a2dba，未新增读取/执行）。主会话独立重算18相对branch/18mutation负控、400个SBB余数、256年份/8试探方向，见Test-OriginalTimeSeaEvidence.py及Builds/TimeSeaStatic/returned-packet-audit.json。这是回传原码的算术核验，不是重新读取原件/源身份校验。**核验捕获首包闰年文字结论反转**，已改实现/期望，保留失败信号如下。未从后来海战伤害调查擅自扩张实现范围。

## 已实现代码

### OriginalGameTime

- 532/533/534/535：年索引、零基月、零基日、日内tick；显示年1501+year，判闰用1500+year，二者故意分开。
- **更正首包**：16030原码`83FA01 1BC0 40`是CMP DX,1/SBB AX,AX/INC AX，余数0→CF1→FFFF+1=0；余数>=1→CF0→0+1=1。配合1601A/16026两个JNE返回0，实际条件为`y%4==0 && y%100==0 && y%400!=0`，不是首包声称的末项==0。索引0（判定1500/显示1501）和200（1700/1701）为闰，索引100（1600/1601）非闰；索引0..52中仅0闰。显示1524年的2月仍28天。这也不是Gregorian，绝不换库修复原行为。
- 普通月份天数31/28/31/30/31/30/31/31/30/31/30/31；构造器严格验证普通日期，但中断哨兵单独API按月/日/tick任一>=F0判断，不把它冒充有效日期检查。
- 一天72tick；LinearMinutes只提供线性换算tick*20，不代表现实20分钟、FPS或driver节奏。
- 城市duration按byte加法回绕；天气cadence只提供CAD==0且tick<72且tick%12==0的条件，不实际抽RNG或生成天气。
- CAA..CAD保存/恢复532..535操作为DS克隆，仅复制四字段。没有读取存档文件。
- **没有自动跨日/月/年**：1627B先整日模拟，随后1627F日++，年度还牵涉120人物年龄等owner；缺少完整模拟闭包时不擅自AdvanceDay，否则会漏舰队、天气和年度写入。YearLimitExceeded仅公开year>52，不伪造写3EA或ending。

### OriginalSeaHeading

- 0北顺时针八向X=[0,1,1,1,0,-1,-1,-1]、Y=[-1,-1,0,1,1,1,0,-1]。
- 仅CAE==FF且heading!=8允许试探；依次h、(h+1)&7、(h-1)&7，首次成功即返回，三次失败才调用blocked回调。三个31728调用后的JE同到31A3B，**AX==0成功**；TryReturnCodes明确倒转为bool成功语义，32rawAX组合测试，避免把非零当成功。
- 回调必须负责真正速度／亚格／碰撞及失败回滚；此模型不移动真实坐标、不写原heading、不套城市dist1..19 side-slide、不把2160/1080/720混当像素宽度。
- 未接John正常出港；原slot3 SNR88/89门保留，未强设crew、补给、flags或eligible。

### OriginalBattleDispatch

- 只实现FE58..FE8B的一个有界调度block：固定10轮，每轮4entry；任何FDB8回调返回0立即终止，不能增加tick；40次都完成才tick++。
- 进入tick>=63时不派发；ReachedTimeLimit只表示时间门，不代表血量胜负，不把63称63回合/63天。
- callback是FDB8资格／链节点推进的调用，不保证真的行动，更不是每船每轮必动。
- 已返回的FE3A EB4F→FE8B、FE90 72AA→FE3C证实每tick先重置四entry，非仅入口一次。新增RunUntilTimeLimit在每个block前调用reset，ResetEntryPointers克隆DS并复制97E0+8*i的word0→word2。新增63个完整起始tick schedule/7跨block中断与65536DS字节写界测试。9BFB实际写入、玩家菜单回调和战后清理仍未实现。炮伤、命中、登舰、单挑、战利品、遇敌触发均未实现。

## 验证

- `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-OriginalGameTime.ps1`：283935断言exit0（含400个CMP/SBB/INC余数oracle），53年日历、byte索引全域闰年、65536duration组合、65536weather组合、中断哨兵、131072保存恢复DS字节比较。首轮测试脚本因Add-Type动态assembly.Location为空exit1，改为单次源码合编后通过。后续Test-OriginalTimeSeaEvidence.py第一次exit1/AssertionError ax==int(remainder==0)，证实首包期望错；按原字节修正生产逻辑及测试期望，并非削弱测试凑通过。
- `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-OriginalSeaHeading.ps1`：2370检查exit0，64方向试探mask、2295城市拒绝组合、stop8、八向表、失败回调次数；另32rawAX模式通过。新增测试初次exit1/找不到类型[Func]，原因PS不识别ushort别名，改System.UInt16后通过，不改期望。
- `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-OriginalBattleDispatch.ps1`：2776block exit0，63tick×41种中断位置及193个时间门；逐call检查entry顺序，最后一次中断亦不得加tick。
- 正式`tools/Test-Prototype.ps1 -Stage Build` exit0，163engine/517model/87textID/487771city；新增C#在团结Windows构建中编译。

## 追加：头节点终止／结果分组／驱动等待（不填伤害公式）

消费来源63+8及49静态断言追加包，未新增读取原件。此前首包判闰错误已由来源书面承认并更正，迟到的旧“余数0返回1”回复不可覆盖当前已校正代码。

- `OriginalBattleTermination`：按A35E只查97E0、97E8两头，D52C的word0非0/byte2非0/node bit40清才active；第一头失效优先，不为了测试第二头去解引用坏指针。既有9BFB非0直接原样返回。失效非玩家4、玩家5，bit40时分别减2到2/3。DS模型仅读不写；对无证据的null node/object拒绝，不能发明空链判负。`Test-OriginalBattleTermination.ps1`270599断言exit0（196608active组合/4096优先组合/255已有码/65536DS不变）。此API只描述A35E来源，**不声称所有code2/3都来自头失效**：FA33/FB7C等另有写码路径。
- `OriginalBattleResultRoute`：106C0 raw表`340871093408a70934087b0a34087b0a3408a709`，逐word按CS0FEA相加核对10目的；code8前置gate，1→10811，3/9→10847，5/7→1091B，其它<=9→106D4，>9公共尾。保留source entry分组而不命名胜败、发奖或抽音乐。11004的3EA==0仅是能进入清理/重建序列的必要门，不宣称清理一定成功。256code/65536exit gate测试exit0。
- `OriginalSeaWaitCounter`：AL非0设置word126/BX并清byte123相位；AL0仅读；每次IRQ相位+0x35，仅进位且remaining非0才减1。3147258断言exit0（256phase×4remaining×1024IRQ、255非0AL命令）；初始相位0/count1的第五IRQ才归零，poll仅读绝不能减量。没有执行driver/中断，也没有推固定ms、FPS或PIT频率。
- 已把三个新suite纳入`Test-Prototype.ps1`各Stage，Static完整exit0；这些新类不依赖Unity且不会自行修改正常John/海上runtime。

**火力上界更正保留**：追加包最初把D9DE误称1..50，来源随后撤回；D95E近战才clamp1..50，D9DE为`max(1,min(rawDamage,50+rand(u8人物25>>1)))`。当前没有实现这两个producer、E735完整damage消费者、CDCD、经验、退出关联解除或奖励，因而绝不将两个clamp合并或把局部扣值冒充全动作。海战六向错列格也不同于海航八向，目前未把两者共用移动算法。

## 追加：天气位组合／恢复尾与补给算术

消费后续53/40/50断言的三份来源packet；这些计数仍是来源声明，主会话未新读原件/存档。独立执行以下表达式与字段模型验证，不以packet PASS替代海上runtime证明。

**CAA..CAD补正**：它们不是纯save镜像。19717日尾主动把CAD设0或CB0 bit80时设24，并清CB3 bit80、byte2E18++；原SaveClockFields/RestoreClockFields只表示已验证的四字段复制操作，不能据此断言没有其他writer。本轮新增纯值NextDayStart/EndDayFlags/IncrementDayCounter，不擅自执行缺失的195B6/19648/196EF日尾副作用。

`OriginalWeatherBits`实现1A011的有界组合：低nibble非0时CB1=(old&3F)|(t1&C0)，不抽常规随机；正常分支严格rand2/rand3/rand5，以LOW8(delta<<3)加t1&F8后mask38和强度min7组成。CB2=t2。CommitState保留高半字节并置state|40；AfterFirstDisplay清40置80，日尾仅清80。TryRecovery只给已证明恢复尾的predicate：bit80无抽数抑制；state1抽8、state2抽20且template低3非0、state3抽30，state1/3在r0或CB1 bit80清才可恢复。**此函数不是全state handler**：state1损伤、显示/8067/9888、1988C移除、模板资源加载、同次恢复后19A99新准入都未实现。不会early-return伪装已完成整个天气owner。

`Test-OriginalWeatherBits.ps1`439937断言exit0：65536 abnormal XOR等价式、7680普通三抽组合/准确2-3-5顺序、daystart0/24与counter byte wrap、三种恢复尾完整随机范围、bit80抑制不允许随机回调。没有按现实秒数调度。

`OriginalSupplyArithmetic`只实现19056/19109/19016的无副作用字段算术，不命名word0/word2为水粮：需求=LOW16(ration*destinationCrew)/divisor+1，divisor由1005&18为0时100否则200；C0也需求1。有source库存扣min且不足不补欠额penalty。source状态使用source人物1C，signed除法截0、clamp0..100；无source状态减min16。低state<20减员保留IMUL lowAX→signed16→signedDIV100→+1的unsigned-word min，包括极端wrap，不无限整数化。

`Test-OriginalSupplyArithmetic.ps1`3027969断言exit0：256模式按原CMP/SBB/AND CL/ADD位算式核divisor（不是356）；需求LOW16/stock边界；393216状态组合；1310720个低state×全crew组合。随后继续新增`OriginalSupplyPass`单10槽pass：克隆输入/结果，按slot0..9逐条（flag&30==10），有自己的资源先用自己，否则重新扫描第一个有资源有效source；扣减立即对后续选择可见，不预分配、不按最大库存、不多source补欠额。需求crew取destination，扣资源/状态/captain/低状态减员归source。无source才penalty当前destination。测试256flag、先借后耗尽、own-first、只一个source、两个缺资源pass的state35→19→3/crew100→98→81、输入与getter clone全exit0。数组slot身份固定，未适配真实DS/逐resource整个owner发布。仍未实现双pass全舰队DS发布、bit10/20发生门与同日额外消耗/减员、末尾资格/3EA19。不能把helper/pass测试说成完整195B6或全日DS一致。三个suite已加入正式Test-Prototype各Stage。

## 追加：state1单船损伤与5DEB字段清理proposal

消费来源43静态断言包（仅来源报告，未在主会话重新读原件）。focus14执行worker空响应失败，主会话自行实现并验证，不把workflow blocked当完成信号。

`OriginalWeatherShipDamage.Apply`仅单9B slot：1005&18免损或slot8&30!=10时不抽数；其余每条固定rand2一次。先signedDiv(100-captain1D,captain24/5+3)+1转u16/min10，再加rand2，descriptor10 bit40清则乘5。依序slot2扣D，slot5/4扣一次算出的half，slot3以unsigned word(old3-1)与type1>>2做max再写低byte，slot2再min(slot3)。**old3=0得到FF，不做饱和0**。输出克隆，不扣crew/cargo，slot2=0仅给RequiresSinkingHandling，未偷跳对话/roster/清理。没有CB3 bit80免损门，因为它只抑制恢复，非损伤。

`Test-OriginalWeatherShipDamage.ps1`2781195断言exit0：全256×256人物byte/2draw/2descriptor组合（正常能力之外仍按源word截断算式而不clamp能力），65536old3/type边界，65536mode/flag组合、每有效船一次rand2、字段写界/clone/沉没handoff。该测试是packet算式的独立表达式oracle，不是完整state1副作用证明。

`OriginalShipRelease.Prepare`给出5DEB的独立slot9/detail30/descriptor22字段proposal：保留slot7，slot2..6FF/word0零/slot8零；descriptor0F=FF，10/11/12word/14word清；detail word0/2/4/6/0A清、5cargoIDFF和qty0、captainFF/state1C/1D零。重复写detail8=19再32，最终**detail8=32、detail9原样**。其余不整record归零。PreviousCaptain/RequiresCaptainDuty6显式交caller，不伪造roster移除或擅改人物。已释放captainFF属未证前置，拒绝。15616recordbytes/256pattern/克隆及重复offset测试exit0。

**尚未接通**：十船损伤循环/主角沉没99F2+3EA18并立即退出跳过恢复；非主角普通分支临时rosterFF后恢复（最终人物仍在roster、duty6）与特殊19849永久解除分支，不能合成一个remove方法。前者缺失captain搜索index30行为也未当支持路径。两新suite已纳正式Static/Build；模型不等同实际海上Player、完整5DEB调用发布或整个weather handler。

以上是可编译纯模型，不是海上航行／海战Player闭环。约翰已有84帧纹理门和独立OSscreen959/959 FAIL仍须分别保留。不得以这些模型测试宣称合法首次出港、全世界时间系统、战斗伤害系统或1:1模拟完成。
