using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace v2rayN.Views;

public partial class HomeLineView
{
    private static readonly Color DownloadColor = Color.FromRgb(0xFF, 0x43, 0x43);
    private static readonly Color UploadColor = Color.FromRgb(0xC0, 0xC0, 0xC8);

    public HomeLineView()
    {
        InitializeComponent();
        btnPower.Background = new SolidColorBrush(Color.FromRgb(0xC4, 0x38, 0x38));

        this.WhenActivated(disposables =>
        {
            this.OneWayBind(ViewModel, vm => vm.HomeLineLabel, v => v.txtLabel.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.HomeIpText, v => v.txtIp.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.HomeFlagText, v => v.txtFlag.FlagText).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.HomeHasFlag, v => v.txtFlag.Visibility, value => value ? Visibility.Visible : Visibility.Collapsed).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.HomeHasFlag, v => v.txtGlobe.Visibility, value => value ? Visibility.Collapsed : Visibility.Visible).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.HomeDownloadText, v => v.txtDownload.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.HomeUploadText, v => v.txtUpload.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.HomeTrafficText, v => v.txtTraffic.Text).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.HomeDownloadText, v => v.txtDownload.Foreground, _ => new SolidColorBrush(DownloadColor)).DisposeWith(disposables);
            this.OneWayBind(ViewModel, vm => vm.HomeUploadText, v => v.txtUpload.Foreground, _ => new SolidColorBrush(UploadColor)).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.ToggleHomeConnectionCmd, v => v.btnPower).DisposeWith(disposables);


            this.WhenAnyValue(v => v.ViewModel.HomeConnected)
                .Subscribe(on => btnPower.Background = new SolidColorBrush(on ? Color.FromRgb(0x35, 0xA8, 0x71) : Color.FromRgb(0xC4, 0x38, 0x38)))
                .DisposeWith(disposables);

            this.WhenAnyValue(v => v.ViewModel.HomeWaveVersion)
                .Subscribe(_ => DrawWave())
                .DisposeWith(disposables);
        });

        txtIp.MouseLeftButtonUp += OnIpClick;
        wave.SizeChanged += (_, _) => DrawWave();
    }

    private void SelectSlide_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button b || !int.TryParse(b.Tag?.ToString(), out var index)) return;
        FrameworkElement[] slides = [liveSlide, speedSlide, monitorSlide, trafficSlide];
        if (index < 0 || index >= slides.Length) return;
        System.Windows.Controls.Button[] indicators = [indicator0, indicator1, indicator2, indicator3];
        for (var i = 0; i < slides.Length; i++)
        {
            slides[i].Visibility = i == index ? Visibility.Visible : Visibility.Collapsed;
            indicators[i].ApplyTemplate();
            if (indicators[i].Template.FindName("line", indicators[i]) is System.Windows.Controls.Border line)
            {
                line.Width = i == index ? 30 : 10;
                line.Background = new SolidColorBrush(i == index ? DownloadColor : Color.FromRgb(85,85,91));
            }
        }
        slides[index].BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0.65, 1, TimeSpan.FromMilliseconds(140)));
        if (index == 0) DrawWave();
        if (index == 3) RefreshTraffic();
    }

    private async void Monitor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button button) return;
        button.IsEnabled = false;
        try { monitorResult.Text = await MeasureConnectionAsync(true); }
        catch { monitorResult.Text = "Check failed"; }
        finally { button.IsEnabled = true; }
    }

    private async Task<string> MeasureConnectionAsync(bool showBars = false)
    {
        var proxy = new System.Net.WebProxy($"socks5://{Global.Loopback}:{AppManager.Instance.GetLocalPort(EInboundProtocol.socks)}");
        var values = new List<int>();
        if (showBars) monitorBars.Children.Clear();
        for (int i = 0; i < 4; i++) { var ms = await ConnectionHandler.GetRealPingTime(proxy); if (ms > 0) values.Add(ms);
            if (showBars) monitorBars.Children.Add(new System.Windows.Controls.Border { Margin = new Thickness(2), CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(ms > 0 ? Color.FromRgb(53,168,113) : DownloadColor), Height = ms > 0 ? Math.Clamp(24-ms/40d,7,24) : 24, VerticalAlignment = VerticalAlignment.Bottom });
        }
        if (values.Count == 0) return "Proxy unreachable • 4/4 checks failed";
        var jitter = values.Count > 1 ? values.Zip(values.Skip(1), (a,b) => Math.Abs(a-b)).Average().ToString("F0") + " ms" : "—";
        return $"Latency {values.Average():F0} ms | Jitter {jitter} | Failed HTTP checks {4-values.Count}/4";
    }

    private async void Test_Click(object sender, RoutedEventArgs e)
    {
        testButton.IsEnabled = false;
        speedResult.Text = "Testing proxy…";
        speedValue.Text = "—";
        speedArc.Data = null;
        try
        {
            var ping = await MeasureConnectionAsync();
            using var client = new System.Net.Http.HttpClient(new System.Net.Http.SocketsHttpHandler { Proxy = new System.Net.WebProxy($"socks5://{Global.Loopback}:{AppManager.Instance.GetLocalPort(EInboundProtocol.socks)}") }) { Timeout = TimeSpan.FromSeconds(20) };
            var sw = Stopwatch.StartNew();
            var bytes = await client.GetByteArrayAsync("https://speed.cloudflare.com/__down?bytes=5000000");
            var down = bytes.Length * 8d / 1000000 / Math.Max(sw.Elapsed.TotalSeconds, .001);
            sw.Restart();
            using var body = new System.Net.Http.ByteArrayContent(new byte[1000000]);
            using var reply = await client.PostAsync("https://speed.cloudflare.com/__up", body);
            reply.EnsureSuccessStatusCode();
            var up = 8d / Math.Max(sw.Elapsed.TotalSeconds, .001);
            speedValue.Text = $"{down:F1}";
            speedArc.Data = Arc(52,61,43,145,Math.Clamp(down/100d,0,1)*250);
            speedResult.Text = $"{ping}\n↑ {up:F1} Mbps";
        }
        catch { speedResult.Text = "Test failed — check proxy connection"; }
        finally { testButton.IsEnabled = true; }
    }

    private static Geometry? Arc(double x, double y, double radius, double start, double sweep)
    {
        if (sweep <= 0) return null;
        sweep = Math.Min(359.9,sweep);
        Point At(double angle) => new(x + radius*Math.Cos(angle*Math.PI/180), y + radius*Math.Sin(angle*Math.PI/180));
        var figure = new PathFigure { StartPoint = At(start) };
        figure.Segments.Add(new ArcSegment(At(start+sweep),new Size(radius,radius),0,sweep>180,SweepDirection.Clockwise,true));
        return new PathGeometry(new[] { figure });
    }

    private void OnIpClick(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        ViewModel?.ToggleHomeIpCmd.Execute(RxVoid.Default).Subscribe();
    }

    private int _trafficPeriod;
    private DateTime _lastTrafficDraw;
    private void Period_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button b && int.TryParse(b.Tag?.ToString(), out int period))
        { _trafficPeriod = period; _lastTrafficDraw = DateTime.MinValue; RefreshTraffic(); }
    }
    private void RefreshTraffic()
    {
        if (DateTime.UtcNow - _lastTrafficDraw < TimeSpan.FromSeconds(1)) return;
        _lastTrafficDraw = DateTime.UtcNow;
        var stats = DailyTrafficManager.Instance.Snapshot(_trafficPeriod);
        long total = stats.Down + stats.Up;
        trafficTotal.Text = stats.Ready ? Utils.HumanFy(total) + " total" : "Statistics unavailable";
        trafficBreakdown.Text = $"↓ {Utils.HumanFy(stats.Down)}   ↑ {Utils.HumanFy(stats.Up)}";
        trafficArc.Data = Arc(40,40,33.5,-90,total>0 ? 360d*stats.Down/total : 0);
        System.Windows.Controls.Button[] buttons = [period0,period1,period2];
        for(int i=0;i<buttons.Length;i++) buttons[i].BorderBrush = i==_trafficPeriod ? new SolidColorBrush(DownloadColor) : (Brush)FindResource("BaraniBorder");
        trafficBars.Children.Clear();
        var max = Math.Max(1L,stats.Bars.Max());
        foreach(var value in stats.Bars)
            trafficBars.Children.Add(new System.Windows.Controls.Border { Height=Math.Max(2,22d*value/max), VerticalAlignment=VerticalAlignment.Bottom, Margin=new Thickness(1,0,1,0), CornerRadius=new CornerRadius(2), Background=new SolidColorBrush(value>0 ? DownloadColor : Color.FromRgb(80,80,85)) });
    }

    private void DrawWave()
    {
        if (!IsVisible || Window.GetWindow(this)?.WindowState == WindowState.Minimized) return;
        if (trafficSlide.IsVisible) RefreshTraffic();
        if (!wave.IsVisible) return;
        wave.Children.Clear();
        if (ViewModel == null || wave.ActualWidth < 2)
        {
            return;
        }

        var width = wave.ActualWidth;
        var height = wave.ActualHeight;
        wave.Children.Add(new Line
        {
            X1 = 0,
            X2 = width,
            Y1 = height - 1,
            Y2 = height - 1,
            Stroke = new SolidColorBrush(Color.FromArgb(0x40, 0x88, 0x88, 0x88)),
            StrokeThickness = 1
        });
        AddSeries(ViewModel.HomeDownloadWave, width, height, DownloadColor);
        AddSeries(ViewModel.HomeUploadWave, width, height, UploadColor);
    }

    private void AddSeries(double[] values, double width, double height, Color color)
    {
        if (values.Length < 2)
        {
            return;
        }

        var max = 1d;
        foreach (var value in values)
        {
            if (value > max)
            {
                max = value;
            }
        }

        var step = width / (values.Length - 1);
        var points = new Point[values.Length];
        for (var i = 0; i < values.Length; i++)
        {
            var y = height - 1 - (values[i] / max) * (height - 2);
            points[i] = new Point(i * step, y);
        }

        var line = new PathFigure { StartPoint = points[0] };
        var fill = new PathFigure { StartPoint = new Point(0, height - 1) };
        fill.Segments.Add(new LineSegment(points[0], true));
        for (var i = 0; i < points.Length - 1; i++)
        {
            var midX = (points[i].X + points[i + 1].X) / 2;
            var segment = new BezierSegment(new Point(midX, points[i].Y), new Point(midX, points[i + 1].Y), points[i + 1], true);
            line.Segments.Add(segment);
            fill.Segments.Add(segment);
        }

        fill.Segments.Add(new LineSegment(new Point(width, height - 1), true));
        fill.IsClosed = true;

        wave.Children.Add(new ShapePath
        {
            Fill = new LinearGradientBrush(Color.FromArgb(0x55, color.R, color.G, color.B), Color.FromArgb(0, color.R, color.G, color.B), 90),
            Data = new PathGeometry(new[] { fill })
        });
        wave.Children.Add(new ShapePath
        {
            Stroke = new SolidColorBrush(color),
            StrokeThickness = 1.6,
            Data = new PathGeometry(new[] { line })
        });
    }
}
