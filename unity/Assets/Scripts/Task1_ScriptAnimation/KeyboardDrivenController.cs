using Homework.Shared;
using UnityEngine;

namespace Homework.Task1
{
    /// <summary>
    /// 任务一 · 键盘驱动的运动与状态切换。
    ///
    /// 与 ScriptDrivenAnimator 的「自动循环」互补：本脚本让玩家通过键盘实时控制物体，
    /// 移动、跳跃、加减速全部由代码写进刚体的速度，属于典型的脚本驱动交互。
    ///
    /// 操作：
    ///   W A S D / 方向键 —— 平面移动
    ///   左 Shift          —— 加速（疾速）
    ///   空格              —— 跳跃（带落地检测，空中不可二段跳）
    ///   C                 —— 循环切换三种状态：常规 → 疾速 → 漂浮
    ///   Q / E             —— 绕垂直轴旋转身体朝向
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [AddComponentMenu("作业/任务一/键盘控制 KeyboardDrivenController")]
    public class KeyboardDrivenController : MonoBehaviour
    {
        public enum MoveState
        {
            Normal = 0,   // 常规：标准速度与重力
            Sprint = 1,   // 疾速：移动更快、跳跃更高
            Float  = 2    // 漂浮：抵消大部分重力，可长时间滞空
        }

        [Header("移动参数")]
        [Tooltip("常规状态的移动速度，单位米/秒。")]
        public float walkSpeed = 4.5f;

        [Tooltip("疾速状态的移动速度，单位米/秒。")]
        public float sprintSpeed = 8.5f;

        [Tooltip("按住左 Shift 时的临时加速倍率（在常规/疾速基础上再乘）。")]
        [Range(1f, 3f)] public float shiftMultiplier = 1.6f;

        [Tooltip("朝向跟随移动方向转动的平滑速度。0 表示不转身。")]
        [Range(0f, 20f)] public float turnSmoothing = 10f;

        [Header("跳跃参数")]
        [Tooltip("起跳瞬间赋予的向上速度。")]
        public float jumpSpeed = 5.6f;

        [Tooltip("落地检测的射线长度，应略大于物体自身半高。")]
        public float groundCheckDistance = 0.62f;

        [Tooltip("参与落地检测的层，默认全部层。")]
        public LayerMask groundMask = ~0;

        [Header("状态")]
        [Tooltip("当前状态，可在 Inspector 里直接改，运行时按 C 也会改它。")]
        public MoveState currentState = MoveState.Normal;

        [Tooltip("漂浮状态下抵消掉的重力比例。0.85 表示只保留 15% 的重力。")]
        [Range(0f, 1f)] public float floatGravityCancel = 0.85f;

        [Header("按键")]
        public KeyCode jumpKey = KeyCode.Space;
        public KeyCode stateKey = KeyCode.C;
        public KeyCode sprintKey = KeyCode.LeftShift;
        public KeyCode rotateLeftKey = KeyCode.Q;
        public KeyCode rotateRightKey = KeyCode.E;

        [Header("相机参考")]
        [Tooltip("留空则自动使用场景中的 Main Camera；移动方向会以相机朝向为基准，手感更自然。")]
        public Transform cameraTransform;

        [Tooltip("是否以相机朝向为移动基准。取消勾选则使用世界坐标轴。")]
        public bool cameraRelativeMovement = true;

        [Header("状态配色")]
        public Color normalColor = new Color(0.30f, 0.82f, 1.00f);
        public Color sprintColor = new Color(1.00f, 0.72f, 0.20f);
        public Color floatColor = new Color(0.65f, 0.42f, 1.00f);

        // ---- 内部状态 ----
        Rigidbody _rb;
        Renderer _renderer;
        MaterialPropertyBlock _mpb;
        int _colorId;
        Collider[] _ownColliders;
        bool _isGrounded;
        float _yaw;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();

            // 没有碰撞体时自动补一个球体碰撞体：
            // 落地检测依赖碰撞体，缺失会让物体直接穿过地面
            if (GetComponent<Collider>() == null)
                gameObject.AddComponent<SphereCollider>();

            _ownColliders = GetComponentsInChildren<Collider>();

            _renderer = GetComponentInChildren<Renderer>();
            if (_renderer != null)
            {
                _mpb = new MaterialPropertyBlock();
                _colorId = _renderer.sharedMaterial != null && _renderer.sharedMaterial.HasProperty("_BaseColor")
                    ? Shader.PropertyToID("_BaseColor")
                    : Shader.PropertyToID("_Color");
            }

            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;

            _yaw = transform.eulerAngles.y;

            // 刚体设置为可插值，运动看起来更顺滑
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.freezeRotation = true; // 由脚本接管旋转，避免物理碰撞把物体撞翻
        }

        void Update()
        {
            HandleStateSwitch();
            HandleManualRotate();
            ApplyStateColor();
        }

        void FixedUpdate()
        {
            _isGrounded = CheckGrounded();
            Move();
            HandleJump();
            ApplyFloatGravity();
        }

        // ------------------------------------------------------------------
        // 移动
        // ------------------------------------------------------------------
        void Move()
        {
            Vector2 input = InputCompat.GetMoveAxis();
            Vector3 dir = new Vector3(input.x, 0f, input.y);

            if (cameraRelativeMovement && cameraTransform != null)
            {
                Vector3 fwd = cameraTransform.forward;
                fwd.y = 0f;
                fwd.Normalize();
                Vector3 right = cameraTransform.right;
                right.y = 0f;
                right.Normalize();
                dir = fwd * input.y + right * input.x;
            }

            if (dir.sqrMagnitude > 1f)
                dir.Normalize();

            float speed = currentState == MoveState.Sprint ? sprintSpeed : walkSpeed;
            if (InputCompat.GetKey(sprintKey))
                speed *= shiftMultiplier;
            if (currentState == MoveState.Float)
                speed *= 0.8f; // 漂浮状态牺牲一点速度换取滞空

            Vector3 horizontalTarget = dir * speed;
            Vector3 current = _rb.GetLinearVelocity();

            // 用插值而不是硬赋值，角色起步和刹车才有重量感
            float blend = Mathf.Clamp01(12f * Time.fixedDeltaTime);
            Vector3 next = Vector3.Lerp(new Vector3(current.x, 0f, current.z), horizontalTarget, blend);
            _rb.SetHorizontalVelocity(next);

            // 朝向：平滑转向移动方向
            if (turnSmoothing > 0f && dir.sqrMagnitude > 0.01f)
            {
                _yaw = Mathf.LerpAngle(_yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, turnSmoothing * Time.fixedDeltaTime);
                _rb.MoveRotation(Quaternion.Euler(0f, _yaw, 0f));
            }
        }

        // ------------------------------------------------------------------
        // 跳跃
        // ------------------------------------------------------------------
        void HandleJump()
        {
            if (!InputCompat.GetKeyDown(jumpKey) || !_isGrounded)
                return;

            float up = jumpSpeed;
            if (currentState == MoveState.Sprint) up *= 1.15f;
            if (currentState == MoveState.Float) up *= 1.35f;

            Vector3 v = _rb.GetLinearVelocity();
            v.y = up;
            _rb.SetLinearVelocity(v);
        }

        // ------------------------------------------------------------------
        // 漂浮状态：额外施加一个反向力抵消重力
        // ------------------------------------------------------------------
        void ApplyFloatGravity()
        {
            if (currentState != MoveState.Float)
                return;

            Vector3 antiGravity = -Physics.gravity * (floatGravityCancel * _rb.mass);
            _rb.AddForce(antiGravity, ForceMode.Force);

            // 限制最大上升速度，避免一直往上飘
            Vector3 v = _rb.GetLinearVelocity();
            if (v.y > 6f)
            {
                v.y = 6f;
                _rb.SetLinearVelocity(v);
            }
        }

        // ------------------------------------------------------------------
        // 状态切换
        // ------------------------------------------------------------------
        void HandleStateSwitch()
        {
            if (!InputCompat.GetKeyDown(stateKey))
                return;

            currentState = (MoveState)(((int)currentState + 1) % 3);
        }

        void HandleManualRotate()
        {
            float spin = 0f;
            if (InputCompat.GetKey(rotateLeftKey)) spin -= 1f;
            if (InputCompat.GetKey(rotateRightKey)) spin += 1f;
            if (Mathf.Approximately(spin, 0f))
                return;

            _yaw += spin * 160f * Time.deltaTime;
            _rb.MoveRotation(Quaternion.Euler(0f, _yaw, 0f));
        }

        // ------------------------------------------------------------------
        // 落地检测：从物体中心向下打一条射线，命中才算站稳
        // ------------------------------------------------------------------
        bool CheckGrounded()
        {
            Vector3 origin = transform.position;
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, groundCheckDistance + 0.05f, groundMask, QueryTriggerInteraction.Ignore);

            foreach (RaycastHit hit in hits)
            {
                // 忽略打到自己身上的碰撞体
                bool isSelf = false;
                foreach (Collider c in _ownColliders)
                {
                    if (hit.collider == c) { isSelf = true; break; }
                }
                if (!isSelf)
                    return true;
            }

            return false;
        }

        void ApplyStateColor()
        {
            if (_renderer == null) return;

            Color target = currentState == MoveState.Normal ? normalColor
                         : currentState == MoveState.Sprint ? sprintColor
                         : floatColor;

            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(_colorId, target);
            _renderer.SetPropertyBlock(_mpb);
        }

        /// <summary>当前状态的文字说明，供界面显示。</summary>
        public string StateLabel
        {
            get
            {
                switch (currentState)
                {
                    case MoveState.Sprint: return "疾速 · 速度与跳跃提升";
                    case MoveState.Float: return "漂浮 · 重力被抵消 " + Mathf.RoundToInt(floatGravityCancel * 100f) + "%";
                    default: return "常规 · 标准速度与重力";
                }
            }
        }

        public bool IsGrounded { get { return _isGrounded; } }

        void OnGUI()
        {
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.fontSize = 14;
            style.normal.textColor = Color.white;

            string text = "状态：" + StateLabel + "\n" +
                          "落地：" + (_isGrounded ? "是" : "否") + "\n" +
                          "水平速度：" + new Vector2(_rb.GetLinearVelocity().x, _rb.GetLinearVelocity().z).magnitude.ToString("0.0") + " m/s\n" +
                          "按键：WASD 移动 / 空格 跳跃 / Shift 加速 / C 切换状态 / Q E 转身";

            GUI.Box(new Rect(12f, 12f, 340f, 96f), GUIContent.none);
            GUI.Label(new Rect(22f, 18f, 320f, 90f), text, style);
        }
    }
}
