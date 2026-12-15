using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using Microsoft.Web.WebView2.Wpf;

namespace MiniBrowser;

public abstract class Observable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

/// <summary>Một tab = một WebView2 + tiêu đề + favicon.</summary>
public sealed class BrowserTab : Observable
{
    string _title = "Tab mới";
    ImageSource? _favicon;

    public required WebView2 WebView { get; init; }

    public string Title { get => _title; set => Set(ref _title, value); }
    public ImageSource? Favicon { get => _favicon; set => Set(ref _favicon, value); }
}

/// <summary>Một mục trong thanh tải xuống.</summary>
public sealed class DownloadItem : Observable
{
    double _progress;
    string _status = "";
    bool _isDone;

    public string FileName { get; init; } = "";
    public string FilePath { get; init; } = "";

    public double Progress { get => _progress; set => Set(ref _progress, value); }
    public string Status { get => _status; set => Set(ref _status, value); }
    public bool IsDone { get => _isDone; set => Set(ref _isDone, value); }
}
