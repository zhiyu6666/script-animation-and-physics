using System.Collections.Generic;
using Homework.Shared;
using UnityEngine;

namespace Homework.Task2
{
#if UNITY_6000_0_OR_NEWER
    using SurfaceMaterial = UnityEngine.PhysicsMaterial;
#else
    using SurfaceMaterial = UnityEngine.PhysicMaterial;
#endif

    /// <summary>
    /// 任务二 · 完整物理交互场景（一键生成）。
    ///
    /// 场景里同时存在多类参与物理交互的物体，并且每类都按顺序配齐了三件套：
    ///   1) 碰撞体 Collider        —— 定义碰撞边界（形状与体积）
    ///   2) 刚体   Rigidbody       —— 赋予质量，让重力与碰撞冲量真正生效
    ///   3) 物理材质 PhysicMaterial —— 定义摩擦（会不会滑）与弹性（会不会弹）
    ///
    /// 材质差异被刻意放大，方便一眼看出物理材质在起作用：
    ///   橡胶球落在普通地面 → 弹一两下就停
    ///   冰面上的物体       → 几乎不减速地一直滑
    ///   弹力球             → 连续高弹跳
    ///
    /// 使用方法：新建空场景 → 新建空物体 → 挂上本脚本 → Play。
    /// 地面、围墙、斜坡、堆叠箱、弹力球、旋转挡板都会由脚本自动生成。
    /// </summary>
    [AddComponentMenu("作业/任务二/物理交互场景 PhysicsPlayground")]
    public class PhysicsPlayground : MonoBehaviour
    {
        public enum SurfaceKind { Rubber = 0, Ice = 1, Bouncy = 2, Wood = 3 }

        [Header("场地尺寸")]
        [Tooltip("场地半径，最终地面是边长 2 倍于此的正方形。")]
        public float arenaHalfSize = 9.5f;

        [Tooltip("围墙高度，防止物体被弹飞出场。")]
        public float wallHeight = 1.6f;

        [Header("重力")]
        [Tooltip("场景重力加速度，地球表面约为 -9.81。")]
        public Vector3 gravity = new Vector3(0f, -9.81f, 0f);

        [Header("堆叠箱（木头材质）")]
        [Range(1, 6)] public int stackColumns = 3;
        [Range(1, 6)] public int stackRows = 3;
        [Range(1, 6)] public int stackLayers = 3;
        public Vector3 stackOrigin = new Vector3(3.5f, 0f, 1.5f);

        [Header("弹力球")]
        [Range(0, 12)] public int bouncyBallCount = 6;

        [Header("冰面斜坡")]
        public Vector3 rampPosition = new Vector3(-5.5f, 1.15f, 1f);
        public Vector3 rampSize = new Vector3(7f, 0.4f, 4.5f);
        [Tooltip("斜坡绕 Z 轴倾斜的角度，负值表示右端更低，物体会向右滑落。")]
        public float rampTiltDegrees = -13f;

        [Header("旋转挡板（运动学刚体）")]
        public Vector3 spinnerPosition = new Vector3(0f, 1.0f, -4.8f);
        public Vector3 spinnerSize = new Vector3(7f, 0.4f, 0.8f);
        public float spinnerDegreesPerSecond = 80f;

        [Header("场景附加")]
        [Tooltip("勾选后地面与围墙也会带上运动学刚体，使场景里每个物体都同时具备碰撞体与刚体。")]
        public bool addKinematicRigidbodyToEnvironment = true;

        [Tooltip("勾选后放宽全局反弹阈值，否则低速反弹会被物理引擎直接吃掉，弹力球看起来像砸在地上。")]
        public bool tuneGlobalPhysics = true;

        [Tooltip("勾选后自动把主相机摆到能俯瞰全场的位置。")]
        public bool autoFrameCamera = true;

        [Header("运行时操作")]
        public KeyCode resetKey = KeyCode.R;
        [Tooltip("按 1 / 2 / 3 键，从上方向场地投下一颗对应材质的球。")]
        public KeyCode spawnRubberKey = KeyCode.Alpha1;
        public KeyCode spawnIceKey = KeyCode.Alpha2;
        public KeyCode spawnBouncyKey = KeyCode.Alpha3;

        // ---- 材质缓存 ----
        SurfaceMaterial _matGround;
        SurfaceMaterial _matRubber;
        SurfaceMaterial _matIce;
        SurfaceMaterial _matBouncy;
        SurfaceMaterial _matWood;

        // ---- 运行时对象表 ----
        readonly List<GameObject> _dynamicObjects = new List<GameObject>();
        int _spawnCounter;

        // ---- 对外只读数据，供界面显示 ----
        public int DynamicObjectCount { get { return _dynamicObjects.Count; } }
        public int ColliderCount { get; private set; }
        public int RigidbodyCount { get; private set; }

        // ==================================================================
        // 生命周期
        // ==================================================================
        void Awake()
        {
            ApplyGlobalSettings();
            CreateMaterials();
            EnsureCamera();
            EnsureLight();
            BuildStaticEnvironment();
            BuildRamp();
            BuildStack();
            BuildBouncyBalls();
            BuildSpinner();
            RecountComponents();
            LogBuildSummary();
        }

        /// <summary>把生成结果打到 Console，录视频时能直接证明场景里到底有多少物体。</summary>
        void LogBuildSummary()
        {
            int boxes = stackColumns * stackRows * stackLayers;
            Debug.Log(string.Format(
                "[物理场景] 已生成：木箱 {0} 个（{1}×{2}×{3}）、弹力球 {4} 颗、旋转挡板 1 块；" +
                "碰撞体 {5} 个、刚体 {6} 个；场地 {7}×{7} 米",
                boxes, stackColumns, stackRows, stackLayers, bouncyBallCount,
                ColliderCount, RigidbodyCount, (arenaHalfSize * 2f).ToString("0.#")));
        }

        void Update()
        {
            // 统一走 InputCompat：Unity 6 新建工程若只启用了新输入系统，
            // 直接读 UnityEngine.Input 会抛异常，这里两种后端都兼容
            if (InputCompat.GetKeyDown(resetKey))
            {
                ResetScene();
                return;
            }

            if (InputCompat.GetKeyDown(spawnRubberKey)) SpawnBall(SurfaceKind.Rubber);
            else if (InputCompat.GetKeyDown(spawnIceKey)) SpawnBall(SurfaceKind.Ice);
            else if (InputCompat.GetKeyDown(spawnBouncyKey)) SpawnBall(SurfaceKind.Bouncy);
        }

        // ==================================================================
        // 全局物理设置与材质
        // ==================================================================
        void ApplyGlobalSettings()
        {
            Physics.gravity = gravity;

            if (tuneGlobalPhysics)
            {
                // 默认阈值偏大：低于该速度的接触不算反弹，
                // 弹力球连续弹跳的尾巴会被吃掉。调低后弹跳更连贯。
                Physics.bounceThreshold = 0.55f;
            }
        }

        void CreateMaterials()
        {
            _matGround = PhysicsMaterialLibrary.Ground();
            _matRubber = PhysicsMaterialLibrary.Rubber();
            _matIce = PhysicsMaterialLibrary.Ice();
            _matBouncy = PhysicsMaterialLibrary.Bouncy();
            _matWood = PhysicsMaterialLibrary.Wood();
        }

        SurfaceMaterial MaterialOf(SurfaceKind kind)
        {
            switch (kind)
            {
                case SurfaceKind.Ice: return _matIce;
                case SurfaceKind.Bouncy: return _matBouncy;
                case SurfaceKind.Wood: return _matWood;
                default: return _matRubber;
            }
        }

        static Color ColorOf(SurfaceKind kind)
        {
            switch (kind)
            {
                case SurfaceKind.Ice: return new Color(0.55f, 0.85f, 1.00f);
                case SurfaceKind.Bouncy: return new Color(1.00f, 0.40f, 0.62f);
                case SurfaceKind.Wood: return new Color(0.85f, 0.68f, 0.45f);
                default: return new Color(1.00f, 0.56f, 0.32f);
            }
        }

        // ==================================================================
        // 静态环境：地面 + 四面围墙
        // ==================================================================
        void BuildStaticEnvironment()
        {
            float half = arenaHalfSize;
            float t = 0.5f;
            Color wallColor = new Color(0.24f, 0.30f, 0.42f);

            // 地面：顶面刚好落在 y = 0
            CreateBoxObject("地面 Ground",
                new Vector3(0f, -t * 0.5f, 0f),
                new Vector3(half * 2f, t, half * 2f),
                Quaternion.identity,
                _matGround,
                new Color(0.30f, 0.38f, 0.52f),
                false);

            CreateBoxObject("围墙 North", new Vector3(0f, wallHeight * 0.5f, half),
                new Vector3(half * 2f, wallHeight, t), Quaternion.identity, _matRubber, wallColor, false);
            CreateBoxObject("围墙 South", new Vector3(0f, wallHeight * 0.5f, -half),
                new Vector3(half * 2f, wallHeight, t), Quaternion.identity, _matRubber, wallColor, false);
            CreateBoxObject("围墙 East", new Vector3(half, wallHeight * 0.5f, 0f),
                new Vector3(t, wallHeight, half * 2f), Quaternion.identity, _matRubber, wallColor, false);
            CreateBoxObject("围墙 West", new Vector3(-half, wallHeight * 0.5f, 0f),
                new Vector3(t, wallHeight, half * 2f), Quaternion.identity, _matRubber, wallColor, false);
        }

        void BuildRamp()
        {
            Quaternion rot = Quaternion.Euler(0f, 0f, rampTiltDegrees);
            CreateBoxObject("冰面斜坡 IceRamp", rampPosition, rampSize, rot,
                _matIce, new Color(0.52f, 0.84f, 1.00f), false);
        }

        // ==================================================================
        // 动态物体
        // ==================================================================
        void BuildStack()
        {
            float size = 1.0f;
            float gap = 0.02f;

            for (int y = 0; y < stackLayers; y++)
            {
                for (int x = 0; x < stackColumns; x++)
                {
                    for (int z = 0; z < stackRows; z++)
                    {
                        Vector3 pos = stackOrigin + new Vector3(
                            x * (size + gap) - (stackColumns - 1) * (size + gap) * 0.5f,
                            size * 0.5f + y * (size + gap),
                            z * (size + gap) - (stackRows - 1) * (size + gap) * 0.5f);

                        GameObject box = CreateBoxObject(
                            string.Format("堆叠箱 {0}-{1}-{2}", x, y, z),
                            pos, Vector3.one * size, Quaternion.identity,
                            _matWood, ColorOf(SurfaceKind.Wood), true);

                        box.AddComponent<CollisionCounter>();
                        _dynamicObjects.Add(box);
                    }
                }
            }
        }

        void BuildBouncyBalls()
        {
            for (int i = 0; i < bouncyBallCount; i++)
            {
                float x = Random.Range(-arenaHalfSize * 0.5f, arenaHalfSize * 0.5f);
                float z = Mathf.Lerp(-arenaHalfSize * 0.4f, -2f, (i + 0.5f) / Mathf.Max(1, bouncyBallCount));
                float y = 4f + i * 1.2f;

                GameObject ball = CreateSphereObject("弹力球 " + i, new Vector3(x, y, z), 0.45f,
                    _matBouncy, ColorOf(SurfaceKind.Bouncy));
                ball.AddComponent<CollisionCounter>();
                _dynamicObjects.Add(ball);
            }
        }

        void BuildSpinner()
        {
            GameObject bar = CreateBoxObject("旋转挡板 Spinner", spinnerPosition, spinnerSize,
                Quaternion.identity, _matRubber, new Color(0.95f, 0.85f, 0.35f), true);

            Rigidbody rb = bar.GetComponent<Rigidbody>();
            if (rb != null)
            {
                // 运动学刚体：自身不受重力与碰撞推力影响，但会把撞上来的动态物体推开
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            Spinner spinner = bar.AddComponent<Spinner>();
            spinner.degreesPerSecond = new Vector3(0f, spinnerDegreesPerSecond, 0f);
            bar.AddComponent<CollisionCounter>();
        }

        void SpawnBall(SurfaceKind kind)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float radius = Random.Range(2f, arenaHalfSize * 0.55f);
            Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, 10f + _spawnCounter * 0.3f, Mathf.Sin(angle) * radius);

            GameObject ball = CreateSphereObject("投放球 " + kind + " " + _spawnCounter, pos, 0.45f,
                MaterialOf(kind), ColorOf(kind));
            ball.AddComponent<CollisionCounter>();
            _dynamicObjects.Add(ball);
            _spawnCounter++;
            RecountComponents();
        }

        // ==================================================================
        // 通用构建工具
        // ==================================================================
        GameObject CreateBoxObject(string name, Vector3 position, Vector3 size, Quaternion rotation,
                                   SurfaceMaterial material, Color color, bool dynamic)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            go.transform.rotation = rotation;
            go.transform.localScale = size;

            ConfigurePhysics(go, material, color, dynamic, false);
            return go;
        }

        GameObject CreateSphereObject(string name, Vector3 position, float radius,
                                      SurfaceMaterial material, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * radius * 2f;
            ConfigurePhysics(go, material, color, true, true);
            return go;
        }

        /// <summary>
        /// 给物体配齐「碰撞体 + 刚体 + 物理材质」三件套，并上色。
        /// </summary>
        void ConfigurePhysics(GameObject go, SurfaceMaterial material, Color color, bool dynamic, bool isBall)
        {
            // 1) 碰撞体：CreatePrimitive 自带 BoxCollider / SphereCollider，这里兜底并绑定材质
            Collider col = go.GetComponent<Collider>();
            if (col == null)
                col = isBall ? (Collider)go.AddComponent<SphereCollider>() : (Collider)go.AddComponent<BoxCollider>();
            col.sharedMaterial = material;

            // 2) 刚体：动态物体参与重力与碰撞响应；静态物体加运动学刚体锁定位置
            if (dynamic)
            {
                Rigidbody rb = go.AddComponent<Rigidbody>();
                rb.mass = isBall ? 1.2f : 2.5f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = isBall
                    ? CollisionDetectionMode.ContinuousDynamic
                    : CollisionDetectionMode.Discrete;
            }
            else if (addKinematicRigidbodyToEnvironment)
            {
                Rigidbody rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            // 3) 上色：URP 用 _BaseColor，内置管线用 _Color，两个都试一遍即可兼容两种管线
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                Material instance = renderer.material;
                if (instance.HasProperty("_BaseColor")) instance.SetColor("_BaseColor", color);
                if (instance.HasProperty("_Color")) instance.SetColor("_Color", color);
                if (instance.HasProperty("_Smoothness")) instance.SetFloat("_Smoothness", 0.4f);
                if (instance.HasProperty("_Glossiness")) instance.SetFloat("_Glossiness", 0.4f);
            }
        }

        // ==================================================================
        // 辅助：相机与灯光（新建空场景时兜底，已有则不重复创建）
        // ==================================================================
        void EnsureCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.06f, 0.09f, 0.14f);
            }

            if (!autoFrameCamera)
                return;

            // 取景按场地尺寸推算：场地越大相机越远，保证物体始终占据画面主体
            float a = Mathf.Max(4f, arenaHalfSize);
            cam.transform.position = new Vector3(0f, a * 0.90f, -a * 1.63f);
            cam.transform.rotation = Quaternion.Euler(30f, 0f, 0f);
        }

        void EnsureLight()
        {
            if (FindFirst<Light>() != null)
                return;

            GameObject lightObj = new GameObject("Directional Light");
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            lightObj.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        }

        // ==================================================================
        // 重置与统计
        // ==================================================================
        public void ResetScene()
        {
            CollisionCounter.ResetCounter();

            foreach (GameObject go in _dynamicObjects)
            {
                if (go != null) Destroy(go);
            }
            _dynamicObjects.Clear();
            _spawnCounter = 0;

            BuildStack();
            BuildBouncyBalls();
            RecountComponents();
        }

        void RecountComponents()
        {
            ColliderCount = FindAll<Collider>().Length;
            RigidbodyCount = FindAll<Rigidbody>().Length;
        }

        // 新版 Unity 把 FindObjectsOfType 标记为过时，这里按版本分支，避免编译警告
        static T[] FindAll<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindObjectsByType<T>(FindObjectsSortMode.None);
#else
            return Object.FindObjectsOfType<T>();
#endif
        }

        static T FindFirst<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindFirstObjectByType<T>();
#else
            return Object.FindObjectOfType<T>();
#endif
        }

        void OnGUI()
        {
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.fontSize = 13;
            style.normal.textColor = Color.white;

            GUIStyle title = new GUIStyle(style);
            title.fontStyle = FontStyle.Bold;
            title.fontSize = 14;

            string line1 = "动态物体 " + DynamicObjectCount + "　碰撞体 " + ColliderCount + "　刚体 " + RigidbodyCount;
            string line2 = "累计碰撞次数 " + CollisionCounter.TotalContacts;
            string line3 = "材质：橡胶 0.90/0.25　冰面 0.04/0.05　弹力 0.35/0.80";
            string line4 = "　　　木头 0.60/0.10　地面 0.85/0.05（摩擦/弹性）";
            string line5 = "按键：1 橡胶球　2 冰球　3 弹力球　R 重置";

            GUI.Box(new Rect(12f, 122f, 372f, 118f), GUIContent.none);
            GUI.Label(new Rect(24f, 128f, 350f, 22f), "【任务二 · 物理交互场景】", title);
            GUI.Label(new Rect(24f, 150f, 350f, 20f), line1, style);
            GUI.Label(new Rect(24f, 168f, 350f, 20f), line2, style);
            GUI.Label(new Rect(24f, 186f, 350f, 20f), line3, style);
            GUI.Label(new Rect(24f, 204f, 350f, 20f), line4, style);
            GUI.Label(new Rect(24f, 222f, 350f, 20f), line5, style);
        }
    }
}
