using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LiquidSort.Core
{
    public static class EventJson
    {
        public static string Write(IReadOnlyDictionary<string, string> fields)
        {
            var json = new StringBuilder("{");
            bool first = true;
            if (fields != null)
            {
                foreach (KeyValuePair<string, string> field in fields)
                {
                    if (!first)
                    {
                        json.Append(',');
                    }

                    first = false;
                    Quote(json, field.Key);
                    json.Append(':');
                    string value = field.Value ?? "";
                    if (value == "true" || value == "false" || IsWhole(value))
                    {
                        json.Append(value);
                    }
                    else
                    {
                        Quote(json, value);
                    }
                }
            }

            return json.Append('}').ToString();
        }

        public static void Quote(StringBuilder json, string text)
        {
            json.Append('"');
            foreach (char c in text)
            {
                switch (c)
                {
                    case '"':
                        json.Append("\\\"");
                        break;
                    case '\\':
                        json.Append("\\\\");
                        break;
                    default:
                        if (c < ' ')
                        {
                            json.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            json.Append(c);
                        }

                        break;
                }
            }

            json.Append('"');
        }

        private static bool IsWhole(string value)
        {
            return value.Length > 0 && value.Length < 10 && (value == "0" || (value[0] >= '1' && value[0] <= '9'))
                && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out _);
        }
    }
}
