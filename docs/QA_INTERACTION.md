# Windows真实键鼠与内核集成验收

## 逆向交接整合后的复验

- 主开发会话重新运行 `Test-Prototype.ps1 -Stage Build`、`-Stage Smoke`，均退出0；内核163、模型/文本391、港口规则487771项，Windows构建PASS，Player PASS及12张新图。
- `Test-Model.ps1 -ResearchGlyphMap <交接JSON>`退出0：761项断言，23条带字码文本逐字匹配派生映射。源转写`・`与简体显示`·`分开保存。此检查不能证明映射本身、标签配对或原版完整开局正确。
- 本轮新图 `Builds/Validation/character4.png`：康迪33岁与统御力84之间有清楚间隔，七项数值、简介和按钮无重叠；`character5.png`：最长简介完整两行。两图底部新增“模板快照/标签配对仍待核实”说明完整两行，未截断。
- 本轮未重试真实键鼠：此前两次焦点失败没有新的根因修正，不能把构建和模型驱动截图冒充真实输入成功。以下保留失败现场与历史验证边界。

## 新增状态诊断后的复验

- Player仅在显式`-sea2InputTrace`时记录输入按下、IMGUI鼠标事件/按钮触发及状态变更；正常试玩不启用。信息限于游戏测试状态，无原版实际存档访问。
- `Test-Interaction.ps1`增加17个逐步检查点，读取最后一条Player状态，核对画面/人物/区域/确认/位置/资源/时钟等必要字段；最多等待3秒，首个不符保存截图并退出，不能再让错误前置状态跑完整条路线。不会根据旧的某条匹配状态假装当前通过。
- 每轮路径改为`Builds/Interaction-宽x高/UTC时间/`，不再清理旧轮现场。本次实际诊断目录为`Builds/Interaction-1000x625/20261129-083729-454`，Player启动并记录初始Menu状态，随后首个前台检查失败，命令退出1：`Cannot focus test player; refusing to send input to another window.`。未继续注入或换机制绕过焦点保护；根因未定位。
- `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Interaction.ps1 -TraceSelfTest`退出0：17个检查点正例均通过；空日志、错误区域、较早绿状态后出现新红状态、未知检查点4个反例均被拒绝。自测不启动Player或发送键鼠，只验证日志断言器，不能算真实输入通过。
- 当前Windows重新Build/Smoke均退出0，12图冒烟通过；另有487771项原版港口局部规则断言，不涉及真实键鼠或新地图渲染。此前真实输入失败仍未被消除。

## 历史：前端接入后的复验（覆盖更早港海结果）

- 团结 `Prepare`、`Build`、Player `Smoke` 均退出0；内核163项、模型/文本254项、编辑器27项断言。Smoke经过菜单、六人资料、返回/取消，再进入明确标注的技术港口，生成12张新截图。
- 1280×800截图目视：四项菜单简体正确；康迪的“迪”、年龄33正确；阿兰的最长简介完整，按钮和底部说明不重叠。这些是功能验证排版，不是原版画面还原。
- 第一次 `Test-Interaction.ps1 -Width 1000 -Height 625` 退出0，生成17张截图，**不等于17项行为通过**：真实Enter能显示读档待实现提示；鼠标选择康迪/年龄33；Esc返回列表并保留选中，返回菜单可见。
- 同次 `05-sea.png` 实际仍是港口(48,69)、100补给，`06-return-cancelled.png` 仍在港口(48,68)；`07-returned.png` 实为海上(48,50)、99补给。因此鼠标出航确认/返港链不计通过，后续碰撞路线的前置状态不成立，也不计通过。不能因文件名叫“returned”就断言已返港。
- 第二次在鼠标移动后增加150ms采样等待、按下90ms、释放后500ms再观察，未改变任何状态预期；运行退出1：`Cannot focus test player; refusing to send input to another window.`。焦点保护正确中止，无第三次尝试。等待调整是否改善真实输入尚未验证，不能宣称修复。
- 第二次运行会清理上一轮该目录截图/完成标记，故该目录现在不是第一轮完整证据集；此前目视观察保存在本记录中。`Builds/Validation` 的12张Player截图是独立的成功冒烟证据，不受影响。
- 外部G++浮层遮挡顶部及部分按钮/说明，不改其配置、不结束该进程。只报告实际可见的区域；真实鼠标出航链根因仍未知。

## 历史：仅港海内核版本已执行的层次

- 工具链：团结2022.3.62t19 / Windows x64，本地已有安装，不改安装目录。
- `Test-Engine.ps1`：独立纯C#内核163项断言；`Test-Model.ps1`：原航海行为116项断言；都退出0。
- `Test-Prototype.ps1 -Stage Build`：实际编译独立内核、游戏/编辑器程序集，27项编辑器断言通过，Windows BuildReport为Succeeded，退出0。
- `Test-Prototype.ps1 -Stage Smoke`：实际Windows Player进程退出0、明确PASS及四张新截图；涵盖12次成功航行后的日维护与返港。该层直接调用模型，不冒充键鼠输入。
- `Test-Interaction.ps1 -Width 1000 -Height 625`：启动本次构建的正常Player，无Smoke参数；通过Windows原生键盘/鼠标事件完成指定路线，退出0，记录11张新客户端截图和 `completed.json`。截图状态已由主模型目视检查，并对其中7张进行独立只读复核。

## 真实输入证据

历史运行曾使用目录 `Builds/Interaction-1000x625`；此目录会被复测覆盖，以下只记录当时观察，不能当本轮新前端的通过证据。

|截图|真实输入与可证伪期望|实际画面观察|
|---|---|---|
|01-initial.png|等待游戏Start就绪、第一帧后再截初始状态|港口(48,69)，0/100，第1天0步；不再是加载黑屏|
|02-empty-departure.png|按E，空补给必须拒绝|仍在港口(48,69)，0/100，无确认框，显示“请先在港口补给，再出航”|
|03-modal-movement-blocked.png|鼠标补给，E请求，W尝试移动|出航确认框可见；仍(48,69)、100/100、0步；底层按钮禁用|
|04-cancelled.png|按Esc取消|港口(48,69)、100/100，确认框消失，没有扣补给或移动|
|05-sea.png|鼠标请求出航，再点确认|海上(48,50)、99/100、0步，只扣一次|
|06-return-cancelled.png|W靠近返港点，E请求，鼠标取消|仍在海上(48,49)、99/100、第1天1步，无确认框|
|07-returned.png|E请求，再按Enter|港口(48,69)、99/100、第1天1步，提示已返港；时间/资源保留|
|08-occupancy-collision.png|尝试从(46,65)进入占位范围(45,65)|仍(46,65)，提示阻挡；占位中心(44,64)的3×3范围生效|
|09-building-collision.png|从(44,57)两次尝试进入建筑(44,56)|仍(44,57)，提示阻挡；未穿墙|
|10-north-boundary.png|沿x=46街道持续北移并多试两步|停在(46,0)，未越北界；镜头未展示地图外|
|11-northwest-camera-clamp.png|再向西走到边界并多试两步|停在(0,0)，未越西界；地图铺满镜头，没有露出外部背景|

`completed.json`只表示输入/截图序列完成，status刻意为 `captured-awaiting-visual-review`，不把它当作图像内容自动断言。上表为后续目视结论，不是OCR或像素自动识别。

## 验证中发现并修正的问题

1. 第一条建筑测试路线沿x=46街道走，并不会撞建筑，因此原来名为building-collision的截图不算通过。纠正**测试前置路径**，改从(44,57)撞(44,56)，没有改变建筑规则或放宽预期。
2. 一次窗口焦点切换导致脚本退出1，错误为 `Cannot focus test player; refusing to send input to another window.`。脚本立即停止并关闭本次Player，没有绕过前台校验。之后完整小窗口运行才计入证据。
3. 固定等2秒首次截到黑屏，E可能早于游戏输入就绪，原空补给场景也不计通过。游戏增加无敏感信息的 `Sea2 input ready` 日志；脚本等待该标记及后续渲染帧再输入。复测01已显示港口，02出现明确拒绝信息。
4. 同目录历史截图可能把中途失败混同完整运行；脚本仅清除该测试目录自己的命名截图/日志/完成标记，结束后才生成完成标记。

## 复现方式与安全边界

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Prototype.ps1 -Stage Build
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Prototype.ps1 -Stage Smoke
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Interaction.ps1 -Width 1000 -Height 625
```

真实输入会临时使用键鼠/前台窗口，请在执行时不要同时操作桌面。脚本每次输入前核验目标是本次创建进程的窗口；失焦则停止，不向其他程序继续发输入；最后释放按键并恢复鼠标位置，只关闭自己启动的Player。

截图可能包含本机“G++游戏加加”通知及顶部硬件监控浮层。这些是外部覆盖，未修改其配置或结束其进程；部分标题/下方提示被覆盖，不能宣称那些遮挡区域无视觉缺陷。坐标、补给和本次使用的确认/取消按钮均有足够可见证据。

## 尚未覆盖

- 上表实际输入含E、W、A、D、Esc、Enter及鼠标按钮；不是所有方向键、S、R、长按/连击、手柄或触屏的完整输入矩阵。
- 小窗口1000×625与既有1280×800画面；不涵盖任意分辨率、DPI、多屏、窗口动态缩放及全屏。
- 镜头只实际走了北/西两个边界；内核数学测试覆盖其余方向，但不是所有镜头角落实机路线。
- 未新增探索、战斗、交易或存档；不得把原型玩法验收当作原游戏规则还原。
