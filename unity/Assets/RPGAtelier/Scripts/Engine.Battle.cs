// RPGアトリエ for Unity — 3/4: たたかい
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace RPGAtelier
{
    public class BO { public bool esc = true, boss, fixedLv; public string bg; public int lv; }

    public partial class RpgEngine
    {
        class BEn { public JV e; public int hp, mp; public string name; public float x, w, cy; public double fl, dead; }
        class Pop { public float x, y; public string s, col; public double t0; }
        class BattleState { public List<BEn> en = new List<BEn>(); public List<Pop> pop = new List<Pop>(); public string text = "", bg = "field"; public int act = -1, sel = -1, hurt = -1, ally = -1; }
        BattleState B;
        class Act { public string t; public int tg = -1; public JV s; public string id; }

        async Task<string> Battle(List<string> ids, BO o)
        {
            int LvOf(JV e) => o.lv > 0 ? o.lv : (map != null && map["enc"]["lv"].I > 0 && !o.fixedLv ? map["enc"]["lv"].I : (int)e["lv"].Or(1));
            string prev = AU.Cur; AU.SE("enc");
            for (int i = 0; i < 6; i++) { flashA = i % 2 == 1 ? 0 : 0.8f; await Sleep(70); }
            flashA = 0;
            var cnt = new Dictionary<string, int>(); foreach (var id in ids) cnt[id] = (cnt.TryGetValue(id, out var c0) ? c0 : 0) + 1;
            var seen = new Dictionary<string, int>();
            B = new BattleState { bg = string.IsNullOrEmpty(o.bg) ? "field" : o.bg };
            foreach (var e0 in ids.Select(EN).Where(x => x != null))
            {
                var e = GameData.EnemyAt(e0, LvOf(e0), P["diff"].S); string id = e["id"].S;
                seen[id] = (seen.TryGetValue(id, out var s0) ? s0 : 0) + 1;
                B.en.Add(new BEn { e = e, hp = e["hp"].I, mp = e["mp"].I, name = e["name"].S + (cnt.TryGetValue(id, out var cc) && cc > 1 ? "ABCDEF"[Math.Min(5, seen[id] - 1)].ToString() : "") });
            }
            if (B.en.Count == 0) { B = null; return "win"; }
            int n = B.en.Count; float Sz(BEn b) => b.e["big"].B ? 80 : n > 3 ? 48 : 64;
            float totalW = B.en.Sum(Sz) + (n - 1) * 4, xx = (W - totalW) / 2;
            foreach (var b in B.en) { float w = Sz(b); b.x = xx + w / 2; b.w = w; b.cy = 118 - w / 2; xx += w + 4; }
            mode = "battle"; AU.BGM(o.boss ? "boss" : "battle");
            var pw = PartyWin(true); UI.Add(pw);
            async Task Say(string s, double ms = 700) { B.text = s; await SleepOrKey(ms); }
            string res = null;
            try
            {
                await Say(B.en.Count > 1 ? $"{B.en[0].name}たちが あらわれた！" : $"{B.en[0].name}が あらわれた！", 1000);
                while (res == null)
                {
                    // コマンドをえらぶ
                    var acts = new Act[Party.Count]; int i = 0; bool ran = false;
                    while (i < Party.Count)
                    {
                        var m = Party[i]; if (m["hp"].I <= 0) { acts[i] = null; i++; continue; }
                        B.act = i; pw.hi = i; B.text = $"{StatOf(m).name}は どうする？";
                        var a = await PartyCmd(m, o.esc && !o.boss);
                        if (a == null) { int j = i - 1; while (j >= 0 && Party[j]["hp"].I <= 0) j--; if (j >= 0) i = j; continue; }
                        if (a.t == "run")
                        {
                            B.act = -1; await Say($"{Leader()}たちは にげだした！", 500);
                            if (Rand() < 0.6) { AU.SE("run"); await Say("うまく にげきれた！", 700); res = "run"; }
                            else await Say("しかし まわりこまれてしまった！", 800);
                            ran = true; break;
                        }
                        acts[i] = a; i++;
                    }
                    B.act = -1; pw.hi = -1; if (res != null) break;
                    // じゅんばん
                    var order = new List<(bool p, int k, Act a, double sp)>();
                    if (!ran) for (int k = 0; k < Party.Count; k++) if (acts[k] != null) order.Add((true, k, acts[k], StatOf(Party[k]).spd * Rnd(0.8, 1.2)));
                    for (int k = 0; k < B.en.Count; k++) if (B.en[k].hp > 0) order.Add((false, k, null, B.en[k].e["spd"].D * Rnd(0.8, 1.2)));
                    order.Sort((x, y) => y.sp.CompareTo(x.sp));
                    foreach (var m in Party) m["guard"] = false;
                    foreach (var x in order) if (x.p && x.a.t == "guard") Party[x.k]["guard"] = true;
                    foreach (var x in order)
                    {
                        if (x.p) { if (Party[x.k]["hp"].I <= 0) continue; await DoAct(Party[x.k], x.a, Say); }
                        else { var b = B.en[x.k]; if (b.hp <= 0) continue; await EnemyAct(b, Say); }
                        if (B.en.All(b => b.hp <= 0)) { res = "win"; break; }
                        if (Party.All(m => m["hp"].I <= 0)) { res = "lose"; break; }
                    }
                }
                if (res == "win") await Victory();
                if (res == "lose") { AU.BGM("none"); AU.SE("lose"); await Say($"{Leader()}たちは ぜんめつ してしまった…", 1800); }
            }
            finally { RmUI(pw); }
            foreach (var m in Party) m["guard"] = false;
            B = null; mode = "map"; if (res != "lose") AU.BGM(prev == "battle" || prev == "boss" ? map["bgm"].S : prev);
            return res;
        }
        // null = ひとつ前の人に もどる
        async Task<Act> PartyCmd(JV m, bool canRun)
        {
            for (;;)
            {
                var cmds = Items("たたかう", "わざ", "どうぐ", "ぼうぎょ", "にげる"); cmds[4].dis = !canRun;
                int k = await Choose(cmds, new CO { x = 4, up = true, y = H - 4, w = 140, cols = 2, cancel = true });
                if (k == -1) return null;
                if (k == 0) { int tg = await PickEnemy(); if (tg >= 0) return new Act { t = "atk", tg = tg }; }
                if (k == 1)
                {
                    var L = SkillsOf(m); if (L.Count == 0) { AU.SE("buzz"); continue; }
                    int j = await Choose(L.Select(s => new CI { t = s["name"].S, r = s["mp"].I + "MP", dis = m["mp"].I < s["mp"].I, h = s["desc"].S }).ToList(), new CO { x = 4, up = true, y = H - 4, w = 170, rows = 4 });
                    if (j < 0) continue; var sk = L[j]; string kind = sk["kind"].S;
                    if (kind == "atk") { int tg = await PickEnemy(); if (tg >= 0) return new Act { t = "skill", s = sk, tg = tg }; continue; }
                    if (kind == "heal") { int tg = await PickAlly(); if (tg >= 0) return new Act { t = "skill", s = sk, tg = tg }; continue; }
                    return new Act { t = "skill", s = sk, tg = -1 };
                }
                if (k == 2)
                {
                    var L = ItemList(it => it["kind"].S == "heal" || it["kind"].S == "mp" || it["kind"].S == "revive"); if (L.Count == 0) { AU.SE("buzz"); continue; }
                    int j = await Choose(L, new CO { x = 4, up = true, y = H - 4, w = 170, rows = 4 }); if (j < 0) continue;
                    int tg = await PickAlly(); if (tg >= 0) return new Act { t = "item", id = L[j].id, tg = tg }; continue;
                }
                if (k == 3) return new Act { t = "guard" };
                if (k == 4) return new Act { t = "run" };
            }
        }
        async Task<int> PickEnemy()
        {
            List<int> Al() => Enumerable.Range(0, B.en.Count).Where(i => B.en[i].hp > 0).ToList();
            var L = Al(); B.sel = L.Count > 0 ? L[0] : -1;
            try
            {
                for (;;)
                {
                    var k = await Key(); L = Al(); int p = L.IndexOf(B.sel); if (L.Count == 0) return -1;
                    if (k == "left" || k == "up") { B.sel = L[(p + L.Count - 1) % L.Count]; AU.SE("cursor"); }
                    if (k == "right" || k == "down") { B.sel = L[(p + 1) % L.Count]; AU.SE("cursor"); }
                    if (k == "a") { AU.SE("ok"); return B.sel; }
                    if (k == "b") { AU.SE("cancel"); return -1; }
                }
            }
            finally { if (B != null) B.sel = -1; }
        }
        async Task<int> PickAlly()
        {
            int i = Math.Max(0, B.act); B.ally = i;
            try
            {
                for (;;)
                {
                    var k = await Key(); int n = Party.Count;
                    if (k == "left" || k == "up") { i = (i + n - 1) % n; AU.SE("cursor"); }
                    if (k == "right" || k == "down") { i = (i + 1) % n; AU.SE("cursor"); }
                    B.ally = i;
                    if (k == "a") { AU.SE("ok"); return i; }
                    if (k == "b") { AU.SE("cancel"); return -1; }
                }
            }
            finally { if (B != null) B.ally = -1; }
        }
        void AddPop(float x, float y, string s, string col = "#ffffff") => B.pop.Add(new Pop { x = x, y = y, s = s, col = col, t0 = Now });
        async Task HitEnemy(BEn b, int dmg, Func<string, double, Task> say, bool crit = false)
        {
            b.hp = Math.Max(0, b.hp - dmg); b.fl = Now; AU.SE(crit ? "crit" : "hit"); AddPop(b.x, b.cy - 6, dmg.ToString());
            await say($"{b.name}に {dmg}の ダメージ！", 650);
            if (b.hp <= 0) { b.dead = Now; AU.SE("cancel"); await say($"{b.name}を やっつけた！", 600); }
        }
        async Task HitMember(JV m, int dmg, Func<string, double, Task> say)
        {
            if (m["guard"].B) dmg = Math.Max(1, (int)Round(dmg / 2.0));
            m["hp"] = Math.Max(0, m["hp"].I - dmg); shakeT = 0.3f; AU.SE("damage"); B.hurt = Party.IndexOf(m); Guard(ClearHurt());
            await say($"{StatOf(m).name}は {dmg}の ダメージを うけた！", 650);
            if (m["hp"].I <= 0) await say($"{StatOf(m).name}は たおれた…", 700);
        }
        async Task ClearHurt() { await Sleep(300); if (B != null) B.hurt = -1; }
        static T Alive1<T>(List<T> L, int i, Func<T, bool> ok) where T : class
        {
            if (i >= 0 && i < L.Count && ok(L[i])) return L[i];
            var a = L.Where(ok).ToList(); return a.Count > 0 ? a[(int)Math.Floor(Rand() * a.Count)] : null;
        }
        async Task DoAct(JV m, Act a, Func<string, double, Task> say)
        {
            var s = StatOf(m);
            if (a.t == "guard") { await say($"{s.name}は みをまもっている。", 500); return; }
            if (a.t == "atk")
            {
                var b = Alive1(B.en, a.tg, x => x.hp > 0); if (b == null) return; await say($"{s.name}の こうげき！", 380);
                if (Rand() < 0.05) { AU.SE("miss"); await say($"ミス！ {b.name}は ひらりと かわした！", 600); return; }
                bool crit = Rand() < 1 / 14.0; int d = Math.Max(1, (int)Round((s.atk - b.e["def"].D * 0.5) * Rnd(0.85, 1.15)));
                if (crit) { d = (int)Round(s.atk * Rnd(1.4, 1.7)); await say("かいしんの いちげき！", 400); }
                await HitEnemy(b, d, say, crit); return;
            }
            if (a.t == "item")
            {
                var it = IT(a.id); var tm = Party[a.tg]; if (it == null || !(st["items"][a.id].I > 0)) return;
                st["items"][a.id] = st["items"][a.id].I - 1; await say($"{s.name}は {it["name"].S}を つかった！", 450);
                var ts = StatOf(tm); string kind = it["kind"].S;
                if (kind == "revive")
                {
                    if (tm["hp"].I > 0) { await say("なにも おこらなかった。", 500); return; }
                    tm["hp"] = Math.Max(1, (int)Round(ts.hp * it["val"].Or(50) / 100)); AU.SE("heal"); await say($"{ts.name}は いきかえった！", 700); return;
                }
                if (tm["hp"].I <= 0) { await say("なにも おこらなかった。", 500); return; }
                if (kind == "mp") { tm["mp"] = Math.Min(ts.mp, tm["mp"].I + it["val"].I); AU.SE("heal"); await say($"{ts.name}の MPが かいふくした！", 650); return; }
                tm["hp"] = Math.Min(ts.hp, tm["hp"].I + it["val"].I); AU.SE("heal"); await say($"{ts.name}の HPが {it["val"].I} かいふくした！", 650); return;
            }
            if (a.t == "skill")
            {
                var sk = a.s; if (m["mp"].I < sk["mp"].I) { await say($"{s.name}は MPが たりない！", 500); return; }
                m["mp"] = m["mp"].I - sk["mp"].I;
                bool phys = sk["phys"].B; string kind = sk["kind"].S; double pw = sk["power"].D;
                await say($"{s.name}は {sk["name"].S}を となえた！", 450); AU.SE(phys ? "crit" : "magic"); flashA = phys ? 0 : 0.35f;
                if (kind == "atk" || kind == "all")
                {
                    var L = kind == "all" ? B.en.Where(b => b.hp > 0).ToList() : new[] { Alive1(B.en, a.tg, x => x.hp > 0) }.Where(x => x != null).ToList();
                    foreach (var b in L)
                    {
                        int d = Math.Max(1, (int)Round(phys ? (s.atk + pw - b.e["def"].D * 0.5) * Rnd(0.9, 1.1) : (pw * (1 + 0.05 * (m["lv"].I - 1)) + s.atk * 0.15 - b.e["def"].D * 0.25) * Rnd(0.9, 1.1)));
                        await HitEnemy(b, d, say);
                    }
                    return;
                }
                var T = kind == "healall" ? Party.Where(x => x["hp"].I > 0).ToList() : new List<JV> { a.tg >= 0 && a.tg < Party.Count ? Party[a.tg] : Party[0] };
                foreach (var tm in T)
                {
                    if (tm["hp"].I <= 0) continue; int v = (int)Round(pw * (1 + 0.05 * (m["lv"].I - 1)));
                    tm["hp"] = Math.Min(StatOf(tm).hp, tm["hp"].I + v); AU.SE("heal"); await say($"{StatOf(tm).name}の HPが {v} かいふくした！", 600);
                }
            }
        }
        async Task EnemyAct(BEn b, Func<string, double, Task> say)
        {
            var e = b.e; var sks = e["skills"].Items.Select(x => SK(x.S)).Where(s => s != null && b.mp >= s["mp"].I).ToList();
            if (sks.Count > 0 && Rand() < 0.33)
            {
                var sk = sks[(int)Math.Floor(Rand() * sks.Count)]; b.mp -= sk["mp"].I; await say($"{b.name}は {sk["name"].S}を はなった！", 500); AU.SE("magic"); flashA = 0.4f;
                string kind = sk["kind"].S;
                if (kind == "heal" || kind == "healall") { b.hp = Math.Min(e["hp"].I, b.hp + sk["power"].I); AU.SE("heal"); await say($"{b.name}の きずが ふさがった！", 600); return; }
                var L = kind == "all" ? Party.Where(m => m["hp"].I > 0).ToList() : new[] { Alive1(Party, (int)Math.Floor(Rand() * Party.Count), x => x["hp"].I > 0) }.Where(x => x != null).ToList();
                foreach (var m in L) { if (m["hp"].I <= 0) continue; await HitMember(m, Math.Max(1, (int)Round((sk["power"].D + e["atk"].D * 0.3 - StatOf(m).def * 0.25) * Rnd(0.9, 1.1))), say); }
                return;
            }
            var mm = Alive1(Party, (int)Math.Floor(Rand() * Party.Count), x => x["hp"].I > 0); if (mm == null) return;
            b.fl = -Now; await say($"{b.name}の こうげき！", 380);
            if (Rand() < 0.06) { AU.SE("miss"); await say($"{StatOf(mm).name}は ひらりと かわした！", 550); return; }
            await HitMember(mm, Math.Max(1, (int)Round((e["atk"].D - StatOf(mm).def * 0.5) * Rnd(0.85, 1.15))), say);
        }
        async Task Victory()
        {
            AU.BGM("victory"); B.text = "";
            int exp = B.en.Sum(b => b.e["exp"].I), gold = B.en.Sum(b => b.e["gold"].I);
            await Message($"まものたちを やっつけた！\n{exp}ポイントの けいけんちを かくとく。\n{gold}ゴールドを てにいれた！");
            st["gold"] = st["gold"].I + gold;
            foreach (var m in Party.ToList())
            {
                if (m["hp"].I <= 0) continue; m["exp"] = m["exp"].I + exp; var s0 = SkillsOf(m).Select(s => s["id"].S).ToList();
                while (m["exp"].I >= ExpFor(m["lv"].I + 1, m) && m["lv"].I < 99)
                {
                    var a = StatOf(m); m["lv"] = m["lv"].I + 1; var b = StatOf(m); m["hp"] = m["hp"].I + b.hp - a.hp; m["mp"] = m["mp"].I + b.mp - a.mp; AU.SE("lvup");
                    await Message($"{b.name}は レベル{m["lv"].I}に あがった！\nHP+{b.hp - a.hp} こうげき+{b.atk - a.atk} ぼうぎょ+{b.def - a.def}");
                    foreach (var s in SkillsOf(m)) if (!s0.Contains(s["id"].S)) { s0.Add(s["id"].S); await Message($"{b.name}は {s["name"].S}を おぼえた！"); }
                }
            }
            foreach (var b in B.en)
                if (b.e["drop"].B && Rand() * 100 < b.e["rate"].D)
                {
                    var it = IT(b.e["drop"].S);
                    if (it != null) { st["items"][it["id"].S] = st["items"][it["id"].S].I + 1; AU.SE("item"); await Message($"{b.name}は {it["name"].S}を おとしていった！"); }
                }
        }
    }
}
