// RPGアトリエ for Unity — JSON の値 (JavaScript と おなじように あつかえる)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RPGAtelier
{
    /// <summary>JSON の値。ない場所を読むと JV.Null が返る (JavaScript の undefined のように使える)</summary>
    public sealed class JV
    {
        public enum Kind { Null, Bool, Num, Str, Arr, Obj }
        public Kind kind;
        double n; string s; bool b; List<JV> a; Dictionary<string, JV> o;

        public static readonly JV Null = new JV();
        static readonly List<JV> Empty = new List<JV>();

        public JV() { kind = Kind.Null; }
        public JV(double v) { kind = Kind.Num; n = v; }
        public JV(string v) { if (v == null) kind = Kind.Null; else { kind = Kind.Str; s = v; } }
        public JV(bool v) { kind = Kind.Bool; b = v; }
        public static JV Obj() => new JV { kind = Kind.Obj, o = new Dictionary<string, JV>() };
        public static JV Arr() => new JV { kind = Kind.Arr, a = new List<JV>() };
        public static JV Arr(IEnumerable<JV> xs) { var r = Arr(); r.a.AddRange(xs); return r; }

        public static implicit operator JV(int v) => new JV(v);
        public static implicit operator JV(double v) => new JV(v);
        public static implicit operator JV(string v) => new JV(v);
        public static implicit operator JV(bool v) => new JV(v);

        public bool IsNull => kind == Kind.Null;
        public bool IsObj => kind == Kind.Obj;
        public bool IsArr => kind == Kind.Arr;
        public bool IsNum => kind == Kind.Num;
        public bool IsStr => kind == Kind.Str;

        public JV this[string k]
        {
            get { if (kind == Kind.Obj && k != null && o.TryGetValue(k, out var v)) return v; return Null; }
            set { if (kind != Kind.Obj) throw new InvalidOperationException("not an object"); o[k] = value ?? Null; }
        }
        public JV this[int i]
        {
            get { if (kind == Kind.Arr && i >= 0 && i < a.Count) return a[i]; return Null; }
            set { if (kind != Kind.Arr) throw new InvalidOperationException("not an array"); while (a.Count <= i) a.Add(Null); a[i] = value ?? Null; }
        }
        public bool Has(string k) => kind == Kind.Obj && o.ContainsKey(k);
        public void Remove(string k) { if (kind == Kind.Obj) o.Remove(k); }
        public void Add(JV v) { if (kind != Kind.Arr) throw new InvalidOperationException("not an array"); a.Add(v ?? Null); }
        public void RemoveAt(int i) { if (kind == Kind.Arr && i >= 0 && i < a.Count) a.RemoveAt(i); }
        public void Insert(int i, JV v) { if (kind == Kind.Arr) a.Insert(Math.Max(0, Math.Min(a.Count, i)), v); }
        public int Count => kind == Kind.Arr ? a.Count : kind == Kind.Obj ? o.Count : kind == Kind.Str ? s.Length : 0;
        public List<JV> Items => kind == Kind.Arr ? a : Empty;
        public IEnumerable<KeyValuePair<string, JV>> Pairs => kind == Kind.Obj ? (IEnumerable<KeyValuePair<string, JV>>)o : Array.Empty<KeyValuePair<string, JV>>();

        /// <summary>JavaScript の Number(x)</summary>
        public double D
        {
            get
            {
                switch (kind)
                {
                    case Kind.Num: return double.IsNaN(n) ? 0 : n;
                    case Kind.Bool: return b ? 1 : 0;
                    case Kind.Str: return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;
                    default: return 0;
                }
            }
        }
        /// <summary>JavaScript の x | 0</summary>
        public int I { get { var d = D; if (double.IsNaN(d) || double.IsInfinity(d)) return 0; return (int)(long)Math.Truncate(d); } }
        /// <summary>文字にする (null は "")</summary>
        public string S
        {
            get
            {
                switch (kind)
                {
                    case Kind.Str: return s;
                    case Kind.Num: return NumStr(n);
                    case Kind.Bool: return b ? "true" : "false";
                    default: return "";
                }
            }
        }
        /// <summary>JavaScript の「真」(0, "", null, false 以外)</summary>
        public bool B
        {
            get
            {
                switch (kind)
                {
                    case Kind.Bool: return b;
                    case Kind.Num: return n != 0 && !double.IsNaN(n);
                    case Kind.Str: return s.Length > 0;
                    case Kind.Arr: case Kind.Obj: return true;
                    default: return false;
                }
            }
        }
        /// <summary>x || def (数)</summary>
        public double Or(double def) => B ? D : def;
        /// <summary>x || def (文字)</summary>
        public string Or(string def) => B ? S : def;
        /// <summary>x !== false</summary>
        public bool NotFalse => !(kind == Kind.Bool && !b);

        static string NumStr(double v)
        {
            if (v == Math.Floor(v) && Math.Abs(v) < 1e15) return ((long)v).ToString(CultureInfo.InvariantCulture);
            return v.ToString("R", CultureInfo.InvariantCulture);
        }

        public JV Clone()
        {
            switch (kind)
            {
                case Kind.Arr: { var r = Arr(); foreach (var x in a) r.a.Add(x.Clone()); return r; }
                case Kind.Obj: { var r = Obj(); foreach (var kv in o) r.o[kv.Key] = kv.Value.Clone(); return r; }
                case Kind.Null: return Null;
                default: return (JV)MemberwiseClone();
            }
        }

        public override string ToString() => ToJson();

        // ---------- 書き出し ----------
        public string ToJson() { var sb = new StringBuilder(); Write(sb); return sb.ToString(); }
        void Write(StringBuilder sb)
        {
            switch (kind)
            {
                case Kind.Null: sb.Append("null"); break;
                case Kind.Bool: sb.Append(b ? "true" : "false"); break;
                case Kind.Num: sb.Append(double.IsNaN(n) || double.IsInfinity(n) ? "null" : NumStr(n)); break;
                case Kind.Str: Quote(sb, s); break;
                case Kind.Arr: sb.Append('['); for (int i = 0; i < a.Count; i++) { if (i > 0) sb.Append(','); a[i].Write(sb); } sb.Append(']'); break;
                case Kind.Obj:
                    sb.Append('{'); bool first = true;
                    foreach (var kv in o) { if (!first) sb.Append(','); first = false; Quote(sb, kv.Key); sb.Append(':'); kv.Value.Write(sb); }
                    sb.Append('}'); break;
            }
        }
        static void Quote(StringBuilder sb, string v)
        {
            sb.Append('"');
            foreach (var c in v)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default: if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4")); else sb.Append(c); break;
                }
            }
            sb.Append('"');
        }

        // ---------- 読みこみ ----------
        public static JV Parse(string text) { int i = 0; var v = ParseVal(text, ref i); return v; }
        static void Ws(string t, ref int i) { while (i < t.Length && char.IsWhiteSpace(t[i])) i++; }
        static JV ParseVal(string t, ref int i)
        {
            Ws(t, ref i); if (i >= t.Length) throw new FormatException("JSON がとちゅうで おわっています");
            char c = t[i];
            if (c == '{')
            {
                i++; var r = Obj(); Ws(t, ref i); if (t[i] == '}') { i++; return r; }
                for (;;)
                {
                    Ws(t, ref i); var k = ParseStr(t, ref i); Ws(t, ref i); if (t[i] != ':') throw new FormatException("JSON: ':' がない"); i++;
                    r.o[k] = ParseVal(t, ref i); Ws(t, ref i);
                    if (t[i] == ',') { i++; continue; }
                    if (t[i] == '}') { i++; return r; }
                    throw new FormatException("JSON: '}' がない");
                }
            }
            if (c == '[')
            {
                i++; var r = Arr(); Ws(t, ref i); if (t[i] == ']') { i++; return r; }
                for (;;)
                {
                    r.a.Add(ParseVal(t, ref i)); Ws(t, ref i);
                    if (t[i] == ',') { i++; continue; }
                    if (t[i] == ']') { i++; return r; }
                    throw new FormatException("JSON: ']' がない");
                }
            }
            if (c == '"') return new JV(ParseStr(t, ref i));
            if (t.Length - i >= 4 && string.CompareOrdinal(t, i, "true", 0, 4) == 0) { i += 4; return new JV(true); }
            if (t.Length - i >= 5 && string.CompareOrdinal(t, i, "false", 0, 5) == 0) { i += 5; return new JV(false); }
            if (t.Length - i >= 4 && string.CompareOrdinal(t, i, "null", 0, 4) == 0) { i += 4; return Null; }
            int st = i; while (i < t.Length && "+-0123456789.eE".IndexOf(t[i]) >= 0) i++;
            if (st == i) throw new FormatException("JSON: よめない文字 " + c);
            return new JV(double.Parse(t.Substring(st, i - st), NumberStyles.Float, CultureInfo.InvariantCulture));
        }
        static string ParseStr(string t, ref int i)
        {
            if (t[i] != '"') throw new FormatException("JSON: '\"' がない"); i++;
            var sb = new StringBuilder();
            while (t[i] != '"')
            {
                char c = t[i++];
                if (c != '\\') { sb.Append(c); continue; }
                char e = t[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u': sb.Append((char)Convert.ToInt32(t.Substring(i, 4), 16)); i += 4; break;
                    default: sb.Append(e); break;
                }
            }
            i++; return sb.ToString();
        }
    }
}
