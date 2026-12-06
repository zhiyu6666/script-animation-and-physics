using UnityEngine;

namespace Homework.Shared
{
    /// <summary>
    /// 版本兼容层。
    /// Unity 6（6000.x）把 Rigidbody.velocity 改名为 linearVelocity，
    /// 把 PhysicMaterial 改名为 PhysicsMaterial。为了让同一套代码在
    /// Unity 2021 LTS ~ Unity 6 之间都能零警告编译，这里用条件编译做适配。
    /// </summary>
    public static class PhysicsCompat
    {
        /// <summary>读取刚体的线速度（自动适配 Unity 6 的 API 改名）。</summary>
        public static Vector3 GetLinearVelocity(this Rigidbody body)
        {
#if UNITY_6000_0_OR_NEWER
            return body.linearVelocity;
#else
            return body.velocity;
#endif
        }

        /// <summary>写入刚体的线速度（自动适配 Unity 6 的 API 改名）。</summary>
        public static void SetLinearVelocity(this Rigidbody body, Vector3 value)
        {
#if UNITY_6000_0_OR_NEWER
            body.linearVelocity = value;
#else
            body.velocity = value;
#endif
        }

        /// <summary>只改水平方向的速度，保留竖直方向（重力/跳跃结果）。</summary>
        public static void SetHorizontalVelocity(this Rigidbody body, Vector3 horizontal)
        {
            Vector3 v = body.GetLinearVelocity();
            v.x = horizontal.x;
            v.z = horizontal.z;
            body.SetLinearVelocity(v);
        }
    }
}
