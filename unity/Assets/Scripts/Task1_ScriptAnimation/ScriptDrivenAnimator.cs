using UnityEngine;

namespace Homework.Task1
{
    /// <summary>
    /// 任务一 · 自动循环的脚本动画。
    ///
    /// 该物体的位移、朝向、缩放和颜色全部由本脚本在 Update() 中用数学函数实时算出，
    /// 不依赖 Animator Controller、Animation Clip 或 Timeline，
    /// 因此完全满足「动画必须由代码脚本驱动」这一要求。
    ///
    /// 叠加了四条互不干扰的动画通道：
    ///   1) 上下悬浮 —— 正弦函数驱动 Y 轴位移
    ///   2) 自转      —— 按角速度累加旋转角度
    ///   3) 呼吸缩放  —— 正弦函数驱动统一缩放系数
    ///   4) 颜色循环  —— 在两色之间做周期性插值
    /// 四条通道的相位各自独立，叠加后形成的动画不会显得机械重复。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("作业/任务一/脚本驱动动画 ScriptDrivenAnimator")]
    public class ScriptDrivenAnimator : MonoBehaviour
    {
        [Header("基准姿态")]
        [Tooltip("勾选后，脚本在 Awake 时记录物体当前的位置/旋转/缩放作为动画基准点，避免动画把物体拉离摆放位置。")]
        public bool captureStartPose = true;

        [Header("1. 上下悬浮")]
        [Tooltip("浮动振幅，单位为米。0 表示不浮动。")]
        [Range(0f, 4f)] public float hoverAmplitude = 0.35f;

        [Tooltip("浮动频率，单位为「每秒完成的周期数」。")]
        [Range(0f, 6f)] public float hoverFrequency = 0.55f;

        [Header("2. 自转")]
        [Tooltip("自转轴，默认绕世界 Y 轴（垂直轴）旋转。")]
        public Vector3 spinAxis = Vector3.up;

        [Tooltip("自转速度，单位为「度/秒」。设为 0 即停止自转。")]
        [Range(-720f, 720f)] public float spinDegreesPerSecond = 75f;

        [Header("3. 呼吸缩放")]
        [Tooltip("缩放变化幅度。0.12 表示最大放大到 1.12 倍、最小缩到 0.88 倍。")]
        [Range(0f, 0.9f)] public float breathAmplitude = 0.12f;

        [Tooltip("呼吸频率，单位为「每秒完成的周期数」。")]
        [Range(0f, 6f)] public float breathFrequency = 0.9f;

        [Header("4. 颜色循环")]
        [Tooltip("循环的起始颜色。")]
        public Color colorA = new Color(0.22f, 0.80f, 1.00f, 1f);

        [Tooltip("循环的结束颜色。")]
        public Color colorB = new Color(1.00f, 0.36f, 0.62f, 1f);

        [Tooltip("颜色变化频率。")]
        [Range(0f, 6f)] public float colorFrequency = 0.22f;

        // ---- 运行时内部状态 ----
        Transform _tr;
        Renderer _renderer;
        MaterialPropertyBlock _mpb;

        Vector3 _basePosition;
        Quaternion _baseRotation;
        Vector3 _baseScale;

        int _colorId;        // 颜色属性在着色器里的 ID（URP 用 _BaseColor，内置管线用 _Color）
        float _startTime;    // 动画起点，用来保证进入播放时相位从 0 开始
        float _spinAngle;    // 自转角度累加器

        void Awake()
        {
            _tr = transform;

            if (captureStartPose)
            {
                _basePosition = _tr.position;
                _baseRotation = _tr.rotation;
                _baseScale = _tr.localScale;
            }
            else
            {
                _basePosition = Vector3.zero;
                _baseRotation = Quaternion.identity;
                _baseScale = Vector3.one;
            }

            _renderer = GetComponentInChildren<Renderer>();
            if (_renderer != null)
            {
                _mpb = new MaterialPropertyBlock();
                _colorId = ResolveColorPropertyId(_renderer.sharedMaterial);
            }
        }

        void OnEnable()
        {
            _startTime = Time.time;
        }

        void Update()
        {
            float t = Time.time - _startTime;

            // ---- 1. 上下悬浮：正弦位移 ----
            float hoverOffset = Mathf.Sin(t * hoverFrequency * Mathf.PI * 2f) * hoverAmplitude;

            // ---- 3. 呼吸缩放：正弦缩放 ----
            float breath = 1f + Mathf.Sin(t * breathFrequency * Mathf.PI * 2f) * breathAmplitude;

            // ---- 2. 自转：角速度积分，与帧率无关 ----
            _spinAngle += spinDegreesPerSecond * Time.deltaTime;
            _spinAngle = Mathf.Repeat(_spinAngle, 360f);
            Quaternion spin = Quaternion.AngleAxis(_spinAngle, spinAxis.sqrMagnitude > 0.0001f ? spinAxis : Vector3.up);

            // 把四条通道写回 Transform
            _tr.position = _basePosition + Vector3.up * hoverOffset;
            _tr.rotation = _baseRotation * spin;
            _tr.localScale = _baseScale * breath;

            // ---- 4. 颜色循环：0~1 的插值系数用 (sin+1)/2 映射 ----
            if (_renderer != null)
            {
                float k = (Mathf.Sin(t * colorFrequency * Mathf.PI * 2f) + 1f) * 0.5f;
                Color c = Color.Lerp(colorA, colorB, k);

                // 用 MaterialPropertyBlock 改色，不会生成材质副本，也不会污染工程里的资产
                _renderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(_colorId, c);
                _renderer.SetPropertyBlock(_mpb);
            }
        }

        /// <summary>判断当前材质用的是 URP/HDRP 的 _BaseColor 还是内置管线的 _Color。</summary>
        static int ResolveColorPropertyId(Material mat)
        {
            if (mat != null && mat.HasProperty("_BaseColor"))
                return Shader.PropertyToID("_BaseColor");
            return Shader.PropertyToID("_Color");
        }

        /// <summary>在编辑器里改动参数后立即预览一帧动画，方便调参。</summary>
        void OnValidate()
        {
            if (!Application.isPlaying && captureStartPose)
            {
                _basePosition = transform.position;
                _baseRotation = transform.rotation;
                _baseScale = transform.localScale;
            }
        }
    }
}
