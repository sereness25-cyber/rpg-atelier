// RPGアトリエ for Unity — ゲームパッド (コントローラー)。
// 新しい Input System があれば それを (リフレクションで よぶので パッケージが なくても エラーに ならない)、
// なければ 古い Input Manager を つかう。engine.js の padPoll と おなじ ボタンの わりあて。
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace RPGAtelier
{
    public static class Pad
    {
        static bool init, legacyOff;
        static PropertyInfo pCurrent, pDpad, pStick, pSouth, pEast, pWest, pNorth, pStart, pSelect, pUp, pDown, pLeft, pRight, pPressed, pRS;
        static MethodInfo mRead;

        static void Init()
        {
            init = true;
            var t = Type.GetType("UnityEngine.InputSystem.Gamepad, Unity.InputSystem");
            if (t == null) return;
            pCurrent = t.GetProperty("current", BindingFlags.Public | BindingFlags.Static);
            pDpad = t.GetProperty("dpad"); pStick = t.GetProperty("leftStick");
            pRS = t.GetProperty("rightShoulder"); pSouth = t.GetProperty("buttonSouth"); pEast = t.GetProperty("buttonEast"); pWest = t.GetProperty("buttonWest"); pNorth = t.GetProperty("buttonNorth");
            pStart = t.GetProperty("startButton"); pSelect = t.GetProperty("selectButton");
        }
        static bool Pressed(object ctl)
        {
            if (ctl == null) return false;
            if (pPressed == null) pPressed = ctl.GetType().GetProperty("isPressed");
            return pPressed != null && (bool)pPressed.GetValue(ctl);
        }
        static object Get(PropertyInfo p, object o) => p == null || o == null ? null : p.GetValue(o);

        /// <summary>いま おされている ボタン ("up" "down" "left" "right" "a" "b")</summary>
        public static void Read(HashSet<string> o)
        {
            o.Clear(); if (!init) Init();
            try
            {
                var g = pCurrent != null ? pCurrent.GetValue(null) : null;
                if (g != null)
                {
                    var dp = Get(pDpad, g);
                    if (dp != null && pUp == null) { var dt = dp.GetType(); pUp = dt.GetProperty("up"); pDown = dt.GetProperty("down"); pLeft = dt.GetProperty("left"); pRight = dt.GetProperty("right"); }
                    Vector2 v = Vector2.zero; var st = Get(pStick, g);
                    if (st != null) { if (mRead == null) mRead = st.GetType().GetMethod("ReadValue", Type.EmptyTypes); if (mRead != null) v = (Vector2)mRead.Invoke(st, null); }
                    if (Pressed(Get(pUp, dp)) || v.y > 0.5f) o.Add("up");
                    if (Pressed(Get(pDown, dp)) || v.y < -0.5f) o.Add("down");
                    if (Pressed(Get(pLeft, dp)) || v.x < -0.5f) o.Add("left");
                    if (Pressed(Get(pRight, dp)) || v.x > 0.5f) o.Add("right");
                    if (Pressed(Get(pSouth, g))) o.Add("a");
                    if (Pressed(Get(pRS, g))) o.Add("fast");
                    if (Pressed(Get(pEast, g)) || Pressed(Get(pWest, g)) || Pressed(Get(pNorth, g)) || Pressed(Get(pStart, g)) || Pressed(Get(pSelect, g))) o.Add("b");
                    return;
                }
            }
            catch (Exception) { pCurrent = null; }
            if (legacyOff) return;
            try
            {
                if (Input.GetKey(KeyCode.JoystickButton0)) o.Add("a");
                if (Input.GetKey(KeyCode.JoystickButton5)) o.Add("fast");
                if (Input.GetKey(KeyCode.JoystickButton1) || Input.GetKey(KeyCode.JoystickButton2) || Input.GetKey(KeyCode.JoystickButton3) || Input.GetKey(KeyCode.JoystickButton7)) o.Add("b");
                // スティックと 十字キー (古い Input Manager の きまりの 軸)
                float h = Input.GetAxisRaw("Horizontal"), vv = Input.GetAxisRaw("Vertical");
                if (vv > 0.5f) o.Add("up"); if (vv < -0.5f) o.Add("down"); if (h < -0.5f) o.Add("left"); if (h > 0.5f) o.Add("right");
            }
            catch (Exception) { legacyOff = true; o.Clear(); }
        }
    }
}
