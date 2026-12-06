using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace Homework.Shared
{
    /// <summary>
    /// 输入兼容层。
    /// 新版本 Unity 模板可能只启用了 Input System 包（旧的 Input 类会直接抛异常）。
    /// 这里把「某个按键是否被按住 / 本帧是否被按下」封装成一个函数，
    /// 两种输入后端都能用，交作业时不必再改 Project Settings。
    /// </summary>
    public static class InputCompat
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER

        static Key Map(KeyCode code)
        {
            switch (code)
            {
                case KeyCode.W: return Key.W;
                case KeyCode.A: return Key.A;
                case KeyCode.S: return Key.S;
                case KeyCode.D: return Key.D;
                case KeyCode.Q: return Key.Q;
                case KeyCode.E: return Key.E;
                case KeyCode.C: return Key.C;
                case KeyCode.R: return Key.R;
                case KeyCode.Space: return Key.Space;
                case KeyCode.LeftShift: return Key.LeftShift;
                case KeyCode.UpArrow: return Key.UpArrow;
                case KeyCode.DownArrow: return Key.DownArrow;
                case KeyCode.LeftArrow: return Key.LeftArrow;
                case KeyCode.RightArrow: return Key.RightArrow;
                case KeyCode.Alpha1: return Key.Digit1;
                case KeyCode.Alpha2: return Key.Digit2;
                case KeyCode.Alpha3: return Key.Digit3;
                default: return Key.None;
            }
        }

        public static bool GetKey(KeyCode code)
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return false;
            Key key = Map(code);
            return key != Key.None && kb[key].isPressed;
        }

        public static bool GetKeyDown(KeyCode code)
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return false;
            Key key = Map(code);
            return key != Key.None && kb[key].wasPressedThisFrame;
        }

#else

        public static bool GetKey(KeyCode code)
        {
            return Input.GetKey(code);
        }

        public static bool GetKeyDown(KeyCode code)
        {
            return Input.GetKeyDown(code);
        }

#endif

        /// <summary>把 WASD 与方向键合成一个 (x = 左右, y = 前后) 的输入向量。</summary>
        public static Vector2 GetMoveAxis()
        {
            float x = 0f;
            float y = 0f;
            if (GetKey(KeyCode.A) || GetKey(KeyCode.LeftArrow)) x -= 1f;
            if (GetKey(KeyCode.D) || GetKey(KeyCode.RightArrow)) x += 1f;
            if (GetKey(KeyCode.S) || GetKey(KeyCode.DownArrow)) y -= 1f;
            if (GetKey(KeyCode.W) || GetKey(KeyCode.UpArrow)) y += 1f;
            Vector2 v = new Vector2(x, y);
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }
    }
}
