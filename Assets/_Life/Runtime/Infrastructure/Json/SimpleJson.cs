using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Life.Infrastructure.Json
{
    /// <summary>
    /// Strict, deterministic, zero-dependency JSON parser and serializer.
    /// Preserves 64-bit integers (long), handles UTF-8 Vietnamese strings, and works identically
    /// across .NET Framework, Unity Mono, Android IL2CPP ARM64, and .NET 8+.
    /// </summary>
    public static class SimpleJson
    {
        public static object Parse(string json)
        {
            if (json == null) throw new FormatException("JSON input is null.");
            Parser p = new Parser(json);
            object val = p.ParseValue();
            p.SkipWhitespace();
            if (!p.IsAtEnd)
            {
                throw new FormatException("Unexpected trailing characters at position " + p.Position);
            }
            return val;
        }

        public static string Serialize(object obj, bool indented)
        {
            StringBuilder sb = new StringBuilder(1024);
            WriteValue(sb, obj, indented, 0);
            return sb.ToString();
        }

        private static void WriteValue(StringBuilder sb, object obj, bool indented, int depth)
        {
            if (obj == null)
            {
                sb.Append("null");
                return;
            }

            string s = obj as string;
            if (s != null)
            {
                WriteString(sb, s);
                return;
            }

            if (obj is bool)
            {
                sb.Append(((bool)obj) ? "true" : "false");
                return;
            }

            if (obj is int || obj is long || obj is uint || obj is ulong || obj is short || obj is byte)
            {
                sb.Append(Convert.ToString(obj, CultureInfo.InvariantCulture));
                return;
            }

            if (obj is double || obj is float || obj is decimal)
            {
                double d = Convert.ToDouble(obj, CultureInfo.InvariantCulture);
                if (double.IsNaN(d) || double.IsInfinity(d))
                {
                    sb.Append("0");
                }
                else
                {
                    sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
                }
                return;
            }

            IDictionary dict = obj as IDictionary;
            if (dict != null)
            {
                sb.Append('{');
                List<string> keys = new List<string>();
                foreach (object k in dict.Keys)
                {
                    keys.Add(Convert.ToString(k, CultureInfo.InvariantCulture));
                }
                // Deterministic key ordering
                keys.Sort(StringComparer.Ordinal);
                for (int i = 0; i < keys.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    if (indented) { sb.Append('\n'); AppendIndent(sb, depth + 1); }
                    WriteString(sb, keys[i]);
                    sb.Append(indented ? ": " : ":");
                    WriteValue(sb, dict[keys[i]], indented, depth + 1);
                }
                if (indented && keys.Count > 0) { sb.Append('\n'); AppendIndent(sb, depth); }
                sb.Append('}');
                return;
            }

            IList list = obj as IList;
            if (list != null)
            {
                sb.Append('[');
                for (int i = 0; i < list.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    if (indented) { sb.Append('\n'); AppendIndent(sb, depth + 1); }
                    WriteValue(sb, list[i], indented, depth + 1);
                }
                if (indented && list.Count > 0) { sb.Append('\n'); AppendIndent(sb, depth); }
                sb.Append(']');
                return;
            }

            WriteString(sb, obj.ToString());
        }

        private static void AppendIndent(StringBuilder sb, int depth)
        {
            for (int i = 0; i < depth; i++) sb.Append("  ");
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
        }

        private sealed class Parser
        {
            private readonly string _s;
            private int _pos;

            public int Position { get { return _pos; } }
            public bool IsAtEnd { get { return _pos >= _s.Length; } }

            public Parser(string s)
            {
                _s = s;
                _pos = 0;
                // Skip UTF-8 BOM if present
                if (_s.Length > 0 && _s[0] == '\uFEFF') _pos = 1;
            }

            public void SkipWhitespace()
            {
                while (_pos < _s.Length)
                {
                    char c = _s[_pos];
                    if (c == ' ' || c == '\t' || c == '\r' || c == '\n') _pos++;
                    else break;
                }
            }

            public object ParseValue()
            {
                SkipWhitespace();
                if (IsAtEnd) throw new FormatException("Unexpected end of JSON.");
                char c = _s[_pos];
                if (c == '{') return ParseObject();
                if (c == '[') return ParseArray();
                if (c == '"') return ParseString();
                if (c == 't') return ParseLiteral("true", true);
                if (c == 'f') return ParseLiteral("false", false);
                if (c == 'n') return ParseLiteral("null", null);
                if (c == '-' || (c >= '0' && c <= '9')) return ParseNumber();
                throw new FormatException("Unexpected character '" + c + "' at position " + _pos);
            }

            private Dictionary<string, object> ParseObject()
            {
                Dictionary<string, object> dict = new Dictionary<string, object>(StringComparer.Ordinal);
                _pos++; // '{'
                SkipWhitespace();
                if (!IsAtEnd && _s[_pos] == '}')
                {
                    _pos++;
                    return dict;
                }
                while (true)
                {
                    SkipWhitespace();
                    if (IsAtEnd || _s[_pos] != '"') throw new FormatException("Expected string key at position " + _pos);
                    string key = ParseString();
                    SkipWhitespace();
                    if (IsAtEnd || _s[_pos] != ':') throw new FormatException("Expected ':' at position " + _pos);
                    _pos++;
                    object val = ParseValue();
                    dict[key] = val;
                    SkipWhitespace();
                    if (IsAtEnd) throw new FormatException("Unterminated JSON object.");
                    if (_s[_pos] == ',') { _pos++; continue; }
                    if (_s[_pos] == '}') { _pos++; break; }
                    throw new FormatException("Expected ',' or '}' at position " + _pos);
                }
                return dict;
            }

            private List<object> ParseArray()
            {
                List<object> list = new List<object>();
                _pos++; // '['
                SkipWhitespace();
                if (!IsAtEnd && _s[_pos] == ']')
                {
                    _pos++;
                    return list;
                }
                while (true)
                {
                    list.Add(ParseValue());
                    SkipWhitespace();
                    if (IsAtEnd) throw new FormatException("Unterminated JSON array.");
                    if (_s[_pos] == ',') { _pos++; continue; }
                    if (_s[_pos] == ']') { _pos++; break; }
                    throw new FormatException("Expected ',' or ']' at position " + _pos);
                }
                return list;
            }

            private string ParseString()
            {
                _pos++; // '"'
                StringBuilder sb = new StringBuilder();
                while (_pos < _s.Length)
                {
                    char c = _s[_pos++];
                    if (c == '"') return sb.ToString();
                    if (c == '\\')
                    {
                        if (_pos >= _s.Length) throw new FormatException("Unterminated escape sequence.");
                        char esc = _s[_pos++];
                        switch (esc)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                if (_pos + 4 > _s.Length) throw new FormatException("Invalid unicode escape.");
                                string hex = _s.Substring(_pos, 4);
                                _pos += 4;
                                sb.Append((char)int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                                break;
                            default:
                                throw new FormatException("Unknown escape '\\" + esc + "'.");
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                throw new FormatException("Unterminated string literal.");
            }

            private object ParseLiteral(string literal, object value)
            {
                if (_pos + literal.Length <= _s.Length && string.Compare(_s, _pos, literal, 0, literal.Length, StringComparison.Ordinal) == 0)
                {
                    _pos += literal.Length;
                    return value;
                }
                throw new FormatException("Invalid literal at position " + _pos);
            }

            private object ParseNumber()
            {
                int start = _pos;
                bool isFloat = false;
                if (_s[_pos] == '-') _pos++;
                while (_pos < _s.Length && _s[_pos] >= '0' && _s[_pos] <= '9') _pos++;
                if (_pos < _s.Length && _s[_pos] == '.')
                {
                    isFloat = true;
                    _pos++;
                    while (_pos < _s.Length && _s[_pos] >= '0' && _s[_pos] <= '9') _pos++;
                }
                if (_pos < _s.Length && (_s[_pos] == 'e' || _s[_pos] == 'E'))
                {
                    isFloat = true;
                    _pos++;
                    if (_pos < _s.Length && (_s[_pos] == '+' || _s[_pos] == '-')) _pos++;
                    while (_pos < _s.Length && _s[_pos] >= '0' && _s[_pos] <= '9') _pos++;
                }

                string raw = _s.Substring(start, _pos - start);
                if (!isFloat)
                {
                    long l;
                    if (long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out l))
                    {
                        return l;
                    }
                    ulong ul;
                    if (ulong.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out ul))
                    {
                        return ul;
                    }
                }
                return double.Parse(raw, NumberStyles.Float, CultureInfo.InvariantCulture);
            }
        }

        // Helper accessors
        public static Dictionary<string, object> AsDict(object obj) { return obj as Dictionary<string, object>; }
        public static List<object> AsList(object obj) { return obj as List<object>; }

        public static string GetString(Dictionary<string, object> d, string key, string fallback)
        {
            object v;
            if (d != null && d.TryGetValue(key, out v) && v != null) return Convert.ToString(v, CultureInfo.InvariantCulture);
            return fallback;
        }

        public static int GetInt(Dictionary<string, object> d, string key, int fallback)
        {
            object v;
            if (d != null && d.TryGetValue(key, out v) && v != null) return Convert.ToInt32(v, CultureInfo.InvariantCulture);
            return fallback;
        }

        public static long GetLong(Dictionary<string, object> d, string key, long fallback)
        {
            object v;
            if (d != null && d.TryGetValue(key, out v) && v != null) return Convert.ToInt64(v, CultureInfo.InvariantCulture);
            return fallback;
        }

        public static ulong GetULong(Dictionary<string, object> d, string key, ulong fallback)
        {
            object v;
            if (d != null && d.TryGetValue(key, out v) && v != null)
            {
                string s = Convert.ToString(v, CultureInfo.InvariantCulture);
                ulong parsed;
                if (ulong.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)) return parsed;
            }
            return fallback;
        }

        public static bool GetBool(Dictionary<string, object> d, string key, bool fallback)
        {
            object v;
            if (d != null && d.TryGetValue(key, out v) && v != null) return Convert.ToBoolean(v, CultureInfo.InvariantCulture);
            return fallback;
        }
    }
}
