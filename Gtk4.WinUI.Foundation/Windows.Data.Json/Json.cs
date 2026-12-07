using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace Windows.Data.Json;

public enum JsonValueType
{
	Null = 0,
	Boolean = 1,
	Number = 2,
	String = 3,
	Array = 4,
	Object = 5,
}

public interface IJsonValue
{
	JsonValueType ValueType { get; }

	string Stringify();

	string GetString();

	double GetNumber();

	bool GetBoolean();

	JsonArray GetArray();

	JsonObject GetObject();
}

/// <summary>A JSON null, boolean, number or string, or a wrapped object or array (as when parsed by <see cref="Parse"/>).</summary>
public sealed class JsonValue : IJsonValue
{
	readonly object? _value;

	JsonValue(JsonValueType type, object? value)
	{
		ValueType = type;
		_value = value;
	}

	public JsonValueType ValueType { get; }

	public static JsonValue CreateBooleanValue(bool input) => new JsonValue(JsonValueType.Boolean, input);

	public static JsonValue CreateNumberValue(double input)
	{
		if (double.IsNaN(input) || double.IsInfinity(input))
			throw new ArgumentException("A JSON number is finite.", nameof(input));
		return new JsonValue(JsonValueType.Number, input);
	}

	public static JsonValue CreateStringValue(string input) =>
		new JsonValue(JsonValueType.String, input ?? throw new ArgumentNullException(nameof(input)));

	public static JsonValue CreateNullValue() => new JsonValue(JsonValueType.Null, null);

	public static JsonValue Parse(string input) => Wrap(JsonParser.ParseValue(input));

	internal static JsonValue Wrap(IJsonValue value) => value as JsonValue
		?? new JsonValue(value.ValueType, value);

	public static bool TryParse(string input, out JsonValue result)
	{
		try
		{
			result = Parse(input);
			return true;
		}
		catch (ArgumentException)
		{
			result = null!;
			return false;
		}
	}

	public string Stringify()
	{
		var sb = new StringBuilder();
		JsonWriter.Write(sb, this);
		return sb.ToString();
	}

	public string GetString() => ValueType == JsonValueType.String ? (string)_value! : throw Wrong(JsonValueType.String);

	public double GetNumber() => ValueType == JsonValueType.Number ? (double)_value! : throw Wrong(JsonValueType.Number);

	public bool GetBoolean() => ValueType == JsonValueType.Boolean ? (bool)_value! : throw Wrong(JsonValueType.Boolean);

	public JsonArray GetArray() => ValueType == JsonValueType.Array ? (JsonArray)_value! : throw Wrong(JsonValueType.Array);

	public JsonObject GetObject() => ValueType == JsonValueType.Object ? (JsonObject)_value! : throw Wrong(JsonValueType.Object);

	public override string ToString() => Stringify();

	internal object? Raw => _value;

	InvalidOperationException Wrong(JsonValueType wanted) =>
		new InvalidOperationException("The value is " + ValueType + ", not " + wanted + ".");
}

/// <summary>A JSON array.</summary>
public sealed class JsonArray : IJsonValue, IList<IJsonValue>
{
	readonly List<IJsonValue> _items = new List<IJsonValue>();

	public JsonValueType ValueType => JsonValueType.Array;

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[IndexerName("ListItem")]
	public IJsonValue this[int index]
	{
		get => _items[index];
		set => _items[index] = value ?? throw new ArgumentNullException(nameof(value));
	}

	public static JsonArray Parse(string input) => JsonParser.ParseValue(input) as JsonArray
		?? throw new ArgumentException("The text is not a JSON array.", nameof(input));

	public static bool TryParse(string input, out JsonArray result)
	{
		try
		{
			result = Parse(input);
			return true;
		}
		catch (ArgumentException)
		{
			result = null!;
			return false;
		}
	}

	public JsonObject GetObjectAt(uint index) => At(index).GetObject();

	public JsonArray GetArrayAt(uint index) => At(index).GetArray();

	public string GetStringAt(uint index) => At(index).GetString();

	public double GetNumberAt(uint index) => At(index).GetNumber();

	public bool GetBooleanAt(uint index) => At(index).GetBoolean();

	public string Stringify()
	{
		var sb = new StringBuilder();
		JsonWriter.Write(sb, this);
		return sb.ToString();
	}

	public string GetString() => throw new InvalidOperationException("The value is Array, not String.");

	public double GetNumber() => throw new InvalidOperationException("The value is Array, not Number.");

	public bool GetBoolean() => throw new InvalidOperationException("The value is Array, not Boolean.");

	public JsonArray GetArray() => this;

	public JsonObject GetObject() => throw new InvalidOperationException("The value is Array, not Object.");

	public int IndexOf(IJsonValue item) => _items.IndexOf(item);

	public void Insert(int index, IJsonValue item) => _items.Insert(index, item ?? throw new ArgumentNullException(nameof(item)));

	public void RemoveAt(int index) => _items.RemoveAt(index);

	public void Add(IJsonValue item) => _items.Add(item ?? throw new ArgumentNullException(nameof(item)));

	public void Clear() => _items.Clear();

	public bool Contains(IJsonValue item) => _items.Contains(item);

	public void CopyTo(IJsonValue[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public bool Remove(IJsonValue item) => _items.Remove(item);

	public IEnumerator<IJsonValue> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	public override string ToString() => Stringify();

	IJsonValue At(uint index) =>
		index < _items.Count ? _items[(int)index] : throw new ArgumentOutOfRangeException(nameof(index));
}

/// <summary>A JSON object. Like the Windows one it does not keep the order of insertion: names are in ordinal order.</summary>
public sealed class JsonObject : IJsonValue, IDictionary<string, IJsonValue>
{
	readonly SortedDictionary<string, IJsonValue> _items = new SortedDictionary<string, IJsonValue>(StringComparer.Ordinal);

	public JsonValueType ValueType => JsonValueType.Object;

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	public ICollection<string> Keys => _items.Keys;

	public ICollection<IJsonValue> Values => _items.Values;

	public IJsonValue this[string key]
	{
		get => _items[key];
		set => _items[key] = value ?? throw new ArgumentNullException(nameof(value));
	}

	public static JsonObject Parse(string input) => JsonParser.ParseValue(input) as JsonObject
		?? throw new ArgumentException("The text is not a JSON object.", nameof(input));

	public static bool TryParse(string input, out JsonObject result)
	{
		try
		{
			result = Parse(input);
			return true;
		}
		catch (ArgumentException)
		{
			result = null!;
			return false;
		}
	}

	public JsonValue GetNamedValue(string name) => JsonValue.Wrap(Named(name));

	public JsonValue GetNamedValue(string name, JsonValue defaultValue) =>
		_items.TryGetValue(name, out var v) ? JsonValue.Wrap(v) : defaultValue;

	public void SetNamedValue(string name, IJsonValue value) => this[name] = value;

	public JsonObject GetNamedObject(string name) => Named(name).GetObject();

	public JsonObject GetNamedObject(string name, JsonObject defaultValue) =>
		_items.TryGetValue(name, out var v) && v is JsonObject value ? value : defaultValue;

	public JsonArray GetNamedArray(string name) => Named(name).GetArray();

	public JsonArray GetNamedArray(string name, JsonArray defaultValue) =>
		_items.TryGetValue(name, out var v) && v is JsonArray value ? value : defaultValue;

	public string GetNamedString(string name) => Named(name).GetString();

	public string GetNamedString(string name, string defaultValue) =>
		_items.TryGetValue(name, out var v) && v.ValueType == JsonValueType.String ? v.GetString() : defaultValue;

	public double GetNamedNumber(string name) => Named(name).GetNumber();

	public double GetNamedNumber(string name, double defaultValue) =>
		_items.TryGetValue(name, out var v) && v.ValueType == JsonValueType.Number ? v.GetNumber() : defaultValue;

	public bool GetNamedBoolean(string name) => Named(name).GetBoolean();

	public bool GetNamedBoolean(string name, bool defaultValue) =>
		_items.TryGetValue(name, out var v) && v.ValueType == JsonValueType.Boolean ? v.GetBoolean() : defaultValue;

	public string Stringify()
	{
		var sb = new StringBuilder();
		JsonWriter.Write(sb, this);
		return sb.ToString();
	}

	public string GetString() => throw new InvalidOperationException("The value is Object, not String.");

	public double GetNumber() => throw new InvalidOperationException("The value is Object, not Number.");

	public bool GetBoolean() => throw new InvalidOperationException("The value is Object, not Boolean.");

	public JsonArray GetArray() => throw new InvalidOperationException("The value is Object, not Array.");

	public JsonObject GetObject() => this;

	public void Add(string key, IJsonValue value) => _items.Add(key, value ?? throw new ArgumentNullException(nameof(value)));

	public bool ContainsKey(string key) => _items.ContainsKey(key);

	public bool Remove(string key) => _items.Remove(key);

	public bool TryGetValue(string key, out IJsonValue value) => _items.TryGetValue(key, out value!);

	void ICollection<KeyValuePair<string, IJsonValue>>.Add(KeyValuePair<string, IJsonValue> item) => Add(item.Key, item.Value);

	public void Clear() => _items.Clear();

	bool ICollection<KeyValuePair<string, IJsonValue>>.Contains(KeyValuePair<string, IJsonValue> item) =>
		_items.TryGetValue(item.Key, out var v) && ReferenceEquals(v, item.Value);

	void ICollection<KeyValuePair<string, IJsonValue>>.CopyTo(KeyValuePair<string, IJsonValue>[] array, int arrayIndex) =>
		((ICollection<KeyValuePair<string, IJsonValue>>)_items).CopyTo(array, arrayIndex);

	bool ICollection<KeyValuePair<string, IJsonValue>>.Remove(KeyValuePair<string, IJsonValue> item) =>
		((ICollection<KeyValuePair<string, IJsonValue>>)this).Contains(item) && _items.Remove(item.Key);

	public IEnumerator<KeyValuePair<string, IJsonValue>> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	public override string ToString() => Stringify();

	IJsonValue Named(string name) =>
		_items.TryGetValue(name, out var v) ? v : throw new JsonValueNotFoundException(name);
}

static class JsonWriter
{
	public static void Write(StringBuilder sb, IJsonValue value)
	{
		switch (value)
		{
			case JsonObject o:
				sb.Append('{');
				var first = true;
				foreach (var pair in o)
				{
					if (!first)
						sb.Append(',');
					first = false;
					WriteString(sb, pair.Key);
					sb.Append(':');
					Write(sb, pair.Value);
				}
				sb.Append('}');
				break;
			case JsonArray a:
				sb.Append('[');
				for (int i = 0; i < a.Count; i++)
				{
					if (i > 0)
						sb.Append(',');
					Write(sb, a[i]);
				}
				sb.Append(']');
				break;
			case JsonValue v:
				switch (v.ValueType)
				{
					case JsonValueType.Object:
					case JsonValueType.Array:
						Write(sb, (IJsonValue)v.Raw!);
						break;
					case JsonValueType.Null:
						sb.Append("null");
						break;
					case JsonValueType.Boolean:
						sb.Append((bool)v.Raw! ? "true" : "false");
						break;
					case JsonValueType.Number:
						sb.Append(((double)v.Raw!).ToString("R", CultureInfo.InvariantCulture));
						break;
					default:
						WriteString(sb, (string)v.Raw!);
						break;
				}
				break;
		}
	}

	static void WriteString(StringBuilder sb, string s)
	{
		sb.Append('"');
		foreach (var c in s)
		{
			switch (c)
			{
				case '"':
					sb.Append("\\\"");
					break;
				case '\\':
					sb.Append("\\\\");
					break;
				case '\b':
					sb.Append("\\b");
					break;
				case '\f':
					sb.Append("\\f");
					break;
				case '\n':
					sb.Append("\\n");
					break;
				case '\r':
					sb.Append("\\r");
					break;
				case '\t':
					sb.Append("\\t");
					break;
				default:
					if (c < ' ')
						sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
					else
						sb.Append(c);
					break;
			}
		}
		sb.Append('"');
	}
}

/// <summary>A strict JSON parser (RFC 8259); every error is an <see cref="ArgumentException"/>.</summary>
sealed class JsonParser
{
	const int MaxDepth = 64;

	readonly string _text;
	int _pos;

	JsonParser(string text)
	{
		_text = text;
	}

	public static IJsonValue ParseValue(string input)
	{
		if (input == null) throw new ArgumentNullException(nameof(input));
		var parser = new JsonParser(input);
		var value = parser.Value(0);
		parser.SkipSpace();
		if (parser._pos != input.Length)
			throw parser.Error();
		return value;
	}

	IJsonValue Value(int depth)
	{
		if (depth > MaxDepth)
			throw Error();
		SkipSpace();
		if (_pos >= _text.Length)
			throw Error();
		switch (_text[_pos])
		{
			case '{':
				return Object(depth);
			case '[':
				return Array(depth);
			case '"':
				return JsonValue.CreateStringValue(String());
			case 't':
				Expect("true");
				return JsonValue.CreateBooleanValue(true);
			case 'f':
				Expect("false");
				return JsonValue.CreateBooleanValue(false);
			case 'n':
				Expect("null");
				return JsonValue.CreateNullValue();
			default:
				return Number();
		}
	}

	JsonObject Object(int depth)
	{
		var result = new JsonObject();
		_pos++;
		SkipSpace();
		if (Peek() == '}')
		{
			_pos++;
			return result;
		}
		while (true)
		{
			SkipSpace();
			if (Peek() != '"')
				throw Error();
			var key = String();
			SkipSpace();
			if (Peek() != ':')
				throw Error();
			_pos++;
			result[key] = Value(depth + 1);
			SkipSpace();
			var c = Peek();
			_pos++;
			if (c == '}')
				return result;
			if (c != ',')
				throw Error();
		}
	}

	JsonArray Array(int depth)
	{
		var result = new JsonArray();
		_pos++;
		SkipSpace();
		if (Peek() == ']')
		{
			_pos++;
			return result;
		}
		while (true)
		{
			result.Add(Value(depth + 1));
			SkipSpace();
			var c = Peek();
			_pos++;
			if (c == ']')
				return result;
			if (c != ',')
				throw Error();
		}
	}

	string String()
	{
		var sb = new StringBuilder();
		_pos++;
		while (true)
		{
			if (_pos >= _text.Length)
				throw Error();
			var c = _text[_pos++];
			if (c == '"')
				return sb.ToString();
			if (c < ' ')
				throw Error();
			if (c != '\\')
			{
				sb.Append(c);
				continue;
			}
			if (_pos >= _text.Length)
				throw Error();
			var e = _text[_pos++];
			switch (e)
			{
				case '"':
				case '\\':
				case '/':
					sb.Append(e);
					break;
				case 'b':
					sb.Append('\b');
					break;
				case 'f':
					sb.Append('\f');
					break;
				case 'n':
					sb.Append('\n');
					break;
				case 'r':
					sb.Append('\r');
					break;
				case 't':
					sb.Append('\t');
					break;
				case 'u':
					if (_pos + 4 > _text.Length
						|| !int.TryParse(_text.Substring(_pos, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
						throw Error();
					sb.Append((char)code);
					_pos += 4;
					break;
				default:
					throw Error();
			}
		}
	}

	JsonValue Number()
	{
		var start = _pos;
		if (Peek() == '-')
			_pos++;
		if (!char.IsDigit(Peek()))
			throw NumberError();
		if (_text[_pos] == '0' && _pos + 1 < _text.Length && char.IsDigit(_text[_pos + 1]))
			throw NumberError();
		while (char.IsDigit(Peek()))
			_pos++;
		if (Peek() == '.')
		{
			_pos++;
			if (!char.IsDigit(Peek()))
				throw NumberError();
			while (char.IsDigit(Peek()))
				_pos++;
		}
		if (Peek() == 'e' || Peek() == 'E')
		{
			_pos++;
			if (Peek() == '+' || Peek() == '-')
				_pos++;
			if (!char.IsDigit(Peek()))
				throw NumberError();
			while (char.IsDigit(Peek()))
				_pos++;
		}
		if (!double.TryParse(_text.Substring(start, _pos - start), NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
			|| double.IsInfinity(number))
			throw Error();
		return JsonValue.CreateNumberValue(number);
	}

	void Expect(string word)
	{
		if (string.CompareOrdinal(_text, _pos, word, 0, word.Length) != 0)
			throw Error();
		_pos += word.Length;
	}

	char Peek() => _pos < _text.Length ? _text[_pos] : '\0';

	void SkipSpace()
	{
		while (_pos < _text.Length && (_text[_pos] == ' ' || _text[_pos] == '\t' || _text[_pos] == '\r' || _text[_pos] == '\n'))
			_pos++;
	}

	ArgumentException Error() => new JsonParseException(
		"The text is not valid JSON (near position " + _pos + ").", JsonError.InvalidJsonString);

	ArgumentException NumberError() => new JsonParseException(
		"The text is not a valid JSON number (near position " + _pos + ").", JsonError.InvalidJsonNumber);
}
