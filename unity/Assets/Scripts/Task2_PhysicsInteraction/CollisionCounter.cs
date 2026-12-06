using UnityEngine;

namespace Homework.Task2
{
    /// <summary>
    /// 任务二 · 碰撞计数器。
    ///
    /// 挂在参与物理交互的物体上，每次发生一次真实碰撞就把全局计数加一。
    /// 它的作用是给场景提供一个可以量化验证的指标：
    /// 计数在涨，说明刚体和碰撞体确实在按物理规则工作，而不只是摆设。
    /// </summary>
    [AddComponentMenu("作业/任务二/碰撞计数 CollisionCounter")]
    public class CollisionCounter : MonoBehaviour
    {
        static long _total;
        static long _lastLoggedTotal;

        /// <summary>场景中所有物体累计发生的碰撞次数。</summary>
        public static long TotalContacts { get { return _total; } }

        public static void ResetCounter()
        {
            _total = 0;
            _lastLoggedTotal = 0;
        }

        // 进入播放模式时清零，避免上一次运行的数据残留
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            ResetCounter();
        }

        void OnCollisionEnter(Collision collision)
        {
            _total++;

            // 每累计 100 次在控制台打一条，方便确认物理确实在运行
            if (_total - _lastLoggedTotal >= 100)
            {
                _lastLoggedTotal = _total;
                Debug.Log("[物理场景] 累计碰撞次数：" + _total);
            }
        }
    }
}
