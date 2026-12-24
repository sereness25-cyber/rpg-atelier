// RPGアトリエ for Unity — イベントの 編集ウィンドウ (マップで ダブルクリックすると ひらく)
using System;
using UnityEditor;
using UnityEngine;

namespace RPGAtelier.Tools
{
    public class EventEditWindow : EditorWindow
    {
        [NonSerialized] public AtelierWindow owner;
        [NonSerialized] public JV map, ev;
        [NonSerialized] public string backup;
        [NonSerialized] public bool isNew;
        [NonSerialized] public Vector2 scL, scR;
        [NonSerialized] public int ezMode = -1;   // 1 = かんたん作成 / 0 = イベント作成

        void OnGUI()
        {
            // Unity の 再読みこみの あとなどで つながりが 切れたら とじる
            if (owner == null || ev == null || map == null) { Close(); return; }
            owner.EventEditorGUI(this);
        }
        void OnDestroy() { if (owner != null) owner.EditClosed(this); }
    }
}
