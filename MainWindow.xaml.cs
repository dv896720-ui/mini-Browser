using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Win32;

namespace MiniBrowser;

public partial class MainWindow : Window
{
    const string HomeUrl = "https://www.google.com";
    const string SearchUrl = "https://www.google.com/search?q=";

    readonly ObservableCollection<BrowserTab> _tabs = new();
    readonly ObservableCollection<DownloadItem> _downloads = new();
    CoreWebView2Environment? _env;
    BrowserTab? _current;
    bool _dark;

    CoreWebView2? Core => _current?.WebView.CoreWebView2;

    public MainWindow()
    {
        InitializeComponent();
        TabList.ItemsSource = _tabs;
        DownloadList.ItemsSource = _downloads;
    }

    // ───────────── Khởi động ─────────────

    async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        ApplyTheme(SystemUsesDarkTheme());
        try
        {
            var dataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MiniBrowser", "WebView2");
            _env = await CoreWebView2Environment.CreateAsync(null, dataDir);
            await AddTabAsync(HomeUrl);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Không khởi tạo được WebView2 Runtime.\nHãy cài đặt tại: https://developer.microsoft.com/microsoft-edge/webview2/\n\n" + ex.Message,
                "MiniBrowser", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
        }
    }

    // ───────────── Quản lý tab ─────────────

    async Task AddTabAsync(string url)
    {
        if (_env == null) return;

        var wv = new WebView2 { Visibility = Visibility.Collapsed };
        var tab = new BrowserTab { WebView = wv };
        ContentHost.Children.Add(wv);
        _tabs.Add(tab);
        TabList.SelectedItem = tab;

        await wv.EnsureCoreWebView2Async(_env);
        var core = wv.CoreWebView2;
        core.Profile.PreferredColorScheme = _dark
            ? CoreWebView2PreferredColorScheme.Dark
            : CoreWebView2PreferredColorScheme.Light;

        core.DocumentTitleChanged += (_, _) =>
        {
            tab.Title = string.IsNullOrWhiteSpace(core.DocumentTitle) ? core.Source : core.DocumentTitle;
            if (tab == _current) Title = tab.Title + " – MiniBrowser";
        };
        core.FaviconChanged += async (_, _) => await UpdateFaviconAsync(tab);
        core.SourceChanged += (_, _) =>
        {
            if (tab == _current && !AddressBox.IsKeyboardFocusWithin) AddressBox.Text = core.Source;
        };
        core.HistoryChanged += (_, _) => { if (tab == _current) UpdateNavButtons(); };
        core.NewWindowRequested += (_, args) => { args.Handled = true; _ = AddTabAsync(args.Uri); };
        core.DownloadStarting += OnDownloadStarting;

        core.Navigate(url);
    }

    static async Task UpdateFaviconAsync(BrowserTab tab)
    {
        try
        {
            using var stream = await tab.WebView.CoreWebView2.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.StreamSource = stream;
            bmp.EndInit();
            bmp.Freeze();
            tab.Favicon = bmp;
        }
        catch
        {
            tab.Favicon = null;
        }
    }

    void CloseTab(BrowserTab tab)
    {
        int index = _tabs.IndexOf(tab);
        bool wasCurrent = tab == _current;

        _tabs.Remove(tab);
        ContentHost.Children.Remove(tab.WebView);
        tab.WebView.Dispose();

        if (_tabs.Count == 0) { Close(); return; }
        if (wasCurrent) TabList.SelectedItem = _tabs[Math.Min(index, _tabs.Count - 1)];
    }

    void TabList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _current = TabList.SelectedItem as BrowserTab;
        foreach (var t in _tabs)
            t.WebView.Visibility = t == _current ? Visibility.Visible : Visibility.Collapsed;

        AddressBox.Text = Core?.Source ?? "";
        Title = _current != null ? _current.Title + " – MiniBrowser" : "MiniBrowser";
        UpdateNavButtons();
    }

    void NewTab_Click(object sender, RoutedEventArgs e) => _ = AddTabAsync(HomeUrl);

    void CloseTab_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is BrowserTab tab) CloseTab(tab);
    }

    // ───────────── Điều hướng ─────────────

    void UpdateNavButtons()
    {
        BackBtn.IsEnabled = Core?.CanGoBack ?? false;
        FwdBtn.IsEnabled = Core?.CanGoForward ?? false;
    }

    void Back_Click(object sender, RoutedEventArgs e) => Core?.GoBack();
    void Forward_Click(object sender, RoutedEventArgs e) => Core?.GoForward();
    void Reload_Click(object sender, RoutedEventArgs e) => Core?.Reload();
    void Home_Click(object sender, RoutedEventArgs e) => Core?.Navigate(HomeUrl);

    void AddressBox_GotFocus(object sender, KeyboardFocusChangedEventArgs e) => AddressBox.SelectAll();

    void AddressBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || _current == null) return;
        Core?.Navigate(ToUrl(AddressBox.Text));
        _current.WebView.Focus();
        e.Handled = true;
    }

    /// <summary>Nhận diện: URL đầy đủ, tên miền, localhost, hoặc từ khóa tìm kiếm Google.</summary>
    static string ToUrl(string input)
    {
        input = input.Trim();
        if (input.Length == 0) return HomeUrl;

        if (Uri.TryCreate(input, UriKind.Absolute, out var u) &&
            (u.Scheme is "http" or "https" or "file" or "edge" or "about"))
            return input;

        if (!input.Contains(' '))
        {
            if (input.StartsWith("localhost", StringComparison.OrdinalIgnoreCase))
                return "http://" + input;
            if (input.Contains('.'))
                return "https://" + input;
        }
        return SearchUrl + Uri.EscapeDataString(input);
    }

    // ───────────── Giao diện Sáng / Tối ─────────────

    static bool SystemUsesDarkTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { return false; }
    }

    void ApplyTheme(bool dark)
    {
        _dark = dark;
        Application.Current.Resources.MergedDictionaries[0] = new ResourceDictionary
        {
            Source = new Uri(dark ? "Themes/Dark.xaml" : "Themes/Light.xaml", UriKind.Relative)
        };
        ThemeBtn.FontFamily = (System.Windows.Media.FontFamily)FindResource("IconFont");
        ThemeBtn.Content = dark ? "\uE706" : "\uE708"; // mặt trời / mặt trăng

        // Profile dùng chung cho mọi tab nên chỉ cần đặt một lần
        var core = _tabs.Select(t => t.WebView.CoreWebView2).FirstOrDefault(c => c != null);
        if (core != null)
            core.Profile.PreferredColorScheme = dark
                ? CoreWebView2PreferredColorScheme.Dark
                : CoreWebView2PreferredColorScheme.Light;
    }

    void Theme_Click(object sender, RoutedEventArgs e) => ApplyTheme(!_dark);

    // ───────────── Quản lý tải xuống ─────────────

    void OnDownloadStarting(object? sender, CoreWebView2DownloadStartingEventArgs e)
    {
        e.Handled = true; // ẩn hộp thoại tải mặc định của WebView2, dùng thanh của mình
        var op = e.DownloadOperation;
        var item = new DownloadItem
        {
            FileName = Path.GetFileName(e.ResultFilePath),
            FilePath = e.ResultFilePath,
            Status = "Đang bắt đầu…"
        };
        _downloads.Insert(0, item);
        DownloadBar.Visibility = Visibility.Visible;

        op.BytesReceivedChanged += (_, _) =>
        {
            long got = op.BytesReceived;
            long total = op.TotalBytesToReceive;
            if (total > 0)
            {
                item.Progress = got * 100.0 / total;
                item.Status = $"{FormatSize(got)} / {FormatSize(total)}";
            }
            else item.Status = FormatSize(got);
        };

        op.StateChanged += (_, _) =>
        {
            switch (op.State)
            {
                case CoreWebView2DownloadState.Completed:
                    item.Progress = 100;
                    item.IsDone = true;
                    item.Status = "Hoàn tất – nhấp để mở";
                    break;
                case CoreWebView2DownloadState.Interrupted:
                    item.Status = "Tải xuống bị gián đoạn";
                    break;
            }
        };
    }

    static string FormatSize(long bytes) =>
        bytes >= 1L << 30 ? $"{bytes / (double)(1L << 30):0.0} GB" :
        bytes >= 1L << 20 ? $"{bytes / (double)(1L << 20):0.0} MB" :
        $"{Math.Max(1, bytes / 1024)} KB";

    void DownloadItem_Click(object sender, MouseButtonEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is DownloadItem { IsDone: true } item && File.Exists(item.FilePath))
            Process.Start(new ProcessStartInfo(item.FilePath) { UseShellExecute = true });
    }

    void CloseDownloads_Click(object sender, RoutedEventArgs e)
    {
        DownloadBar.Visibility = Visibility.Collapsed;
        _downloads.Clear();
    }

    // ───────────── Phím tắt ─────────────

    void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.T: _ = AddTabAsync(HomeUrl); e.Handled = true; break;
                case Key.W: if (_current != null) CloseTab(_current); e.Handled = true; break;
                case Key.L: AddressBox.Focus(); e.Handled = true; break;
            }
        }
        else if (e.Key == Key.F5) { Core?.Reload(); e.Handled = true; }
    }
}
