using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WinSpeed
{
    /// <summary>A value that eases towards its target and repaints its control. Jumps if Windows animations are switched off.</summary>
    sealed class Anim
    {
        const double Ms = 160;
        readonly Control owner;
        readonly Timer timer = new Timer { Interval = 15 };
        readonly Stopwatch clock = new Stopwatch();
        double from, to;
        public double Value { get; private set; }

        public Anim(Control owner, double value = 0)
        {
            this.owner = owner;
            Value = to = value;
            timer.Tick += (s, e) => Step();
            owner.Disposed += (s, e) => timer.Dispose();
        }

        public void Go(double target)
        {
            if (target == to) return;
            from = Value; to = target;
            if (!owner.IsHandleCreated || !owner.Visible || !Enabled) { timer.Stop(); Value = to; owner.Invalidate(); return; }
            clock.Restart();
            timer.Start();
        }

        void Step()
        {
            double t = Math.Min(1, clock.Elapsed.TotalMilliseconds / Ms), ease = 1 - Math.Pow(1 - t, 3);
            Value = t >= 1 ? to : from + (to - from) * ease;
            if (t >= 1) timer.Stop();
            owner.Invalidate();
        }

        [DllImport("user32.dll")] static extern bool SystemParametersInfo(int action, int param, out bool value, int flags);
        static bool Enabled => !SystemParametersInfo(0x1042 /* SPI_GETCLIENTAREAANIMATION */, 0, out bool on, 0) || on;
    }

    static class Draw
    {
        public static Color Blend(Color a, Color b, double t) =>
            Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

        public static void Box(Graphics g, Rectangle r, int radius, Color fill, Color border, float width = 1)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = UiTheme.Rounded(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1.5f, r.Height - 1.5f), Dpi.S(radius)))
            using (var b = new SolidBrush(fill))
            using (var pen = new Pen(border, width)) { g.FillPath(b, path); g.DrawPath(pen, path); }
        }

        /// <summary>Input frame: accent-coloured while focused.</summary>
        public static void Input(Graphics g, Control c, bool focused, bool hover)
        {
            g.Clear(c.Parent?.BackColor ?? UiTheme.Surface);
            Box(g, c.ClientRectangle, 5, c.Enabled ? UiTheme.Input : UiTheme.Surface2,
                focused ? UiTheme.Accent : hover && c.Enabled ? UiTheme.Muted : UiTheme.InputBorder, focused ? 1.5f : 1);
        }

        public static void Icon(Graphics g, string glyph, float pt, Color color, Rectangle r)
        {
            using (var f = UiTheme.IconFont(pt))
                TextRenderer.DrawText(g, glyph, f, r, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        public const int WM_MOUSEWHEEL = 0x020A;

        /// <summary>Sends the mouse wheel to the page instead, so scrolling past a control never changes its value.</summary>
        public static bool PassWheel(Control c, ref Message m)
        {
            if (m.Msg != WM_MOUSEWHEEL || c.Parent == null) return false;
            SendMessage(c.Parent.Handle, m.Msg, m.WParam, m.LParam);
            return true;
        }
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    }

    class RoundButton : Button, ThemedControl
    {
        readonly Anim hover;
        bool down;
        public RoundButton()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            hover = new Anim(this);
        }
        public void OnThemeChanged() => Invalidate();
        protected override void OnMouseEnter(EventArgs e) { hover.Go(1); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover.Go(0); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; base.OnMouseUp(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? UiTheme.Surface);
            bool primary = Tag as string == "primary";
            var fill = primary ? Draw.Blend(UiTheme.Accent, UiTheme.AccentHover, hover.Value) : Draw.Blend(UiTheme.Surface2, UiTheme.Border, hover.Value);
            if (down) fill = Draw.Blend(fill, UiTheme.Page, 0.15);
            if (!Enabled) fill = UiTheme.Surface2;
            bool focus = Focused && ShowFocusCues;
            Draw.Box(g, ClientRectangle, 6, fill, focus ? UiTheme.Text : primary && Enabled ? fill : UiTheme.InputBorder, focus ? 2 : 1);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, !Enabled ? UiTheme.Muted : primary ? UiTheme.AccentText : UiTheme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>On/off switch with its label. Still a CheckBox to the code, the keyboard and screen readers.</summary>
    sealed class Switch : CheckBox, ThemedControl
    {
        readonly Anim pos;
        bool hot;
        static int TrackW => Dpi.S(36);
        static int TrackH => Dpi.S(20);

        public Switch(string text)
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            pos = new Anim(this);
            Text = text; AutoSize = true; Cursor = Cursors.Hand;
        }
        public void OnThemeChanged() => Invalidate();
        public override Size GetPreferredSize(Size proposed) =>
            new Size(TrackW + Dpi.S(12) + TextRenderer.MeasureText(Text, Font).Width, Math.Max(Dpi.S(26), Font.Height + Dpi.S(4)));
        protected override void OnCheckedChanged(EventArgs e) { pos.Go(Checked ? 1 : 0); base.OnCheckedChanged(e); }
        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? UiTheme.Surface);
            var track = new Rectangle(1, (Height - TrackH) / 2, TrackW, TrackH);
            double t = pos.Value;
            var on = hot ? UiTheme.AccentHover : UiTheme.Accent;
            bool focus = Focused && ShowFocusCues;
            var edge = focus ? UiTheme.Text : Draw.Blend(UiTheme.Muted, on, t);
            var fill = Draw.Blend(hot ? UiTheme.Surface2 : UiTheme.Input, on, t);
            var knob = Draw.Blend(UiTheme.Muted, UiTheme.AccentText, t);
            if (!Enabled) { fill = UiTheme.Surface2; edge = UiTheme.InputBorder; knob = UiTheme.InputBorder; }
            Draw.Box(g, track, 10, fill, edge, focus ? 2 : 1);
            float d = Dpi.S(12), pad = (TrackH - d) / 2f, x = track.X + pad + (float)((TrackW - d - pad * 2) * t);
            using (var b = new SolidBrush(knob)) g.FillEllipse(b, x - 0.5f, track.Y + pad - 0.5f, d, d);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(TrackW + Dpi.S(8), 0, Width - TrackW - Dpi.S(8), Height), Enabled ? UiTheme.Text : UiTheme.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    sealed class Radio : RadioButton, ThemedControl
    {
        readonly Anim dot;
        public Radio(string text)
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            dot = new Anim(this);
            Text = text; AutoSize = true; Cursor = Cursors.Hand;
        }
        public void OnThemeChanged() => Invalidate();
        public override Size GetPreferredSize(Size proposed) =>
            new Size(Dpi.S(32) + TextRenderer.MeasureText(Text, Font).Width, Math.Max(Dpi.S(26), Font.Height + Dpi.S(4)));
        protected override void OnCheckedChanged(EventArgs e) { dot.Go(Checked ? 1 : 0); base.OnCheckedChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? UiTheme.Surface);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float d = Dpi.S(18), y = (Height - d) / 2f, inner = (float)(Dpi.S(8) * dot.Value);
            bool focus = Focused && ShowFocusCues;
            using (var b = new SolidBrush(Draw.Blend(UiTheme.Input, UiTheme.Accent, dot.Value))) g.FillEllipse(b, 1, y, d, d);
            using (var pen = new Pen(focus ? UiTheme.Text : Draw.Blend(UiTheme.Muted, UiTheme.Accent, dot.Value), focus ? 2 : 1)) g.DrawEllipse(pen, 1, y, d, d);
            using (var b = new SolidBrush(UiTheme.AccentText)) g.FillEllipse(b, 1 + (d - inner) / 2, y + (d - inner) / 2, inner, inner);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(Dpi.S(26), 0, Width - Dpi.S(26), Height), Enabled ? UiTheme.Text : UiTheme.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Drop-down list drawn with the theme's colours.</summary>
    sealed class DropDown : ComboBox, ThemedControl
    {
        bool hot;
        public DropDown()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = Dpi.S(23);
            MaxDropDownItems = 14;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
        public void OnThemeChanged() => Invalidate();
        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnSelectedIndexChanged(EventArgs e) { Invalidate(); base.OnSelectedIndexChanged(e); }
        protected override void OnDropDownClosed(EventArgs e) { Invalidate(); base.OnDropDownClosed(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void WndProc(ref Message m)
        {
            // check the message first: DroppedDown itself sends one to this window
            if (m.Msg == Draw.WM_MOUSEWHEEL && !DroppedDown && Draw.PassWheel(this, ref m)) return;
            base.WndProc(ref m);
        }

        const TextFormatFlags Flags = TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;

        protected override void OnPaint(PaintEventArgs e)
        {
            Draw.Input(e.Graphics, this, Focused, hot);
            int arrow = Dpi.S(28);
            TextRenderer.DrawText(e.Graphics, GetItemText(SelectedItem), Font, new Rectangle(Dpi.S(6), 0, Width - arrow - Dpi.S(6), Height), Enabled ? UiTheme.Text : UiTheme.Muted, Flags);
            Draw.Icon(e.Graphics, Glyph.ChevronDown, 7.5f, UiTheme.Muted, new Rectangle(Width - arrow, 0, arrow, Height));
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool sel = (e.State & DrawItemState.Selected) != 0;
            using (var b = new SolidBrush(sel ? UiTheme.NavSelected : UiTheme.Input)) e.Graphics.FillRectangle(b, e.Bounds);
            TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, new Rectangle(e.Bounds.X + Dpi.S(6), e.Bounds.Y, e.Bounds.Width - Dpi.S(8), e.Bounds.Height), UiTheme.Text, Flags);
        }
    }

    /// <summary>Date field drawn with the theme's colours; a click anywhere opens the calendar.</summary>
    sealed class DateBox : DateTimePicker, ThemedControl
    {
        bool hot;
        public DateBox()
        {
            Format = DateTimePickerFormat.Short;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            MinimumSize = new Size(0, Dpi.S(29));
        }
        public void OnThemeChanged() => Invalidate();
        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnValueChanged(EventArgs e) { Invalidate(); base.OnValueChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void WndProc(ref Message m)
        {
            if (Draw.PassWheel(this, ref m)) return;
            // the native control only opens on its button: treat every click as one there
            if (m.Msg == 0x0201 /* WM_LBUTTONDOWN */) m.LParam = (IntPtr)((Height / 2 << 16) | (Width - Dpi.S(8)));
            base.WndProc(ref m);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Draw.Input(e.Graphics, this, Focused, hot);
            TextRenderer.DrawText(e.Graphics, Value.ToShortDateString(), Font, new Rectangle(Dpi.S(6), 0, Width - Dpi.S(34), Height), UiTheme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine);
            Draw.Icon(e.Graphics, Glyph.Calendar, 9.5f, UiTheme.Muted, new Rectangle(Width - Dpi.S(30), 0, Dpi.S(28), Height));
        }
    }

    sealed class NumberBox : NumericUpDown
    {
        protected override void WndProc(ref Message m) { if (!Draw.PassWheel(this, ref m)) base.WndProc(ref m); }
    }

    /// <summary>Rounded frame around a borderless text or number box.</summary>
    sealed class Field : Panel, ThemedControl
    {
        readonly Control inner;
        bool focused;
        public Field(Control inner)
        {
            this.inner = inner;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            if (inner is TextBox t) t.BorderStyle = BorderStyle.None;
            if (inner is NumericUpDown n) n.BorderStyle = BorderStyle.None;
            Size = new Size(inner.Width, Dpi.S(29));
            Margin = new Padding(0, 0, Dpi.S(6), 0);
            Controls.Add(inner);
            inner.Enter += (s, e) => { focused = true; Invalidate(); };
            inner.Leave += (s, e) => { focused = false; Invalidate(); };
            Click += (s, e) => inner.Focus();
        }
        public void OnThemeChanged() => Invalidate();
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (inner == null) return;
            int right = inner is NumericUpDown ? Dpi.S(3) : Dpi.S(8);
            inner.SetBounds(Dpi.S(8), (Height - inner.Height) / 2, Width - Dpi.S(8) - right, inner.Height);
        }
        protected override void OnPaint(PaintEventArgs e) => Draw.Input(e.Graphics, this, focused, false);
    }
}
