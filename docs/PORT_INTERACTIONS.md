# 港口交互接通清单

当前优先级：入城玩家与港口信息 → 酒店、商店等普通入口的进入/显示/对话/退出 → 详细业务；暂停新增海上模型和孤立业务核心。此清单不是完成声明。

## 最新试玩修复与跨会话证据边界

- 已修复正常Player四方向两帧：授权CHAR的John记录5120字节，方向上0/右1/下2/左3，phase XOR0280；初始C80不变。独立8200断言（8192遮罩像素）通过，正常Player94帧260步CPU/GPU回归exit0。
- 已恢复原1BA8F..1BADE空闲分支的6269(FFFF)：不按方向键仍更新活动路人，保留碰撞、共享RNG和玩家位置；模态期间不更新。实际Player32次显式及4次正常Update空闲poll，4名动态路人移动、完整307200CPU及RNG对照通过。沿现有0.14秒现代输入节奏，不宣称原PIT时序或保证每处阻挡自动解除。严格全屏959/959差异仍FAIL，不掩盖。
- 后续收到来源会话 `esmbktf32zbkl2hqbiwixqshfwcbudp6l6n6w7t2n5ye3mv5gl7a/default` 的五批静态包（188/31/36/54/57断言）。**以下仅待独立核对线索，不是本会话已验证事实或读取授权**：日推进16275→71F0及1627C→1B2BA→19717→19648/196EF；预约仅record+11递减、+10为状态；MAIN文件DS初值不等于新游戏完成状态；菜单为DS far表间接分发；槽位表A612而非A616；设施2主MENU16六项、MENU17四项子菜单；入口日程双闸门与随机事件分支；随机事件初值可达性仍未闭合。
- 这些包不能替代酒店/商店正常场景或首屏字段验证。当前普通入口与完整信息栏尚未接通，不能借模板数值、通用店铺背景或强制资格伪装完成。现有Appointment代码已具备无预约/等待/结果门控及5/85除数，包未显示需要立即反转现有门控；日尾尚未集成。
- 最新focus只读复核在工具启动前被权限层拒绝：`permission denied: ask unavailable (non-interactive): not pre-approved`，无命令退出码。未改换机制重复读取MAIN，未将此workflow的completed包装当作原码已核对。需要恢复此范围只读检查能力，或提供已授权且带原字节/来源清单的本地869F/入口画面证据后，才能继续忠实接入；新跨会话文本本身不扩大授权。

## 新到港口面板与设施包（未独立复核，非实现依据）

来源仍为上述跨会话发送者，不是直接用户指令。报告计数109/105/132/270/184/191均为发送方自报；本会话没有据此宣称测试通过，也没有新增银行或付费信息业务模型。

- 优先核查线索：DS A59E 的12条9字节矩形；最后四条据报位于VGA X618..639、Y72..392，对应A612[12..15]与MENU 1A/1B/1C/2E或11D。命中函数的调用者尚未定位；原版坐标与当前逻辑画布映射、边界归属、正式文本、菜单恢复和禁用位仍须独立确认。不能仅画四个可点区域就声称功能接通。
- 其余待查线索：slot3..11菜单分发表与重叠表；slot7的DS2A26二十条22字节建筑记录、类型子菜单18/19；slot5子菜单37；slot8余额12B2/12B4与存取借还；slot4市场指数；slot11付费50的四项信息服务。业务名称、文案与可达性仍未经本会话核定。
- 后续200断言包同样未独立复核：slot6 MENU1据报为日程预约及100付费查询；slot9 MENU5据报操作5CDE(AL)=8248+14h*AL的20字节记录，不应直接等同现有船员雇佣模型；2E57二十字节据报为该记录族索引而非船槽。线性扫描八处写者不排除间接寻址写入或运行期装载，不能仅据此宣称完整普查或80..89不可达。37BC/3722参数顺序仍未证，禁止照猜测公式实现经济写入。文件模板D5E等全0同样不代表完成新游戏状态。正式文案未知，未据此添加普通设施假场景。
- 警戒：发送包中“处理函数范围内出现写入”不等于该入口实际经过写入；共享尾与宿主帧必须按控制流核对。DS文件模板全0不等于完成新游戏的初值；不得用所谓初始余额或主角字段覆盖现有生涯状态。存款/还债未初始化栈的说法只是待查异常，不自行补规则或模拟任意栈值。
- 最新285断言包仍未独立复核：撤回旧B07E dispatcher28547（据报落在28545指令中间），实际由284AB内B07E前三项分发；slot3补给浏览器与BDCC矩形、5D36载量只作待查线索。包内数量上限同时写“min”和“商<=free取free”，两者数学上相反；4684返回索引idx>>1与四列矩形亦未闭合，5D36后半未读完，不采用其完整载量/经济结论，也不把无money写的扣减直接叫卖出。
- 音乐报告所指出的事件认证缺口已修复：Render-PortSceneWav每次从已验证D2字节目录重新有界walk，逐项比对整个事件列表、摘要、跨度、重奏指针；不只相信旧JSON的source SHA及patch。持久六负控拒绝opcode/patch/operand/duration/restart/directory篡改；新repeat命令exit0，三WAV哈希均未变。后续已用获授权FMDRV只读固定SHA字节核对B6E..B91：current stream pointer为0则在B87返回、早于两个倒计时递减。OpeningMusicStream以None表示真空指针，不造第四声部；新增256组空指针状态不变断言，selftest共68497通过。resource16/slot5首遍2751104样本SHA7a3a13f5588cacca10fc8529938281fb1459e6d4851643e530a8a347bc47e44f，一次重奏5501548样本SHAdfd9b27249e735cc2eeca19901753dbe298d3c9a4ef25e20803b8d1d0070cfb9；与原三曲合计四曲两个命令exit0、负控/确定性重放/静音负控均通过，原三曲哈希不变。真实入场/重复控制仍未验证，未集成游戏音乐。
- 发送方修正：28C30近调用目标应为28A7B；关键指令优先核对原始字节，不能依赖其反汇编器漏指令的列表。段偏移仍先转换为image，禁止再次错加FEA0。
- 本次focus右菜单原件复核仍在启动前拒绝：`permission denied: ask unavailable (non-interactive): not pre-approved`，无退出码、无读取。未换机制重试，未改正常Player。需工具层恢复既定范围只读能力，或本地含原字节和来源清单的证据包。

兼容系统/F10退出已通过实际Player方法驱动的模态、取消、生产退出路径验证；不是原版四菜单。默认Static现含1536条ConfirmationKeyboard断言、exit0。原生Windows按键试验exit1：`Owned Player lost foreground; no input sent`，不算按键实测通过。音乐离线验证已增加三曲“一次真实重奏”：`python tools/Render-PortSceneWav.py --repeat-once`及原首遍命令串联exit0。标题18重奏1352tick（跳过96tick前奏），John城市11为4623tick，slot1资源20为6144tick；各四路FF仅执行一次，保留连续寄存器/音源状态，原首遍寄存器前缀不变。三份WAV均通过确定性native重放、全key-on移除后PCM精确零、准确采样数；新WAV前缀与旧首遍逐样本相同（末2个重采样边界样本单列）。另3个负控拒绝错指针、紧缩首音符及异步时长。仍是显式诊断初态/假定repeat启用、停在第二FF前的有界证据，不是原运行捕获、无限循环、酒馆三声部或正常游戏BGM接入；不能用整段WAV循环代替。

## 贸易卖出状态链与货物绘制（最新，尚非Player接线）

- 固定MAIN SHA只读直接核对 image24DBF..24F91、24C01/24C6E/24CEA、FEA:2DEA=image12C8A、B6BC=image1B55C，未执行原件/读取save/cache。`JohnSaleFlow` 实现：有效船bit30==10（不凭bit80删船）→只保留ID!=FF的有货船→AX82原行映射→货槽ID<46稳定压缩→数量初0/CWD库存上限→成交→同船重列；货物取消回船名单、船取消退出、卖尽MSG15等待/796D后重建名单。无有效船直接退出，不凭空显示无货消息；ID!=FF和ID<46不是同一判断。
- 成交沿既有 `JohnCargoSale` 实时三次价格/市场更新；DS与原768字节日志组成单引用发布，不调用买入日志追加。发布前故障保持原owner，保留已确认数量且仅Enter可重试；qty0也按源重列，不套买入取消规则。`Test-JohnSaleFlow.ps1` exit0，203521断言：全部256状态字节/1024舰队mask、货槽映射、数量越界重输/零/部分/卖尽/取消、写回和日志不变、故障重试。
- `JohnSaleCargoScreen` 复用已校验原GRAPH22与十种已提取商品原名，新增原MAIN AE79标题/AE96格式 `%10s   %5d %5d`、8个PAT字形296字节包 SHA `6645fdb480bb29e920a59ff7689ad6d56e9faa5e4d804b58aefaddb3ffcf02cd`。实际只读提取MAIN和1.PAT；探索GRAPH25仅只读解码确认，未当作卖出背景使用。B6BC的BX16h指原GRAPH22，并非24CEA设置文字光标的AX19h。
- 原400行坐标GRAPH(104,136)、标题(200,144)、行(184,160+24r)经现有480行画布顶部40行适配：实际逻辑位置176/184/200+24r，不是窗口像素。初稿及初测曾漏此40行；复核现有原版适配后修正，旧oracle在pixel87144明确exit1，再纠正测试坐标域，未放宽像素断言。`Test-JohnSaleCargoScreen.ps1` exit0，24883200调色板像素比较，31货槽mask/80选择、原PAT独立投影、signed数量、未知商品在写VRAM前拒绝。测试ASCII为明确合成fixture，生产继续使用用户授权的Windows默认兼容字形，不伪称原ROM。
- 两测试已加入默认Build。**尚未接正常MENU6 index1**：AX82船TABLE(type2)不能冒用买入type4标题/宽度；4684输入、名单清理/背景恢复、共享poll/RNG与Player数量键路由仍须接通验收。此轮没有用自动选船或强制资格绕过这些缺口。跨会话新增设施2类型/数量/改名证据尚未独立核定或写为完整业务。

## 设施1第五项 callback0 补齐

- 新 `JohnFacility1ServiceGift` 对应 image26941，不是消耗库存的26A64。固定MAIN SHA只读再次核对真实分支及5CCE：记录基址为DS7F8C、90条×7字节；5CCE是函数，不能当数据基址。按记录6的bit80清且bit20置顺序生成DS538映射；无候选MSG138，取消不改业务字段。
- 681C展示返回后读取记录5，gain=byte5/10+1，必经MSG139。接待者记录12的高两位类型>=2才gain翻倍、显示[13A,13B,13C,13D,13E,13F,140,13B][record6&7]，且在该消息返回后清CB040。类型0/1既不显示额外消息也不清CB040。490B返回后重检当前CB040，清时关系加gain上限100并置40；置时不加。不是无条件清标记或入口快照判断。
- 接到 `JohnFacility1ServiceFlow.BeginServiceGift/FinishServiceGift`：沿原RecordDisplay→callback→796D→菜单，同次入口不再收费。连续四业务fixture保留前三项的库存/预约，callback0关系90→96，钱始终90；不消耗库存、不改钱、不凭空加入新物品。
- `Test-JohnFacility1ServiceGift.ps1` exit0，131328断言覆盖4类型/256数值/8消息组/入口与等待CB0组合、90行顺序、全部256候选flags、全DS写界限及重复等待拒绝；组合测试34424335断言exit0。已纳入默认Build，正式Build exit0。**这是DS结果端口及组合验收，原681C展示/消息资源与普通Player设施1仍未接通**。小游戏和设施2跨会话报告保留为待独立复核证据，没有冒充已实现。

## 设施1菜单渲染及高清适配（覆盖下文历史缺口）

- `JohnFacility1MenuScreen` 已实现MENU0F六行、MENU0E四行/压缩成原code2/3两行、MENU0D三行的原PAT菜单、居中、原帧/阴影、选择XOR7、禁用覆盖、上下循环、不跳过禁用行、禁用Enter拒绝、Enter/Esc/0精确恢复。不是固定套用MENU6的宽高；宽度来自实际最长原字节行，行数来自实际行映射。
- 本轮固定MAIN SHA只读静态核对（文件偏移=image地址+5200；不能混用旧导出器的其他地址域）：27755、272F9、27408三个调用均AX003C/DX0068；FEA:B5CE=image1B46E调用image14364。14364先取最长行宽、窗口宽+4字节、高24*(行数+1)，1387A输出16高文字带/24行距/disabled A14C；13278选择带保留高bit。6A67逐列重置源0280、OR AH04调用063E→0572→0186/01D6，模式04转换为00，低三planes OR stipple、高plane AND反stipple；mask1像素置7，**不是XOR或删行**。这是静态源码证据，不执行原EXE，也未运行模拟目标指令。
- `Test-JohnFacility1MenuScreen.ps1` 独立tile/原字节光标/PAT投影核对61132800像素：4种菜单变体、全部92种禁用mask、15种Enter回调行、循环/禁用/退出还原。组件通过，**普通设施入口/背景、消息追加、portrait、业务分派与mouse/RNG接线尚未在Player验收**。
- 用户新增要求：现在起考虑高清化，界面/尺寸不可绑定实际窗口。`GameViewport` 分开逻辑画布、物理窗口、源纹理分辨率；原版坐标只属于source adapter。前端640x400、城市640x480都经同一等比留边变换，名字overlay共用变换；支持整数放大/连续缩放与屏幕→逻辑输入反算，黑边/右下exclusive边界拒绝。未来高清替换图不应改变业务命中坐标；此轮没有伪称已有高清美术。
- `Test-GameViewport.ps1` 471604断言，10种屏幕尺寸（含1080p/2K/4K/超宽/竖屏/小屏）×3逻辑尺寸×2策略。原窗口不固定：`Test-Prototype.ps1 -Stage Smoke -ScreenWidth 1920 -ScreenHeight 1080` exit0，原27张截图fresh且PNG物理尺寸逐张符合1920x1080；默认1280x800 Smoke也exit0。不是截图内容/原生输入/IME的全面验收。
- 最新正式Build exit0；正常John实际94帧/260步纹理CPU+GPU回归exit0，三笔采购钱884与DS/log/sharedRNG保留。严格screen仍initial959/return959失败，未降低此门槛。

## 设施1原资源与渲染前置（历史步骤）

- 在既有六文件只读授权内，`tools/Facility1Resources.py export` 实际只读取并校验 MENU.DAT、MESSAGE.DAT、1.PAT；未执行原件，未访问 save/cache。独立包 `Assets/StreamingAssets/Facility1Resources/facility1-resources.bytes`：8184 bytes，SHA256 `40ad60696768b6485ed734391d0aacdb1ad0eda7c2e6f75af975affc41cc5c7e`。
- 包含菜单0F/0E/0D/0C/0B/0A/2C/2D、26条原消息、186个原PAT字形。保留完整菜单头、所有行（含显式退出行）、空格、源NUL与指针；没有擅自译名或用现代菜单代替。特别是MENU0C原记录四行，不能把三个业务callback误作只有三行资源。
- `JohnFacility1Resources` 是固定SHA、克隆保护的团结可编译读取器；文本投影去掉源末尾NUL，含格式参数的消息不允许走PlainMessage。未提取的ID直接拒绝。
- 两套Python本地校验通过：合成98/16断言，独立真包34记录/186字形。`Test-JohnFacility1Resources.ps1` 对照manifest逐字节验证，再将141..145五条赠物消息的原PAT通过现有ordinary-message frame渲染，以独立字节光标/位图投影核对1536000调色板像素。已纳入默认 `Test-Prototype.ps1`，本轮正式Build exit0。
- 这只是原资源与现有绘制原语的组件验收：24行距是明确fixture，尚未证明设施调用时继承行距、消息追加/清屏、portrait与各菜单保存/阴影/禁用区域。**普通Player设施1仍未接通**；不能把这五帧组件结果当整店可玩。

## 正常 John Player 当前边界

| 设施 slot | 已接通 | 未接通 |
|---|---|---|
| 0 | 首访剧情；普通 MENU6；买入原价两笔；零报价返回；退出/复访保留钱货日志 | MENU6 index1..3；正数讨价；买入阻断消息；禁用项；特殊欢迎；local90 retained-list |
| 1 | event09 23页、加钱、剧情字段 | 普通设施业务 |
| 2 | event11 四次等待和 FA 写入 | 普通设施业务 |
| 3 | event11 后 0088/0089 剧情阻挡 | 原生 MENU9 和实际普通业务，不能强行放行 |
| 4/5/6 | 城市入口已存在 | 设施身份和业务分派未闭合，不猜名称或交易规则 |
| 7 | 07/08/10/11剧情对话 | 普通设施业务 |

代码锚：`OriginalJohnCityPlayer.cs` 的 `TryCityStep`、`BeginNormalTrade`、`TradeKey`。MENU6 非买入目前只记录 `JOHN_TRADE_CALLBACK_PENDING`，不能把四项选择控件测试当四项业务完成。slot4/5/6没有业务分派，亦不能把成功步行/音乐映射当入店完成。

## 实施顺序和验收

1. 闭合现有交易所四个 callback、正数讨价、拒绝/返回菜单路径。先核原码合同，再修改经济规则，沿用单 immutable DS+log 发布。
2. 普通设施1/2/7及4/5/6：确认入口身份、剧情拦截、营业/费用/退出、菜单分派；按业务逐个接真实 Player。
3. 原生港口 MENU9、补给/招募与相关造修业务：先保持剧情阻挡，再测试合法业务资格。港内阶段不借机扩海上。
4. 每项至少验证进入→导航→对话/输入→取消不变→成功单次发布→返回→复访；有失败门时验证失败后仍可继续操作。每次经济发布检查全65536 DS及768日志、共享 RNG 和恢复画面。纯模型/组件 fixture 另列，不代替正常 Player。

不得强造 eligibility、人物、crew、供应、剧情位或离港许可。不得凭菜单文字猜成交算术。原件仅既定只读白名单，禁止存档/cache/执行；已拒读取不换工具重放。

## 本次接续基线（未新增港口功能）

`Test-JohnHagglingOffer.ps1`、`Test-JohnTradeScreen.ps1`、`Test-JohnBuyPresentation.ps1 -WindowsDefault`、`Test-JohnHagglingPresentation.ps1` 均 exit0。包括原价两笔模型 money919/两cargo/两日志、发布异常不重复扣钱、TABLE恢复、正报价明确拒绝及报价0返回。组件测试不证明正报价或其它设施完成。

既有正常 Player 门为260步84纹理帧；严格 OS screen initial959/return959 FAIL仍独立保留。Windows默认ASCII是用户授权兼容，不是原ROM。

## 已消费港口合同，新增业务核心（尚未接界面）

来自逆向会话turn396 `rea-port-menu6-sell-cargo-live-pricing-20261204`：27项源锚/算术为来源报告，不是本会话重新读原件。`JohnCargoSale`实现24C88卖价（外来货sector[2*id] signed base/100，本地产物ext18 signed base/200，均返回LOW16）、显示行→原cargo slot映射、signed数量上限、DWORD加钱、扣货及清空ID。市场第一次降本group后第三次重新取价，再用LOW16乘积/1000降全部10组；不能缓存成交前价。id!=FF有货门与id<46显示门分别保留。数量0仍生成重新列表proposal，不误作退出，不追加买入日志。未新增直接随机抽数，不宣称传递输入闭包零RNG。`Test-JohnCargoSale.ps1`1048611断言exit0，覆盖786432 signed价组合、1005→991跨spread边界、quotient65536→LOW16=0、双重降组、signedmax/DWORDwrap/除数回绕拒绝及全DS写界/clone。当前没有rendered卖出或normalPlayer成功卖出声明。

来自turn397重发已有turn395 `rea-port-positive-bargain-existing-evidence-resend`：本次重发无新读取/验证，21静态断言仅来源报告。`JohnHagglingDecision`实现246C2报价决策：底价是LOW16(P*word(19-rank))/20，非宽乘积/20；T=P-(word(P-L)>>1)。报价≥T接受玩家价；差T-L为0/1时MSG0B重报价；其余MSG0C显示的counter不是最终价。先查持久actor.bit01捷径，否则5CEE首个duty4覆盖actor，再查bit02，不能选后面的合格人物；MSG353两条介入路径均出现，最终MSG354发布L，仍须96/选船/数量才能实际成交。actor跨重报价保留，报价0退出，无经济DS写入。`Test-JohnHagglingDecision.ps1`33619980断言exit0，全65536价×256rank的LOW16 floor/T与首duty4/持久actor/两种介入/重报价/0返回/全DS不变均覆盖。该核心未替换正常Player正报价拒绝：响应资源/渲染等待/最终价传入244FD尚未接，不宣称讨价可玩。

MENU6 far表原16B `494ED91F2F50D91F2653D91F3F55D91F`：index0 24BD9买、index1 24DBF卖、index2 250B6、index3 252CF（后两项业务尚待闭合）。这些是稳定原index，不过滤禁用项改号。新增两套港口核心测试加入正式Test-Prototype，Build exit0。focus16子执行定点资源读取曾被权限层拒绝，未换壳重试；随后向用户明确询问固定六文件只读提取并获答“允许只读提取（推荐）”，见下节。

## 重新授权后：原版消息资源及成交后阻断交互

用户明确允许只读 F:/test/DHH2 的 MAIN.EXE、MESSAGE.DAT、MENU.DAT、GRAPH.DAT、1.PAT、2.PAT 用于港口资源，仍不执行/修改原件、不读save/cache。本步实际只读MESSAGE.DAT及1.PAT，固定身份后导出0A/0B/0C/15/1A/1B/1C/353/354九条原文与51 PAT字模；`john-port-messages.bytes`1806B SHA `a2fdc8da2149f0c2445e72c023a6dfe0f51adf614f6c253eb519a4dab1ff44c1`。原始中文不替换，%d按signed16、%u按unsigned16；bounded renderer不含源NUL。

`JohnPortMessages`冻结/校验资源，`JohnPostedQuoteScreen.DrawPortText`复用已测8F03原框/排字。正常`OriginalJohnCityPlayer`已给购买presentation安装真实消息provider。`JohnBuyFlow.CompleteBlockMessage`及presentation将成交后BlockMessagePending绘成原1A/1B/1C；等待Enter/Esc/0（Space不推进、无generic poll），恢复已更新现金的underlay并交回MENU6，不再停在无响应的pending。已提交DS+log不变，不重复购买；retained-list变化仍保留原拒绝，不偷偷refilter。

`Test-JohnPortMessages.ps1`exit0：独立组件fixture money36→0真实调用已有购买提交，随后原MESSAGE1C→Space忽略→Esc关闭/restore，三帧921600pixels比较、单日志、同immutable owner及fixedhash/printf/corruptbank拒绝。它验证组件交互，不冒称正常John真实钱耗尽路径已实测。初次入买的阻断、新正报价对话流/最终价244FD、卖出列表标题/格式仍需接线。

本步正式`Test-Prototype.ps1 -Stage Build` exit0（含两套新业务核心及portMessages组件），随后正常`Test-JohnEvent09TexturePlayer.ps1` exit0：既有260步84纹理帧/全DS+log/钱919两货两日志不回归；strict screen仍initial959/return959 FAIL。该历史节点没有把核心决策测试包装成可玩卖出/讨价。

## 后续实际接通：接受报价与MSG0B重报价

`JohnBuyFlow.EnableSimpleHaggling`显式允许已闭合两个分支：q>=源T→原MSG0A等待；q<T且word(T-L)为0/1→原MSG0B等待后重新MSG6/初值0报价。rank从实际人物/当前港口所属及主角14B记录0D读取，不给测试造能力或折扣。MSG0C/353/354介入分支仍在确认之前明确拒绝，保留可编辑数字/报价0退出，不省略辅助人物或伪造整段讨价完成。

接受报价不等于成交：MSG0A之后直接原MESSAGE96（signed%d协商价）再到原TABLE，不新增YesNo或跳船；TABLE取消/数量0保持同DS+log owner。`JohnPostedPurchase.MaximumAtPrice/PrepareAtPrice`、snapshot单引用发布及controller携带同一agreedPrice，使容量/钱数/市场冲击/交易日志均用实际协议价，而非偷偷回原价。普通原价入口仍调用同核心原价参数，各原测试保持通过。wait/数字不加generic RNG，TABLE仍实际poll；正常Player已启用此有界路径。

`Test-JohnNegotiatedPurchase.ps1`加入正式Test-Prototype：原价36，报价34→MSG0B→重新0；报价35→MSG0A等待→MESSAGE96→TABLE max1000/35=28→数量1→钱965/货11/单日志35。三次307200像素比较、谈成前后到数量前owner恒等、TABLE取消和qty0不成交均exit0。它是组件fixture，另有下述正常Player实测。

`JohnEvent09TextureValidation`在已有真实两笔购买后继续第三笔，未改钱、rank、剧情位或crew：选择重入初始row0的good11，PriceEsc→原MSG6→输入35→原MSG0A→原MESSAGE96/TABLE→数量1确认，money919→884、good11数量1→2、local16仍1，独立日志第三条price35。新增10张fresh截图，整体**260步94纹理帧**每帧307200 CPU+GPU/全65536 DS+768log/共享LCG通过。原两笔money964/919验证仍保留，第三笔确认前每阶段钱均919。严格OSscreen仍initial959/return959 FAIL，不能用94帧纹理PASS覆盖。

首轮新增Player验证exit1 `Counteroffer/person intervention rendering not covered`，原因是验证代码误以为重入仍停local9，额外向上导航选错商品；源码grid在重入已reset0。删除错误导航并新增明确Selection==0断言，未改变生产门或钱数期望。第二轮Player自身exit0，但PS脚本旧84帧门拒绝`Missing full texture assertion count`；扩展为94并同时要求新的10张fresh图及独立NEGOTIATED_PURCHASE标记，不删除旧帧/经济/严格screen门。之后Build及完整Player命令exit0。

## 收到但尚未实施的资金投入/行情证据边界

来源最新包给出250B6→24F92→2C7EC的字段闭包：份额>=75的最后index取得归属（不是最大份额），保留port15高5bit；旧归属关系扣减有三条件，取得当前组奖励读取ext.word4+word0而非投入金额。此处尚未实现投入callback，不能只扣钱后声称完整业务。来源29静态断言不当本会话Player证据。focus17子执行缺合同正文且MAIN读取被其权限层拒绝，无改动；本会话没有换工具重放该读取。

行情index3以来源最终修正为准：252D6 `7D0D`→252E5先列表；252F4 `75EB`→252E1，仅选中AX后251A2展示，再列表，FFFF退出。早先首次group9、BX参数、未初始化AX预览推导全部撤回。251A2 locals6后的PUSH AX保存输入group。尚未实现行情UI，无旧错误假设进入代码。继续范围是港口卖出/完整讨价/投入/行情和其它设施，不扩海上。

## 设施1增员合同：首个算术实现边界

消费来源设施1 `2591F/259CE/25568/257D6` 包（29静态断言仅来源报告），本会话没有读取原件或执行源指令。`JohnCrewArithmetic`实现：unitCost=portScale/20+5；供给=minU16(LOW16(E*scale/500),LOW16((rank+1)*E))；最大人数在money/unitCost取LOW16之后与供给和word累加free总量比较；费用乘积只取signed16 lowAX。正常费用域退款=min(initial,remaining)*unitCost并执行600000000上限，异常负费用/超上限初始钱明确拒绝，不猜signed退款比较闭包。增员state按oldState*oldCrew+60*(newCrew-oldCrew)除newCrew加权；90→100/state80→78，旧crew0增员→60，未增员保持原state，不把减员按同公式处理。签名crew异常>=32768拒绝，此helper不声称覆盖源signed异常crew。

`Test-JohnCrewArithmetic.ps1`6215944断言exit0：全65536 scale/24 E-rank组合、LOW16 affordability/cost、2611456正常crew/state组合、min(initial,remaining)退款与上限/异常拒绝。首次exit1 `Crew arithmetic assertion 6215944`是最后一条负费用测试数据选错：1000*3281的LOW16为正，不能期待拒绝。改为10*3281=32810 signed负值（生产规则未改）后通过。加入正式Test-Prototype，Build exit0。该算术没有改career crew、钱、CB0；尚未接原船选择/剩余池/退款确认、原MSG21/79/7A/7B/22/7C/7D、加权全船发布或slot1普通菜单，不叫增员交互完成。

来源设施普通分派需继续保留：slot1 CB0bit1只禁item0而不是截断整个菜单；slot2 bit2是入口拒绝且退出收尾不同；slot7首个同港record的type分派，不是统一六项菜单。275D2读取旧AEEE的依赖不可擅改为新找到指针。这里尚未实现这些业务顶层，因此不以分派静态表宣称设施可玩。focus18 worker没有收到完整合同，返回阻塞无修改；主会话依据已有正文自行实现/验证上述算术。

## 设施1增员/调整：分配状态机与职业DS适配

后续`JohnCrewFlow`消费257D6完整结果端口：船选择→592A初0/有符号最大值→写crew→雇佣资料等待→重新选船；池清零也必须先完成资料等待。雇佣取消进入MSG23 YesNo，No回选船不退款，Yes才结束；调整现有人数的变化先MSG35A(old-new)，No不改任何船员字段，Yes才写。结束按入口crew/state基线一次加权，避免反复选同船累计舍入；mode0只清有效船crew0的state，不随减员重算健康。所有eligible值显式传入/克隆，不能把无效船当可选船或清其状态。CB0来源bit01是**掩码1，不是位序号1的掩码2**；全256旧值逐一检查其它七位保持。

`JohnCrewCareerSession`把结果映射到65536字节职业DS：有效船槽word0为crew，descriptor.word12为容量（不是货舱word14）；detail.byte1C为状态。真实初始支付在分配前发生、退款在结束发生，外部getter返回克隆，未动货物/日志/技能/分工。范围拒绝包括未知fleet>=70、异常signed负费用、源忽略的扣款失败，未把这些异常自动修成unsigned交易。该适配器尚不在NormalPlayer调用链上，没有原入场对话/低E确认/船TABLE/原592A渲染，因此不是“港口招募已可玩”。

审查发现旧算术先拒绝高位crew再作比较，会让未变的0x8000人数在取消时也失败。已改为先按signed16比较跳过无增长，再拒绝未闭合的signed增员除法；测试由旧的错误拒绝期望改为明确验证：高位人数不变可退出，有符号-1→1仍拒绝且不发布最终owner。保留原正常域断言并新增131072个高位/相等比较。

验证：`Test-JohnCrewArithmetic.ps1`6347016断言、`Test-JohnCrewFlow.ps1`98722断言、`Test-JohnCrewCareerSession.ps1`32375909断言均exit0。职业DS测试覆盖70fleet×65536字节写界/输入输出克隆，10000先扣550为9450，分配90→95后余5退款275得9725，状态80→78/CB0 80→81，取消No/减员No逐字节不变；无效船状态保留，重复退款拒绝。初次DS手工验证exit1 `Hiring admission failed`是手工fixture有效船地址错9字节，改成明确十六进制源码映射后exit0，生产准入未放宽。focus19执行超时但留下Flow与测试草稿，主会话检查后修复掩码、显式eligible与signed比较并独立实测；不把workflow超时当成功。

请求后续slot1渲染合同的跨会话ask返回`permission denied: permission required (denied)`，没有送达ask_id，没有换message/工具重试，不能声称后台正在调查或等待自动回报。尚缺原MENU0F六项文本/AX87船TABLE与256EB完整投影/增员消息参数接图，保留原件访问限制。港口卖出/完整讨价/投入/行情/其它设施仍未完成，海上继续暂停。

## 设施1第三项25F16：25D99事件分流（非完整业务）

来源跨会话包报告28静态opcode/谓词PASS，仅作为来源证据；本会话没有新读原件。`JohnFacility1EventFlow`实现从提示完成到下游owner的结果端口：主角记录前三word按unsigned严格大于选最大（平手保留较早项），<1000/1000..4999/>=5000分别24/84/85；D5E优先到25C01，非零返回结束、零返回普通随机分流；D5E为0且D62低2位非零/bit04清则到25D56，完成后对**该owner返回后的D62** OR02，不覆盖其写入。普通路径rand200与char23严格比较；进入七项尝试后每项先rand3再测试类型3/7，不预过滤记录或省抽数。**来源纠正：6114/6116的OR AX/JE6124证明rand3零跳过本项且不读类型；仅非零才测试类型3/7。旧“零直接命中”合同错误，已废止。**七项失败或未进入提示尝试才计算WORD(1300−12*S)；再次抽数后r严格大于ext.word0才选25A99，否则25BA4。下游必须由显式完成接口确认，本类不伪造港口信息/事件/资金写入。

历史测试`Test-JohnFacility1EventFlow.ps1`1085498断言exit0含错误零抽数预期，不作为该分支正确性证据。纠正独立oracle先exit1 `6114 zero rand3 advances record, NEVER hint #786674`，随后生产改为`if(draw==0)continue;`，同命令**1085414断言exit0**；全部技能×rand200的零provider要求9次或2次抽数且不读取记录。保留覆盖：全65536 score与S回绕bound、256×256 D5E/D62组合、char23全部256值×rand200全部200值、七个首命中位置/非零rand3/type3及7仍先抽数、完整七项失败顺序、严格边界、使用既有JohnSourceRandom与独立u32算术逐步对照、bound0不推进（如S=11031）、回调修改D62后OR02、随机provider中途异常后禁止重放入口造成重复抽数。已加入默认Test-Prototype，正式Build exit0。focus20子执行空响应而blocked，不作为验证；以上均主会话实际测得。

当前补充：本地直接6009对齐ASM已复核上述6114分支；Static6b5、Prepare6b7均exit0。完整饮酒业务仍未接线，7E15随机拼装头像不在既有KAO44/演员96限定授权内；未读取更多KAO。详见`Builds/PortEntryEvidence/FACILITY1-DRINK.md`。下段保留历史状态，37EE后来已闭合（见后续来源纠正），不代表当前缺口。

这不是第三项完整付款/Player交互。数量上限仍依赖未闭合37EE；本轮没有猜money%10000或cap10000；没有提前扣款或永久写char22。25F16合法positive数量的AEE8先写/LOW16费用/忽略扣款返回合同已收到，但为避免“收钱后下游丢失”仍不接到普通菜单。25C01/25D56/25BA4内部、25A99完整事件与原菜单文本/布局仍缺，第三项不命名为船只治疗。第四项268FF只确认人物选择表/映射与2682C下游，不假冒雇佣完成。

## 后续来源纠正与第五项控制流程

新的跨会话来源27断言包已收束37EE为signed32余数；上段“未闭合”是历史状态，不再是当前算术缺口。`JohnFacility1Quantity`实现source余数/尾数窗口，正钱money%10000，money>=10000再加10000，不是cap10000。signed异常钱先保留有符号余数、word SI与CWD/IDIV顺序再minU16(50,商)。unitPrice255时19999钱最大50、20000钱最大39，保留这一非单调性。另实现LOW16(quantity*200)/portScale、AEE8的signedLOW16(scale*char22)/10加word再minU16(100)、费用signedLOW16；零除明确抛出，不修成0。`Test-JohnFacility1Quantity.ps1`11712178断言exit0（40000钱×255unit、signed32极值、全65536quantity/scale、零除），加入默认Build exit0。未接第三项真实付款/事件/UI，没有永久写char22。

第五项27337新增`JohnFacility1ServiceFlow`：AEEE0拒绝；char31 bit10按原索引压缩成[2,3]，否则[0,1,2,3]；先MSG92/490B完成接口采用返回DS再检查钱，避免把wait假作纯显示。够钱以SUB/SBB语义一次扣10后选单；FF取消不退；子业务循环不再扣10。code1不调用记录展示/796D，其他先记录展示→far callback→796D→菜单。每个未知原owner都需显式完成接口传回DS，保留实际副作用及克隆，不能把一个按钮点击当已执行业务。没有新增8894调用。没有新增到NormalPlayer入口。

`Test-JohnFacility1ServiceFlow.ps1`34424325断言exit0：256种身份映射；5种highword×全65536lowword验证signed钱准入及SUB/SBB；三轮每项派发、不重复收费；取消不退/重复entry拒绝；code1例外；不足MSG93→796D结束；wait后钱变化先于检查；65536字节只改4个钱字段与输入输出克隆。正式Build exit0，已有全部默认套件通过。第五项四个callback内部仍未实现（26941只有来源未单独锚定的合同，不假称通过），原MENU0E文本与布局未接，所以这不是“第五项可玩”。focus子审查空响应blocked，主会话实际编码验证；无原件/save/cache读取、无跨会话权限拒绝重试、无提交。

人物MENU0C最新两个来源包（27/26静态断言为来源报告）补齐资格/付费关系/免费邻港提示/正常mode1招募；本轮保留合同但尚未编码。必须保留先扣费再剧情门、5属性提示与7属性招募区别、共享LCG rand8→rand4及招募rand20→rand3、拒绝确认不等于成功、roster关联byte=requestByte/10、提交先改人物后找空位且不可声称原码原子回滚。63BF/64B6仍不闭合，不能用正常业务覆盖剧情。

## 第五项子2预约：26ECE/26BDC状态与两级输入

最新两个跨会话包各报告29静态断言；本会话未新读原件，来源子0现有静态锚不等于本会话Player验收。新增`JohnFacility1Appointment`：byte10非FF先看byte11，精确0交给26CB4结果待办，任何非零（含FF）MSG219；byte10为FF按关系>=80/40或char31bit10准入。首层7项选后立即写byte10、类别6用MENU2D否则2C；二层3项选后编码高nibble，再rand3一次，等待值LOW8(r+trunc((110-rel)/5或85))。允许0，不强制至少1，不在预约完成自动查询。首层取消不写；次层取消恢复byte10=FF而保留byte11。只有外部实际结果owner明确完成，才把byte10/11都FF；没有猜fleet资料投影，也没有实现未知逐日递减。

`Test-JohnFacility1Appointment.ps1`1160957断言exit0：全256关系/类型与两类身份、全部255pending×256wait、所有合法关系×7×3×3输入及抽数、signed负分子截断、两层取消、wait0仍MSG218而非即查、结果完成字段写界/克隆、随机provider失败前的byte10写入保留且不重放抽数。已加入默认套件，正式`Test-Prototype.ps1 -Stage Build`exit0，之前全部套件通过。该状态机不在正常Player菜单链，原MSG/输入渲染、26CB4投影与逐日owner未闭；不叫预约可玩。focus只读审查超时blocked，无验证产物；本会话自行实现测试，不声称后台仍执行。

仍未编码的最新合同：26A64仅库存20slot压缩category10/11/重复ID、Yes才关系增益及消耗首匹物品；26941不消耗该库存，不能共用成功删除；27224的rand50严格比较/27299关系>80（非>=80）；272C5子菜单disable是赋值1不是OR且不删行。第六项仅钱0拒绝及两far callback定位，未猜赌博/交易。其它港口缺口与NormalPlayer接线继续未完成，海上不扩展。

## 第五项连续业务：赠物/预约/信息提示组合

`JohnFacility1Gift`（DS enum JohnGiftDsStage，与独立mapped草稿JohnFacility1GiftFlow区分）实现26A64：20库存按category10/11压缩、保留重复ID；取消列表FFFF不动状态，No保留同一候选表。Yes按type/物品类别匹配算gain=min(item12,10)及匹配双倍，关系>=80且匹配才额外wait→MSG145；公共wait结束先关系封顶100，再删首个同ID库存slot。gain0或关系100仍消费，未扣额外钱；真实item记录由显式provider给出，不猜5CDE地址。原MSG/portrait/列表渲染未接。测试357383断言exit0，包括全部4type×2category×256value×5relation、重复首匹/拒绝不消耗/等待与65536DS写界及克隆。

`JohnFacility1RelationHint`实现27224一次rand50严格r<relation与type增益2/4，关系先改再490B；27299关系严格>80才194（80仍193），无抽数/扣钱/改关系。测试569347断言exit0。`JohnFacility1InformationMenu`实现272C5三项原索引far分派，入口MSG18E一次，循环只重建禁用；D5E或D5F为0时A14C=1（赋值不是OR），两者非零不自行清mask；callback返回值不作为胜负/退出。已组合两个提示回调，26F2F仍外部owner。测试262154断言exit0，包括全部65536旧mask/真实提示写回/循环不重新entry。

上述三类与`JohnFacility1Appointment`已接入`JohnFacility1ServiceFlow`结果链，而非独立后不使用：同一DS/同一次扣10，连续赠物→预约→信息提示→取消，库存删除/预约编码/关系更新相互保留，钱100→90后始终90。组合套件34424331断言exit0。此为明确结果端口测试，**不是正常Player可玩**，没有原MENU0F/0E/0D和物品/记录资料渲染、真实输入与wait传递，不能替代Player验收。

修复/失败记录：初次组合测试exit1 `Original row disabled`，原因是fixture随机字节令D5E/D5F都非零且旧mask禁了该项；测试明确设置正常剧情门为0后验证原赋值mask1，不改生产禁用规则。首次Build exit1 `CS0101 ... JohnGiftStage`，发现工作区另有独立mapped赠物草稿；仅将本会话DS enum改名JohnGiftDsStage，保留其它文件不覆盖，重新编译及正式Build均exit0。曾有Add-Type exit1未使用hint字段警告，删除未使用字段后编译通过。所有新增组件/组合套件纳入默认Test-Prototype。未读原件/cache/save/未提交，未将新小游戏半截合同插进港口可玩流程。

剩余：26F2F剧情信息/商品查找新30断言包已收到但未编码，保留库存原顺序首命中、rand150先于bit10快捷、40港首匹/sector最终最小匹配/无覆盖回扫，不造固定空结果；第六项2E8ED计分/取牌包已收到但下注/牌生成/复杂结算未闭，暂不扩展小游戏helpers。优先仍是把港口原资源/渲染/业务接入NormalPlayer，不以更多纯算术冒充完成。
