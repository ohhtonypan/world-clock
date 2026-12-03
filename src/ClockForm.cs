using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class ClockForm : Form
{
    const int BaseW = 214;
    const int BaseH = 112;

    static readonly Color BgColor = Color.FromArgb(19, 21, 27);
    static readonly Color CityColor = Color.FromArgb(152, 162, 176);
    static readonly Color DateColor = Color.FromArgb(126, 136, 150);

    static readonly string AppDir = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string SettingsDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WorldClock");
    static readonly string SettingsFile = Path.Combine(SettingsDir, "settings.ini");
    static readonly string StartupLnk = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Startup), "WorldClock.lnk");

    static readonly CultureInfo Zh = new CultureInfo("zh-CN");

    float _scale = 1f;
    Font _cityFont, _dateFont, _timeFont, _suffixFont;
    System.Windows.Forms.Timer _timer;
    ContextMenuStrip _menu;
    ToolStripMenuItem _cityRoot, _itemH24, _itemSec, _itemAuto;
    List<City> _cities;
    TimeZoneInfo _tz;
    int _cityIndex = 0;
    bool _hour24 = true;
    bool _showSeconds = true;
    string _lastKey = "";
    bool _dragging;
    Point _dragOffset;
    int _posX = int.MinValue;
    int _posY = int.MinValue;

    public ClockForm()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = BgColor;
        Opacity = 0.95;
        Text = "世界时钟";

        try
        {
            using (Graphics g = CreateGraphics()) _scale = g.DpiX / 96f;
        }
        catch { _scale = 1f; }
        if (_scale < 0.5f || _scale > 4f) _scale = 1f;

        ClientSize = new Size((int)Math.Round(BaseW * _scale), (int)Math.Round(BaseH * _scale));

        // 城市列表：优先 exe 旁的 cities.txt，其次 src/Cities.cs 里的默认表
        _cities = CityStore.Load(Path.Combine(AppDir, "cities.txt"));

        LoadSettings();
        if (_cityIndex < 0 || _cityIndex >= _cities.Count) _cityIndex = 0;
        _tz = TimeZoneInfo.FindSystemTimeZoneById(_cities[_cityIndex].Id);

        BuildFonts();
        BuildMenu();
        PlaceWindow(false);
        UpdateRegion();

        _timer = new System.Windows.Forms.Timer();
        _timer.Interval = 300;
        _timer.Tick += OnTick;
        _timer.Start();

        MouseDown += OnMouseDownHandler;
        MouseMove += OnMouseMoveHandler;
        MouseUp += OnMouseUpHandler;
        FormClosing += OnClosing;
    }

    // ---------- 时间 ----------
    DateTime GetTargetTime()
    {
        return TimeZoneInfo.ConvertTime(DateTime.Now, TimeZoneInfo.Local, _tz);
    }

    string OffsetLabel(DateTime t)
    {
        TimeSpan off = _tz.GetUtcOffset(t);
        int hours = (int)off.TotalHours;
        int mins = Math.Abs(off.Minutes);
        string sign = hours < 0 ? "-" : "+";
        if (mins == 0) return string.Format("UTC{0}{1}", sign, Math.Abs(hours));
        return string.Format("UTC{0}{1}:{2:00}", sign, Math.Abs(hours), mins);
    }

    string DiffLabel(DateTime t)
    {
        TimeSpan diff = _tz.GetUtcOffset(t) - TimeZoneInfo.Local.GetUtcOffset(t);
        double h = diff.TotalHours;
        if (Math.Abs(h) < 0.01) return "与本地同一时刻";
        string span = Math.Abs(h).ToString("0.#");
        return h < 0 ? "比本地慢 " + span + " 小时" : "比本地快 " + span + " 小时";
    }

    void OnTick(object sender, EventArgs e)
    {
        DateTime t = GetTargetTime();
        string key = t.ToString("yyyyMMddHHmmss");
        if (!_showSeconds) key = key.Substring(0, 12);
        if (key != _lastKey) { _lastKey = key; Invalidate(); }
    }

    // ---------- 外观 ----------
    void BuildFonts()
    {
        float s = _scale;
        _cityFont = new Font("Microsoft YaHei UI", 12f * s, FontStyle.Regular, GraphicsUnit.Pixel);
        _dateFont = new Font("Microsoft YaHei UI", 11f * s, FontStyle.Regular, GraphicsUnit.Pixel);
        _suffixFont = new Font("Segoe UI", 13f * s, FontStyle.Regular, GraphicsUnit.Pixel);

        float maxW = (BaseW - 30) * s;
        float size = 38f * s;
        using (Bitmap bmp = new Bitmap(1, 1))
        using (Graphics g = Graphics.FromImage(bmp))
        {
            while (size > 16f * s)
            {
                Font f = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel);
                if (g.MeasureString("23:59:59", f).Width <= maxW) { _timeFont = f; break; }
                f.Dispose();
                size -= 1f * s;
            }
        }
        if (_timeFont == null) _timeFont = new Font("Segoe UI", 16f * s, FontStyle.Bold, GraphicsUnit.Pixel);
    }

    static GraphicsPath RoundedPath(Rectangle r, int radius)
    {
        GraphicsPath path = new GraphicsPath();
        int d = radius * 2;
        if (d <= 0) { path.AddRectangle(r); return path; }
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    void UpdateRegion()
    {
        Region old = Region;
        using (GraphicsPath p = RoundedPath(new Rectangle(0, 0, Width, Height), (int)(14 * _scale)))
        {
            Region = new Region(p);
        }
        if (old != null) old.Dispose();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateRegion();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.Clear(BackColor);

        float s = _scale;
        float barH = 3f * s;
        using (LinearGradientBrush lb = new LinearGradientBrush(
                   new Rectangle(0, 0, Math.Max(2, Width), 8),
                   Color.FromArgb(79, 125, 243),
                   Color.FromArgb(139, 92, 246),
                   LinearGradientMode.Horizontal))
        {
            g.FillRectangle(lb, 0, 0, Width, barH);
        }

        DateTime t = GetTargetTime();
        float padX = 14f * s;

        using (SolidBrush brCity = new SolidBrush(CityColor))
            g.DrawString(_cities[_cityIndex].Name + "  ·  " + OffsetLabel(t), _cityFont, brCity, padX, 9f * s);

        string main;
        if (_hour24)
            main = _showSeconds ? t.ToString("HH:mm:ss") : t.ToString("HH:mm");
        else
            main = _showSeconds ? t.ToString("h:mm:ss") : t.ToString("h:mm");

        float timeY = 27f * s;
        using (SolidBrush brTime = new SolidBrush(Color.White))
            g.DrawString(main, _timeFont, brTime, padX - 2f * s, timeY);

        if (!_hour24)
        {
            string ap = t.Hour < 12 ? "AM" : "PM";
            SizeF msz = g.MeasureString(main, _timeFont);
            SizeF asz = g.MeasureString(ap, _suffixFont);
            using (SolidBrush brAp = new SolidBrush(Color.FromArgb(200, 205, 215)))
                g.DrawString(ap, _suffixFont, brAp, padX - 2f * s + msz.Width + 4f * s,
                             timeY + msz.Height - asz.Height - 7f * s);
        }

        string dateText = t.ToString("M月d日 ddd", Zh) + "  ·  " + DiffLabel(t);
        using (SolidBrush brDate = new SolidBrush(DateColor))
            g.DrawString(dateText, _dateFont, brDate, padX, 81f * s);

        using (GraphicsPath p = RoundedPath(new Rectangle(0, 0, Width - 1, Height - 1), (int)(14 * s)))
        using (Pen pen = new Pen(Color.FromArgb(44, 49, 60), 1f))
            g.DrawPath(pen, p);
    }

    // ---------- 菜单 ----------
    void BuildMenu()
    {
        _menu = new ContextMenuStrip();
        _menu.ShowImageMargin = false;

        _cityRoot = new ToolStripMenuItem("城市 / 时区");
        for (int i = 0; i < _cities.Count; i++)
        {
            int idx = i;
            ToolStripMenuItem item = new ToolStripMenuItem(_cities[i].Name);
            item.Click += delegate { SetCity(idx); };
            _cityRoot.DropDownItems.Add(item);
        }
        _menu.Items.Add(_cityRoot);

        _itemH24 = new ToolStripMenuItem("24 小时制");
        _itemH24.Click += delegate { _hour24 = !_hour24; SaveSettings(); Invalidate(); };
        _menu.Items.Add(_itemH24);

        _itemSec = new ToolStripMenuItem("显示秒");
        _itemSec.Click += delegate { _showSeconds = !_showSeconds; SaveSettings(); Invalidate(); };
        _menu.Items.Add(_itemSec);

        _menu.Items.Add(new ToolStripSeparator());

        _itemAuto = new ToolStripMenuItem("开机自动启动");
        _itemAuto.Click += delegate { ToggleAutostart(); };
        _menu.Items.Add(_itemAuto);

        ToolStripMenuItem reset = new ToolStripMenuItem("重置位置");
        reset.Click += delegate { PlaceWindow(true); SaveSettings(); };
        _menu.Items.Add(reset);

        _menu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem exit = new ToolStripMenuItem("退出");
        exit.Click += delegate { Close(); };
        _menu.Items.Add(exit);

        _menu.Opening += delegate
        {
            for (int i = 0; i < _cityRoot.DropDownItems.Count; i++)
                ((ToolStripMenuItem)_cityRoot.DropDownItems[i]).Checked = (i == _cityIndex);
            _itemH24.Checked = _hour24;
            _itemSec.Checked = _showSeconds;
            _itemAuto.Checked = File.Exists(StartupLnk);
        };

        ContextMenuStrip = _menu;
    }

    void SetCity(int index)
    {
        if (index < 0 || index >= _cities.Count) return;
        _cityIndex = index;
        _tz = TimeZoneInfo.FindSystemTimeZoneById(_cities[index].Id);
        SaveSettings();
        Invalidate();
    }

    void ToggleAutostart()
    {
        try
        {
            if (File.Exists(StartupLnk)) { File.Delete(StartupLnk); return; }
            object shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            object sc = shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell,
                new object[] { StartupLnk });
            Type t = sc.GetType();
            t.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc,
                new object[] { Application.ExecutablePath });
            t.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc,
                new object[] { Path.GetDirectoryName(Application.ExecutablePath) });
            t.InvokeMember("Description", BindingFlags.SetProperty, null, sc,
                new object[] { "世界时钟桌面小组件" });
            t.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
            Marshal.ReleaseComObject(sc);
            Marshal.ReleaseComObject(shell);
        }
        catch (Exception ex)
        {
            MessageBox.Show("设置开机启动失败：" + ex.Message, "世界时钟");
        }
    }

    // ---------- 窗口行为 ----------
    void PlaceWindow(bool forceDefault)
    {
        if (!forceDefault && _posX != int.MinValue && _posY != int.MinValue)
        {
            Rectangle r = new Rectangle(_posX, _posY, Width, Height);
            foreach (Screen sc in Screen.AllScreens)
            {
                if (sc.WorkingArea.IntersectsWith(r))
                {
                    Location = new Point(_posX, _posY);
                    return;
                }
            }
        }
        Rectangle wa = GetUsableArea();
        Location = new Point(wa.Right - Width - (int)(20 * _scale),
                             wa.Bottom - Height - (int)(20 * _scale));
        _posX = Location.X;
        _posY = Location.Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    struct APPBARDATA
    {
        public int cbSize;
        public IntPtr hWnd;
        public int uCallbackMessage;
        public int uEdge;
        public RECT rc;
        public IntPtr lParam;
    }

    [DllImport("shell32.dll")]
    static extern IntPtr SHAppBarMessage(int dwMessage, ref APPBARDATA pData);

    const int ABM_GETTASKBARPOS = 5;

    /// <summary>取屏幕可用区域：部分机器 WorkingArea 会返回整屏，所以直接读任务栏位置。</summary>
    static Rectangle GetUsableArea()
    {
        Screen sc = Screen.PrimaryScreen;
        Rectangle wa = sc.WorkingArea;
        Rectangle sb = sc.Bounds;
        try
        {
            APPBARDATA abd = new APPBARDATA();
            abd.cbSize = Marshal.SizeOf(typeof(APPBARDATA));
            if (SHAppBarMessage(ABM_GETTASKBARPOS, ref abd) != IntPtr.Zero)
            {
                int th = abd.rc.Bottom - abd.rc.Top;
                int tw = abd.rc.Right - abd.rc.Left;
                if (abd.uEdge == 3 && th > 0 && th < 200)
                    wa.Height = Math.Max(0, abd.rc.Top - sb.Top);
                else if (abd.uEdge == 1 && th > 0 && th < 200)
                {
                    int d = Math.Max(0, abd.rc.Bottom - sb.Top);
                    wa.Y += d; wa.Height -= d;
                }
                else if (abd.uEdge == 2 && tw > 0 && tw < 400)
                    wa.Width = Math.Max(0, abd.rc.Left - sb.Left);
                else if (abd.uEdge == 0 && tw > 0 && tw < 400)
                {
                    int d = Math.Max(0, abd.rc.Right - sb.Left);
                    wa.X += d; wa.Width -= d;
                }
            }
        }
        catch { }
        if (wa.Width < 100 || wa.Height < 100) wa = sc.WorkingArea;
        return wa;
    }

    void OnMouseDownHandler(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _dragging = true;
            _dragOffset = e.Location;
        }
    }

    void OnMouseMoveHandler(object sender, MouseEventArgs e)
    {
        if (_dragging)
        {
            Point p = PointToScreen(e.Location);
            Location = new Point(p.X - _dragOffset.X, p.Y - _dragOffset.Y);
        }
    }

    void OnMouseUpHandler(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && _dragging)
        {
            _dragging = false;
            SaveSettings();
        }
    }

    void OnClosing(object sender, FormClosingEventArgs e)
    {
        SaveSettings();
    }

    // ---------- 配置 ----------
    void LoadSettings()
    {
        try
        {
            if (!File.Exists(SettingsFile)) return;
            foreach (string line in File.ReadAllLines(SettingsFile))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim();
                string v = line.Substring(eq + 1).Trim();
                int tmp;
                if (k == "city") { if (int.TryParse(v, out tmp)) _cityIndex = tmp; }
                else if (k == "hour24") _hour24 = (v != "0");
                else if (k == "seconds") _showSeconds = (v != "0");
                else if (k == "x") { if (int.TryParse(v, out tmp)) _posX = tmp; }
                else if (k == "y") { if (int.TryParse(v, out tmp)) _posY = tmp; }
            }
        }
        catch { }
    }

    void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(SettingsDir);
            string[] lines = new string[]
            {
                "city=" + _cityIndex,
                "hour24=" + (_hour24 ? "1" : "0"),
                "seconds=" + (_showSeconds ? "1" : "0"),
                "x=" + Location.X,
                "y=" + Location.Y
            };
            File.WriteAllLines(SettingsFile, lines);
            _posX = Location.X;
            _posY = Location.Y;
        }
        catch { }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        if (_timer != null) { _timer.Stop(); _timer.Dispose(); }
        if (_menu != null) _menu.Dispose();
        if (_cityFont != null) _cityFont.Dispose();
        if (_dateFont != null) _dateFont.Dispose();
        if (_timeFont != null) _timeFont.Dispose();
        if (_suffixFont != null) _suffixFont.Dispose();
    }
}
