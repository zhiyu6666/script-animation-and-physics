# Unity 复现 · 录制 · 上传 GitHub 全流程

这份文档解决三件事：把脚本在 Unity 里跑起来、录一条能拿分的演示视频、把仓库干净地推上 GitHub。照着做，全程大约 60 分钟，其中真正需要你动手操作的时间不到 20 分钟。

---

## 一、准备环境

**安装 Unity。** 打开 Unity Hub，装一个 2021.3 LTS 或更新的版本（2022.3 LTS 最稳，Unity 6 也可以，脚本已做两版 API 的兼容）。安装时勾选 `Windows Build Support (IL2CPP)`，其余默认即可。

**建工程。** 在 Hub 里点 `New project`，模板选 `3D`（Built-in 渲染管线），工程名填 `ScriptAnimationAndPhysics`，路径放在纯英文目录下，例如 `D:\UnityProjects\ScriptAnimationAndPhysics`。中文路径本身能用，但某些插件会出问题，能避就避。

### 如果你装的是 Unity 6（6000.x）

Unity 6 的模板列表与旧版命名不同，你可能找不到名字完全叫 `3D` 的模板。按下面的对应关系选：

| 模板名 | 渲染管线 | 能否用 |
| --- | --- | --- |
| `Universal 3D` | URP | 可以，推荐 |
| `3D (Built-In Render Pipeline)` | 内置管线 | 可以 |
| `High Definition 3D` | HDRP | 不建议，首次导入很慢 |

两种管线都能跑，因为脚本给物体上色时会先看材质有没有 `_BaseColor` 属性（URP 用这个），没有再退回 `_Color`（内置管线用这个），所以不会出现粉红色材质。

在 Unity 6 下，交付的脚本会自动走 `UNITY_6000_0_OR_NEWER` 分支，用到的三个新名字是 `PhysicsMaterial`（旧名 `PhysicMaterial`）、`Rigidbody.linearVelocity`（旧名 `velocity`）、`PhysicsMaterialCombine`（旧名 `PhysicMaterialCombine`），这些都是 Unity 6 官方文档里确认存在的类型与属性，不需要你手动改。

新建工程后第一次打开会比较慢（要导入模板自带的包），等右下角的进度条走完再操作。

**导入脚本。** 把交付包里的 `unity/Assets/Scripts` 整个文件夹拖进工程的 `Assets` 目录（拖进 Unity 窗口下方的 Project 面板即可）。等右下角编译转圈结束，打开 `Window > General > Console`，确认没有红色报错。

**如果 Console 报输入相关的错。** 打开 `Edit > Project Settings > Player`，把 `Active Input Handling` 改成 `Both`，Unity 会重启一次，之后就不会再报。

---

## 二、任务一场景（约 10 分钟）

### 2.0 一键生成（推荐，30 秒）

脚本里带了一个编辑器菜单，能把两个场景连同物体位置、参数、材质一起生成好，不需要手动摆任何一个物体。

1. 确认 `Assets/Scripts` 已经导入并编译完成（Console 无红字）。
2. 点顶部菜单 `作业` → `一键生成两个场景（推荐）`。
3. 弹出「生成完成」提示后，打开 `Assets/Scenes/Task1_ScriptAnimation.unity`，按 Play。

生成的内容与我手动搭建的结果完全一致：相机在 `(0, 5, -9)`、朝向 `(18, 0, 0)`、FOV 55；地面是缩放 2 倍的 Plane；`AnimatedOrb`、`WaveRow`、`Player` 三个对象的坐标和脚本参数都已按 2.2 节的表格填好；两个场景同时登记进了 Build Settings。

用了一键生成，下面 2.1 到 2.3 的手动步骤全部可以跳过，直接看 2.3 的自检四项。

**为什么不能直接给你现成的场景文件。** Unity 的 `.unity` 文件是 YAML 文本，里面引用脚本靠的是 GUID，而 GUID 是在 Unity 导入脚本时写进同名 `.meta` 文件的。我这边生成的 GUID 和你机器上导入后生成的对不上，硬拷过去的场景会全部显示为「Missing Script」。所以场景只能在你自己的工程里生成一次——现在这一步也自动化了。

### 2.1 建场景（手动路径，可选）

1. `File > New Scene`，在弹出的场景模板列表里选 `Basic (URP)`（如果列表里显示的是 `Basic (Built-in)`，说明工程用的是内置管线，选它即可），点 `Create`。
2. `File > Save As`，保存到 `Assets/Scenes/Task1_ScriptAnimation.unity`（没有 Scenes 文件夹就先建一个）。
3. 选中 `Main Camera`，Inspector 里设 `Position (0, 5, -9)`、`Rotation (18, 0, 0)`、`Field of View 55`。
4. `GameObject > 3D Object > Plane`，命名 `Ground`，`Position (0,0,0)`、`Scale (2,1,2)`，给它一个灰色材质方便看阴影。

有一点要提前说清楚：URP 工程新建的 `Basic (URP)` 场景不带 Volume，画面会比模板自带的 `SampleScene` 朴素不少，光照偏灰、没有泛光。这是正常的，不是配置错了。录视频时如果想好看一点，可以 `GameObject > Volume > Global Volume` 加一个全局后处理体积，再给它 New 一个 Profile 勾上 Bloom，或者干脆用 `SampleScene` 把原有的东西删掉再搭。

### 2.2 放三个对象

| 对象 | 创建方式 | Transform | 挂载脚本 | 关键参数 |
| --- | --- | --- | --- | --- |
| `AnimatedOrb` | 3D Object > Sphere | Position (-3, 1.5, 0) | `ScriptDrivenAnimator` | Hover Amplitude 0.45、Spin 90、Breath 0.14 |
| `WaveRow` | Create Empty | Position (2.5, 0.4, 0) | `ProceduralWaveRow` | Count 10、Spacing 1.0、Phase Step 0.55 |
| `Player` | 3D Object > Sphere | Position (0, 1, 2.5) | `KeyboardDrivenController` | 其余保持默认 |

`Player` 挂上脚本后 Rigidbody 会自动添加，`Ground Check Distance` 保持 0.62（球体半径 0.5，够用）。

### 2.3 自检四项

按 Play，逐项确认：

1. `AnimatedOrb` 在原位上下来回浮动、持续自转、周期性放大缩小、颜色在青蓝与品红之间循环。
2. `WaveRow` 在运行时长出 10 个方块，形成向右推进的波浪。
3. 按 `WASD` 能推动 `Player`，按空格能跳起来，按 `C` 三次能让它依次变成橙色、紫色、再变回青色。
4. 左上角信息面板显示状态、落地状态、水平速度三个实时数值。

四项都对，任务一就完成了。有任何一项不对，先看第七节排查。

---

## 三、任务二场景（约 5 分钟）

如果已经执行过 `作业` → `一键生成两个场景`，这个场景也已经建好了，直接打开 `Assets/Scenes/Task2_Physics.unity` 按 Play 就能跳到最后自检。下面是手动路径。

1. `File > New Scene`，同样选 `Basic (URP)`（或 `Basic (Built-in)`，取决于你的管线）。
2. `GameObject > Create Empty`，命名 `PhysicsPlayground`，`Position` 保持 `(0,0,0)`。
3. 把 `PhysicsPlayground.cs` 拖到这个空物体上。
4. `File > Save As`，保存为 `Assets/Scenes/Task2_Physics.unity`。
5. 按 Play。地面、四面围墙、冰面斜坡、27 个木箱、6 颗弹力球、旋转挡板会在 0.1 秒内全部生成，相机被自动摆到俯瞰位置。

### 3.1 自检五项

1. 弹力球从空中落下，连续弹跳多次；木箱堆稳稳立着不动。
2. 旋转的黄色挡板把撞上来的球拍飞。
3. 按 `1` 投橡胶球、`2` 投冰球、`3` 投弹力球，三者在场上的运动表现明显不同。
4. 按 `R` 能清空并重建箱堆与弹力球。
5. 左上角显示动态物体数、碰撞体数、刚体数、累计碰撞次数四个数字，其中碰撞次数在不断增大。

### 3.2 顺手做两件事

在 Hierarchy 里选中 `PhysicsPlayground`，在 Inspector 里把 `Stack Layers` 改成 4，再按 Play，箱堆会变成 4 层 36 个箱子——录视频时用这个当"参数可调"的佐证。演示完记得改回 3。

另外，把两个场景加进 Build Settings（`File > Build Settings > Add Open Scenes`），这样别人下载仓库后能直接切换场景运行。

---

## 四、录制准备

### 4.1 选工具

**交互演示用 OBS 或系统自带录屏。** 按 `Win + G` 打开 Xbox Game Bar 就能录单个窗口，零安装；想要更干净的画面就装 OBS Studio（免费），场景设一个"窗口捕获"，捕获 Unity 编辑器窗口。

**固定机位动画可用 Unity Recorder。** 在 `Window > Package Manager` 里装 `Unity Recorder`，然后 `Window > General > Recorder > Recorder Window`，加一条 `Movie` 记录器，Source 选 `Game View`，分辨率 1920×1080，帧率 60，点 `START RECORDING`。它的优点是不掉帧、画面干净；缺点是录制期间按固定帧推进，没法同时用键盘操作，所以键盘演示那段还得用 OBS。

我的建议是全程用 OBS 一条录完，省掉拼接的麻烦。

### 4.2 录制参数

| 项目 | 取值 | 理由 |
| --- | --- | --- |
| 分辨率 | 1920×1080 | 作业通用标准 |
| 帧率 | 60 fps | 物理运动在 30 fps 下会显得拖影 |
| 码率 | 6000–8000 Kbps | 再高文件就超 GitHub 单文件 100 MB 限制 |
| 编码 | H.264 + AAC | 兼容性最好 |
| 格式 | MP4 | 同上 |

**Game 视图设置。** 把 Game 视图的分辨率下拉框改成 `16:9` 与 `1920x1080`，这样录出来的画面比例和内容分布都是确定的。

**关掉 Gizmos。** Scene 视图右上角的 `Gizmos` 按钮点灭，场景里就不显示坐标轴和图标了。

**字号问题。** Unity 编辑器界面文字在 1080p 视频里偏小，老师用小窗看会看不清 Inspector 参数。最省事的办法是把 Windows 显示缩放调到 125% 或 150% 再录，或者直接录 2560×1440 后期缩到 1080p。

---

## 五、分镜表（含逐句讲解词）

总长约 4 分 40 秒。左列是操作，右列可以直接照读，也可以按自己的语气改写。

### 开场（0:00–0:20）

| 画面 | 操作 | 讲解词 |
| --- | --- | --- |
| 任务一场景全景，已按 Play | 鼠标不点任何东西，让三个对象都在动 | 「这个演示包含两个任务。前两分钟是任务一，一个完全由代码脚本驱动的动画场景；后面是任务二，一个包含碰撞体、刚体、物理材质的物理交互场景。」 |

### 任务一 · 证明是脚本驱动（0:20–1:20）

| 画面 | 操作 | 讲解词 |
| --- | --- | --- |
| 选中 `AnimatedOrb`，Inspector 显示脚本参数 | 拖动 `Hover Frequency` 从 0.55 到 1.5，再拖回 | 「这个球体的上下浮动、自转、缩放和变色，全部是脚本在每一帧里用正弦函数算出来的。我把浮动频率从 0.55 拖到 1.5，动画立刻变快，说明它不是预先烘焙好的关键帧。」 |
| 同上 | 把脚本组件左上角的勾去掉，物体静止；再勾回来 | 「把脚本组件取消勾选，物体就完全静止了。这就是脚本驱动和时间轴动画最直接的区别：动画的生命周期完全由代码决定。」 |
| 选中 `WaveRow` | 运行时把 `Count` 从 10 改成 20 | 「这一排方块不是我手动摆的，是脚本在运行时按参数生成的。把数量从 10 改成 20，它立刻长出二十个方块。」 |

### 任务一 · 键盘控制（1:20–1:55）

| 画面 | 操作 | 讲解词 |
| --- | --- | --- |
| 选中 `Player` | 按 WASD 绕场移动 | 「第二个形态是键盘控制。移动不是直接改坐标，而是每帧把目标速度写进刚体，所以它有加速和刹车的惯性。」 |
| 同上 | 按空格跳两下，按住 Shift 加速跑 | 「空格跳跃，按住 Shift 加速。落地检测是从球心向下打一条射线，所以它在空中不能二段跳。」 |
| 同上，看左上角面板 | 按 C 三次，颜色依次变化 | 「按 C 切换三种状态：常规、疾速、漂浮。漂浮状态会给刚体施加一个反向力抵消 85% 的重力，这是状态切换真正影响了物理参数，而不只是换个颜色。」 |

### 任务二 · 三件套（1:55–2:40）

| 画面 | 操作 | 讲解词 |
| --- | --- | --- |
| 切到任务二场景，按 Play | 让球落地弹跳几秒 | 「任务二是物理交互场景。场上有二十七个木箱、六颗弹力球、一片冰面斜坡和一块旋转挡板，每个物体都配齐了碰撞体、刚体、物理材质这三样东西。」 |
| 选中一个木箱，Inspector 依次展开三个组件 | 先点 Box Collider，再点 Rigidbody，最后点 Material 槽里的资源 | 「选中一个箱子。第一项是 Box Collider，它定义了碰撞边界，尺寸和网格一致。第二项是 Rigidbody，质量 2.5，开启了重力和碰撞响应。第三项是物理材质，这个箱子用的是木头材质，摩擦 0.6、弹性 0.1。」 |

### 任务二 · 三个反证镜头（2:40–4:10）

这一段是拿分重点，三个镜头分别证明三个组件各自在起作用。

| 画面 | 操作 | 讲解词 |
| --- | --- | --- |
| 选中一个木箱，展开 Box Collider | 勾上 `Is Trigger`，箱子穿地掉下去 | 「先验证碰撞体。把这个箱子的 Is Trigger 勾上，碰撞体不再阻挡物体，它立刻穿过地面往下掉。取消勾选，把它恢复成实体碰撞。」 |
| 打开 `Edit > Project Settings > Physics` | 把 `Gravity Y` 从 -9.81 改成 -2.5 | 「再验证刚体。我把全局重力从负九点八一改成负二点五，场上所有正在弹跳的球立刻飘得更高、落得更慢，说明它们的运动确实由刚体响应重力驱动。改回负九点八一。」 |
| 选中一颗弹力球，展开 Material | 把 Bounciness 从 0.8 改成 0.05，按 R 重置 | 「最后验证物理材质。这颗弹力球的弹性是 0.8，落地能弹很多次。我把弹性改成 0.05，重新投放一颗，它就只弹一下就停住。摩擦系数也一样，冰面的摩擦是 0.04，橡胶是 0.9，所以按二投的冰球会一直滑，按一投的橡胶球很快就停。」 |

### 收尾（4:10–4:40）

| 画面 | 操作 | 讲解词 |
| --- | --- | --- |
| 回到全场俯瞰 | 让画面自然播放几秒，展示 Console 的碰撞日志 | 「总结一下，任务一用三个脚本分别实现了自动循环动画、键盘控制和程序化生成，全部不依赖时间轴；任务二用碰撞体、刚体、物理材质三件套搭出了完整的物理交互。代码和说明都已经放在仓库里，谢谢。」 |

---

## 六、剪辑与压缩

录完先看一遍，重点检查三处：Inspector 参数是否拍清楚、反证镜头的对比是否明显、有没有把误操作录进去。这些用剪映或 DaVinci Resolve 剪掉即可，不需要加特效。

如果成片超过 100 MB，用 ffmpeg 压一次（没装的话先 `winget install Gyan.FFmpeg`）：

```bash
ffmpeg -i 原视频.mp4 -c:v libx264 -crf 24 -preset slow -vf "scale=1920:-2" -c:a aac -b:a 128k 压缩后.mp4
```

`-crf` 越大画质越低、文件越小，24 对屏幕录制来说基本无损，压完通常在 40–80 MB。

**文件命名。** 建议 `学号_姓名_脚本动画与物理交互.mp4`，老师收作业时不用猜是谁的。

---

## 七、排查清单

| 现象 | 原因 | 处理 |
| --- | --- | --- |
| Console 报 `Input` 相关的错 | 工程只启用了新输入系统 | `Project Settings > Player > Active Input Handling` 改成 `Both` |
| 球体按 WASD 不动 | Game 视图没有焦点 | 用鼠标点一下 Game 视图再按键 |
| 球体跳到空中不下来 | 不小心按了两次 C 进了漂浮状态 | 再按一次 C 回到常规 |
| 球体穿过地面 | 场景里没放 Plane，或者 Plane 的 Collider 被删了 | 补一个 Plane，确认带 Mesh Collider |
| 物体是粉红色 / 紫色 | 材质着色器与渲染管线不匹配 | 本项目脚本用默认材质改色，正常不会出现；若出现，检查是否误用了 URP 模板建工程又切了管线 |
| 任务二场地没生成 | 脚本没挂上，或挂在了子物体上 | 确认 `PhysicsPlayground` 这个空物体上确实有该组件 |
| 箱堆缓慢滑动 | 木头摩擦 0.6 在长斜坡上确实会滑 | 这是设计内的表现，讲课时正好可以说明摩擦系数的意义 |

---

## 八、上传 GitHub

### 8.1 工程文件已经补齐

仓库里的 `unity/` 现在是一个**完整的 Unity 工程目录**，包含 `Assets`（场景、材质、脚本）、`ProjectSettings`、`Packages` 三部分，已经可以直接用 Unity Hub 的「添加项目」打开。这一步不用你再动手。

如果你后来在 Unity 里改了场景或加了物体，记得把这几个文件的变化同步进仓库：`unity/Assets/Scenes/*.unity`、`unity/Assets/Materials/*.mat`、以及它们同名的 `.meta` 文件。`.meta` 千万不能漏——GUID 就写在里面，缺了会导致场景里的脚本引用失效。

`Library`、`Temp`、`Logs` 这些缓存目录没有提交，它们有几 GB，Unity 打开工程时会自动重建。`.gitignore` 已经把它们挡住了。

### 8.2 放视频

有三个方案，按你的实际情况选一个：

**方案 A（推荐）· 视频进仓库，控制在 100 MB 以内。** 把压缩后的 mp4 放到 `video/` 目录，改名为 `demo.mp4`。GitHub 单文件上限 100 MB，超过就会被拒。

**方案 B · 视频用 Git LFS。** 适合成片质量要求高、体积超过 100 MB 的情况。在仓库目录里执行：

```bash
git lfs install
git lfs track "*.mp4"
```

这两条命令会自动往 `.gitattributes` 里追加 LFS 规则，然后正常提交即可。注意 LFS 免费额度是 1 GB 存储、1 GB 流量，作业够用。

**方案 C · 视频外链。** 把视频传到 B 站（设成不公开）或网盘，README 里放链接。仓库最轻，老师看也方便，但依赖外部平台，链接可能失效。

### 8.3 建仓库并推送

先在浏览器打开 `https://github.com/new`，仓库名填 `script-animation-and-physics`，可见性选 `Public`（作业一般要公开），**不要勾选** `Add a README file`、`.gitignore`、`license` 这三项，否则推送时会产生冲突。

然后在仓库根目录（就是这个 `2026-12-02-18-59-33` 文件夹）打开 Git Bash，依次执行：

```bash
git init -b main
git config user.name "你的名字"
git config user.email "你的邮箱"

git add .
git commit -m "feat: 脚本驱动动画与物理交互场景（任务一 / 任务二）"

git remote add origin https://github.com/你的用户名/script-animation-and-physics.git
git push -u origin main
```

第一次 push 会弹出浏览器让你登录 GitHub，登录完就推上去了。

**如果 push 报 `file is 105.00 MB; this exceeds GitHub's file size limit`**，说明视频太大，回到 8.2 选方案 B 或 C，并把已经 commit 进历史的大文件移出：

```bash
git rm --cached video/demo.mp4
git commit --amend --no-edit
git push -f
```

### 8.4 推送后补一次 README

仓库推上去之后，在网页上直接编辑 `README.md`，把最上面替换成你的信息：

```markdown
# 脚本驱动动画与物理交互（任务一 / 任务二）

- 姓名：你的姓名
- 学号：你的学号
- 班级：你的班级
- 演示视频：[点击观看](video/demo.mp4)（或 B 站链接）
```

---

## 九、提交前检查清单

- [ ] 用无痕窗口打开仓库地址，确认不登录也能看到内容（说明是 Public）
- [ ] `unity/Assets/Scripts` 下七个 `.cs` 文件都在
- [ ] `unity/` 下有 `Assets`、`ProjectSettings`、`Packages` 三个文件夹
- [ ] `Library`、`Temp`、`Logs`、`obj` 没有被提交（网页上看不到这些目录）
- [ ] README 顶部有姓名、学号、视频链接
- [ ] 视频能在网页上直接播放（或外链可访问）
- [ ] 视频里能看清 Inspector 的三个组件和三次反证操作
- [ ] 仓库总大小小于 1 GB

---

## 十、参考资料

Unity Technologies. "Recorder." *Unity Manual*, https://docs.unity3d.com/Packages/com.unity.recorder@4.0/manual/index.html.

GitHub. "About large files on GitHub." *GitHub Docs*, https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-large-files-on-github.

GitHub. "Git LFS." *GitHub Docs*, https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-git-large-file-storage.

FFmpeg. "FFmpeg Documentation." *ffmpeg.org*, https://ffmpeg.org/documentation.html.
