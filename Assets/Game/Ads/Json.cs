using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Game.Ads
{
    public static class Json
    {
        public static object Parse(string text)
        {
            if (text == null)
            {
                throw new FormatException("no text");
            }

            var reader = new Reader(text);
            reader.Space();
            object value = reader.Value(0);
            reader.Space();
            if (!reader.AtEnd)
            {
                throw new FormatException("text after the value at " + reader.Position);
            }

            return value;
        }

        public static string Canonical(object value)
        {
            var text = new StringBuilder();
            Write(value, text);
            return text.ToString();
        }

        private static void Write(object value, StringBuilder text)
        {
            switch (value)
            {
                case null:
                    text.Append("null");
                    break;
                case bool b:
                    text.Append(b ? "true" : "false");
                    break;
                case double d:
                    text.Append(d.ToString("R", CultureInfo.InvariantCulture));
                    break;
                case string s:
                    text.Append('"');
                    foreach (char c in s)
                    {
                        if (c == '"' || c == '\\')
                        {
                            text.Append('\\').Append(c);
                        }
                        else if (c < ' ')
                        {
                            text.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            text.Append(c);
                        }
                    }

                    text.Append('"');
                    break;
                case List<object> list:
                    text.Append('[');
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (i > 0)
                        {
                            text.Append(',');
                        }

                        Write(list[i], text);
                    }

                    text.Append(']');
                    break;
                case Dictionary<string, object> map:
                    text.Append('{');
                    bool first = true;
                    foreach (string key in new SortedSet<string>(map.Keys, StringComparer.Ordinal))
                    {
                        if (!first)
                        {
                            text.Append(',');
                        }

                        first = false;
                        Write(key, text);
                        text.Append(':');
                        Write(map[key], text);
                    }

                    text.Append('}');
                    break;
                default:
                    throw new ArgumentException("not a JSON value: " + value.GetType().Name);
            }
        }

        private sealed class Reader
        {
            private const int MaxDepth = 32;

            private readonly string _text;

            public Reader(string text)
            {
                _text = text;
            }

            public int Position { get; private set; }

            public bool AtEnd => Position >= _text.Length;

            public void Space()
            {
                while (!AtEnd && (_text[Position] == ' ' || _text[Position] == '\t' || _text[Position] == '\n' || _text[Position] == '\r'))
                {
                    Position++;
                }
            }

            public object Value(int depth)
            {
                if (depth > MaxDepth)
                {
                    throw new FormatException("nested too deep");
                }

                if (AtEnd)
                {
                    throw new FormatException("the text ends before a value");
                }

                char c = _text[Position];
                switch (c)
                {
                    case '{':
                        return Object(depth);
                    case '[':
                        return Array(depth);
                    case '"':
                        return String();
                    case 't':
                        return Word("true", true);
                    case 'f':
                        return Word("false", false);
                    case 'n':
                        return Word("null", null);
                    default:
                        if (c == '-' || (c >= '0' && c <= '9'))
                        {
                            return Number();
                        }

                        throw new FormatException("unexpected '" + c + "' at " + Position);
                }
            }

            private Dictionary<string, object> Object(int depth)
            {
                var map = new Dictionary<string, object>(StringComparer.Ordinal);
                Position++;
                Space();
                if (Take('}'))
                {
                    return map;
                }

                while (true)
                {
                    Space();
                    if (AtEnd || _text[Position] != '"')
                    {
                        throw new FormatException("a key expected at " + Position);
                    }

                    string key = String();
                    Space();
                    Expect(':');
                    Space();
                    object value = Value(depth + 1);
                    if (map.ContainsKey(key))
                    {
                        throw new FormatException("the key " + key + " twice");
                    }

                    map[key] = value;
                    Space();
                    if (Take('}'))
                    {
                        return map;
                    }

                    Expect(',');
                }
            }

            private List<object> Array(int depth)
            {
                var list = new List<object>();
                Position++;
                Space();
                if (Take(']'))
                {
                    return list;
                }

                while (true)
                {
                    Space();
                    list.Add(Value(depth + 1));
                    Space();
                    if (Take(']'))
                    {
                        return list;
                    }

                    Expect(',');
                }
            }

            private string String()
            {
                Expect('"');
                var text = new StringBuilder();
                while (true)
                {
                    if (AtEnd)
                    {
                        throw new FormatException("a string without its end");
                    }

                    char c = _text[Position++];
                    if (c == '"')
                    {
                        return text.ToString();
                    }

                    if (c < ' ')
                    {
                        throw new FormatException("a control character in a string");
                    }

                    if (c != '\\')
                    {
                        text.Append(c);
                        continue;
                    }

                    if (AtEnd)
                    {
                        throw new FormatException("an escape without its letter");
                    }

                    char e = _text[Position++];
                    switch (e)
                    {
                        case '"':
                        case '\\':
                        case '/':
                            text.Append(e);
                            break;
                        case 'b':
                            text.Append('\b');
                            break;
                        case 'f':
                            text.Append('\f');
                            break;
                        case 'n':
                            text.Append('\n');
                            break;
                        case 'r':
                            text.Append('\r');
                            break;
                        case 't':
                            text.Append('\t');
                            break;
                        case 'u':
                            if (Position + 4 > _text.Length
                                || !int.TryParse(_text.Substring(Position, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int code))
                            {
                                throw new FormatException("a bad \\u escape");
                            }

                            text.Append((char)code);
                            Position += 4;
                            break;
                        default:
                            throw new FormatException("a bad escape \\" + e);
                    }
                }
            }

            private double Number()
            {
                int start = Position;
                Take('-');
                if (Take('0'))
                {
                }
                else if (!Digits())
                {
                    throw new FormatException("a number without digits at " + start);
                }

                if (Take('.') && !Digits())
                {
                    throw new FormatException("a fraction without digits at " + start);
                }

                if (Take('e') || Take('E'))
                {
                    if (!Take('+'))
                    {
                        Take('-');
                    }

                    if (!Digits())
                    {
                        throw new FormatException("an exponent without digits at " + start);
                    }
                }

                double value = double.Parse(_text.Substring(start, Position - start), NumberStyles.Float, CultureInfo.InvariantCulture);
                if (double.IsInfinity(value))
                {
                    throw new FormatException("a number out of range at " + start);
                }

                return value;
            }

            private bool Digits()
            {
                int start = Position;
                while (!AtEnd && _text[Position] >= '0' && _text[Position] <= '9')
                {
                    Position++;
                }

                return Position > start;
            }

            private object Word(string word, object value)
            {
                if (string.CompareOrdinal(_text, Position, word, 0, word.Length) != 0)
                {
                    throw new FormatException("unexpected text at " + Position);
                }

                Position += word.Length;
                return value;
            }

            private bool Take(char c)
            {
                if (!AtEnd && _text[Position] == c)
                {
                    Position++;
                    return true;
                }

                return false;
            }

            private void Expect(char c)
            {
                if (!Take(c))
                {
                    throw new FormatException("'" + c + "' expected at " + Position);
                }
            }
        }
    }
}
