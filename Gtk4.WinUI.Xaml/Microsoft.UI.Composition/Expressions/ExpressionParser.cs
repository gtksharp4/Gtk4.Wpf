using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Microsoft.UI.Composition;

/// <summary>
/// The context an expression is evaluated in: the parameters of the animation (a snapshot taken when it started),
/// the animated object and the values <c>this.StartingValue</c>, <c>this.CurrentValue</c> and
/// <c>this.FinalValue</c> stand for.
/// </summary>
sealed class ExpressionContext
{
	public IReadOnlyDictionary<string, object?> Parameters { get; set; } = new Dictionary<string, object?>();

	public CompositionObject? Target { get; set; }

	public object? StartingValue { get; set; }

	public Func<object?>? CurrentValue { get; set; }

	public object? FinalValue { get; set; }
}

/// <summary>A parsed expression: the evaluator and the parameter names it refers to.</summary>
sealed class CompiledExpression
{
	public CompiledExpression(Func<ExpressionContext, object> evaluate, IReadOnlyCollection<string> parameters)
	{
		Evaluate = evaluate;
		Parameters = parameters;
	}

	public Func<ExpressionContext, object> Evaluate { get; }

	public IReadOnlyCollection<string> Parameters { get; }
}

/// <summary>
/// Parses the Composition expression language: numbers (<c>1</c>, <c>0.5f</c>), <c>true</c> and <c>false</c>, parameter
/// references with member access (<c>target.Offset.Y</c>, <c>this.Target.Opacity</c>, swizzles such as <c>.XY</c>),
/// the operators <c>+ - * / %</c>, unary <c>-</c> and <c>!</c>, the comparisons, <c>&amp;&amp;</c>, <c>||</c> and the
/// conditional <c>a ? b : c</c>, and function calls (see <see cref="ExpressionFunctions"/>).
/// </summary>
sealed class ExpressionParser
{
	enum Kind { Number, Identifier, Symbol, End }

	struct Token
	{
		public Kind Kind;
		public string Text;
		public float Number;
		public int Position;
	}

	readonly List<Token> _tokens = new List<Token>();
	readonly HashSet<string> _parameters = new HashSet<string>(StringComparer.Ordinal);
	readonly string _text;
	int _index;

	ExpressionParser(string text)
	{
		_text = text;
		Tokenize();
	}

	static readonly Dictionary<string, CompiledExpression> _cache = new Dictionary<string, CompiledExpression>();

	/// <summary>Parses an expression (cached by text); an invalid one throws <see cref="ArgumentException"/>.</summary>
	public static CompiledExpression Parse(string text)
	{
		if (string.IsNullOrWhiteSpace(text))
			throw new ArgumentException("The expression is empty.");
		lock (_cache)
			if (_cache.TryGetValue(text, out var cached))
				return cached;
		var parser = new ExpressionParser(text);
		var root = parser.ParseTernary();
		if (parser.Current.Kind != Kind.End)
			throw parser.Error("unexpected '" + parser.Current.Text + "'");
		var compiled = new CompiledExpression(root, parser._parameters);
		lock (_cache)
			_cache[text] = compiled;
		return compiled;
	}

	Token Current => _tokens[_index];

	ArgumentException Error(string message) =>
		new ArgumentException("Invalid expression '" + _text + "': " + message + ".");

	void Tokenize()
	{
		int i = 0;
		while (i < _text.Length)
		{
			char c = _text[i];
			if (char.IsWhiteSpace(c))
			{
				i++;
			}
			else if (char.IsDigit(c) || c == '.' && i + 1 < _text.Length && char.IsDigit(_text[i + 1]))
			{
				int start = i;
				while (i < _text.Length && (char.IsDigit(_text[i]) || _text[i] == '.'))
					i++;
				if (i < _text.Length && (_text[i] == 'e' || _text[i] == 'E') && i + 1 < _text.Length
					&& (char.IsDigit(_text[i + 1]) || (_text[i + 1] == '-' || _text[i + 1] == '+')
						&& i + 2 < _text.Length && char.IsDigit(_text[i + 2])))
				{
					i += 2;
					while (i < _text.Length && char.IsDigit(_text[i]))
						i++;
				}
				string number = _text.Substring(start, i - start);
				if (!float.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
					throw new ArgumentException("Invalid expression '" + _text + "': bad number '" + number + "'.");
				if (i < _text.Length && (_text[i] == 'f' || _text[i] == 'F'))
					i++;
				_tokens.Add(new Token { Kind = Kind.Number, Text = number, Number = value, Position = start });
			}
			else if (char.IsLetter(c) || c == '_')
			{
				int start = i;
				while (i < _text.Length && (char.IsLetterOrDigit(_text[i]) || _text[i] == '_'))
					i++;
				_tokens.Add(new Token { Kind = Kind.Identifier, Text = _text.Substring(start, i - start), Position = start });
			}
			else
			{
				string two = i + 1 < _text.Length ? _text.Substring(i, 2) : string.Empty;
				if (two == "<=" || two == ">=" || two == "==" || two == "!=" || two == "&&" || two == "||")
				{
					_tokens.Add(new Token { Kind = Kind.Symbol, Text = two, Position = i });
					i += 2;
				}
				else if ("+-*/%()<>?:,.!".IndexOf(c) >= 0)
				{
					_tokens.Add(new Token { Kind = Kind.Symbol, Text = c.ToString(), Position = i });
					i++;
				}
				else
				{
					throw new ArgumentException("Invalid expression '" + _text + "': unexpected character '" + c + "'.");
				}
			}
		}
		_tokens.Add(new Token { Kind = Kind.End, Text = "end of the expression", Position = _text.Length });
	}

	bool Accept(string symbol)
	{
		if (Current.Kind == Kind.Symbol && Current.Text == symbol)
		{
			_index++;
			return true;
		}
		return false;
	}

	void Expect(string symbol)
	{
		if (!Accept(symbol))
			throw Error("expected '" + symbol + "' but found '" + Current.Text + "'");
	}

	Func<ExpressionContext, object> ParseTernary()
	{
		var condition = ParseOr();
		if (!Accept("?"))
			return condition;
		var whenTrue = ParseTernary();
		Expect(":");
		var whenFalse = ParseTernary();
		return c => ExpressionOperators.AsBool(condition(c), "?") ? whenTrue(c) : whenFalse(c);
	}

	Func<ExpressionContext, object> ParseOr()
	{
		var left = ParseAnd();
		while (Accept("||"))
		{
			var l = left;
			var r = ParseAnd();
			left = c => ExpressionOperators.AsBool(l(c), "||") || ExpressionOperators.AsBool(r(c), "||");
		}
		return left;
	}

	Func<ExpressionContext, object> ParseAnd()
	{
		var left = ParseEquality();
		while (Accept("&&"))
		{
			var l = left;
			var r = ParseEquality();
			left = c => ExpressionOperators.AsBool(l(c), "&&") && ExpressionOperators.AsBool(r(c), "&&");
		}
		return left;
	}

	Func<ExpressionContext, object> ParseEquality()
	{
		var left = ParseRelational();
		while (Current.Kind == Kind.Symbol && (Current.Text == "==" || Current.Text == "!="))
		{
			string op = _tokens[_index++].Text;
			var l = left;
			var r = ParseRelational();
			left = c => ExpressionOperators.Equality(op, l(c), r(c));
		}
		return left;
	}

	Func<ExpressionContext, object> ParseRelational()
	{
		var left = ParseAdditive();
		while (Current.Kind == Kind.Symbol && (Current.Text == "<" || Current.Text == ">" || Current.Text == "<="
			|| Current.Text == ">="))
		{
			string op = _tokens[_index++].Text;
			var l = left;
			var r = ParseAdditive();
			left = c => ExpressionOperators.Relational(op, l(c), r(c));
		}
		return left;
	}

	Func<ExpressionContext, object> ParseAdditive()
	{
		var left = ParseMultiplicative();
		while (Current.Kind == Kind.Symbol && (Current.Text == "+" || Current.Text == "-"))
		{
			string op = _tokens[_index++].Text;
			var l = left;
			var r = ParseMultiplicative();
			left = op == "+" ? c => ExpressionOperators.Add(l(c), r(c)) : c => ExpressionOperators.Subtract(l(c), r(c));
		}
		return left;
	}

	Func<ExpressionContext, object> ParseMultiplicative()
	{
		var left = ParseUnary();
		while (Current.Kind == Kind.Symbol && (Current.Text == "*" || Current.Text == "/" || Current.Text == "%"))
		{
			string op = _tokens[_index++].Text;
			var l = left;
			var r = ParseUnary();
			left = op == "*" ? c => ExpressionOperators.Multiply(l(c), r(c))
				: op == "/" ? c => ExpressionOperators.Divide(l(c), r(c))
				: c => ExpressionOperators.Modulo(l(c), r(c));
		}
		return left;
	}

	Func<ExpressionContext, object> ParseUnary()
	{
		if (Accept("-"))
		{
			var operand = ParseUnary();
			return c => ExpressionOperators.Negate(operand(c));
		}
		if (Accept("+"))
			return ParseUnary();
		if (Accept("!"))
		{
			var operand = ParseUnary();
			return c => !ExpressionOperators.AsBool(operand(c), "!");
		}
		return ParsePrimary();
	}

	Func<ExpressionContext, object> ParsePrimary()
	{
		var token = Current;
		Func<ExpressionContext, object> result;
		if (token.Kind == Kind.Number)
		{
			_index++;
			object boxed = token.Number;
			result = c => boxed;
		}
		else if (Accept("("))
		{
			result = ParseTernary();
			Expect(")");
		}
		else if (token.Kind == Kind.Identifier)
		{
			_index++;
			if (string.Equals(token.Text, "true", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(token.Text, "false", StringComparison.OrdinalIgnoreCase))
			{
				object boxed = string.Equals(token.Text, "true", StringComparison.OrdinalIgnoreCase);
				result = c => boxed;
			}
			else if (string.Equals(token.Text, "Pi", StringComparison.OrdinalIgnoreCase))
			{
				object boxed = (float)Math.PI;
				result = c => boxed;
			}
			else
			{
				result = ParseReference(token.Text);
			}
		}
		else
		{
			throw Error("unexpected '" + token.Text + "'");
		}
		while (Accept("."))
			result = Member(result, ExpectIdentifier());
		return result;
	}

	string ExpectIdentifier()
	{
		if (Current.Kind != Kind.Identifier)
			throw Error("expected a member name but found '" + Current.Text + "'");
		return _tokens[_index++].Text;
	}

	static Func<ExpressionContext, object> Member(Func<ExpressionContext, object> owner, string name) =>
		c => ExpressionMembers.Get(owner(c), name);

	// A dotted name followed by '(' is a function ("Matrix3x2.CreateTranslation"); otherwise it is a parameter or
	// "this.<value>" followed by members.
	Func<ExpressionContext, object> ParseReference(string first)
	{
		int mark = _index;
		string name = first;
		while (Current.Kind == Kind.Symbol && Current.Text == "."
			&& _tokens[_index + 1].Kind == Kind.Identifier)
		{
			name += "." + _tokens[_index + 1].Text;
			_index += 2;
			if (Current.Kind == Kind.Symbol && Current.Text == "(")
				break;
		}
		if (Current.Kind == Kind.Symbol && Current.Text == "(" && ExpressionFunctions.Exists(name))
		{
			_index++;
			var args = new List<Func<ExpressionContext, object>>();
			if (!Accept(")"))
			{
				do
				{
					args.Add(ParseTernary());
				}
				while (Accept(","));
				Expect(")");
			}
			var function = ExpressionFunctions.Resolve(name, args.Count);
			var arguments = args.ToArray();
			return c =>
			{
				var values = new object[arguments.Length];
				for (int i = 0; i < values.Length; i++)
					values[i] = arguments[i](c);
				return function(values);
			};
		}
		if (Current.Kind == Kind.Symbol && Current.Text == "(")
			throw Error("unknown function '" + name + "'");
		_index = mark;
		if (string.Equals(first, "this", StringComparison.OrdinalIgnoreCase))
			return ParseThis();
		_parameters.Add(first);
		return c => c.Parameters.TryGetValue(first, out var value) && value != null
			? value : throw new InvalidOperationException("The parameter '" + first + "' is not set.");
	}

	Func<ExpressionContext, object> ParseThis()
	{
		if (!Accept("."))
			throw Error("'this' needs a member (Target, StartingValue, CurrentValue or FinalValue)");
		string member = ExpectIdentifier();
		switch (member)
		{
			case "Target":
				return c => c.Target ?? throw new InvalidOperationException("The expression has no target.");
			case "StartingValue":
				return c => c.StartingValue ?? throw new InvalidOperationException("There is no starting value.");
			case "CurrentValue":
				return c => c.CurrentValue?.Invoke() ?? throw new InvalidOperationException("There is no current value.");
			case "FinalValue":
				return c => c.FinalValue ?? c.StartingValue
					?? throw new InvalidOperationException("There is no final value.");
			default:
				throw Error("'this." + member + "' is not a value of an expression");
		}
	}
}
