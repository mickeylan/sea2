# Sea2.Engine：可复用2D内核第一层

## 定位

用户授权在航海游戏开发中逐步封装游戏引擎。本阶段交付的是**纯C#、可脱离团结运行的游戏内核**，不是另造渲染器，也不是声称已有一套完整通用引擎。优先从已被游戏验证的机制中提取，不先堆框架。

```text
Assets/Sea2Engine/Runtime/
  GridKernel.cs        坐标、网格、碰撞查询、步时钟、镜头计算
  Sea2.Engine.asmdef   独立程序集，无Unity/游戏引用

Assets/Scripts/
  VoyageModel.cs      使用内核的航海规则：补给、港海区域、确认、天数
  SeaPrototype.cs     团结适配：输入、纹理、精灵、字体、GUI、相机Transform
```

依赖方向：`团结表现层 → 航海业务 → Sea2.Engine`。内核仅引用 `System`；asmdef设置 `noEngineReferences: true`、空references。默认游戏程序集自动引用内核；没有引入包依赖、第三方框架、ECS或服务定位器。

## 当前API契约

|类型/API|责任及边界|
|---|---|
|`GridPosition`|整数格坐标值，+X向右、+Y向下；值相等与哈希；不绑定Unity的负Y世界轴|
|`GridWorld(width,height,terrain,occupancy)`|支持矩形地图，两个可选的`Func<int,int,bool>`分别查询地形和动态阻挡；true表示拒绝；每次查询最新状态，不缓存NPC|
|`Contains` / `IsBlocked`|地图外直接拒绝，不访问地形/动态回调；地图内依次检查地形和占位|
|`TryStep(from,dx,dy,out result)`|只接收四方向单位步；返回`InvalidInput`、`Blocked`、`Moved`。失败保持原坐标；不会自动推进时间或寻路。非法方向包括0、对角、跳格和int.MinValue|
|`StepClock(period)`|正整数步数周期；调用者决定何时Advance；周期到达返回true并将余步归零，Reset只清余步。无“海上”“天”“补给”语义|
|`GridCamera.ClampAxis(target,size,halfExtent)`|按格中心0..size-1、地图边缘-0.5..size-0.5计算镜头中心；视口大于地图时居中；拒绝非有限参数。只返回数值，不访问相机|

回调无并发保证，当前设计为单线程游戏循环。地形尺寸与坐标输入均显式提供；没有隐式的96格、港口或12步周期。

## 非航海用法示例

将源文件加入普通C#项目即可运行，无需引用Unity程序集：

```csharp
using Sea2.Engine;

bool gateClosed = true;
var world = new GridWorld(20, 12,
    (x, y) => x == 10 && y < 8,
    (x, y) => gateClosed && x == 4 && y == 3);
var position = new GridPosition(3, 3);
GridPosition next;
if (world.TryStep(position, 1, 0, out next) == MoveResult.Moved)
    position = next;
// 当前被动态门挡住；gateClosed=false后，同一个world即可通过。
```

这只是API示例；独立运行验证来自下面的实际测试，不把示例冒充第二款已完成游戏。

## 业务没有被搬进内核

- 港口建筑几何、动态占位3×3范围、码头/返港点、海上不阻挡等仍由VoyageModel提供。
- 模态确认阻止移动、成功出航扣补给、海上成功步才计时，以及周期完成后的天数/补给/消息，都仍归航海业务。
- 返港保留日内余步，取消不改变区域和资源；提取前后的116项原行为断言保持通过。
- Unity输入优先级、键重复间隔、坐标负Y转换、字体与材质不属于纯内核；SeaPrototype仅将镜头边界数学交给GridCamera。
- 文本ID、原版静态考据与未确认公式没有混入通用层。

## 验证与复用

```powershell
# 只编译内核，无Unity/航海源码，163项独立断言
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Engine.ps1

# 内核163 + 游戏116；不启动团结
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Prototype.ps1 -Stage Static

# 实际团结程序集隔离和Windows运行集成
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Prototype.ps1 -Stage Build
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Test-Prototype.ps1 -Stage Smoke
```

内核测试覆盖7×5等非原型尺寸地图、四方向、非法输入与所有边界、实时占位变化、回调边界保护、多周期与重置、镜头边缘和超大视口及非法参数。团结实际编译生成 `Sea2.Engine.dll`；Windows构建与Player往返冒烟已通过。

复用到另一个Unity/团结项目时，可复制整个 `Assets/Sea2Engine`（含.meta和asmdef）；其他.NET宿主可直接使用源文件。不需要复制VoyageModel、原版资产或航海文本。

后续先让本游戏继续驱动需求；只有出现实际复用点才增加地图资源接口或新模块。本次未扩展战斗、交易、存档、编辑器工具或多平台后端。
