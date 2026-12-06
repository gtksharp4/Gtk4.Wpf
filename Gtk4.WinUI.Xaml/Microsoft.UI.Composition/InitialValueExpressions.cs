using System;
using System.Collections;
using System.Collections.Generic;

namespace Microsoft.UI.Composition;

/// <summary>
/// Expressions (by property name) that give an animation its initial value in place of the property's current value
/// when it starts: <c>animation.InitialValueExpressions.Add("Opacity", "source.Opacity")</c>.
/// The expression is evaluated when the animation starts and may use the animation's parameters and
/// <c>this.StartingValue</c> (the current value); one that fails, or yields another type than the property,
/// is ignored. Only key frame animations use them.
/// </summary>
public sealed class InitialValueExpressionCollection : CompositionObject, IDictionary<string, string>
{
	readonly Dictionary<string, string> _items = new Dictionary<string, string>();

	internal InitialValueExpressionCollection(Compositor compositor) : base(compositor)
	{
	}

	internal IReadOnlyDictionary<string, string> Items => _items;

	public string this[string key]
	{
		get => _items[key];
		set => _items[key ?? throw new ArgumentNullException(nameof(key))] =
			value ?? throw new ArgumentNullException(nameof(value));
	}

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	public ICollection<string> Keys => _items.Keys;

	public ICollection<string> Values => _items.Values;

	public void Add(string key, string value)
	{
		if (key == null)
			throw new ArgumentNullException(nameof(key));
		if (value == null)
			throw new ArgumentNullException(nameof(value));
		_items.Add(key, value);
	}

	public void Add(KeyValuePair<string, string> item) => Add(item.Key, item.Value);

	public void Clear() => _items.Clear();

	public bool Contains(KeyValuePair<string, string> item) =>
		_items.TryGetValue(item.Key, out var value) && value == item.Value;

	public bool ContainsKey(string key) => _items.ContainsKey(key);

	public void CopyTo(KeyValuePair<string, string>[] array, int arrayIndex) =>
		((ICollection<KeyValuePair<string, string>>)_items).CopyTo(array, arrayIndex);

	public bool Remove(string key) => _items.Remove(key);

	public bool Remove(KeyValuePair<string, string> item) => Contains(item) && _items.Remove(item.Key);

	public bool TryGetValue(string key, out string value) => _items.TryGetValue(key, out value!);

	public IEnumerator<KeyValuePair<string, string>> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public partial class CompositionAnimation
{
	InitialValueExpressionCollection? _initialValueExpressions;

	/// <summary>The expressions that give the animation its initial values; see the collection.</summary>
	public InitialValueExpressionCollection InitialValueExpressions =>
		_initialValueExpressions ??= new InitialValueExpressionCollection(Compositor);

	internal IReadOnlyDictionary<string, string>? InitialExpressionsOrNull => _initialValueExpressions?.Items;
}

sealed partial class CompositionAnimationPlan
{
	readonly Dictionary<string, CompiledExpression> _initialExpressions = new Dictionary<string, CompiledExpression>();

	void ReadInitialExpressions(KeyFrameAnimation source)
	{
		var texts = source.InitialExpressionsOrNull;
		if (texts == null)
			return;
		foreach (var pair in texts)
		{
			try
			{
				_initialExpressions[pair.Key] = ExpressionParser.Parse(pair.Value);
			}
			catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
			{
				// An expression the parser does not know leaves the property's current value as the initial value.
			}
		}
	}

	/// <summary>The initial value the animation's expression gives the property, or <paramref name="current"/>.</summary>
	public object? EvaluateInitial(string key, CompositionObject target, object? current)
	{
		if (current == null || !_initialExpressions.TryGetValue(key, out var compiled))
			return current;
		try
		{
			var value = compiled.Evaluate(new ExpressionContext
			{
				Parameters = _parameters,
				Target = target,
				StartingValue = current,
				FinalValue = current,
				CurrentValue = () => current,
			});
			return value != null && value.GetType() == current.GetType() ? value : current;
		}
		catch (Exception)
		{
			return current;
		}
	}
}
