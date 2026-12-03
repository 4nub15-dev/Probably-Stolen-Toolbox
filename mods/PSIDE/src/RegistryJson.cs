using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ps_inventory_data_exporter
{
    // Bounded strict JSON reader for PSLI's external schema-1 registry.
    // Independent of Unity's native JSON APIs so validation is testable off-game.
    internal sealed class RegistryJson
    {
        private readonly string text;
        private int position;
        private RegistryJson(string input) { text = input ?? ""; }
        internal static object Parse(string input)
        {
            var reader = new RegistryJson(input);
            if (reader.Peek == '\ufeff') reader.position++;
            object result = reader.Value(0); reader.White();
            if (reader.position != reader.text.Length) throw new FormatException("Trailing registry JSON data.");
            return result;
        }
        private char Peek => position < text.Length ? text[position] : '\0';
        private void White() { while (Peek == ' ' || Peek == '\r' || Peek == '\n' || Peek == '\t') position++; }
        private void Expect(char ch) { if (Peek != ch) throw new FormatException("Invalid registry JSON."); position++; }
        private object Value(int depth)
        {
            if (depth > 24) throw new FormatException("Registry JSON nesting exceeds its limit.");
            White();
            if (Peek == '"') return String();
            if (Peek == '{')
            {
                position++; White(); var result = new Dictionary<string, object>(StringComparer.Ordinal);
                if (Peek != '}') while (true)
                {
                    White(); string key = String(); White(); Expect(':');
                    if (result.ContainsKey(key)) throw new FormatException("Duplicate registry JSON key.");
                    result.Add(key, Value(depth + 1)); White();
                    if (Peek != ',') break; position++;
                }
                Expect('}'); return result;
            }
            if (Peek == '[')
            {
                position++; White(); var result = new List<object>();
                if (Peek != ']') while (true)
                {
                    if (result.Count >= 100000) throw new FormatException("Registry array exceeds its limit.");
                    result.Add(Value(depth + 1)); White(); if (Peek != ',') break; position++;
                }
                Expect(']'); return result;
            }
            foreach (string literal in new[] { "true", "false", "null" })
                if (position + literal.Length <= text.Length && text.Substring(position, literal.Length) == literal)
                { position += literal.Length; return literal == "null" ? null : (object)(literal == "true"); }
            int start = position;
            if (Peek == '-') position++;
            if (Peek == '0') position++;
            else { if (!Digit(Peek)) throw new FormatException("Invalid registry number."); while (Digit(Peek)) position++; }
            if (Peek == '.') { position++; if (!Digit(Peek)) throw new FormatException("Invalid registry fraction."); while (Digit(Peek)) position++; }
            if (Peek == 'e' || Peek == 'E') { position++; if (Peek == '+' || Peek == '-') position++; if (!Digit(Peek)) throw new FormatException("Invalid registry exponent."); while (Digit(Peek)) position++; }
            string token = text.Substring(start, position - start);
            long integer; if (Int64.TryParse(token, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out integer)) return integer;
            decimal fraction; if (Decimal.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out fraction)) return fraction;
            throw new FormatException("Registry number exceeds its supported range.");
        }
        private static bool Digit(char ch) => ch >= '0' && ch <= '9';
        private string String()
        {
            Expect('"'); var value = new StringBuilder();
            while (position < text.Length)
            {
                char ch = text[position++]; if (ch == '"') return value.ToString();
                if (ch < 0x20) throw new FormatException("Control character in registry string.");
                if (ch != '\\') { value.Append(ch); continue; }
                if (position >= text.Length) throw new FormatException("Truncated registry escape.");
                ch = text[position++];
                switch (ch)
                {
                    case '"': case '\\': case '/': value.Append(ch); break;
                    case 'b': value.Append('\b'); break; case 'f': value.Append('\f'); break;
                    case 'n': value.Append('\n'); break; case 'r': value.Append('\r'); break; case 't': value.Append('\t'); break;
                    case 'u':
                        if (position + 4 > text.Length) throw new FormatException("Truncated registry unicode escape.");
                        ushort code; if (!UInt16.TryParse(text.Substring(position, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out code)) throw new FormatException("Invalid registry unicode escape.");
                        value.Append((char)code); position += 4; break;
                    default: throw new FormatException("Invalid registry escape.");
                }
            }
            throw new FormatException("Unterminated registry string.");
        }
    }
}
