using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Vela.Core;

namespace Vela.Views;

/// <summary>图标与常用控件的小工具。图标取自 Material Icons (Apache-2.0)。</summary>
public static class Ui
{
    public static readonly IBrush Accent = new SolidColorBrush(Color.Parse("#2F8CFF"));
    public static readonly IBrush Panel = new SolidColorBrush(Color.Parse("#F2141518")), Bar = new SolidColorBrush(Color.Parse("#111214"));

    public const string Play = "M8 5v14l11-7z", Pause = "M6 19h4V5H6v14zm8-14v14h4V5h-4z", Prev = "M6 6h2v12H6zm3.5 6l8.5 6V6z", Next = "M6 18l8.5-6L6 6v12zM16 6v12h2V6h-2z",
        Vol = "M3 9v6h4l5 5V4L7 9H3zm13.5 3c0-1.77-1.02-3.29-2.5-4.03v8.05c1.48-.73 2.5-2.25 2.5-4.02zM14 3.23v2.06c2.89.86 5 3.54 5 6.71s-2.11 5.85-5 6.71v2.06c4.01-.91 7-4.49 7-8.77s-2.99-7.86-7-8.77z",
        Mute = "M16.5 12c0-1.77-1.02-3.29-2.5-4.03v2.21l2.45 2.45c.03-.2.05-.41.05-.63zm2.5 0c0 .94-.2 1.82-.54 2.64l1.51 1.51C20.63 14.91 21 13.5 21 12c0-4.28-2.99-7.86-7-8.77v2.06c2.89.86 5 3.54 5 6.71zM4.27 3L3 4.27 7.73 9H3v6h4l5 5v-6.73l4.25 4.25c-.67.52-1.42.93-2.25 1.18v2.06c1.38-.31 2.63-.95 3.69-1.81L19.73 21 21 19.73l-9-9L4.27 3zM12 4L9.91 6.09 12 8.18V4z",
        Full = "M7 14H5v5h5v-2H7v-3zm-2-4h2V7h3V5H5v5zm12 7h-3v2h5v-5h-2v3zM14 5v2h3v3h2V5h-5z", UnFull = "M5 16h3v3h2v-5H5v2zm3-8H5v2h5V5H8v3zm6 11h2v-3h3v-2h-5v5zm2-11V5h-2v5h5V8h-3z",
        List = "M4 10h12v2H4zm0-4h12v2H4zm0 8h8v2H4zm10 0v6l5-3z", Tune = "M3 17v2h6v-2H3zM3 5v2h10V5H3zm10 16v-2h8v-2h-8v-2h-2v6h2zM7 9v2H3v2h4v2h2V9H7zm14 4v-2H11v2h10zm-6-4h2V7h4V5h-4V3h-2v6z",
        Pip = "M19 11h-8v6h8v-6zm4 8V4.98C23 3.88 22.1 3 21 3H3c-1.1 0-2 .88-2 1.98V19c0 1.1.9 2 2 2h18c1.1 0 2-.9 2-2zm-2 .02H3V4.97h18v14.05z", Music = "M12 3v10.55c-.59-.34-1.27-.55-2-.55-2.21 0-4 1.79-4 4s1.79 4 4 4 4-1.79 4-4V7h4V3h-6z",
        Menu = "M3 18h18v-2H3v2zm0-5h18v-2H3v2zm0-7v2h18V6H3z", Close = "M19 6.41L17.59 5 12 10.59 6.41 5 5 6.41 10.59 12 5 17.59 6.41 19 12 13.41 17.59 19 19 17.59 13.41 12z", Min = "M5 11h14v2H5z", Max = "M5 5h14v14H5V5zm2 2v10h10V7H7z",
        Add = "M19 13h-6v6h-2v-6H5v-2h6V5h2v6h6v2z", Trash = "M6 19c0 1.1.9 2 2 2h8c1.1 0 2-.9 2-2V7H6v12zM19 4h-3.5l-1-1h-5l-1 1H5v2h14V4z", Repeat = "M7 7h10v3l4-4-4-4v3H5v6h2V7zm10 10H7v-3l-4 4 4 4v-3h12v-6h-2v4z",
        RepeatOne = "M7 7h10v3l4-4-4-4v3H5v6h2V7zm10 10H7v-3l-4 4 4 4v-3h12v-6h-2v4zm-4-2V9h-1l-2 1v1h1.5v4H13z", Shuffle = "M10.59 9.17L5.41 4 4 5.41l5.17 5.17 1.42-1.41zM14.5 4l2.04 2.04L4 18.59 5.41 20 17.96 7.46 20 9.5V4h-5.5zm.33 9.41l-1.41 1.41 3.13 3.13L14.5 20H20v-5.5l-2.04 2.04-3.13-3.13z",
        Folder = "M10 4H4c-1.1 0-2 .9-2 2v12c0 1.1.9 2 2 2h16c1.1 0 2-.9 2-2V8c0-1.1-.9-2-2-2h-8l-2-2z", Pin = "M16 9V4h1V2H7v2h1v5c0 1.66-1.34 3-3 3v2h5.97v7l1 1 1-1v-7H19v-2c-1.66 0-3-1.34-3-3z";

    public const string Stop = "M6 6h12v12H6z", Down = "M7.41 8.59L12 13.17l4.59-4.58L18 10l-6 6-6-6z",
        Tools = "M20 6h-4V4c0-1.11-.89-2-2-2h-4c-1.11 0-2 .89-2 2v2H4c-1.11 0-2 .89-2 2v11c0 1.11.89 2 2 2h16c1.11 0 2-.89 2-2V8c0-1.11-.89-2-2-2zm-6 0h-4V4h4v2z";

    public static PathIcon Icon(string data) => new() { Data = Geometry.Parse(data) };

    public static Button IconButton(string icon, string tip, Action click, string? extraClass = null)
    {
        var b = new Button { Content = Icon(icon), VerticalAlignment = VerticalAlignment.Center };
        b.Classes.Add("icon"); if (extraClass != null) b.Classes.Add(extraClass);
        ToolTip.SetTip(b, tip);
        Avalonia.Automation.AutomationProperties.SetName(b, tip);
        b.Click += (_, _) => click();
        return b;
    }
    public static void SetIcon(Button b, string icon) => ((PathIcon)b.Content!).Data = Geometry.Parse(icon);

    public static Button Button(string text, Action click, bool accent = false)
    {
        var b = new Button { Content = text };
        if (accent) b.Classes.Add("accent");
        b.Click += (_, _) => click();
        return b;
    }

    public static TextBlock Header(string t) { var x = new TextBlock { Text = t }; x.Classes.Add("h"); return x; }
    public static TextBlock Dim(string t) { var x = new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap }; x.Classes.Add("dim"); return x; }

    public static StackPanel H(params Control[] c) { var p = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 }; p.Children.AddRange(c); return p; }
    /// <summary>横向排列，放不下时换行。</summary>
    public static WrapPanel Wrap(params Control[] c) { var p = new WrapPanel { ItemSpacing = 6, LineSpacing = 6 }; p.Children.AddRange(c); return p; }
    public static StackPanel V(params Control[] c) { var p = new StackPanel { Spacing = 6 }; p.Children.AddRange(c); return p; }

    /// <summary>左标签、右控件的一行。</summary>
    public static Control Row(string label, Control c, string? hint = null)
    {
        var g = new Grid { ColumnDefinitions = new("*,Auto"), MinHeight = 34 };
        Control l = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        if (hint != null) { l = V(l, Dim(hint)); ((StackPanel)l).Spacing = 1; l.VerticalAlignment = VerticalAlignment.Center; l.Margin = new Thickness(0, 4, 12, 4); }
        c.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(c, 1); g.Children.Add(l); g.Children.Add(c);
        return g;
    }

    public static ToggleSwitch Toggle(bool v, Action<bool> set)
    {
        var t = new ToggleSwitch { IsChecked = v, OnContent = "", OffContent = "", MinWidth = 0 };
        t.IsCheckedChanged += (_, _) => set(t.IsChecked == true);
        return t;
    }

    public static ComboBox Combo<T>(IEnumerable<(string Label, T Value)> items, T current, Action<T> set, double width = 200)
    {
        var list = items.ToList();
        var c = new ComboBox { ItemsSource = list.Select(i => i.Label).ToList(), SelectedIndex = list.FindIndex(i => Equals(i.Value, current)) };
        if (double.IsNaN(width)) c.HorizontalAlignment = HorizontalAlignment.Stretch; else c.MinWidth = width; // 各语言文字长短不一，允许撑宽
        c.SelectionChanged += (_, _) => { if (c.SelectedIndex >= 0) set(list[c.SelectedIndex].Value); };
        return c;
    }

    public static TextBox Text(string v, Action<string> set, string placeholder = "", double width = 240)
    {
        var t = new TextBox { Text = v, Width = width, PlaceholderText = placeholder };
        t.LostFocus += (_, _) => set(t.Text ?? "");
        return t;
    }

    /// <summary>带标题、数值和双击复位的滑块。</summary>
    public static Control SliderRow(string label, double min, double max, double value, double reset, double step, Func<double, string> fmt, Action<double> set)
    {
        var val = new TextBlock { Text = fmt(value), HorizontalAlignment = HorizontalAlignment.Right, FontSize = 12, Opacity = 0.75 };
        var s = new Slider { Minimum = min, Maximum = max, Value = value, SmallChange = step, LargeChange = step * 5, IsSnapToTickEnabled = true, TickFrequency = step, MinHeight = 0 };
        Avalonia.Automation.AutomationProperties.SetName(s, label);
        s.ValueChanged += (_, e) => { val.Text = fmt(e.NewValue); set(e.NewValue); };
        var head = new Grid { ColumnDefinitions = new("*,Auto,Auto") };
        var r = new Button { Content = "↺", Padding = new Thickness(6, 0), Background = Brushes.Transparent, FontSize = 12 };
        ToolTip.SetTip(r, L.T("复位", "Reset")); r.Click += (_, _) => s.Value = reset;
        Grid.SetColumn(val, 1); Grid.SetColumn(r, 2);
        head.Children.Add(new TextBlock { Text = label, FontSize = 12 }); head.Children.Add(val); head.Children.Add(r);
        return new StackPanel { Children = { head, s }, Margin = new Thickness(0, 2) };
    }

    public static async void Fire(Task t)
    {
        try { await t; } catch (Exception e) { Console.Error.WriteLine(e); }
    }
}
