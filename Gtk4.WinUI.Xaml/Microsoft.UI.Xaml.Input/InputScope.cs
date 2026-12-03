using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Input;

/// <summary>The kinds of text an input method can be asked for (the values of the real enumeration).</summary>
public enum InputScopeNameValue
{
	Default = 0,
	Url = 1,
	EmailSmtpAddress = 5,
	PersonalFullName = 7,
	CurrencyAmountAndSymbol = 20,
	CurrencyAmount = 21,
	DateMonthNumber = 23,
	DateDayNumber = 24,
	DateYear = 25,
	Digits = 28,
	Number = 29,
	Password = 31,
	TelephoneNumber = 32,
	TelephoneCountryCode = 33,
	TelephoneAreaCode = 34,
	TelephoneLocalNumber = 35,
	TimeHour = 37,
	TimeMinutesOrSeconds = 38,
	NumberFullWidth = 39,
	AlphanumericHalfWidth = 40,
	AlphanumericFullWidth = 41,
	Hiragana = 44,
	KatakanaHalfWidth = 45,
	KatakanaFullWidth = 46,
	Hanja = 47,
	HangulHalfWidth = 48,
	HangulFullWidth = 49,
	Search = 50,
	Formula = 51,
	SearchIncremental = 52,
	ChineseHalfWidth = 53,
	ChineseFullWidth = 54,
	NativeScript = 55,
	Text = 57,
	Chat = 58,
	NameOrPhoneNumber = 59,
	EmailNameOrAddress = 60,
	Maps = 62,
	NumericPassword = 63,
	NumericPin = 64,
	AlphanumericPin = 65,
	FormulaNumber = 67,
	ChatWithoutEmoji = 68,
}

public sealed class InputScopeName : DependencyObject
{
	public InputScopeName()
	{
	}

	public InputScopeName(InputScopeNameValue nameValue)
	{
		NameValue = nameValue;
	}

	public InputScopeNameValue NameValue { get; set; }
}

/// <summary>
/// The text an input method is asked for. Stored and bindable: it only steers an on-screen keyboard, which a
/// desktop GTK window has no use for, so it changes no behaviour here (as on a WinUI desktop with a hardware keyboard).
/// </summary>
public sealed class InputScope : DependencyObject
{
	public IList<InputScopeName> Names { get; } = new List<InputScopeName>();
}
