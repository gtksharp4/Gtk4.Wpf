using System;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>A small calculator for NumberBox.AcceptsExpression: + - * / ^, parentheses and unary minus.</summary>
static class NumberExpression
{
	public static double? TryEvaluate(string text, Func<string, double?> parseNumber)
	{
		var parser = new Parser(text, parseNumber);
		double? value = parser.Sum();
		parser.SkipSpace();
		return parser.AtEnd && value.HasValue && !double.IsNaN(value.Value) ? value : null;
	}

	sealed class Parser
	{
		readonly string _text;
		readonly Func<string, double?> _parse;
		int _at;

		public Parser(string text, Func<string, double?> parse)
		{
			_text = text;
			_parse = parse;
		}

		public bool AtEnd => _at >= _text.Length;

		public void SkipSpace()
		{
			while (_at < _text.Length && char.IsWhiteSpace(_text[_at]))
				_at++;
		}

		bool Take(char c)
		{
			SkipSpace();
			if (_at < _text.Length && _text[_at] == c)
			{
				_at++;
				return true;
			}
			return false;
		}

		public double? Sum()
		{
			double? left = Product();
			while (left.HasValue)
			{
				if (Take('+')) left = Combine(left, Product(), (a, b) => a + b);
				else if (Take('-')) left = Combine(left, Product(), (a, b) => a - b);
				else break;
			}
			return left;
		}

		double? Product()
		{
			double? left = Power();
			while (left.HasValue)
			{
				if (Take('*')) left = Combine(left, Power(), (a, b) => a * b);
				else if (Take('/')) left = Combine(left, Power(), (a, b) => b == 0 ? double.NaN : a / b);
				else break;
			}
			return left;
		}

		double? Power()
		{
			double? left = Unary();
			if (left.HasValue && Take('^'))
				return Combine(left, Power(), Math.Pow);
			return left;
		}

		double? Unary()
		{
			if (Take('-'))
				return -Unary();
			if (Take('+'))
				return Unary();
			if (Take('('))
			{
				double? inner = Sum();
				return Take(')') ? inner : null;
			}
			SkipSpace();
			int start = _at;
			while (_at < _text.Length && !"+-*/^() ".Contains(_text[_at]))
				_at++;
			return _at == start ? null : _parse(_text.Substring(start, _at - start));
		}

		static double? Combine(double? a, double? b, Func<double, double, double> op) =>
			a.HasValue && b.HasValue ? op(a.Value, b.Value) : (double?)null;
	}
}
