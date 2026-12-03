using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PSLivestockIdentifier
{
    internal sealed class NativeSaveJson
    {
        internal string Json;
        internal string RunId;
        internal int Slot = -1;
        internal int Day = -1;
        private string _input;
        private int _position;
        private readonly StringBuilder _output = new StringBuilder();
        private bool _slotSeen, _runSeen, _daySeen, _playerSeen, _stationSeen;

        // ES3 writes numeric dictionary keys without quotes. Validate the whole
        // document, quote only those keys, and preserve strings/numeric values.
        internal static NativeSaveJson Parse(string text)
        {
            var parser = new NativeSaveJson { _input = text ?? "" };
            if (parser._input.Length > 0 && parser._input[0] == '\ufeff') parser._position++;
            parser.White();
            if (parser.Peek != '{') throw new FormatException("Native save is not a JSON object.");
            parser.Value("", 0);
            parser.White();
            if (parser._position != parser._input.Length || !parser._playerSeen || !parser._stationSeen || !parser._slotSeen || !parser._runSeen || !parser._daySeen ||
                parser.Slot < 0 || parser.Day < 0 || String.IsNullOrEmpty(parser.RunId))
                throw new FormatException("Native save is incomplete or missing its slot/run/day header.");
            parser.Json = parser._output.ToString();
            return parser;
        }

        private char Peek { get { return _position < _input.Length ? _input[_position] : '\0'; } }
        private static bool Digit(char c) { return c >= '0' && c <= '9'; }
        private void White()
        {
            while (Peek == ' ' || Peek == '\t' || Peek == '\r' || Peek == '\n') _output.Append(_input[_position++]);
        }
        private void Expect(char c)
        {
            if (Peek != c) throw new FormatException("Invalid native JSON near character " + _position + ".");
            _output.Append(_input[_position++]);
        }
        private void Value(string path, int depth)
        {
            if (depth > 128) throw new FormatException("Native JSON nesting is too deep.");
            White();
            if (Peek == '{') Object(path, depth + 1);
            else if (Peek == '[')
            {
                Expect('['); White();
                if (Peek != ']')
                    while (true)
                    {
                        Value(path + "[]", depth + 1); White();
                        if (Peek != ',') break;
                        Expect(',');
                    }
                Expect(']');
            }
            else if (Peek == '"') Capture(path, ReadString(), depth, true);
            else if (Peek == '-' || Digit(Peek)) Capture(path, Number(), depth, false);
            else if (Peek == 't') Literal("true");
            else if (Peek == 'f') Literal("false");
            else if (Peek == 'n') Literal("null");
            else throw new FormatException("Invalid or truncated native JSON value.");
        }
        private void Object(string path, int depth)
        {
            Expect('{'); White();
            var keys = new HashSet<string>(StringComparer.Ordinal);
            if (Peek != '}')
                while (true)
                {
                    White();
                    string key;
                    if (Peek == '"') key = ReadString();
                    else
                    {
                        int start = _position;
                        if (Peek == '-') _position++;
                        if (!Digit(Peek)) throw new FormatException("Unsupported unquoted native JSON key.");
                        while (Digit(Peek)) _position++;
                        key = _input.Substring(start, _position - start);
                        _output.Append('"').Append(key).Append('"');
                    }
                    if (!keys.Add(key)) throw new FormatException("Duplicate native JSON object key.");
                    if (path == "")
                    {
                        if (key == "psli") throw new FormatException("Source already contains an enriched-copy block.");
                        if (key == "playerStore") { if (_playerSeen) throw new FormatException("Duplicate playerStore."); _playerSeen = true; }
                        if (key == "storeStation") { if (_stationSeen) throw new FormatException("Duplicate storeStation."); _stationSeen = true; }
                    }
                    White(); Expect(':');
                    Value(path.Length == 0 ? key : path + "." + key, depth);
                    White();
                    if (Peek != ',') break;
                    Expect(',');
                }
            Expect('}');
        }
        private string ReadString()
        {
            int start = _position;
            if (Peek != '"') throw new FormatException("Expected JSON string.");
            _position++;
            var decoded = new StringBuilder();
            while (_position < _input.Length)
            {
                char c = _input[_position++];
                if (c == '"')
                {
                    _output.Append(_input, start, _position - start);
                    return decoded.ToString();
                }
                if (c < 0x20) throw new FormatException("Unescaped control character in native JSON.");
                if (c != '\\') { decoded.Append(c); continue; }
                if (_position >= _input.Length) throw new FormatException("Truncated JSON escape.");
                c = _input[_position++];
                switch (c)
                {
                    case '"': case '\\': case '/': decoded.Append(c); break;
                    case 'b': decoded.Append('\b'); break;
                    case 'f': decoded.Append('\f'); break;
                    case 'n': decoded.Append('\n'); break;
                    case 'r': decoded.Append('\r'); break;
                    case 't': decoded.Append('\t'); break;
                    case 'u':
                        if (_position + 4 > _input.Length || !UInt16.TryParse(_input.Substring(_position, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort code))
                            throw new FormatException("Invalid Unicode escape.");
                        decoded.Append((char)code); _position += 4; break;
                    default: throw new FormatException("Invalid JSON escape.");
                }
            }
            throw new FormatException("Unterminated JSON string.");
        }
        private string Number()
        {
            int start = _position;
            if (Peek == '-') _position++;
            if (Peek == '0') _position++;
            else
            {
                if (!Digit(Peek)) throw new FormatException("Invalid JSON number.");
                while (Digit(Peek)) _position++;
            }
            if (Peek == '.')
            {
                _position++;
                if (!Digit(Peek)) throw new FormatException("Invalid JSON fraction.");
                while (Digit(Peek)) _position++;
            }
            if (Peek == 'e' || Peek == 'E')
            {
                _position++;
                if (Peek == '+' || Peek == '-') _position++;
                if (!Digit(Peek)) throw new FormatException("Invalid JSON exponent.");
                while (Digit(Peek)) _position++;
            }
            string number = _input.Substring(start, _position - start);
            _output.Append(number);
            return number;
        }
        private void Literal(string literal)
        {
            if (_position + literal.Length > _input.Length || String.CompareOrdinal(_input, _position, literal, 0, literal.Length) != 0)
                throw new FormatException("Invalid JSON literal.");
            _output.Append(literal); _position += literal.Length;
        }
        private void Capture(string path, string value, int depth, bool isString)
        {
            if (depth != 3) return;
            if (path == "playerStore.value.runID")
            {
                if (_runSeen || !isString) throw new FormatException("Invalid run ID.");
                _runSeen = true; RunId = value;
            }
            else if (path == "playerStore.value.saveSlotId")
            {
                if (_slotSeen || isString || !Int32.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out Slot)) throw new FormatException("Invalid save slot.");
                _slotSeen = true;
            }
            else if (path == "storeStation.value.dayCounter")
            {
                if (_daySeen || isString || !Int32.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out Day)) throw new FormatException("Invalid save day.");
                _daySeen = true;
            }
        }
    }
}
