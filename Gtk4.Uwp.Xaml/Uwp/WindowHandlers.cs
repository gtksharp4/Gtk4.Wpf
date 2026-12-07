using Windows.UI.Core;

namespace Windows.UI.Xaml;

public delegate void WindowActivatedEventHandler(object sender, WindowActivatedEventArgs e);

public delegate void WindowClosedEventHandler(object sender, CoreWindowEventArgs e);

public delegate void WindowSizeChangedEventHandler(object sender, WindowSizeChangedEventArgs e);

public delegate void WindowVisibilityChangedEventHandler(object sender, VisibilityChangedEventArgs e);
