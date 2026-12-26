using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Sheeko.Core
{
    /// <summary>Thrown when a data file or a save cannot be read. The message says where.</summary>
    public sealed class DataException : Exception
    {
        public DataException(string message) : base(message) { }
    }

    /// <summary>
    /// A small JSON reader and writer. It uses no reflection, so IL2CPP code stripping cannot break it.
    /// Values are: null, bool, double, string, List&lt;object&gt; and JsonObject.
    /// </summary>
    public static class Json
    {
        const int MaxDepth = 64;

        public static JsonObject ParseObject(string text)
        {
            var value = Parse(text) as JsonObject;
            return value ?? throw new DataException("The file must start with a { object }.");
        }

        public static object Parse(string text)
        {
            if (text == null) throw new DataException("There is no text to read.");
            var p = new Parser(text);
            return p.ReadDocument();
        }

        public static string Write(object value)
        {
            var sb = new StringBuilder(1024);
            WriteValue(sb, value);
            return sb.ToString();
        }

        static void WriteValue(StringBuilder sb, object value)
        {
            switch (value)
            {
                case null: sb.Append("null"); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case string s: WriteString(sb, s); break;
                case int i: sb.Append(i.ToString(CultureInfo.InvariantCulture)); break;
                case long l: sb.Append(l.ToString(CultureInfo.InvariantCulture)); break;
                case float f: WriteNumber(sb, f); break;
                case double d: WriteNumber(sb, d); break;
                case JsonObject o:
                    sb.Append('{');
                    var first = true;
                    foreach (var pair in o.Values)
                    {
                        if (!first) sb.Append(',');
                        first = false;
                        WriteString(sb, pair.Key);
                        sb.Append(':');
                        WriteValue(sb, pair.Value);
                    }
                    sb.Append('}');
                    break;
                case System.Collections.IEnumerable list:
                    sb.Append('[');
                    var start = true;
                    foreach (var item in list)
                    {
                        if (!start) sb.Append(',');
                        start = false;
                        WriteValue(sb, item);
                    }
                    sb.Append(']');
                    break;
                default: throw new DataException("Cannot write a value of type " + value.GetType().Name + ".");
            }
        }

        static void WriteNumber(StringBuilder sb, double d)
        {
            if (double.IsNaN(d) || double.IsInfinity(d)) throw new DataException("Cannot write a number that is not finite.");
            sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
        }

        static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        // lone surrogates are escaped, because a file written as UTF-8 would lose them
                        if (c < ' ' || char.IsSurrogate(c)) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        sealed class Parser
        {
            readonly string _s;
            int _i;

            public Parser(string s) { _s = s; if (s.Length > 0 && s[0] == '\uFEFF') _i = 1; }

            public object ReadDocument()
            {
                var value = ReadValue(0);
                Skip();
                if (_i != _s.Length) throw Fail("There is extra text after the end");
                return value;
            }

            object ReadValue(int depth)
            {
                if (depth > MaxDepth) throw Fail("The data is nested too deeply");
                Skip();
                if (_i >= _s.Length) throw Fail("The text ends too early");
                var c = _s[_i];
                if (c == '{') return ReadObject(depth);
                if (c == '[') return ReadList(depth);
                if (c == '"') return ReadString();
                if (c == '-' || (c >= '0' && c <= '9')) return ReadNumber();
                if (TryWord("true")) return true;
                if (TryWord("false")) return false;
                if (TryWord("null")) return null;
                throw Fail("Unexpected character '" + c + "'");
            }

            JsonObject ReadObject(int depth)
            {
                _i++;
                var o = new JsonObject();
                Skip();
                if (Take('}')) return o;
                while (true)
                {
                    Skip();
                    if (_i >= _s.Length || _s[_i] != '"') throw Fail("Expected a name in quotes");
                    var key = ReadString();
                    Skip();
                    if (!Take(':')) throw Fail("Expected ':'");
                    if (o.Has(key)) throw Fail("The name \"" + key + "\" is used twice");
                    o.Values[key] = ReadValue(depth + 1);
                    Skip();
                    if (Take(',')) continue;
                    if (Take('}')) return o;
                    throw Fail("Expected ',' or '}'");
                }
            }

            List<object> ReadList(int depth)
            {
                _i++;
                var list = new List<object>();
                Skip();
                if (Take(']')) return list;
                while (true)
                {
                    list.Add(ReadValue(depth + 1));
                    Skip();
                    if (Take(',')) continue;
                    if (Take(']')) return list;
                    throw Fail("Expected ',' or ']'");
                }
            }

            string ReadString()
            {
                _i++;
                var sb = new StringBuilder();
                while (_i < _s.Length)
                {
                    var c = _s[_i++];
                    if (c == '"') return sb.ToString();
                    if (c < ' ') throw Fail("A text runs over the end of its line");
                    if (c != '\\') { sb.Append(c); continue; }
                    if (_i >= _s.Length) break;
                    c = _s[_i++];
                    switch (c)
                    {
                        case '"': case '\\': case '/': sb.Append(c); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u':
                            if (_i + 4 > _s.Length || !int.TryParse(_s.Substring(_i, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
                                throw Fail("A \\u code is not valid");
                            sb.Append((char)code);
                            _i += 4;
                            break;
                        default: throw Fail("Unknown escape \\" + c);
                    }
                }
                throw Fail("A text has no closing quote");
            }

            object ReadNumber()
            {
                var start = _i;
                while (_i < _s.Length && "+-0123456789.eE".IndexOf(_s[_i]) >= 0) _i++;
                var part = _s.Substring(start, _i - start);
                if (!double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) || double.IsInfinity(d) || double.IsNaN(d))
                    throw Fail("\"" + part + "\" is not a number");
                return d;
            }

            bool TryWord(string word)
            {
                if (string.CompareOrdinal(_s, _i, word, 0, word.Length) != 0) return false;
                _i += word.Length;
                return true;
            }

            bool Take(char c)
            {
                if (_i >= _s.Length || _s[_i] != c) return false;
                _i++;
                return true;
            }

            void Skip()
            {
                while (_i < _s.Length && (_s[_i] == ' ' || _s[_i] == '\n' || _s[_i] == '\r' || _s[_i] == '\t')) _i++;
            }

            DataException Fail(string what)
            {
                int line = 1, column = 1;
                for (var k = 0; k < _i && k < _s.Length; k++)
                {
                    if (_s[k] == '\n') { line++; column = 1; } else column++;
                }
                return new DataException(what + " (line " + line + ", column " + column + ").");
            }
        }
    }

    /// <summary>A JSON object with typed readers. Every error names the field.</summary>
    public sealed class JsonObject
    {
        public readonly Dictionary<string, object> Values = new Dictionary<string, object>();

        public bool Has(string key) => Values.ContainsKey(key);

        public JsonObject Set(string key, object value) { Values[key] = value; return this; }

        public string Text(string key)
        {
            if (Values.TryGetValue(key, out var v) && v is string s) return s;
            throw new DataException("\"" + key + "\" is missing or is not text.");
        }

        public string Text(string key, string fallback) => Values.TryGetValue(key, out var v) && v != null ? (v as string ?? throw new DataException("\"" + key + "\" is not text.")) : fallback;

        public double Number(string key)
        {
            if (Values.TryGetValue(key, out var v))
            {
                if (v is double d) return d;
                if (v is int i) return i; // set by code, for example in a save upgrade
            }
            throw new DataException("\"" + key + "\" is missing or is not a number.");
        }

        public int Int(string key)
        {
            var d = Number(key);
            if (d != Math.Floor(d) || d < int.MinValue || d > int.MaxValue) throw new DataException("\"" + key + "\" is not a whole number.");
            return (int)d;
        }

        public int Int(string key, int fallback) => Has(key) ? Int(key) : fallback;

        public bool Bool(string key, bool fallback)
        {
            if (!Values.TryGetValue(key, out var v) || v == null) return fallback;
            return v is bool b ? b : throw new DataException("\"" + key + "\" is not true or false.");
        }

        public JsonObject Object(string key) => Values.TryGetValue(key, out var v) && v is JsonObject o ? o : throw new DataException("\"" + key + "\" is missing or is not an object.");

        public List<object> List(string key) => Values.TryGetValue(key, out var v) && v is List<object> l ? l : throw new DataException("\"" + key + "\" is missing or is not a list.");

        public List<JsonObject> Objects(string key)
        {
            var result = new List<JsonObject>();
            foreach (var item in List(key)) result.Add(item as JsonObject ?? throw new DataException("\"" + key + "\" holds something that is not an object."));
            return result;
        }

        public List<string> Texts(string key)
        {
            var result = new List<string>();
            foreach (var item in List(key)) result.Add(item as string ?? throw new DataException("\"" + key + "\" holds something that is not text."));
            return result;
        }
    }
}
