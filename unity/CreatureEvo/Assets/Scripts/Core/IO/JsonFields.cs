using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Evo.Core.IO
{
    // Reads a JSON object field by field. A bad field leaves its target untouched and adds one error.
    internal sealed class JsonFields
    {
        // Json.NET reads 010 as octal 8. Strings and comments are matched first so their text is skipped.
        private static readonly Regex NonJsonNumber = new Regex(
            @"""(?:[^""\\]|\\.)*""|'(?:[^'\\]|\\.)*'|//[^\r\n]*|/\*[\s\S]*?\*/|(?<![\w.+-])(?<bad>-?(?:0[0-9xX]|\.[0-9])[\w.+-]*)",
            RegexOptions.Compiled);

        private readonly JObject _obj;
        private readonly string _path;
        private readonly List<string> _errors;
        private readonly bool _required;
        private readonly HashSet<string> _read = new HashSet<string>();
        private readonly List<JsonFields> _children = new List<JsonFields>();

        public JsonFields(JObject obj, string path, List<string> errors, bool required)
        {
            _obj = obj;
            _path = path;
            _errors = errors;
            _required = required;
        }

        public static JObject ParseObject(string json)
        {
            Match bad = NonJsonNumber.Matches(json).Cast<Match>().FirstOrDefault(m => m.Groups["bad"].Success);
            if (bad != null)
                throw new ArgumentException("Invalid JSON: " + bad.Value + " is not a valid number.");

            JToken root;
            try
            {
                // Json.NET would otherwise turn date-like text into dates.
                using (var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None })
                {
                    root = JToken.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                    // Load stops after the first value; reading on makes the reader reject trailing text.
                    while (reader.Read())
                        if (reader.TokenType != JsonToken.Comment)
                            throw new ArgumentException("Invalid JSON: unexpected text after the document.");
                }
            }
            catch (JsonException e)
            {
                string path = (e as JsonReaderException)?.Path;
                string prefix = string.IsNullOrEmpty(path) ? "Invalid JSON: " : path + ": invalid JSON: ";
                throw new ArgumentException(prefix + e.Message);
            }

            return root as JObject ?? throw new ArgumentException("Invalid JSON: the root must be an object.");
        }

        public bool Has(string name) => _obj.Property(name) != null;

        public void Error(string name, string message) => _errors.Add(_path + name + ": " + message);

        public void Read(string name, ref bool target)
        {
            if (Take(name, out JToken token))
                Set(name, token, ref target, token.Type == JTokenType.Boolean, t => (bool)t, "true or false");
        }

        public void Read(string name, ref int target, Func<int, bool> valid = null, string rule = null)
        {
            if (Take(name, out JToken token))
                Set(name, token, ref target,
                    token.Type == JTokenType.Integer && int.TryParse(Digits(token), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _),
                    t => (int)t, "an integer", valid, rule);
        }

        public void Read(string name, ref ulong target)
        {
            if (Take(name, out JToken token))
                Set(name, token, ref target,
                    token.Type == JTokenType.Integer && ulong.TryParse(Digits(token), NumberStyles.None, CultureInfo.InvariantCulture, out _),
                    t => ulong.Parse(Digits(t), CultureInfo.InvariantCulture), "an integer between 0 and " + ulong.MaxValue);
        }

        public void Read(string name, ref double target, Func<double, bool> valid = null, string rule = null)
        {
            if (Take(name, out JToken token))
                Set(name, token, ref target,
                    (token.Type == JTokenType.Integer || token.Type == JTokenType.Float) && IsFinite((double)token),
                    t => (double)t, "a finite number", valid, rule);
        }

        public void Read(string name, ref float target)
        {
            if (Take(name, out JToken token))
                Set(name, token, ref target, IsFiniteFloat(token), ToFloat, "a finite number");
        }

        public void Read(string name, ref string target, Func<string, bool> valid = null, string rule = null)
        {
            if (Take(name, out JToken token))
                Set(name, token, ref target, token.Type == JTokenType.String, t => (string)t, "a string", valid, rule);
        }

        // A missing or mistyped object reads as empty and optional, so its fields are not reported one by one.
        public JsonFields Object(string name)
        {
            bool present = Take(name, out JToken token);
            return Child(name, token, present);
        }

        // Null when the value is not an array of the given length; a bad element is NaN and adds one error.
        public float[] Numbers(string name, int? length = null)
        {
            JArray array = Array(name, length);
            if (array == null)
                return null;

            var values = new float[array.Count];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = float.NaN;
                Set(name + "[" + i + "]", array[i], ref values[i], IsFiniteFloat(array[i]), ToFloat, "a finite number");
            }

            return values;
        }

        // Null when the value is not an array of the given length, so its items are not read at all.
        public JsonFields[] Objects(string name, int length)
        {
            JArray array = Array(name, length);
            return array?.Select((token, i) => Child(name + "[" + i + "]", token, true)).ToArray();
        }

        // Call once on the root, after every field has been read.
        public void ReportUnknown()
        {
            foreach (JProperty property in _obj.Properties().Where(p => !_read.Contains(p.Name)))
                Error(property.Name.Replace('\r', ' ').Replace('\n', ' '), "unknown field");
            foreach (JsonFields child in _children)
                child.ReportUnknown();
        }

        private JsonFields Child(string name, JToken token, bool present)
        {
            if (present && !(token is JObject))
                Error(name, "must be an object, got " + Text(token));

            var child = new JsonFields(token as JObject ?? new JObject(), _path + name + ".", _errors, _required && token is JObject);
            _children.Add(child);
            return child;
        }

        private JArray Array(string name, int? length)
        {
            if (!Take(name, out JToken token))
                return null;

            if (!(token is JArray array))
                Error(name, "must be an array, got " + Text(token));
            else if (length != null && array.Count != length)
                Error(name, "must have " + length + " items, got " + array.Count);
            else
                return array;

            return null;
        }

        private bool Take(string name, out JToken token)
        {
            _read.Add(name);
            if (_obj.TryGetValue(name, StringComparison.Ordinal, out token))
                return true;

            if (_required)
                Error(name, "missing");
            return false;
        }

        private void Set<T>(string name, JToken token, ref T target, bool typeOk, Func<JToken, T> convert, string type,
            Func<T, bool> valid = null, string rule = null)
        {
            if (!typeOk)
            {
                Error(name, "must be " + type + ", got " + Text(token));
                return;
            }

            T value = convert(token);
            if (valid != null && !valid(value))
                Error(name, rule + ", got " + Text(token));
            else
                target = value;
        }

        private static string Text(JToken token) => token.ToString(Formatting.None);

        private static string Digits(JToken token) => Convert.ToString(((JValue)token).Value, CultureInfo.InvariantCulture);

        private static float ToFloat(JToken token) => (float)(double)token;

        // Checked after the narrowing, which turns a huge double into infinity.
        private static bool IsFiniteFloat(JToken token) =>
            (token.Type == JTokenType.Integer || token.Type == JTokenType.Float) && IsFinite(ToFloat(token));

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
