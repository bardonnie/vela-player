using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Vela.Core;
using Vela.Platform;

namespace Vela.Views;

/// <summary>发现新版本时的提示；下载、校验后启动安装程序并退出。</summary>
public sealed class UpdateDialog : Dialog
{
    readonly CancellationTokenSource _cts = new();

    public UpdateDialog(UpdateInfo u, Settings s, Action quit) : base(L.T("发现新版本", "Update available"), 480, 380, false)
    {
        var auto = u.CanInstall && Shell.IsInstalled;
        var title = new TextBlock { Text = $"Vela {u.Version}", FontSize = 20, FontWeight = FontWeight.SemiBold };
        var info = Ui.Dim(L.T($"当前版本 {Updater.Current}", $"You have {Updater.Current}") + (u.Size > 0 ? L.T($"，下载大小 {u.Size / 1048576.0:0} MB", $", {u.Size / 1048576.0:0} MB download") : ""));
        var notes = new ScrollViewer { Content = new TextBlock { Text = u.Notes, TextWrapping = TextWrapping.Wrap }, Margin = new Thickness(0, 12) };
        var status = Ui.Dim(auto ? L.T("更新时 Vela 会关闭，装好后自动重新打开。设置和播放历史会保留。", "Vela closes to update, then reopens. Your settings and history are kept.") : L.T("将在浏览器中打开下载页面。", "Opens the download page in your browser."));
        var bar = new ProgressBar { Maximum = 1, Height = 4, IsVisible = false, Margin = new Thickness(0, 8, 0, 0) };
        Button skip = null!, later = null!, go = null!;
        skip = Ui.Button(L.T("跳过此版本", "Skip this version"), () => { s.SkippedVersion = u.Version.ToString(); s.Save(); Close(); });
        later = Ui.Button(L.T("稍后", "Later"), Close);
        go = Ui.Button(auto ? L.T("立即更新", "Update now") : L.T("打开下载页面", "Open download page"), async () =>
        {
            if (!auto) { Shell.OpenWeb(u.Page); Close(); return; }
            go.IsEnabled = skip.IsEnabled = false; bar.IsVisible = true; later.Content = L.T("取消", "Cancel");
            try
            {
                using var http = OnlineSubtitles.CreateClient(s);
                var file = await new Updater(http).Download(u, v => Dispatcher.UIThread.Post(() => { bar.Value = v; status.Text = L.T($"正在下载… {v:P0}", $"Downloading… {v:P0}"); }), _cts.Token);
                if (_cts.IsCancellationRequested) return;
                Process.Start(new ProcessStartInfo(file, "/UPDATE") { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(file)! })!.Dispose();
                Close(); quit();
            }
            catch (OperationCanceledException) when (_cts.IsCancellationRequested) { }
            catch (Exception e)
            {
                status.Text = e is InvalidDataException ? L.T("下载的文件校验不通过，已删除，没有安装。", "The download failed verification. It was deleted and not installed.") : L.T("更新失败：", "Update failed: ") + (e is OperationCanceledException ? L.T("连接超时", "timed out") : e.Message);
                bar.IsVisible = false; go.IsEnabled = skip.IsEnabled = true; go.Content = L.T("重试", "Retry"); later.Content = L.T("稍后", "Later");
            }
        }, true);
        Closed += (_, _) => _cts.Cancel();
        var right = Ui.H(later, go); right.HorizontalAlignment = HorizontalAlignment.Right;
        var buttons = new Grid { Children = { skip, right }, Margin = new Thickness(0, 14, 0, 0) };
        var top = Ui.V(title, info); var bottom = new StackPanel { Children = { status, bar, buttons } };
        DockPanel.SetDock(top, Dock.Top); DockPanel.SetDock(bottom, Dock.Bottom);
        Content = new DockPanel { Margin = new Thickness(24, 20), Children = { top, bottom, notes } };
    }
}
