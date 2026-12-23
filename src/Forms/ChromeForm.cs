using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WinSpeed
{
    /// <summary>
    /// A window that draws its own title bar. It keeps the normal window frame, so the shadow, edge resizing, snapping,
    /// the snap-layouts flyout, double-click to maximise and Alt+Space all still come from Windows.
    /// </summary>
    class ChromeForm : Form
    {
        const int WM_NCCALCSIZE = 0x83, WM_NCHITTEST = 0x84, WM_NCMOUSEMOVE = 0xA0, WM_NCLBUTTONDOWN = 0xA1, WM_NCLBUTTONUP = 0xA2,
            WM_NCLBUTTONDBLCLK = 0xA3, WM_NCMOUSELEAVE = 0x2A2, WM_WINDOWPOSCHANGED = 0x47;
        const int HTCLIENT = 1, HTCAPTION = 2, HTMINBUTTON = 8, HTMAXBUTTON = 9, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14, HTCLOSE = 20;

        protected static int BarHeight => Dpi.S(32);
        static int ButtonWidth => Dpi.S(46);
        int hot, down; // hit-test code of the button under the pointer / being pressed

        public ChromeForm()
        {
            DoubleBuffered = true;
            Padding = new Padding(0, BarHeight, 0, 0);
        }

        /// <summary>Width of the strip on the left that continues the navigation's colour into the title bar.</summary>
        protected virtual int NavWidth => 0;

        /// <summary>Height of the system title bar that is not there. WinForms still adds it when it works out a window size from ClientSize.</summary>
        protected int MissingCaption => SystemInformation.CaptionHeight + FrameTop;

        // For the same reason WinForms would make the window that much taller each time it is restored.
        // Windows has already put it back in the right place by then, so ignore that correction.
        bool posChanging;
        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            if (!posChanging) base.SetBoundsCore(x, y, width, height, specified);
        }

        int FrameTop => FormBorderStyle == FormBorderStyle.Sizable
            ? SystemInformation.FrameBorderSize.Height + GetSystemMetrics(92 /* SM_CXPADDEDBORDER */)
            : SystemInformation.FixedFrameBorderSize.Height + GetSystemMetrics(92);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UiTheme.TitleBar(this);
            // have Windows ask for the frame again, now that WndProc answers
            SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x37 /* NOSIZE | NOMOVE | NOZORDER | NOACTIVATE | FRAMECHANGED */);
        }

        protected override void OnActivated(EventArgs e) { base.OnActivated(e); InvalidateBar(); }
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); InvalidateBar(); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); InvalidateBar(); }
        void InvalidateBar() => Invalidate(new Rectangle(0, 0, ClientSize.Width, BarHeight));

        /// <summary>The button's place counted from the right: 0 is close.</summary>
        Rectangle ButtonRect(int code)
        {
            int slot = code == HTCLOSE ? 0 : code == HTMAXBUTTON ? 1 : MaximizeBox ? 2 : 1;
            return new Rectangle(ClientSize.Width - ButtonWidth * (slot + 1), 0, ButtonWidth, BarHeight);
        }

        bool Has(int code) => code == HTCLOSE || (code == HTMAXBUTTON ? MaximizeBox : MinimizeBox);

        int HitTest(Point p)
        {
            bool sizable = FormBorderStyle == FormBorderStyle.Sizable && WindowState == FormWindowState.Normal;
            if (sizable && p.Y < Dpi.S(5)) return p.X < Dpi.S(8) ? HTTOPLEFT : p.X >= ClientSize.Width - Dpi.S(8) ? HTTOPRIGHT : HTTOP;
            if (p.Y >= BarHeight) return HTCLIENT;
            foreach (int code in new[] { HTCLOSE, HTMAXBUTTON, HTMINBUTTON })
                if (Has(code) && ButtonRect(code).Contains(p)) return code;
            return HTCAPTION;
        }

        void SetHot(int code)
        {
            if (code == hot) return;
            hot = code;
            InvalidateBar();
        }

        protected override void WndProc(ref Message m)
        {
            int code = (int)(long)m.WParam;
            bool button = code == HTCLOSE || code == HTMAXBUTTON || code == HTMINBUTTON;
            switch (m.Msg)
            {
                case WM_NCCALCSIZE:
                {
                    // both forms of this message start with the window rectangle; keep the side and bottom frame, drop the top
                    int top = Marshal.ReadInt32(m.LParam, 4);
                    base.WndProc(ref m);
                    bool max = IsZoomed(Handle);
                    Marshal.WriteInt32(m.LParam, 4, top + (max ? FrameTop : 0)); // a maximised window hangs over the screen edge
                    if (max) LeaveRoomForHiddenTaskbar(m.LParam);
                    m.Result = IntPtr.Zero;
                    return;
                }
                case WM_WINDOWPOSCHANGED:
                    posChanging = true;
                    try { base.WndProc(ref m); } finally { posChanging = false; }
                    return;
                case WM_NCHITTEST:
                    base.WndProc(ref m);
                    long lp = (long)m.LParam;
                    var pt = PointToClient(new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF)));
                    if (ClientRectangle.Contains(pt)) m.Result = (IntPtr)HitTest(pt);
                    return;
                case WM_NCMOUSEMOVE:
                    SetHot(button ? code : 0);
                    var t = new TRACKMOUSEEVENT { size = Marshal.SizeOf(typeof(TRACKMOUSEEVENT)), flags = 0x12 /* LEAVE | NONCLIENT */, hwnd = Handle };
                    TrackMouseEvent(ref t);
                    break;
                case WM_NCMOUSELEAVE:
                    down = 0;
                    SetHot(0);
                    break;
                case WM_NCLBUTTONDOWN:
                case WM_NCLBUTTONDBLCLK:
                    if (!button) break;
                    down = code; // Windows would draw its own old-style button here
                    InvalidateBar();
                    return;
                case WM_NCLBUTTONUP:
                    if (!button) break;
                    bool click = down == code;
                    down = 0;
                    InvalidateBar();
                    if (!click) return;
                    if (code == HTCLOSE) Close();
                    else if (code == HTMINBUTTON) WindowState = FormWindowState.Minimized;
                    else WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
                    return;
            }
            base.WndProc(ref m);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            if (NavWidth > 0)
            {
                using (var b = new SolidBrush(UiTheme.Nav)) g.FillRectangle(b, 0, 0, NavWidth, BarHeight);
                using (var pen = new Pen(UiTheme.Border)) g.DrawLine(pen, NavWidth - 1, 0, NavWidth - 1, BarHeight);
            }
            bool active = ActiveForm == this;
            foreach (int code in new[] { HTMINBUTTON, HTMAXBUTTON, HTCLOSE })
            {
                if (!Has(code)) continue;
                var r = ButtonRect(code);
                bool lit = hot == code, close = code == HTCLOSE;
                if (lit)
                {
                    var fill = close ? Color.FromArgb(0xC4, 0x2B, 0x1C) : UiTheme.Border;
                    using (var b = new SolidBrush(down == code ? Draw.Blend(fill, UiTheme.Page, 0.2) : fill)) g.FillRectangle(b, r);
                }
                string glyph = close ? Glyph.WinClose : code == HTMINBUTTON ? Glyph.WinMinimize : WindowState == FormWindowState.Maximized ? Glyph.WinRestore : Glyph.WinMaximize;
                Draw.Icon(g, glyph, 7.5f, lit && close ? Color.White : active || lit ? UiTheme.Text : UiTheme.Muted, r);
            }
            // Windows 11 outlines the whole window itself; Windows 10 leaves the top edge open
            if (Environment.OSVersion.Version.Build < 22000 && WindowState == FormWindowState.Normal)
                using (var pen = new Pen(UiTheme.InputBorder)) g.DrawLine(pen, 0, 0, ClientSize.Width, 0);
        }

        /// <summary>A window covering every pixel of the screen would keep an auto-hidden taskbar from sliding in.</summary>
        void LeaveRoomForHiddenTaskbar(IntPtr rect)
        {
            var screen = Screen.FromHandle(Handle).Bounds;
            for (int edge = 0; edge < 4; edge++) // left, top, right, bottom: the order of the rectangle's fields too
            {
                var d = new APPBARDATA { size = Marshal.SizeOf(typeof(APPBARDATA)), edge = edge };
                d.rect.Left = screen.Left; d.rect.Top = screen.Top; d.rect.Right = screen.Right; d.rect.Bottom = screen.Bottom;
                if (SHAppBarMessage(11 /* ABM_GETAUTOHIDEBAREX */, ref d) == IntPtr.Zero) continue;
                Marshal.WriteInt32(rect, edge * 4, Marshal.ReadInt32(rect, edge * 4) + (edge < 2 ? 2 : -2));
            }
        }

        [StructLayout(LayoutKind.Sequential)] struct TRACKMOUSEEVENT { public int size, flags; public IntPtr hwnd; public int hover; }
        [StructLayout(LayoutKind.Sequential)] struct APPBARDATA { public int size; public IntPtr hwnd; public int callback, edge; public Native.RECT rect; public IntPtr lParam; }
        [DllImport("user32.dll")] static extern bool TrackMouseEvent(ref TRACKMOUSEEVENT t);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int ht, int flags);
        [DllImport("shell32.dll")] static extern IntPtr SHAppBarMessage(int msg, ref APPBARDATA data);
    }
}
