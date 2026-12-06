#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using Homework.Task1;
using Homework.Task2;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Homework.EditorTools
{
    /// <summary>
    /// 一键生成两个作业场景。
    ///
    /// 为什么需要这一步：Unity 的场景文件（.unity）是 YAML，其中的脚本引用靠 GUID 定位，
    /// 而 GUID 是 Unity 导入脚本时写进 .meta 文件的。因此场景无法随脚本一起交付，
    /// 必须在目标工程里由编辑器生成一次。本脚本把「手动摆物体」这件事自动化，
    /// 生成的场景与手动搭建的结果完全一致，且位置、参数、材质都已经填好。
    ///
    /// 用法：脚本编译完成后，点顶部菜单 作业 → 一键生成两个场景（推荐）。
    /// </summary>
    public static class SceneBootstrapper
    {
        const string SceneFolder = "Assets/Scenes";
        const string MaterialFolder = "Assets/Materials";
        const string Task1Path = SceneFolder + "/Task1_ScriptAnimation.unity";
        const string Task2Path = SceneFolder + "/Task2_Physics.unity";
        const string CombinedPath = SceneFolder + "/Task3_ScriptAnimationAndPhysics.unity";

        // ==================================================================
        // 菜单入口
        // ==================================================================
        [MenuItem("作业/一键生成两个场景（推荐）", false, 0)]
        public static void BuildAll()
        {
            if (!Prepare()) return;

            BuildTask1Scene();
            BuildTask2Scene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 批处理模式（-batchmode）下不允许弹窗，否则进程会挂住
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "生成完成",
                    "两个场景已生成并登记到 Build Settings：\n\n" +
                    Task1Path + "\n" +
                    Task2Path + "\n\n" +
                    "现在直接按 Play 即可验证。录视频前建议先分别打开两个场景各跑一次。\n\n" +
                    "如果只录一条视频，可以再用菜单「生成合并场景」把两个任务合到一个场景里。",
                    "好");
            }
        }

        [MenuItem("作业/只生成任务一场景", false, 20)]
        public static void BuildTask1Only()
        {
            if (!Prepare()) return;
            BuildTask1Scene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("作业/只生成任务二场景", false, 21)]
        public static void BuildTask2Only()
        {
            if (!Prepare()) return;
            BuildTask2Scene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("作业/生成合并场景（两个任务同场，单次录屏用）", false, 30)]
        public static void BuildCombinedOnly()
        {
            if (!Prepare()) return;
            BuildCombinedScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "合并场景已生成",
                    "场景路径：" + CombinedPath + "\n\n" +
                    "这个场景同时包含两个任务的内容：\n" +
                    "· 场地边缘：脚本动画球、程序化波浪阵列\n" +
                    "· 场地中央：物理交互场景\n" +
                    "· 靠前位置：键盘控制的球，可以撞进箱堆\n\n" +
                    "适合一次录完；如果老师要求两个任务分开演示，还是用前两个场景。",
                    "好");
            }
        }

        // ==================================================================
        // 场景一：脚本驱动动画
        // ==================================================================
        static void BuildTask1Scene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            EnsureFolder(SceneFolder);
            EnsureFolder(MaterialFolder);

            // --- 相机：略高一点向下看，三个对象都能进画面 ---
            Camera cam = Camera.main;
            if (cam == null)
            {
#if UNITY_2023_1_OR_NEWER
                cam = Object.FindFirstObjectByType<Camera>();
#else
                cam = Object.FindObjectOfType<Camera>();
#endif
            }

            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 5f, -9f);
                cam.transform.rotation = Quaternion.Euler(18f, 0f, 0f);
                cam.fieldOfView = 55f;
            }

            // --- 地面：Plane 默认边长 10，缩放 2 倍即 20×20 ---
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(2f, 1f, 2f);
            ApplyMaterial(ground, "M_Ground", new Color(0.40f, 0.44f, 0.52f));

            // --- 对象一：自动循环脚本动画 ---
            GameObject orb = CreateAnimatedOrb(new Vector3(-3f, 1.5f, 0f));

            // --- 对象二：程序化波浪阵列（子物体在运行时由脚本生成） ---
            CreateWaveRow(new Vector3(2.5f, 0.4f, 0f));

            // --- 对象三：键盘控制（Rigidbody 由 RequireComponent 自动补上） ---
            CreatePlayer(new Vector3(0f, 1f, 2.5f));

            // --- 保存 ---
            bool saved = EditorSceneManager.SaveScene(scene, Task1Path);
            RegisterScene(Task1Path);

            if (saved)
            {
                Selection.activeGameObject = orb;
                Debug.Log("[作业] 任务一场景已生成：" + Task1Path);
            }
            else
            {
                Debug.LogError("[作业] 任务一场景保存失败，请检查 " + SceneFolder + " 是否可写。");
            }
        }

        // ==================================================================
        // 场景二：物理交互（物体在运行时由 PhysicsPlayground 自动生成）
        // ==================================================================
        static void BuildTask2Scene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            EnsureFolder(SceneFolder);

            GameObject root = new GameObject("PhysicsPlayground");
            root.transform.position = Vector3.zero;

            PhysicsPlayground playground = root.AddComponent<PhysicsPlayground>();
            EditorUtility.SetDirty(playground);

            bool saved = EditorSceneManager.SaveScene(scene, Task2Path);
            RegisterScene(Task2Path);

            if (saved)
            {
                Selection.activeGameObject = root;
                Debug.Log("[作业] 任务二场景已生成：" + Task2Path);
            }
            else
            {
                Debug.LogError("[作业] 任务二场景保存失败，请检查 " + SceneFolder + " 是否可写。");
            }
        }

        // ==================================================================
        // 场景三：两个任务合并到同一场景（单次录屏用）
        // ==================================================================
        static void BuildCombinedScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            EnsureFolder(SceneFolder);
            EnsureFolder(MaterialFolder);

            Camera cam = Camera.main;
            if (cam == null)
            {
#if UNITY_2023_1_OR_NEWER
                cam = Object.FindFirstObjectByType<Camera>();
#else
                cam = Object.FindObjectOfType<Camera>();
#endif
            }

            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 16f, -24f);
                cam.transform.rotation = Quaternion.Euler(30f, 0f, 0f);
                cam.fieldOfView = 55f;
            }

            // --- 物理交互场景：物体在运行时由脚本生成，覆盖 -14 ~ 14 的场地 ---
            GameObject root = new GameObject("PhysicsPlayground");
            root.transform.position = Vector3.zero;
            PhysicsPlayground playground = root.AddComponent<PhysicsPlayground>();
            EditorUtility.SetDirty(playground);

            // --- 任务一的三个脚本对象，摆在场地内侧边缘，不挡中央的物理演示 ---
            GameObject orb = CreateAnimatedOrb(new Vector3(-10f, 2.4f, 9f));

            GameObject wave = CreateWaveRow(new Vector3(10f, 0.45f, 10f));
            ProceduralWaveRow row = wave.GetComponent<ProceduralWaveRow>();
            if (row != null)
            {
                row.count = 8;          // 缩短一点，避免顶到右侧围墙
                row.spacing = 0.9f;
                row.amplitude = 0.6f;
                EditorUtility.SetDirty(row);
            }

            // 键盘控制的球放在靠近相机的一侧，可以直接冲进箱堆
            CreatePlayer(new Vector3(0f, 1.2f, 7f));

            bool saved = EditorSceneManager.SaveScene(scene, CombinedPath);
            RegisterScene(CombinedPath);

            if (saved)
            {
                Selection.activeGameObject = root;
                Debug.Log("[作业] 合并场景已生成：" + CombinedPath);
            }
            else
            {
                Debug.LogError("[作业] 合并场景保存失败，请检查 " + SceneFolder + " 是否可写。");
            }
        }

        // ==================================================================
        // 场景对象的复用构造（任务一场景与合并场景共用）
        // ==================================================================
        static GameObject CreateAnimatedOrb(Vector3 position)
        {
            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "AnimatedOrb";
            orb.transform.position = position;
            ApplyMaterial(orb, "M_Orb", new Color(0.22f, 0.80f, 1.00f));

            ScriptDrivenAnimator anim = orb.AddComponent<ScriptDrivenAnimator>();
            anim.hoverAmplitude = 0.45f;
            anim.hoverFrequency = 0.55f;
            anim.spinDegreesPerSecond = 90f;
            anim.breathAmplitude = 0.14f;
            anim.colorA = new Color(0.22f, 0.80f, 1.00f);
            anim.colorB = new Color(1.00f, 0.36f, 0.62f);
            EditorUtility.SetDirty(anim);
            return orb;
        }

        static GameObject CreateWaveRow(Vector3 position)
        {
            GameObject wave = new GameObject("WaveRow");
            wave.transform.position = position;
            ProceduralWaveRow row = wave.AddComponent<ProceduralWaveRow>();
            row.count = 10;
            row.spacing = 1.0f;
            row.phaseStep = 0.55f;
            row.amplitude = 0.7f;
            EditorUtility.SetDirty(row);
            return wave;
        }

        static GameObject CreatePlayer(Vector3 position)
        {
            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            player.name = "Player";
            player.transform.position = position;
            ApplyMaterial(player, "M_Player", new Color(0.30f, 0.82f, 1.00f));

            KeyboardDrivenController controller = player.AddComponent<KeyboardDrivenController>();
            EditorUtility.SetDirty(controller);
            return player;
        }

        // ==================================================================
        // 工具
        // ==================================================================

        /// <summary>统一下水前检查：是否在播放、是否愿意保存当前场景。</summary>
        static bool Prepare()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("请先退出播放模式", "生成场景需要退出 Play 模式后再执行。", "好");
                return false;
            }

            return EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        }

        /// <summary>
        /// 给物体套一个材质资产。第一次调用时从默认图元材质克隆，
        /// 这样无论工程是 URP 还是内置管线，拿到的都是当前管线的正确着色器。
        /// </summary>
        static void ApplyMaterial(GameObject go, string assetName, Color color)
        {
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer == null) return;

            string path = MaterialFolder + "/" + assetName + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (mat == null)
            {
                Material source = null;

                // 用一个临时立方体取当前管线的默认材质，取完立刻销毁
                GameObject probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Renderer probeRenderer = probe.GetComponent<Renderer>();
                if (probeRenderer != null)
                    source = probeRenderer.sharedMaterial;
                Object.DestroyImmediate(probe);

                if (source != null)
                {
                    mat = new Material(source);
                }
                else
                {
                    Shader fallback = Shader.Find("Universal Render Pipeline/Lit");
                    if (fallback == null) fallback = Shader.Find("Standard");
                    if (fallback == null)
                    {
                        Debug.LogWarning("[作业] 找不到可用的光照着色器，材质将使用引擎默认值。");
                        return;
                    }
                    mat = new Material(fallback);
                }

                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.35f);

                AssetDatabase.CreateAsset(mat, path);
            }

            renderer.sharedMaterial = mat;
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;

            string parent = Path.GetDirectoryName(folder);
            string leaf = Path.GetFileName(folder);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(leaf)) return;

            parent = parent.Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);

            AssetDatabase.CreateFolder(parent, leaf);
        }

        static void RegisterScene(string path)
        {
            List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (list.Exists(s => s.path == path)) return;

            list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
#endif
