using UnityEngine;

namespace Homework.Task2
{
    /// <summary>
    /// 任务二 · 旋转挡板。
    ///
    /// 挡板是运动学刚体（isKinematic = true）：它不服从重力、也不会被别人推走，
    /// 但物理引擎仍然会计算它的碰撞，撞上来的动态物体会被它拍飞。
    /// 旋转角度由代码逐帧积分得到，因此这也是一个脚本驱动的运动。
    ///
    /// 注意：运动学刚体必须用 MoveRotation / MovePosition 移动，
    /// 直接改 transform 会绕过物理求解器，容易出现穿透。
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [AddComponentMenu("作业/任务二/旋转挡板 Spinner")]
    public class Spinner : MonoBehaviour
    {
        [Tooltip("每秒旋转的角度（X/Y/Z 三轴分别配置，通常只填 Y 轴）。")]
        public Vector3 degreesPerSecond = new Vector3(0f, 80f, 0f);

        [Tooltip("反向旋转开关，运行时切换可以让挡板来回摆动。")]
        public bool reverse = false;

        Rigidbody _rb;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        void FixedUpdate()
        {
            Vector3 delta = degreesPerSecond * (reverse ? -1f : 1f) * Time.fixedDeltaTime;
            Quaternion next = _rb.rotation * Quaternion.Euler(delta);
            _rb.MoveRotation(next);
        }
    }
}
