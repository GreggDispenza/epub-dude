// EPUB Dude — Windows host. Shows the reader page (app\epub-reader.html) in a WebView2 window with a
// native menu bar, a single-window model (opening another book reuses the running window), a native
// Open dialog, recent files, and a library built from folders the user chooses.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly: System.Reflection.AssemblyTitle("EPUB Dude")]
[assembly: System.Reflection.AssemblyProduct("EPUB Dude")]
[assembly: System.Reflection.AssemblyCompany("Ambrose Tong")]
[assembly: System.Reflection.AssemblyCopyright("© 2026 Ambrose Tong")]
[assembly: System.Reflection.AssemblyDescription("EPUB Dude — developed by Ambrose Tong")]
[assembly: System.Reflection.AssemblyVersion("1.5.3.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.5.3.0")]

static class Program
{
    public const string Version = "1.5.3";
    // One window per data folder: a copy started with its own EPUBDUDE_DATA (testing, screenshots) runs on its
    // own and never hands its book to the user's open window.
    static string InstanceSuffix
    {
        get
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EPUBDUDE_DATA"))) return "";
            return "." + ((uint)MainForm.DataDir.ToLowerInvariant().GetHashCode()).ToString("x8");
        }
    }
    public static string PipeName { get { return "EpubDude.Pipe." + Environment.UserName + InstanceSuffix; } }

    [STAThread]
    static void Main(string[] args)
    {
        string file = null;
        foreach (string a in args)
            if (!a.StartsWith("--") && File.Exists(a)) { file = Path.GetFullPath(a); break; }

        bool created;
        using (Mutex mutex = new Mutex(true, "Local\\EpubDude.SingleInstance" + InstanceSuffix, out created))
        {
            if (!created && SendToRunningInstance(file)) return;
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => ReportCrash(e.Exception, false);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ReportCrash(e.ExceptionObject as Exception, true);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(file));
        }
    }

    // Writes unexpected errors to %LOCALAPPDATA%\EpubDude\crash.log (kept local; nothing is sent anywhere).
    static void ReportCrash(Exception ex, bool fatal)
    {
        string log = Path.Combine(MainForm.DataDir, "crash.log");
        try
        {
            Directory.CreateDirectory(MainForm.DataDir);
            File.AppendAllText(log, DateTime.Now.ToString("u") + "  v" + Version + (fatal ? "  FATAL" : "") + "\r\n" + ex + "\r\n\r\n");
        }
        catch { }
        if (!fatal)
            MessageBox.Show("Sorry — EPUB Dude hit an unexpected problem, but you can keep reading.\n\nDetails were saved to:\n" + log,
                "EPUB Dude", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    static bool SendToRunningInstance(string file)
    {
        try
        {
            using (NamedPipeClientStream c = new NamedPipeClientStream(".", PipeName, PipeDirection.Out))
            {
                c.Connect(3000);
                StreamWriter w = new StreamWriter(c, new UTF8Encoding(false));
                w.WriteLine(file ?? "");
                w.Flush();
            }
            return true;
        }
        catch { return false; }
    }
}

// ---------------------------------------------------------------------- appearance
// Colours of the window frame and menus. They match the reader page's own light/dark UI colours, so the
// title bar, menu bar and toolbar read as one surface (like the Windows 11 apps).
class Theme
{
    public bool Dark;
    public Color Bg, Fg, Muted, Pop, Hover, Border;
    public static readonly Theme Light = new Theme { Dark = false,
        Bg = Color.FromArgb(243, 243, 243), Fg = Color.FromArgb(29, 29, 29), Muted = Color.FromArgb(150, 150, 150),
        Pop = Color.FromArgb(249, 249, 249), Hover = Color.FromArgb(226, 226, 226), Border = Color.FromArgb(212, 212, 212) };
    public static readonly Theme DarkTheme = new Theme { Dark = true,
        Bg = Color.FromArgb(43, 43, 43), Fg = Color.FromArgb(230, 230, 230), Muted = Color.FromArgb(120, 120, 120),
        Pop = Color.FromArgb(44, 44, 44), Hover = Color.FromArgb(61, 61, 61), Border = Color.FromArgb(65, 65, 65) };

    // "system" follows Settings → Personalization → Colors → "Choose your app mode".
    public static bool SystemIsDark()
    {
        try
        {
            object v = Microsoft.Win32.Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
            return v is int && (int)v == 0;
        }
        catch { return false; }
    }
}

static class Dwm
{
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    public static readonly bool IsWin11 = Environment.OSVersion.Version.Build >= 22000;
    static int ColorRef(Color c) { return c.R | (c.G << 8) | (c.B << 16); }
    static void Set(IntPtr h, int attr, int value) { try { DwmSetWindowAttribute(h, attr, ref value, 4); } catch { } }

    // Dark/light title bar; on Windows 11 the caption is painted in exactly the menu bar's colour.
    public static void StyleWindow(IntPtr h, Theme t)
    {
        Set(h, 20, t.Dark ? 1 : 0);                 // DWMWA_USE_IMMERSIVE_DARK_MODE
        Set(h, 19, t.Dark ? 1 : 0);                 // same attribute on Windows 10 before 20H1
        if (IsWin11)
        {
            Set(h, 35, ColorRef(t.Bg));             // DWMWA_CAPTION_COLOR
            Set(h, 36, ColorRef(t.Fg));             // DWMWA_TEXT_COLOR
        }
    }
    // Windows 11 style menus: small rounded corners and a thin border.
    public static void StylePopup(IntPtr h, Theme t)
    {
        if (!IsWin11) return;
        Set(h, 33, 3);                              // DWMWA_WINDOW_CORNER_PREFERENCE = DWMWCP_ROUNDSMALL
        Set(h, 34, ColorRef(t.Border));             // DWMWA_BORDER_COLOR
    }
}

class ThemedColors : ProfessionalColorTable
{
    readonly Theme t;
    public ThemedColors(Theme t) { this.t = t; UseSystemColors = false; }
    public override Color MenuStripGradientBegin { get { return t.Bg; } }
    public override Color MenuStripGradientEnd { get { return t.Bg; } }
    public override Color ToolStripDropDownBackground { get { return t.Pop; } }
    public override Color ImageMarginGradientBegin { get { return t.Pop; } }
    public override Color ImageMarginGradientMiddle { get { return t.Pop; } }
    public override Color ImageMarginGradientEnd { get { return t.Pop; } }
    public override Color MenuBorder { get { return t.Border; } }
    public override Color MenuItemBorder { get { return Color.Transparent; } }
    public override Color MenuItemSelected { get { return t.Hover; } }
    public override Color SeparatorDark { get { return t.Border; } }
    public override Color SeparatorLight { get { return t.Border; } }
}

class ThemedRenderer : ToolStripProfessionalRenderer
{
    readonly Theme t;
    public ThemedRenderer(Theme t) : base(new ThemedColors(t)) { this.t = t; RoundedEdges = false; }

    static System.Drawing.Drawing2D.GraphicsPath Round(Rectangle r, int rad)
    {
        System.Drawing.Drawing2D.GraphicsPath p = new System.Drawing.Drawing2D.GraphicsPath();
        int d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using (SolidBrush b = new SolidBrush(e.ToolStrip is ToolStripDropDown ? t.Pop : t.Bg))
            e.Graphics.FillRectangle(b, e.AffectedBounds);
    }
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        // Windows 11 draws the (rounded) border itself; on Windows 10 draw a thin one.
        if (!(e.ToolStrip is ToolStripDropDown) || Dwm.IsWin11) return;
        using (Pen p = new Pen(t.Border)) e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
    }
    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        ToolStripMenuItem it = e.Item as ToolStripMenuItem;
        bool top = e.Item.Owner is MenuStrip;
        bool on = e.Item.Enabled && (e.Item.Selected || (it != null && it.DropDown.Visible && top));
        if (!on) return;
        Rectangle r = top ? new Rectangle(1, 2, e.Item.Width - 2, e.Item.Height - 4) : new Rectangle(4, 1, e.Item.Width - 7, e.Item.Height - 2);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (SolidBrush b = new SolidBrush(t.Hover))
        using (System.Drawing.Drawing2D.GraphicsPath p = Round(r, 4)) e.Graphics.FillPath(b, p);
    }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Enabled ? t.Fg : t.Muted;
        base.OnRenderItemText(e);
    }
    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = e.Item == null || e.Item.Enabled ? t.Fg : t.Muted;
        base.OnRenderArrow(e);
    }
    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        int y = e.Item.Height / 2;
        using (Pen p = new Pen(t.Border)) e.Graphics.DrawLine(p, 12, y, e.Item.Width - 10, y);
    }
    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        Rectangle r = e.ImageRectangle;
        int cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
        float s = r.Height / 16f;
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (Pen p = new Pen(e.Item.Enabled ? t.Fg : t.Muted, 1.6f * s))
            e.Graphics.DrawLines(p, new[] { new PointF(cx - 5 * s, cy), new PointF(cx - 1.5f * s, cy + 3.5f * s), new PointF(cx + 5 * s, cy - 4 * s) });
    }
}

class MainForm : Form
{
    // These host names are internal. They are kept from v1.0 because the saved reading data
    // (positions, bookmarks, highlights, library) is stored per host name inside WebView2.
    const string AppHost = "epubreader.app";
    const string FileHost = "files.epubreader.app";
    public static readonly string DataDir = ResolveDataDir();

    // %LOCALAPPDATA%\EpubDude (EPUBDUDE_DATA overrides it, e.g. for clean screenshots).
    // Data from the earlier "EPUB Reader" builds is moved over on first run.
    static string ResolveDataDir()
    {
        string custom = Environment.GetEnvironmentVariable("EPUBDUDE_DATA");
        if (!string.IsNullOrEmpty(custom)) return custom;
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string dir = Path.Combine(local, "EpubDude"), old = Path.Combine(local, "EpubReader");
        try { if (!Directory.Exists(dir) && Directory.Exists(old)) Directory.Move(old, dir); } catch { }
        return dir;
    }

    // Packaged (Microsoft Store / MSIX) or a normal install?
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern int GetCurrentPackageFamilyName(ref uint length, StringBuilder name);
    static string PackageFamilyName()
    {
        try
        {
            uint len = 0;
            if (GetCurrentPackageFamilyName(ref len, null) == 15700) return null; // APPMODEL_ERROR_NO_PACKAGE
            StringBuilder sb = new StringBuilder((int)len);
            return GetCurrentPackageFamilyName(ref len, sb) == 0 ? sb.ToString() : null;
        }
        catch { return null; }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern void SHAddToRecentDocs(uint flags, string path);

    WebView2 web = new WebView2();
    readonly MenuStrip menu = new MenuStrip();
    readonly Button keySink = new Button { Size = new Size(1, 1), Location = new Point(-50, -50), TabStop = false };
    readonly Label loading = new Label { Text = "Starting EPUB Dude…", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Visible = false };
    readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
    readonly Dictionary<string, string> tokenToPath = new Dictionary<string, string>();
    readonly Dictionary<string, string> pathToToken = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    readonly List<ToolStripMenuItem> bookItems = new List<ToolStripMenuItem>();
    readonly Dictionary<string, ToolStripMenuItem> viewItems = new Dictionary<string, ToolStripMenuItem>();
    ToolStripMenuItem fileMenu, recentMenu;
    string pendingFile;
    bool ready, isFull, fullByMenu, closing, hasBook;
    FormBorderStyle prevBorder;
    FormWindowState prevState;
    string appearance = "system";   // system | light | dark  (View → App Theme)
    Theme theme = Theme.Light;
    readonly Dictionary<string, ToolStripMenuItem> themeItems = new Dictionary<string, ToolStripMenuItem>();

    public MainForm(string file)
    {
        pendingFile = file;
        Text = "EPUB Dude";
        // All sizes from the .ico next to the program (sharp title bar and taskbar at any DPI); the icon
        // built into the .exe is the fallback.
        try
        {
            string ico = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "app.ico");
            Icon = File.Exists(ico) ? new Icon(ico) : Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch { }
        MinimumSize = new Size(700, 460);
        KeyPreview = true;
        List<string> ap = LoadList("appearance.txt");
        if (ap.Count > 0 && (ap[0] == "light" || ap[0] == "dark")) appearance = ap[0];
        RestoreWindow();
        BuildMenu();
        web.Dock = DockStyle.Fill;
        Controls.Add(keySink);
        Controls.Add(loading);
        Controls.Add(web);
        Controls.Add(menu);
        MainMenuStrip = menu;
        // A slow start (e.g. right after closing) shows a message instead of an empty window.
        System.Windows.Forms.Timer slow = new System.Windows.Forms.Timer { Interval = 700 };
        slow.Tick += (s, e) => { slow.Stop(); if (!ready) { loading.Visible = true; loading.BringToFront(); } };
        slow.Start();
        ApplyTheme();
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnSystemPreferenceChanged;
        Load += async (s, e) => { StartPipeServer(); await InitAsync(); };
        FormClosing += (s, e) => { closing = true; SaveWindow(); };
        FormClosed += (s, e) => Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnSystemPreferenceChanged;
    }

    // ------------------------------------------------------------------ appearance
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Dwm.StyleWindow(Handle, theme);
    }

    void OnSystemPreferenceChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        if (appearance == "system" && !closing && IsHandleCreated) BeginInvoke(new Action(ApplyTheme));
    }

    void SetAppearance(string a)
    {
        appearance = a;
        SaveList("appearance.txt", new List<string> { a });
        ApplyTheme();
    }

    void ApplyTheme()
    {
        bool dark = appearance == "dark" || (appearance == "system" && Theme.SystemIsDark());
        theme = dark ? Theme.DarkTheme : Theme.Light;
        BackColor = theme.Bg;
        loading.BackColor = theme.Bg; loading.ForeColor = theme.Muted; loading.Font = new Font("Segoe UI", 11f);
        ToolStripManager.Renderer = new ThemedRenderer(theme);
        menu.Invalidate();
        if (web != null) web.DefaultBackgroundColor = theme.Bg;
        if (IsHandleCreated) Dwm.StyleWindow(Handle, theme);
        StyleItems(menu.Items);
        foreach (KeyValuePair<string, ToolStripMenuItem> kv in themeItems) kv.Value.Checked = kv.Key == appearance;
        if (web != null && web.CoreWebView2 != null)
        {
            try
            {
                web.CoreWebView2.Profile.PreferredColorScheme = appearance == "dark" ? CoreWebView2PreferredColorScheme.Dark
                    : appearance == "light" ? CoreWebView2PreferredColorScheme.Light : CoreWebView2PreferredColorScheme.Auto;
            }
            catch { }   // older WebView2 runtimes: the page follows Windows' own setting
        }
    }

    // Roomier, Windows 11-style menus with rounded drop-downs (applied to every sub-menu, recursively).
    void StyleItems(ToolStripItemCollection items)
    {
        foreach (ToolStripItem i in items)
        {
            ToolStripMenuItem it = i as ToolStripMenuItem;
            if (it == null) continue;
            it.Padding = it.Owner is MenuStrip ? new Padding(6, 2, 6, 2) : new Padding(0, 3, 0, 3);
            if (!it.HasDropDownItems && it != recentMenu) continue;
            ToolStripDropDown dd = it.DropDown;
            dd.Padding = new Padding(0, 4, 0, 4);
            if (dd.Tag == null)
            {
                dd.Tag = "styled";
                dd.HandleCreated += (s, e) => Dwm.StylePopup(dd.Handle, theme);
            }
            if (dd.IsHandleCreated) Dwm.StylePopup(dd.Handle, theme);
            StyleItems(it.DropDownItems);
        }
    }

    // ------------------------------------------------------------------ menu
    ToolStripMenuItem Item(ToolStripMenuItem parent, string text, string keys, Action act, bool needsBook)
    {
        ToolStripMenuItem it = new ToolStripMenuItem(text);
        if (keys != null) it.ShortcutKeyDisplayString = keys;
        it.Click += (s, e) => act();
        if (needsBook) { it.Enabled = false; bookItems.Add(it); }
        parent.DropDownItems.Add(it);
        return it;
    }
    ToolStripMenuItem Cmd(ToolStripMenuItem parent, string text, string keys, string cmd)
    {
        return Item(parent, text, keys, () => RunCommand(cmd), true);
    }
    static void Sep(ToolStripMenuItem m) { m.DropDownItems.Add(new ToolStripSeparator()); }

    void BuildMenu()
    {
        menu.Padding = new Padding(4, 2, 0, 2);
        menu.Font = new Font("Segoe UI", 9f);

        fileMenu = new ToolStripMenuItem("&File");
        Item(fileMenu, "&Open…", "Ctrl+O", ShowOpenDialog, false);
        recentMenu = new ToolStripMenuItem("Open &Recent");
        fileMenu.DropDownItems.Add(recentMenu);
        fileMenu.DropDownOpening += (s, e) => BuildRecentMenu();
        Sep(fileMenu);
        Item(fileMenu, "&Library && Home", null, () => RunCommand("home"), false);
        Item(fileMenu, "Add &Folder to Library…", null, AddLibraryFolder, false);
        Sep(fileMenu);
        Cmd(fileMenu, "&Close Book", "Ctrl+W", "close");
        Cmd(fileMenu, "&Print…", "Ctrl+P", "print");
        Cmd(fileMenu, "Expor&t Highlights && Notes…", null, "exportNotes");
        Sep(fileMenu);
        Cmd(fileMenu, "Book Propert&ies", "Ctrl+D", "info");
        Item(fileMenu, "Show in File &Explorer", null, ShowInExplorer, true);
        Sep(fileMenu);
        Item(fileMenu, "E&xit", "Alt+F4", Close, false);

        ToolStripMenuItem view = new ToolStripMenuItem("&View");
        Cmd(view, "Side &Panel", "F4", "sidebar");
        Cmd(view, "&Contents", null, "toc");
        Cmd(view, "Page &Thumbnails", null, "thumbs");
        Sep(view);
        viewItems["single"] = Cmd(view, "&Single Page", null, "view-single");
        viewItems["scroll"] = Cmd(view, "&Enable Scrolling", null, "view-scroll");
        viewItems["two"] = Cmd(view, "T&wo Page View", null, "view-two");
        viewItems["twoscroll"] = Cmd(view, "Two Page Scrolli&ng", null, "view-twoscroll");
        Sep(view);
        Cmd(view, "Zoom &In", "Ctrl++", "zoomIn");
        Cmd(view, "Zoom &Out", "Ctrl+-", "zoomOut");
        Cmd(view, "&Fit Page", "Ctrl+0", "fitPage");
        Cmd(view, "&Actual Size", "Ctrl+1", "actual");
        Cmd(view, "Fit Wi&dth", "Ctrl+2", "fitWidth");
        Sep(view);
        Cmd(view, "Te&xt && Page Settings…", null, "text");
        ToolStripMenuItem themeMenu = new ToolStripMenuItem("App T&heme");
        themeItems["system"] = Item(themeMenu, "Use &Windows Setting", null, () => SetAppearance("system"), false);
        themeItems["light"] = Item(themeMenu, "&Light", null, () => SetAppearance("light"), false);
        themeItems["dark"] = Item(themeMenu, "&Dark", null, () => SetAppearance("dark"), false);
        view.DropDownItems.Add(themeMenu);
        Sep(view);
        Cmd(view, "&Read Mode", "Ctrl+H", "readMode");
        Item(view, "F&ull Screen", "F11", ToggleMenuFullScreen, true);

        ToolStripMenuItem go = new ToolStripMenuItem("&Go");
        Cmd(go, "&Next Page", "Right", "next");
        Cmd(go, "&Previous Page", "Left", "prev");
        Cmd(go, "&First Page", "Home", "first");
        Cmd(go, "&Last Page", "End", "last");
        Cmd(go, "&Go to Page…", "Ctrl+Shift+N", "goto");
        Sep(go);
        Cmd(go, "&Back", "Alt+Left", "back");

        ToolStripMenuItem tools = new ToolStripMenuItem("&Tools");
        Cmd(tools, "&Find…", "Ctrl+F", "find");
        Cmd(tools, "Find &Next", "F3", "findNext");
        Sep(tools);
        Cmd(tools, "&Bookmark This Page", "Ctrl+B", "bookmark");
        Cmd(tools, "Show B&ookmarks", null, "bookmarks");
        Cmd(tools, "Show &Highlights", null, "highlights");

        ToolStripMenuItem help = new ToolStripMenuItem("&Help");
        Item(help, "&Keyboard Shortcuts", null, () => RunCommand("shortcuts"), false);
        Item(help, "Make EPUB Dude the &Default for .epub Files…", null, MakeDefault, false);
        Sep(help);
        Item(help, "&About EPUB Dude", null, ShowAbout, false);

        menu.Items.AddRange(new ToolStripItem[] { fileMenu, view, go, tools, help });
        menu.MenuDeactivate += (s, e) => { if (web.CoreWebView2 != null) web.Focus(); };   // back to the book
    }

    void BuildRecentMenu()
    {
        recentMenu.DropDownItems.Clear();
        List<string> recent = LoadList("recent.txt");
        int n = 0;
        foreach (string p in recent)
        {
            if (!File.Exists(p)) continue;
            string path = p;
            n++;
            ToolStripMenuItem it = new ToolStripMenuItem((n < 10 ? "&" + n + "  " : "    ") + Path.GetFileNameWithoutExtension(p));
            it.ToolTipText = p;
            it.Click += (s, e) => OpenFile(path);
            recentMenu.DropDownItems.Add(it);
        }
        if (n == 0) recentMenu.DropDownItems.Add(new ToolStripMenuItem("(No recent books)") { Enabled = false });
        else
        {
            recentMenu.DropDownItems.Add(new ToolStripSeparator());
            ToolStripMenuItem clear = new ToolStripMenuItem("Clear Recent List");
            clear.Click += (s, e) => SaveList("recent.txt", new List<string>());
            recentMenu.DropDownItems.Add(clear);
        }
        StyleItems(recentMenu.DropDownItems);
    }

    void ShowAbout()
    {
        Dictionary<string, object> info = new Dictionary<string, object>();
        info["version"] = Program.Version; info["dataDir"] = DataDir; info["store"] = PackageFamilyName() != null;
        if (web.CoreWebView2 != null && ready)
        {
            web.CoreWebView2.ExecuteScriptAsync("window.epubReader && epubReader.showAbout(" + json.Serialize(info) + ")");
            web.Focus();
        }
        else MessageBox.Show(this, "EPUB Dude " + Program.Version + "\nDeveloped by Ambrose Tong\n© 2026 Ambrose Tong",
            "About EPUB Dude", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    void RunCommand(string cmd)
    {
        if (web.CoreWebView2 == null) return;
        web.CoreWebView2.ExecuteScriptAsync("window.epubReader && epubReader.command(" + json.Serialize(cmd) + ")");
        web.Focus();
    }

    // ------------------------------------------------------------------ WebView2
    void RecreateWebView()
    {
        Controls.Remove(web);
        try { web.Dispose(); } catch { }
        web = new WebView2();
        web.Dock = DockStyle.Fill;
        web.DefaultBackgroundColor = BackColor;
        Controls.Add(web);
        web.BringToFront();   // fill the space left under the menu bar
        if (loading.Visible) loading.BringToFront();
    }

    async Task InitAsync()
    {
        // If the app was just closed, its WebView2 processes can still be shutting down and hold the
        // profile folder ("resource is in use", 0x800700AA). Wait and retry instead of failing.
        const int ResourceInUse = unchecked((int)0x800700AA);
        Exception last = null;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            bool ok = false;
            try
            {
                Directory.CreateDirectory(DataDir);
                CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(DataDir, "WebView2"), null);
                await web.EnsureCoreWebView2Async(env);
                ok = true;
            }
            catch (Exception ex) { last = ex; }
            if (ok) { last = null; break; }
            if (Marshal.GetHRForException(last) != ResourceInUse) break;
            await Task.Delay(750);
            RecreateWebView();   // a WebView2 control that failed to initialise cannot be reused
        }
        if (last != null)
        {
            bool busy = Marshal.GetHRForException(last) == ResourceInUse;
            MessageBox.Show(this, busy
                ? "EPUB Dude is still closing from last time. Please wait a few seconds and open it again."
                : "EPUB Dude needs the Microsoft Edge WebView2 Runtime, which could not be started.\n\n" +
                  "You can install it from https://go.microsoft.com/fwlink/p/?LinkId=2124703\n\nDetails: " + last.Message,
                "EPUB Dude", MessageBoxButtons.OK, busy ? MessageBoxIcon.Information : MessageBoxIcon.Error);
            Close();
            return;
        }

        CoreWebView2 core = web.CoreWebView2;
        ApplyTheme();   // tells the page which colour scheme to use
        CoreWebView2Settings st = core.Settings;
        st.AreBrowserAcceleratorKeysEnabled = false;
        st.IsZoomControlEnabled = false;
        st.IsStatusBarEnabled = false;
        st.IsPasswordAutosaveEnabled = false;
        st.IsGeneralAutofillEnabled = false;
        st.AreDevToolsEnabled = Environment.GetEnvironmentVariable("EPUBREADER_DEVTOOLS") == "1";

        string appDir = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "app");
        core.SetVirtualHostNameToFolderMapping(AppHost, appDir, CoreWebView2HostResourceAccessKind.Deny);
        core.AddWebResourceRequestedFilter("https://" + FileHost + "/*", CoreWebView2WebResourceContext.All);
        core.WebResourceRequested += OnResourceRequested;
        core.WebMessageReceived += OnWebMessage;
        core.DocumentTitleChanged += (s, e) => { Text = core.DocumentTitle; };
        core.NewWindowRequested += (s, e) => { e.Handled = true; OpenExternal(e.Uri); };
        core.NavigationStarting += (s, e) =>
        {
            if (!e.Uri.StartsWith("https://" + AppHost + "/")) { e.Cancel = true; OpenExternal(e.Uri); }
        };
        core.ContainsFullScreenElementChanged += (s, e) => SetFullScreen(core.ContainsFullScreenElement);
        core.NavigationCompleted += (s, e) => { ready = true; loading.Visible = false; SendPendingFile(); };
        core.Navigate("https://" + AppHost + "/epub-reader.html");
    }

    string TokenFor(string path)
    {
        string t;
        if (!pathToToken.TryGetValue(path, out t))
        {
            t = Guid.NewGuid().ToString("N");
            pathToToken[path] = t;
            tokenToPath[t] = path;
        }
        return t;
    }
    string UrlFor(string path) { return "https://" + FileHost + "/" + TokenFor(path); }

    void OnResourceRequested(object sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        CoreWebView2Environment env = web.CoreWebView2.Environment;
        string token = new Uri(e.Request.Uri).AbsolutePath.Trim('/');
        string path;
        const string cors = "Access-Control-Allow-Origin: https://" + AppHost;
        if (tokenToPath.TryGetValue(token, out path) && File.Exists(path))
        {
            try
            {
                // streamed from disk (no full copy in memory); sharing flags let the user move or delete the file meanwhile
                FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16);
                e.Response = env.CreateWebResourceResponse(fs, 200, "OK",
                    "Content-Type: application/epub+zip\r\nContent-Length: " + fs.Length + "\r\n" + cors);
                return;
            }
            catch { }
        }
        e.Response = env.CreateWebResourceResponse(null, 404, "Not Found", cors);
    }

    void Post(object msg)
    {
        if (web.CoreWebView2 != null) web.CoreWebView2.PostWebMessageAsJson(json.Serialize(msg));
    }

    void OnWebMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        Dictionary<string, object> m;
        try { m = json.Deserialize<Dictionary<string, object>>(e.WebMessageAsJson); } catch { return; }
        object o;
        string type = m.TryGetValue("type", out o) ? o as string : null;
        string path = m.TryGetValue("path", out o) ? o as string : null;
        switch (type)
        {
            case "openDialog": ShowOpenDialog(); break;
            case "openPath":
                if (path != null && path.EndsWith(".epub", StringComparison.OrdinalIgnoreCase) && File.Exists(path)) OpenFile(path);
                break;
            case "addFolder": AddLibraryFolder(); break;
            case "reveal":
                if (path != null && File.Exists(path)) Process.Start("explorer.exe", "/select,\"" + path + "\"");
                break;
            case "removeFolder":
                if (path != null)
                {
                    List<string> f = LoadLibraryFolders();
                    f.RemoveAll(x => string.Equals(x, path, StringComparison.OrdinalIgnoreCase));
                    SaveList("library.txt", f);
                    ScanLibrary();
                }
                break;
            case "rescan": ScanLibrary(); break;
            case "makeDefault": MakeDefault(); break;
            case "menu":
                if (isFull) break;
                // Move keyboard focus out of the page into the window, then let Windows Forms handle the
                // key exactly as if it had been pressed there (Alt/F10 = menu bar, Alt+letter = that menu).
                string key = m.TryGetValue("key", out o) ? o as string : null;
                if (key != null && !"fvgth".Contains(key)) break;
                keySink.Focus();
                SendKeys.Send(key == null ? "{F10}" : "%" + key);
                break;
            case "openDataDir":
                try { Directory.CreateDirectory(DataDir); Process.Start("explorer.exe", "\"" + DataDir + "\""); } catch { }
                break;
            case "fullscreen": ToggleMenuFullScreen(); break;
            case "saveNotes": SaveNotes(m); break;
            case "state":
                hasBook = m.TryGetValue("hasBook", out o) && o is bool && (bool)o;
                foreach (ToolStripMenuItem it in bookItems) it.Enabled = hasBook;
                string v = m.TryGetValue("view", out o) ? o as string : null;
                foreach (KeyValuePair<string, ToolStripMenuItem> kv in viewItems) kv.Value.Checked = kv.Key == v;
                bool readMode = m.TryGetValue("readMode", out o) && o is bool && (bool)o;
                if (fullByMenu && !readMode) { fullByMenu = false; SetFullScreen(false); }
                break;
        }
    }

    // Saves the highlights and notes the page exported, in the format the user picks.
    void SaveNotes(Dictionary<string, object> m)
    {
        object o;
        string name = m.TryGetValue("name", out o) ? o as string : null;
        if (string.IsNullOrEmpty(name)) name = "Highlights and notes";
        foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, ' ');
        using (SaveFileDialog dlg = new SaveFileDialog())
        {
            dlg.Title = "Export Highlights and Notes";
            dlg.Filter = "Markdown (*.md)|*.md|Web page (*.html)|*.html|Plain text (*.txt)|*.txt";
            dlg.FileName = name;
            dlg.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            dlg.OverwritePrompt = true;
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            string ext = Path.GetExtension(dlg.FileName).ToLowerInvariant();
            string key = ext == ".html" || ext == ".htm" ? "html" : ext == ".txt" ? "txt" : ext == ".md" ? "md"
                : dlg.FilterIndex == 2 ? "html" : dlg.FilterIndex == 3 ? "txt" : "md";
            string text = m.TryGetValue(key, out o) ? o as string : null;
            try
            {
                File.WriteAllText(dlg.FileName, (text ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n"), new UTF8Encoding(key == "txt"));
                Post(new Dictionary<string, object> { { "type", "toast" }, { "text", "Saved " + Path.GetFileName(dlg.FileName) } });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "The file could not be saved:\n" + ex.Message, "EPUB Dude", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    // ------------------------------------------------------------------ opening files
    public void OpenFile(string path)
    {
        try { path = Path.GetFullPath(path); } catch { return; }
        if (!File.Exists(path)) { MessageBox.Show(this, "The file could not be found:\n" + path, "EPUB Dude", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        List<string> recent = LoadList("recent.txt");
        recent.RemoveAll(x => string.Equals(x, path, StringComparison.OrdinalIgnoreCase));
        recent.Insert(0, path);
        if (recent.Count > 15) recent.RemoveRange(15, recent.Count - 15);
        SaveList("recent.txt", recent);
        try { SHAddToRecentDocs(3, path); } catch { }
        currentPath = path;
        pendingFile = path;
        SendPendingFile();
    }
    string currentPath;

    void SendPendingFile()
    {
        if (pendingFile == null || !ready) return;
        string p = pendingFile;
        pendingFile = null;
        Dictionary<string, object> msg = new Dictionary<string, object>();
        msg["type"] = "open"; msg["url"] = UrlFor(p); msg["name"] = Path.GetFileName(p); msg["path"] = p;
        Post(msg);
        if (currentPath == null) currentPath = p;
    }

    void ShowOpenDialog()
    {
        using (OpenFileDialog dlg = new OpenFileDialog())
        {
            dlg.Title = "Open Book";
            dlg.Filter = "EPUB books (*.epub)|*.epub|All files (*.*)|*.*";
            List<string> last = LoadList("lastdir.txt");
            if (last.Count > 0 && Directory.Exists(last[0])) dlg.InitialDirectory = last[0];
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                SaveList("lastdir.txt", new List<string> { Path.GetDirectoryName(dlg.FileName) });
                OpenFile(dlg.FileName);
            }
        }
    }

    void ShowInExplorer()
    {
        if (currentPath != null && File.Exists(currentPath))
            Process.Start("explorer.exe", "/select,\"" + currentPath + "\"");
    }

    // ------------------------------------------------------------------ library
    List<string> LoadLibraryFolders()
    {
        if (!File.Exists(Path.Combine(DataDir, "library.txt")))
        {
            List<string> d = new List<string>();
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            foreach (string x in new[] { docs, downloads }) if (Directory.Exists(x)) d.Add(x);
            SaveList("library.txt", d);
        }
        return LoadList("library.txt");
    }

    void AddLibraryFolder()
    {
        using (FolderBrowserDialog dlg = new FolderBrowserDialog())
        {
            dlg.Description = "Choose a folder that contains .epub books. EPUB Dude will list every book in it (including subfolders).";
            dlg.ShowNewFolderButton = false;
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            List<string> f = LoadLibraryFolders();
            if (!f.Exists(x => string.Equals(x, dlg.SelectedPath, StringComparison.OrdinalIgnoreCase))) f.Add(dlg.SelectedPath);
            SaveList("library.txt", f);
            RunCommand("home");
            ScanLibrary();
        }
    }

    int scanGen;
    void ScanLibrary()
    {
        int gen = ++scanGen;
        List<string> folders = LoadLibraryFolders();
        Task.Run(() =>
        {
            List<string> files = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string f in folders) Walk(f, files, seen, 0);
            return files;
        }).ContinueWith(t =>
        {
            if (gen != scanGen || closing || IsDisposed) return;
            BeginInvoke(new Action(() =>
            {
                List<object> books = new List<object>();
                foreach (string p in t.Result)
                {
                    try
                    {
                        FileInfo fi = new FileInfo(p);
                        Dictionary<string, object> b = new Dictionary<string, object>();
                        b["path"] = p; b["name"] = fi.Name; b["size"] = fi.Length; b["folder"] = fi.DirectoryName;
                        b["mtime"] = (long)(fi.LastWriteTimeUtc - new DateTime(1970, 1, 1)).TotalMilliseconds;
                        b["url"] = UrlFor(p);
                        books.Add(b);
                    }
                    catch { }
                }
                Dictionary<string, object> msg = new Dictionary<string, object>();
                msg["type"] = "library"; msg["folders"] = folders; msg["books"] = books;
                Post(msg);
            }));
        });
    }

    static void Walk(string dir, List<string> files, HashSet<string> seen, int depth)
    {
        if (depth > 12 || files.Count >= 5000) return;
        try
        {
            foreach (string f in Directory.GetFiles(dir, "*.epub"))
                if (seen.Add(f) && files.Count < 5000) files.Add(f);
            foreach (string d in Directory.GetDirectories(dir))
            {
                try { if ((new DirectoryInfo(d).Attributes & (FileAttributes.ReparsePoint | FileAttributes.Hidden | FileAttributes.System)) != 0) continue; } catch { continue; }
                Walk(d, files, seen, depth + 1);
            }
        }
        catch { }
    }

    // ------------------------------------------------------------------ single instance
    void StartPipeServer()
    {
        Thread t = new Thread(() =>
        {
            while (!closing)
            {
                try
                {
                    using (NamedPipeServerStream s = new NamedPipeServerStream(Program.PipeName, PipeDirection.In, 1))
                    {
                        s.WaitForConnection();
                        string line = new StreamReader(s, Encoding.UTF8).ReadLine();
                        if (closing || IsDisposed) return;
                        BeginInvoke(new Action(() =>
                        {
                            BringWindowForward();
                            if (!string.IsNullOrEmpty(line)) OpenFile(line);
                        }));
                    }
                }
                catch { Thread.Sleep(300); }
            }
        });
        t.IsBackground = true;
        t.Start();
    }

    void BringWindowForward()
    {
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Show(); Activate();
        TopMost = true; TopMost = false;
    }

    // ------------------------------------------------------------------ misc
    void MakeDefault()
    {
        string pfn = PackageFamilyName();
        string uri = pfn != null
            ? "ms-settings:defaultapps?registeredAUMID=" + Uri.EscapeDataString(pfn + "!App")
            : "ms-settings:defaultapps?registeredAppUser=EPUB%20Dude";
        try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); }
        catch { }
        MessageBox.Show(this,
            "Windows Settings is opening.\n\nIn the \".epub\" row choose EPUB Dude (or click \"Set default\").\n\n" +
            "If Settings doesn't show it: right-click any .epub file → Open with → Choose another app → EPUB Dude → Always.",
            "Make EPUB Dude the default", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    static void OpenExternal(string uri)
    {
        if (uri == null) return;
        string u = uri.ToLowerInvariant();
        if (u.StartsWith("http://") || u.StartsWith("https://") || u.StartsWith("mailto:"))
        {
            try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); } catch { }
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F11 && hasBook) { ToggleMenuFullScreen(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    void ToggleMenuFullScreen()
    {
        if (!hasBook) return;
        bool on = !isFull;
        fullByMenu = on;
        SetFullScreen(on);
        RunCommand(on ? "readModeOn" : "readModeOff");
    }

    void SetFullScreen(bool on)
    {
        if (on == isFull) return;
        isFull = on;
        menu.Visible = !on;
        if (on)
        {
            prevBorder = FormBorderStyle; prevState = WindowState;
            FormBorderStyle = FormBorderStyle.None;
            if (WindowState == FormWindowState.Maximized) WindowState = FormWindowState.Normal;
            WindowState = FormWindowState.Maximized;
        }
        else
        {
            FormBorderStyle = prevBorder;
            WindowState = prevState;
        }
    }

    static List<string> LoadList(string name)
    {
        try { return new List<string>(File.ReadAllLines(Path.Combine(DataDir, name), Encoding.UTF8)).FindAll(x => x.Trim().Length > 0); }
        catch { return new List<string>(); }
    }
    static void SaveList(string name, List<string> items)
    {
        try { Directory.CreateDirectory(DataDir); File.WriteAllLines(Path.Combine(DataDir, name), items.ToArray(), Encoding.UTF8); } catch { }
    }

    void RestoreWindow()
    {
        Rectangle wa = Screen.PrimaryScreen.WorkingArea;
        Size = new Size(Math.Min(1400, wa.Width - 80), Math.Min(950, wa.Height - 60));
        StartPosition = FormStartPosition.CenterScreen;
        try
        {
            string[] p = File.ReadAllText(Path.Combine(DataDir, "window.txt")).Split(',');
            Rectangle r = new Rectangle(int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]), int.Parse(p[3]));
            bool visible = false;
            foreach (Screen sc in Screen.AllScreens) if (sc.WorkingArea.IntersectsWith(r)) visible = true;
            if (visible && r.Width >= 400 && r.Height >= 300)
            {
                StartPosition = FormStartPosition.Manual;
                Bounds = r;
                if (p.Length > 4 && p[4] == "1") WindowState = FormWindowState.Maximized;
            }
        }
        catch { }
    }

    void SaveWindow()
    {
        try
        {
            if (isFull) return;
            Rectangle r = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            Directory.CreateDirectory(DataDir);
            File.WriteAllText(Path.Combine(DataDir, "window.txt"), r.X + "," + r.Y + "," + r.Width + "," + r.Height + "," + (WindowState == FormWindowState.Maximized ? "1" : "0"));
        }
        catch { }
    }
}
