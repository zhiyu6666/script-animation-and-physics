using UnityEngine;

namespace Homework.Task1
{
    /// <summary>
    /// 任务一 · 程序化波浪阵列（第三个脚本动画样例）。
    ///
    /// 脚本在运行时按参数生成一排物体，再用「正弦波 + 相位差」逐帧更新它们的高度，
    /// 形成连贯的行波效果。整个过程没有使用任何关键帧动画，
    /// 波形形状可以随时改参数实时变化，这是纯时间轴动画做不到的。
    ///
    /// 用法：新建空物体 → 挂上本脚本 → Play。子物体由脚本自己生成。
    /// </summary>
    [AddComponentMenu("作业/任务一/程序化波浪 ProceduralWaveRow")]
    public class ProceduralWaveRow : MonoBehaviour
    {
        [Header("阵列")]
        [Tooltip("生成的方块数量。")]
        [Range(1, 64)] public int count = 12;

        [Tooltip("相邻方块的间距，单位米。")]
        [Range(0.2f, 5f)] public float spacing = 1.1f;

        [Tooltip("方块边长。")]
        [Range(0.1f, 3f)] public float cubeSize = 0.8f;

        [Header("波浪")]
        [Tooltip("波浪高度，单位米。")]
        [Range(0f, 4f)] public float amplitude = 0.7f;

        [Tooltip("波浪沿阵列推进的周期数（每秒）。")]
        [Range(0f, 5f)] public float frequency = 0.55f;

        [Tooltip("相邻方块之间的相位差，值越大波峰越密集。")]
        [Range(0f, 3.14f)] public float phaseStep = 0.55f;

        [Tooltip("第二条波形叠加的比例，让运动不那么单调。")]
        [Range(0f, 1f)] public float secondaryWaveWeight = 0.35f;

        [Header("外观")]
        public Color baseColor = new Color(0.30f, 0.78f, 1.00f);
        public Color peakColor = new Color(1.00f, 0.55f, 0.35f);
        public bool colorByHeight = true;

        [Tooltip("是否让每个方块各自绕自身轴自转。")]
        public bool spinEachCube = true;

        Transform[] _cubes;
        Renderer[] _renderers;
        MaterialPropertyBlock _mpb;
        int _colorId;
        Vector3[] _basePositions;
        float _startTime;

        void Awake()
        {
            Build();
        }

        void OnEnable()
        {
            _startTime = Time.time;
        }

        /// <summary>按当前参数重建阵列，运行时改参数后可手动调用。</summary>
        public void Build()
        {
            ClearChildren();

            _cubes = new Transform[count];
            _renderers = new Renderer[count];
            _basePositions = new Vector3[count];

            float startX = -(count - 1) * spacing * 0.5f;

            for (int i = 0; i < count; i++)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "WaveCube_" + i.ToString("00");
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * cubeSize;
                go.transform.localPosition = new Vector3(startX + i * spacing, 0f, 0f);
                go.transform.localRotation = Quaternion.identity;

                _cubes[i] = go.transform;
                _renderers[i] = go.GetComponent<Renderer>();
                _basePositions[i] = go.transform.localPosition;
            }

            _mpb = new MaterialPropertyBlock();
            Material sample = _renderers.Length > 0 ? _renderers[0].sharedMaterial : null;
            _colorId = sample != null && sample.HasProperty("_BaseColor")
                ? Shader.PropertyToID("_BaseColor")
                : Shader.PropertyToID("_Color");
        }

        void Update()
        {
            if (_cubes == null || _cubes.Length == 0)
                return;

            float t = Time.time - _startTime;

            for (int i = 0; i < _cubes.Length; i++)
            {
                // 主波：沿阵列方向推进的行波
                float phase = t * frequency * Mathf.PI * 2f - i * phaseStep;
                float h = Mathf.Sin(phase) * amplitude;

                // 次波：频率翻倍，权重较低，打破单调感
                float h2 = Mathf.Sin(phase * 2f + 0.7f) * amplitude * secondaryWaveWeight;

                float y = h + h2;
                _cubes[i].localPosition = _basePositions[i] + Vector3.up * y;

                if (spinEachCube)
                    _cubes[i].localRotation = Quaternion.Euler(0f, 0f, y * 25f);

                if (colorByHeight && _renderers[i] != null)
                {
                    // 把当前高度归一化到 0~1 再取色，波峰偏暖、波谷偏冷
                    float k = Mathf.InverseLerp(-amplitude, amplitude, h);
                    Color c = Color.Lerp(baseColor, peakColor, k);
                    _renderers[i].GetPropertyBlock(_mpb);
                    _mpb.SetColor(_colorId, c);
                    _renderers[i].SetPropertyBlock(_mpb);
                }
            }
        }

        void ClearChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }

        void OnValidate()
        {
            if (Application.isPlaying && _cubes == null)
                Build();
        }
    }
}
