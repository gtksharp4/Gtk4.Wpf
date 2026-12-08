using System;
using System.Linq;

namespace Microsoft.UI.Text;

partial class TextFormatStore
{
	/// <summary>The stored (unresolved) formats of the characters start..end, to carry them to another story.</summary>
	internal (CharAttr[] Chars, ParaAttr[] Paras) Slice(int start, int end)
	{
		start = Clamp(start);
		end = Clamp(end);
		if (end <= start || _chars.Count == 0)
			return (Array.Empty<CharAttr>(), Array.Empty<ParaAttr>());
		return (_chars.Skip(start).Take(end - start).ToArray(), _paras.Skip(start).Take(end - start).ToArray());
	}

	/// <summary>Sets the stored formats of the characters from <paramref name="start"/> on (the text is already there).</summary>
	internal void Overlay(int start, CharAttr[] chars, ParaAttr[] paras)
	{
		if (_chars.Count == 0)
			return;
		bool changed = false;
		for (int i = 0; i < chars.Length && start + i < _chars.Count; i++)
		{
			_chars[start + i] = chars[i];
			_paras[start + i] = paras[i];
			changed = true;
		}
		if (changed)
			Changed?.Invoke();
	}

	/// <summary>A store for a story of its own that resolves against the same defaults as this one.</summary>
	internal TextFormatStore Detach(string text)
	{
		var copy = new TextFormatStore(BaseChar, BasePara) { DefaultChar = DefaultChar, DefaultPara = DefaultPara };
		copy.Reset(text);
		return copy;
	}
}
