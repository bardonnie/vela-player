using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Vela.Core;
using Vela.Platform;

namespace Vela.Views;

/// <summary>播放列表 / 章节侧栏。列表支持拖动排序。</summary>
public sealed class PlaylistPanel : UserControl
{
    readonly PlayerCore _p; readonly Action<string> _action;
    readonly ListBox _list, _chapters;
    readonly RadioButton _tabList, _tabChap;
    readonly Control _listPage; readonly TextBlock _count = Ui.Dim(""), _noChapters = Ui.Dim(L.T("此文件没有章节", "This file has no chapters"));
    readonly Button _loop, _shuffle;
    int _dragFrom = -1;
    public bool ShowingChapters => _tabChap.IsChecked == true;

    public PlaylistPanel(PlayerCore p, Action<string> action)
    {
        _p = p; _action = action;
        _list = new ListBox { SelectionMode = SelectionMode.Multiple }; _list.Classes.Add("flat");
        _list.ItemTemplate = new FuncDataTemplate<PlaylistItem>((i, _) => i == null ? null : new TextBlock
        {
            Text = (i.Current ? "▶ " : "") + i.Display, TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = i.Current ? new SolidColorBrush(Color.Parse("#4FD1C2")) : null, FontWeight = i.Current ? FontWeight.SemiBold : FontWeight.Normal,
            [ToolTip.TipProperty] = i.Path,
        }.Fix());
        _list.DoubleTapped += (_, _) => PlaySelected();
        _list.AddHandler(PointerPressedEvent, (_, e) => _dragFrom = e.GetCurrentPoint(_list).Properties.IsLeftButtonPressed ? IndexAt(e) : -1, RoutingStrategies.Tunnel);
        _list.AddHandler(PointerReleasedEvent, (_, e) =>
        {
            int to = IndexAt(e), from = _dragFrom; _dragFrom = -1;
            // playlist-move 的目标是“插到该项之前”，向下拖时需要 +1
            if (from >= 0 && to >= 0 && from != to) _p.Mpv.Command("playlist-move", from.ToString(), (to > from ? to + 1 : to).ToString());
        }, RoutingStrategies.Tunnel);
        _list.ContextMenu = new ContextMenu
        {
            ItemsSource = new[]
            {
                Item(L.T("播放", "Play"), PlaySelected), Item(L.T("下一个播放", "Play next"), PlayNext),
                Item(L.T("从列表移除", "Remove from playlist"), RemoveSelected),
                Item(L.T("打开所在文件夹", "Show in folder"), () => { if (Selected().FirstOrDefault() is { } i) Shell.Reveal(i.Path); }),
            },
        };
        _list.KeyDown += (_, e) => { if (e.Key == Key.Delete) { RemoveSelected(); e.Handled = true; } };

        _loop = Ui.IconButton(Ui.Repeat, L.T("循环模式", "Loop mode"), p.CycleLoop);
        _shuffle = Ui.IconButton(Ui.Shuffle, L.T("随机播放", "Shuffle"), p.ToggleShuffle);
        var bar = new DockPanel { Margin = new Thickness(10, 4, 10, 8) };
        var right = Ui.H(_shuffle, _loop, Ui.IconButton(Ui.Add, L.T("添加文件", "Add files"), () => _action("@add-files")), Ui.IconButton(Ui.Trash, L.T("清空其他项", "Clear other items"), () => p.Mpv.Command("playlist-clear")));
        right.Spacing = 0; DockPanel.SetDock(right, Dock.Right); _count.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center; _count.Margin = new Thickness(6, 0);
        bar.Children.Add(right); bar.Children.Add(_count); DockPanel.SetDock(bar, Dock.Bottom);
        _list.Margin = new Thickness(8, 4);
        _listPage = new DockPanel { Children = { bar, _list } };

        _chapters = new ListBox { Margin = new Thickness(8, 4) }; _chapters.Classes.Add("flat");
        _chapters.ItemTemplate = new FuncDataTemplate<Chapter>((c, _) =>
        {
            if (c == null) return null;
            var t = new TextBlock { Text = Media.Time(c.Time), Opacity = 0.6, FontSize = 12, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            DockPanel.SetDock(t, Dock.Right);
            return new DockPanel { Children = { t, new TextBlock { Text = c.Display, TextTrimming = TextTrimming.CharacterEllipsis } } };
        });
        _chapters.Tapped += (_, _) => { if (_chapters.SelectedItem is Chapter c) p.Mpv.Set("chapter", c.Index); };
        _noChapters.Margin = new Thickness(20);

        var tabs = new UniformTabs();
        _tabList = tabs.Add(L.T("播放列表", "Playlist"), () => Show(false)); _tabChap = tabs.Add(L.T("章节", "Chapters"), () => Show(true));
        Content = new DockPanel { Children = { tabs.With(Dock.Top), new Panel { Children = { _listPage, _chapters, _noChapters } } } };
        p.Changed += n => { if (n is "playlist" or "chapters" or "chapter" or "loop") Refresh(n); };
        Show(false);
        foreach (var n in new[] { "playlist", "chapters", "loop" }) Refresh(n);
    }

    static MenuItem Item(string t, Action a) { var m = new MenuItem { Header = t }; m.Click += (_, _) => a(); return m; }
    int IndexAt(PointerEventArgs e) => (_list.InputHitTest(e.GetPosition(_list)) as Visual)?.FindAncestorOfType<ListBoxItem>(true) is { } i ? _list.IndexFromContainer(i) : -1;
    List<PlaylistItem> Selected() => _list.SelectedItems?.OfType<PlaylistItem>().OrderBy(i => i.Index).ToList() ?? [];
    void PlaySelected() { if (Selected().FirstOrDefault() is { } i) _p.PlayIndex(i.Index); }
    void RemoveSelected() { foreach (var i in Selected().AsEnumerable().Reverse()) _p.Mpv.Command("playlist-remove", i.Index.ToString()); }
    void PlayNext()
    {
        int cur = _p.Playlist.FindIndex(i => i.Current);
        if (Selected().FirstOrDefault() is { } i && i.Index != cur) _p.Mpv.Command("playlist-move", i.Index.ToString(), (cur + 1).ToString());
    }

    public void Show(bool chapters)
    {
        (chapters ? _tabChap : _tabList).IsChecked = true;
        _listPage.IsVisible = !chapters; _chapters.IsVisible = chapters && _p.Chapters.Count > 0; _noChapters.IsVisible = chapters && _p.Chapters.Count == 0;
        if (!chapters && _p.Playlist.FindIndex(i => i.Current) is >= 0 and var c) _list.ScrollIntoView(c);
    }

    void Refresh(string what)
    {
        switch (what)
        {
            case "playlist": _list.ItemsSource = _p.Playlist; _count.Text = L.T($"{_p.Playlist.Count} 项", $"{_p.Playlist.Count} items"); break;
            case "chapters": _chapters.ItemsSource = _p.Chapters; Show(ShowingChapters); break;
            case "chapter": _chapters.SelectedIndex = _p.CurrentChapter >= 0 && _p.CurrentChapter < _p.Chapters.Count ? (int)_p.CurrentChapter : -1; break;
            case "loop":
                Ui.SetIcon(_loop, _p.LoopFile != "no" ? Ui.RepeatOne : Ui.Repeat);
                _loop.Classes.Set("on", _p.LoopFile != "no" || _p.LoopPlaylist != "no"); _shuffle.Classes.Set("on", _p.Shuffled); break;
        }
    }
}

static class TextFix
{
    /// <summary>Foreground 为 null 时恢复继承色，而不是透明。</summary>
    public static TextBlock Fix(this TextBlock t) { if (t.Foreground == null) t.ClearValue(TextBlock.ForegroundProperty); return t; }
}
