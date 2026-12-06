using System;
using System.Collections.Generic;
using System.Dynamic;

namespace System.Windows.Controls;

/// <summary>
/// The late-bound object <see cref="WebBrowser.Document"/> returns (and its elements): <c>dynamic</c> member access is
/// evaluated against the page with synchronous script calls. Primitive property values come back as CLR values, object
/// values as another script object, method calls run in the page. There is no mshtml type library behind it.
/// </summary>
internal sealed class WebBrowserScriptObject : DynamicObject
{
	readonly Func<string, string?> _evaluate;
	readonly string _expression;

	public WebBrowserScriptObject(Func<string, string?> evaluate, string expression)
	{
		_evaluate = evaluate;
		_expression = expression;
	}

	public override bool TryGetMember(GetMemberBinder binder, out object? result)
	{
		string name = Quote(Property(binder.Name));
		string script = $"(function(){{var o={_expression};if(o==null)return {{n:1}};var v=o[{name}];" +
			"if(v!==null&&(typeof v==='object'||typeof v==='function'))return {o:1};" +
			"return {v:v===undefined?null:v};})()";
		result = Convert(_evaluate(script), $"{_expression}[{name}]", out _);
		return true;
	}

	public override bool TrySetMember(SetMemberBinder binder, object? value)
	{
		string name = Quote(Property(binder.Name));
		_evaluate($"(function(){{var o={_expression};if(o!=null)o[{name}]={WebBrowserScriptValues.Encode(value)};}})()");
		return true;
	}

	public override bool TryInvokeMember(InvokeMemberBinder binder, object?[]? args, out object? result)
	{
		string name = Quote(binder.Name);
		string arguments = string.Join(",", Array.ConvertAll(args ?? Array.Empty<object?>(), WebBrowserScriptValues.Encode));
		string call = $"{_expression}[{name}]({arguments})";
		string script = $"(function(){{var o={_expression};if(o==null)return {{n:1}};var f=o[{name}];" +
			"if(typeof f!=='function')return {x:1};" +
			$"var v=f.apply(o,[{arguments}]);" +
			"if(v!==null&&typeof v==='object')return {o:1};return {v:v===undefined?null:v};})()";
		result = Convert(_evaluate(script), call, out bool missing);
		return !missing;
	}

	public override IEnumerable<string> GetDynamicMemberNames() => Array.Empty<string>();

	// The lowercase spelling the managed mshtml wrapper exposes for the document URL.
	string Property(string name) =>
		_expression == "document" && string.Equals(name, "url", StringComparison.Ordinal) ? "URL" : name;

	object? Convert(string? json, string childExpression, out bool missing)
	{
		missing = false;
		if (json == null)
			return null;
		using var document = System.Text.Json.JsonDocument.Parse(json);
		var root = document.RootElement;
		if (root.ValueKind != System.Text.Json.JsonValueKind.Object)
			return WebBrowserScriptValues.FromElement(root);
		if (root.TryGetProperty("x", out _))
		{
			missing = true;
			return null;
		}
		if (root.TryGetProperty("n", out _))
			return null;
		if (root.TryGetProperty("o", out _))
			return new WebBrowserScriptObject(_evaluate, childExpression);
		return root.TryGetProperty("v", out var value) ? WebBrowserScriptValues.FromElement(value) : null;
	}

	static string Quote(string value) => Web.Engines.WebViewBridge.QuoteJs(value);
}
