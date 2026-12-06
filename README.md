# 脚本动画 + 物理交互 · 两个任务的完整交付

对应作业要求：**任务一** 制作一个脚本驱动的动画物体；**任务二** 构建一个包含完整物理交互的场景。

本交付包含两条路径：想先看效果，就打开 `demo/script-animation-physics.html`；要交 Unity 作业，就把 `unity/Assets` 复制进工程，按下面的步骤挂两个脚本即可。

```
仓库
├─ README.md                                 本文档
├─ .gitignore  /  .gitattributes             仓库配置（已按 Unity 工程调好）
├─ docs/
│  └─ Unity复现与录制指南.md                 复现步骤 + 录制分镜 + 上传 GitHub 全流程
├─ video/                                    放录制好的演示视频（见指南 8.2）
├─ demo/
│  ├─ script-animation-physics.html          浏览器可视化演示（两个任务同时呈现）
│  └─ preview.png                            演示页截图
└─ unity/                                    ← 完整 Unity 工程，可直接用 Unity Hub 打开
   ├─ Assets/
   │  ├─ Scenes/
   │  │  ├─ Task1_ScriptAnimation.unity      任务一场景（相机/地面/球体/波浪阵列/角色）
   │  │  ├─ Task2_Physics.unity              任务二场景（物理场地，物体运行时生成）
   │  │  └─ SampleScene.unity                URP 模板自带，可忽略
   │  ├─ Materials/                          地面、球体、角色三份材质
   │  └─ Scripts/
   │     ├─ Shared/
   │     │  ├─ PhysicsCompat.cs              刚体速度 API 的跨版本适配
   │     │  └─ InputCompat.cs                新旧输入系统的跨版本适配
   │     ├─ Task1_ScriptAnimation/
   │     │  ├─ ScriptDrivenAnimator.cs       任务一 · 自动循环脚本动画（悬浮/自转/呼吸/变色）
   │     │  ├─ KeyboardDrivenController.cs   任务一 · 键盘控制运动与三态切换
   │     │  └─ ProceduralWaveRow.cs          任务一 · 程序化波浪阵列
   │     ├─ Task2_PhysicsInteraction/
   │     │  ├─ PhysicsPlayground.cs          任务二 · 场景一键生成（碰撞体+刚体+材质）
   │     │  ├─ PhysicsMaterialLibrary.cs     任务二 · 五种物理材质预设
   │     │  ├─ Spinner.cs                    任务二 · 运动学旋转挡板
   │     │  └─ CollisionCounter.cs           任务二 · 碰撞次数统计（可量化验证）
   │     └─ Editor/
   │        └─ SceneBootstrapper.cs          编辑器菜单：一键生成场景（含物体位置与参数）
   ├─ ProjectSettings/                       工程设置（含 ProjectVersion.txt，Unity 6000.3.29f1）
   └─ Packages/                              依赖清单（URP + Input System）
```

`Library`、`Temp`、`Logs` 这些缓存目录没有提交——它们有数 GB，且 Unity 打开工程时会自动重建。

## 演示视频

- [任务一 · 脚本驱动动画](video/task1-script-animation.mp4)　57 秒，4 MB
- [任务二 · 物理交互场景](video/task2-physics.mp4)　55 秒，5 MB

两段视频由 2544×1440 原始录屏以 CRF 20 重编码而来，与原始画面的 SSIM 为 0.998 与 0.997，体积从 120 MB 压缩到 9 MB，以便放进仓库。

## 交付流程（三步）

1. **看效果**：打开 `demo/script-animation-physics.html`，确认两个任务的表现符合预期。
2. **在 Unity 里复现并录屏**：用 Unity Hub 打开 `unity/` 目录，点顶部菜单 `作业` → `一键生成两个场景（推荐）`，场景会按当前工程重新生成一遍，按 Play 就能录。录制参数和逐句分镜见 `docs/Unity复现与录制指南.md` 第四、五节。
3. **推上 GitHub**：按同一份文档的第八节操作，`.gitignore` 已经挡掉了 `Library`、`Temp` 这类不该提交的目录。

仓库顶部需要填的姓名、学号模板，在指南 8.4 节。


---

## 一、先看效果（30 秒）

双击 `demo/script-animation-physics.html`，用 Chrome 或 Edge 打开。页面需要联网，首次加载会从 CDN 拉取 three.js 与 cannon-es。

演示页里两个任务同时运行：右后方悬浮发光的小球是任务一的脚本动画；场地里的木箱堆、弹力球、冰面斜坡、旋转挡板是任务二的物理场景。

操作：`W A S D` 移动、`空格` 跳跃、`Shift` 加速、`C` 切换状态、`1 2 3` 投放不同材质的球、`R` 重置、`P` 暂停。鼠标左键拖动可以旋转视角。

需要说明的是，这个网页是**用于预览效果的等价实现**，不是作业本体。作业本体是 `unity/` 目录下的 C# 脚本，两者用的是同一套设计：同一个物体的所有运动都由代码实时计算，同一组碰撞体、刚体、物理材质配置。

---

## 二、导入 Unity 工程

1. 用 Unity Hub 新建一个 3D 工程（Built-in、URP、HDRP 三种渲染管线都可用，脚本对上色属性做了兼容判断）。
2. 把交付包里的 `unity/Assets/Scripts` 整个文件夹拖进工程的 `Assets` 目录，等编译完成，Console 应无报错。
3. 如果 Console 报输入相关的错误，把 `Edit > Project Settings > Player > Active Input Handling` 改成 `Both`。脚本本身已经做了新旧输入系统适配，多数情况下不用改。

---

## 三、任务一：脚本驱动的动画物体

### 3.1 为什么算「脚本驱动」而不是「时间轴动画」

作业要求动画必须由代码脚本驱动，不能只靠时间轴。这里的判定标准很明确：删掉脚本，物体完全静止；工程里没有任何 `.anim` 动画文件，也没有 Animator Controller。所有姿态都是 `Update()` 里用 `Mathf.Sin`、角速度累加、颜色插值算出来再写回 `Transform` 的。

三个脚本覆盖了作业允许的两种形态：

| 脚本 | 形态 | 动画内容 |
| --- | --- | --- |
| `ScriptDrivenAnimator` | 自动循环 | 正弦上下悬浮 + 匀角速度自转 + 正弦呼吸缩放 + 双色循环渐变 |
| `KeyboardDrivenController` | 键盘控制 | 移动、跳跃、加速、三态切换（常规/疾速/漂浮），状态会改变物理参数 |
| `ProceduralWaveRow` | 自动循环（程序化生成） | 运行时生成一排方块，用带相位差的正弦波做出行波效果 |

### 3.2 搭建步骤（建议三个都做，逐个演示）

**自动循环动画**

1. `GameObject > 3D Object > Sphere` 创建一个球，位置设在 `(0, 2, 0)`。
2. 把 `ScriptDrivenAnimator.cs` 拖到球上。
3. 按 Play。球会在原位上下来回浮动、持续自转、周期性放大缩小，颜色在青蓝与品红之间循环。

**键盘控制**

4. 再创建一个 `Sphere`，位置设在 `(0, 1, 4)`，把 `KeyboardDrivenController.cs` 拖上去，Rigidbody 会自动添加。
5. 按 Play，用 `WASD` 推动它，`空格` 跳跃，按 `C` 切换状态，观察左上角信息面板里速度和落地状态的变化。

**程序化波浪**

6. 新建空物体，命名 `WaveRow`，把 `ProceduralWaveRow.cs` 拖上去。
7. 按 Play，脚本会在运行时生成 12 个方块并让它们起伏。运行中把 `Count` 改成 24、把 `Phase Step` 改成 0.9，波形立刻变化——这是关键帧动画做不到的。

### 3.3 关键参数

`ScriptDrivenAnimator`：

| 参数 | 默认值 | 含义 |
| --- | --- | --- |
| Hover Amplitude | 0.35 | 悬浮振幅，单位米 |
| Hover Frequency | 0.55 | 每秒完成的浮动周期数 |
| Spin Degrees Per Second | 75 | 自转速度，度/秒 |
| Breath Amplitude | 0.12 | 缩放变化幅度，0.12 表示最大 1.12 倍 |
| Color A / Color B | 青蓝 / 品红 | 颜色循环的两端 |

`KeyboardDrivenController`：

| 参数 | 默认值 | 说明 |
| --- | --- | --- |
| Walk Speed | 4.5 | 常规状态移动速度（米/秒） |
| Sprint Speed | 8.5 | 疾速状态移动速度 |
| Jump Speed | 5.6 | 起跳初速度 |
| Ground Check Distance | 0.62 | **必须按物体尺寸调**：球体 0.62，边长 1 的立方体 0.55，默认胶囊 1.05 |
| Float Gravity Cancel | 0.85 | 漂浮状态抵消的重力比例 |

最后一项要特别注意：落地检测是从物体中心向下打射线，射线长度小于「中心到脚底」的距离时，物体会被判定为永远在空中，从而无法跳跃。

---

## 四、任务二：完整物理交互场景

### 4.1 场景由哪些物体组成

| 物体 | 碰撞体 | 刚体 | 物理材质（摩擦 / 弹性） | 作用 |
| --- | --- | --- | --- | --- |
| 地面 | BoxCollider 19×0.5×19 | 运动学 | 地面 0.85 / 0.05 | 承接所有物体，摩擦高不易打滑 |
| 四面围墙 | BoxCollider | 运动学 | 橡胶 0.90 / 0.25 | 防止物体被弹飞出场 |
| 冰面斜坡 | BoxCollider，倾斜 −13° | 运动学 | 冰面 0.04 / 0.05 | 物体放上去几乎不减速地滑下来 |
| 27 个木箱（3×3×3） | BoxCollider 1×1×1 | 动态，质量 2.5 | 木头 0.60 / 0.10 | 堆叠、被撞塌 |
| 6 颗弹力球 | SphereCollider 半径 0.45 | 动态，质量 1.2 | 弹力 0.35 / 0.80 | 连续高弹跳 |
| 旋转挡板 | BoxCollider 9×0.4×0.8 | 运动学，代码驱动旋转 | 橡胶 0.90 / 0.25 | 把撞上来的物体拍开 |

三件套的关系值得在演示时讲清楚：**碰撞体决定「碰得到吗」**（形状和边界）；**刚体决定「碰了会怎样」**（有质量才会被重力拉、被冲量推）；**物理材质决定「碰的手感」**（摩擦管滑不滑，弹性管弹不弹）。缺任何一项，物理交互都不完整——只有碰撞体没有刚体，物体会静止悬空；只有刚体没有材质，所有表面手感都一样。

### 4.2 一键生成（推荐）

1. 新建空场景（`File > New Scene`，选 Basic 模板）。
2. `GameObject > Create Empty`，命名 `PhysicsPlayground`。
3. 把 `PhysicsPlayground.cs` 拖到这个空物体上。
4. 按 Play。地面、围墙、斜坡、箱堆、弹力球、旋转挡板会自动生成，Console 里能看到累计碰撞次数的日志。

脚本会自动把相机摆到能俯瞰全场的位置，灯光缺了也会补一盏平行光。场景全部由代码构建，因此不存在「忘记挂脚本」或「材质拖错」的风险。

### 4.3 手动搭建（如果老师要求 Hierarchy 里逐个摆）

按 4.1 的表格逐个创建，每个物体在 Inspector 里的配置顺序是：先 `Add Component > Box Collider`（调整 Size 与物体网格一致），再 `Add Component > Rigidbody`（填 Mass，静态物体勾 Is Kinematic），最后在 Collider 组件的 `Material` 槽里塞入对应的 Physic Material 资产。

物理材质资产在 `Assets` 里右键 `Create > Physics Material`（Unity 6 里叫 `Physics Material`），然后按表格填 Dynamic Friction、Static Friction、Bounciness 三项。

### 4.4 运行时可操作的内容

| 按键 | 效果 |
| --- | --- |
| `1` / `2` / `3` | 从空中投下一颗橡胶球 / 冰球 / 弹力球，观察同尺寸球体因材质不同而产生的差异 |
| `R` | 清空动态物体并重建箱堆与弹力球 |
| 鼠标 | 旋转视角（仅浏览器演示版；Unity 版用场景视图观察） |

界面左上角实时显示动态物体数、碰撞体总数、刚体总数和累计碰撞次数。这几个数字是现场可验证的证据：数字在涨，说明物理确实在计算。

---

## 五、逐条对照作业要求

| 作业要求 | 落实位置 | 怎么验证 |
| --- | --- | --- |
| 创建一个具有动态效果的对象 | `ScriptDrivenAnimator` 挂载的球体 | Play 后球体持续运动 |
| 动画必须由代码脚本驱动，不能只用时间轴 | 三个脚本均在 `Update()` 中计算姿态，工程无 `.anim` 与 Animator Controller | 删除脚本后物体静止；Hierarchy 里没有 Animator 组件 |
| 可以是自动循环的脚本动画 | `ScriptDrivenAnimator`、`ProceduralWaveRow` | 无需任何输入即持续播放 |
| 也可以是键盘输入控制运动或状态变化 | `KeyboardDrivenController` | WASD 移动、空格跳跃、C 键切换三种状态 |
| 场景包含多个参与物理交互的物体 | 27 个木箱 + 6 颗弹力球 + 旋转挡板 + 地面/围墙/斜坡 | 界面显示动态物体数与碰撞次数 |
| 配置碰撞体（碰撞边界） | 每个物体都有 BoxCollider 或 SphereCollider | Inspector 中可见，尺寸与网格一致 |
| 配置刚体（质量、重力、受力响应） | 动态物体动态添加 Rigidbody 并设 Mass；静态物体用运动学刚体锁定 | 物体受重力下落、被挡板拍飞 |
| 配置物理材质（摩擦、弹性） | `PhysicsMaterialLibrary` 生成五种材质并赋给 `collider.sharedMaterial` | 冰面滑、弹力球弹、橡胶球很快停 |

---

## 六、设计取舍与已知限制

**弹力材质的弹性值取 0.80 而不是 0.90。** 在浏览器演示版里我实测过：cannon-es 在固定步长下使用 0.90 的高弹性会出现能量累积，弹力球回弹的最高点（约 5.29 米）高于释放高度（5.00 米），看起来像凭空获得能量。改成 0.80 后回弹顶点约 4.46 米，符合「低于释放高度」的物理直觉。Unity 版沿用 0.80 是为了让两边的观感一致，PhysX 本身没有这个能量累积问题，你若想让球弹得更高，把 `PhysicsMaterialLibrary.Bouncy()` 里的 0.80 调回 0.90 即可。

**静态环境也挂了运动学刚体。** 严格按物理引擎的最佳实践，地面和围墙只需要碰撞体、不需要刚体。但作业表述要求「这些物体需要配置刚体」，为了逐条对齐要求，`PhysicsPlayground` 里的 `addKinematicRigidbodyToEnvironment` 默认开启，给地面和围墙加了 `isKinematic = true` 的刚体。它不会移动，行为与纯静态碰撞体一致。若老师强调性能，把这个开关关掉即可。

**Unity 脚本没有在本机编辑器里实际编译运行。** 我本地只有浏览器环境，C# 部分是按 Unity 2021.3 LTS 至 Unity 6 的官方 API 编写的，并针对 Unity 6 的两处改名（`velocity` → `linearVelocity`、`PhysicMaterial` → `PhysicsMaterial`）做了条件编译适配，但没有在 Unity 编辑器里点过 Play。浏览器演示版的渲染与物理后果是我实际跑过的：页面能正常渲染，刚体 40 个、碰撞事件正常触发、27 个箱堆静置 10 秒后最大位移 0.114 米（未塌），弹力球回弹高度低于释放高度。若你在 Unity 里遇到编译报错，把报错贴给我，我按行修。

---

## 七、常见问题

**物体在编辑器里是粉红色/紫色。** 材质的着色器与当前渲染管线不匹配。脚本用的是 `CreatePrimitive` 的默认材质再改颜色，正常不会出现；如果出现，说明工程里默认材质被替换过，`Edit > Render Pipeline > Convert` 转换一次即可。

**球体穿过地面。** 检查 Collider 是否存在、Rigidbody 是否被误设为运动学；高速小物体还要把 Collision Detection 调成 Continuous Dynamic（本交付里球体已经这样设置）。

**键盘没有反应。** 先确认 Game 视图处于焦点状态（点一下 Game 视图）；仍无反应就去 `Player Settings` 把 Active Input Handling 设为 `Both`。

**箱堆自己缓慢滑动。** 木头摩擦 0.60 在长斜坡上确实会滑。把地面材质的 Dynamic Friction 提到 0.95，或减少堆叠层数。

---

## 八、参考来源

Unity Technologies. "Rigidbody." *Unity Scripting API*, Unity Technologies, https://docs.unity3d.com/ScriptReference/Rigidbody.html.

Unity Technologies. "Collider." *Unity Scripting API*, Unity Technologies, https://docs.unity3d.com/ScriptReference/Collider.html.

Unity Technologies. "Physic Material." *Unity Manual* (2022.3), Unity Technologies, https://docs.unity3d.com/2022.3/Documentation/Manual/class-PhysicMaterial.html.

Unity Technologies. "Physics Material (Unity 6)." *Unity Manual*, Unity Technologies, https://docs.unity3d.com/6000.0/Documentation/Manual/class-PhysicsMaterial.html.

"cannon-es." *GitHub*, pmndrs, https://github.com/pmndrs/cannon-es.

"three.js documentation." *three.js*, https://threejs.org/docs/.
