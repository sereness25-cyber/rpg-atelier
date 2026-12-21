// RPGアトリエ for Unity — 絵を 見ながら えらぶ ウィンドウ (顔など)
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RPGAtelier.Tools
{
    public class PickWindow : EditorWindow
    {
        public class Item { public string label, value, group; public Func<Texture2D> tex; public Rect uv = new Rect(0, 0, 1, 1); }

        [NonSerialized] List<Item> items;
        [NonSerialized] List<(string, Action)> actions;
        [NonSerialized] string cur;
        [NonSerialized] Action<string> onPick;
        [NonSerialized] float cell;
        [NonSerialized] readonly Dictionary<Item, Texture2D> cache = new Dictionary<Item, Texture2D>();
        string q = ""; Vector2 sc; [NonSerialized] double opened;

        public static void Open(string title, List<Item> items, string cur, Action<string> onPick, List<(string, Action)> actions = null, float cell = 88)
        {
            var w = CreateInstance<PickWindow>();
            w.titleContent = new GUIContent(title); w.items = items; w.cur = cur; w.onPick = onPick; w.actions = actions; w.cell = cell;
            w.minSize = new Vector2(420, 360);
            var mp = GUIUtility.GUIToScreenPoint(Event.current != null ? Event.current.mousePosition : Vector2.zero);
            w.position = new Rect(Mathf.Max(0, mp.x - 300), Mathf.Max(40, mp.y - 120), 640, 560);
            w.opened = EditorApplication.timeSinceStartup; w.ShowUtility();
        }

        void OnLostFocus() { if (items != null && EditorApplication.timeSinceStartup - opened > 0.5) Close(); }

        void OnGUI()
        {
            if (items == null) { Close(); return; }
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label("🔍", GUILayout.Width(20));
            q = EditorGUILayout.TextField(q, EditorStyles.toolbarSearchField);
            if (actions != null) foreach (var (label, act) in actions) if (GUILayout.Button(label, EditorStyles.toolbarButton)) { var a = act; Close(); a(); GUIUtility.ExitGUI(); }
            EditorGUILayout.EndHorizontal();

            var vis = items.Where(i => q == "" || i.label.Contains(q)).ToList();
            sc = EditorGUILayout.BeginScrollView(sc);
            float w = position.width - 20, cw = cell + 8, ch = cell + 26;
            int cols = Mathf.Max(1, (int)(w / cw));
            foreach (var grp in vis.GroupBy(i => i.group ?? ""))
            {
                if (grp.Key != "") EditorGUILayout.LabelField(grp.Key, EditorStyles.boldLabel);
                var list = grp.ToList(); int rows = (list.Count + cols - 1) / cols;
                var area = GUILayoutUtility.GetRect(w, rows * ch);
                for (int n = 0; n < list.Count; n++)
                {
                    var it = list[n];
                    var r = new Rect(area.x + (n % cols) * cw, area.y + (n / cols) * ch, cell + 4, ch - 4);
                    bool on = it.value == cur, hover = r.Contains(Event.current.mousePosition);
                    if (Event.current.type == EventType.Repaint)
                    {
                        EditorGUI.DrawRect(r, on ? new Color(0.24f, 0.4f, 0.7f) : hover ? new Color(0.3f, 0.3f, 0.35f) : new Color(0.17f, 0.17f, 0.2f));
                        var ir = new Rect(r.x + 2, r.y + 2, cell, cell);
                        // 見えている ところだけ 絵を 読みこむ
                        bool shown = ir.yMax >= sc.y && ir.y <= sc.y + position.height;
                        Texture2D t = null;
                        if (it.tex != null && shown && !cache.TryGetValue(it, out t)) { t = it.tex(); cache[it] = t; }
                        if (t != null)
                        {
                            float tw = t.width * it.uv.width, th = t.height * it.uv.height, k = Mathf.Min(ir.width / tw, ir.height / th);
                            if (t.filterMode == FilterMode.Point) k = Mathf.Max(1, Mathf.Floor(k));
                            GUI.DrawTextureWithTexCoords(new Rect(ir.center.x - tw * k / 2, ir.center.y - th * k / 2, tw * k, th * k), t, it.uv);
                        }
                        else if (it.tex == null) GUI.Label(ir, "—", new GUIStyle(EditorStyles.largeLabel) { alignment = TextAnchor.MiddleCenter });
                        GUI.Label(new Rect(r.x, r.y + cell + 3, r.width, 18), it.label, new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip });
                    }
                    if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && hover)
                    {
                        var v = it.value; var f = onPick; Event.current.Use(); Close(); f(v); GUIUtility.ExitGUI();
                    }
                }
            }
            if (vis.Count == 0) EditorGUILayout.HelpBox("見つかりません", MessageType.None);
            EditorGUILayout.EndScrollView();
            if (Event.current.type == EventType.MouseMove) Repaint();
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape) Close();
        }
        void OnEnable() { wantsMouseMove = true; }
    }
}
