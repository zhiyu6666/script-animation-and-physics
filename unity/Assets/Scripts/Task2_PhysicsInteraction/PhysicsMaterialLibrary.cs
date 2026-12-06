using UnityEngine;

namespace Homework.Task2
{
#if UNITY_6000_0_OR_NEWER
    using SurfaceMaterial = UnityEngine.PhysicsMaterial;
#else
    using SurfaceMaterial = UnityEngine.PhysicMaterial;
#endif

    /// <summary>
    /// 任务二 · 物理材质（Physics / Physic Material）预设库。
    ///
    /// 物理材质不描述物体形状，只描述「两个表面接触时怎么互动」：
    ///   Dynamic Friction（动态摩擦）—— 已经在滑动时的阻力系数
    ///   Static  Friction（静态摩擦）—— 静止时抵抗起步的系数，一般略大于动态摩擦
    ///   Bounciness（弹性）          —— 0 表示几乎不反弹，1 表示接近完全弹性碰撞
    ///
    /// 这里用代码在运行时创建不同手感的材质，避免手动拖拽时把参数记错。
    /// Unity 6 把类名从 PhysicMaterial 改成 PhysicsMaterial，文件顶部已做别名适配。
    /// </summary>
    public static class PhysicsMaterialLibrary
    {
        public static SurfaceMaterial Create(string name, float dynamicFriction, float staticFriction, float bounciness)
        {
            // 不依赖带参构造函数：Unity 6 的 PhysicsMaterial 与旧版 PhysicMaterial 构造函数签名不完全一致
            SurfaceMaterial mat = new SurfaceMaterial();
            mat.name = name;
            mat.dynamicFriction = Mathf.Clamp01(dynamicFriction);
            mat.staticFriction = Mathf.Clamp01(staticFriction);
            mat.bounciness = Mathf.Clamp01(bounciness);

            // 摩擦取两表面的平均值；弹性取两者最大值——碰撞时只要有一方很弹，就会弹起来
#if UNITY_6000_0_OR_NEWER
            mat.frictionCombine = PhysicsMaterialCombine.Average;
            mat.bounceCombine = PhysicsMaterialCombine.Maximum;
#else
            mat.frictionCombine = PhysicMaterialCombine.Average;
            mat.bounceCombine = PhysicMaterialCombine.Maximum;
#endif
            return mat;
        }

        /// <summary>橡胶：高摩擦、中低弹性，落地后很快停住。</summary>
        public static SurfaceMaterial Rubber()
        {
            return Create("橡胶 Rubber", 0.90f, 1.00f, 0.25f);
        }

        /// <summary>冰面：极低摩擦，物体几乎不减速地滑行。</summary>
        public static SurfaceMaterial Ice()
        {
            return Create("冰面 Ice", 0.04f, 0.06f, 0.05f);
        }

        /// <summary>弹力球：中摩擦、高弹性，落地后连续反弹（0.8 已足够弹，且不会因求解误差越弹越高）。</summary>
        public static SurfaceMaterial Bouncy()
        {
            return Create("弹力 Bouncy", 0.35f, 0.45f, 0.80f);
        }

        /// <summary>木头：堆叠用的中等摩擦材质，堆起来不会自己滑塌。</summary>
        public static SurfaceMaterial Wood()
        {
            return Create("木头 Wood", 0.60f, 0.70f, 0.10f);
        }

        /// <summary>地面：摩擦高、弹性低，保证物体落地后能停下来。</summary>
        public static SurfaceMaterial Ground()
        {
            return Create("地面 Ground", 0.85f, 0.95f, 0.05f);
        }
    }
}
