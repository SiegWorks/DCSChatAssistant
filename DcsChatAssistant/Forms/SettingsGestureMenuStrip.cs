namespace DcsChatAssistant;

// Intercept right mouse messages only over the top-level Settings item.
public sealed class SettingsGestureMenuStrip : MenuStrip
{
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal ToolStripItem? GestureTarget { get; set; }
    internal event EventHandler? SettingsRightDoubleClick;
    private long? firstDown;
    private Point firstPoint;
    private bool secondDown;
    private bool targetPressed;

    protected override void WndProc(ref Message m)
    {
        const int LeftDown = 0x0201, LeftDoubleClick = 0x0203;
        const int RightDown = 0x0204, RightUp = 0x0205, RightDoubleClick = 0x0206;
        if (m.Msg is LeftDown or LeftDoubleClick) ResetGesture();
        if (m.Msg is RightDown or RightUp or RightDoubleClick)
        {
            long coordinates = m.LParam.ToInt64();
            var point = new Point(unchecked((short)(coordinates & 0xffff)), unchecked((short)((coordinates >> 16) & 0xffff)));
            bool onTarget = GestureTarget is not null && ReferenceEquals(GetItemAt(point), GestureTarget);
            if (m.Msg is RightDown or RightDoubleClick)
            {
                if (!onTarget) { ResetGesture(); base.WndProc(ref m); return; }
                var now = Environment.TickCount64;
                var size = SystemInformation.DoubleClickSize;
                secondDown = firstDown is long first && now - first <= SystemInformation.DoubleClickTime
                    && Math.Abs(point.X - firstPoint.X) <= size.Width / 2
                    && Math.Abs(point.Y - firstPoint.Y) <= size.Height / 2;
                if (!secondDown) { firstDown = now; firstPoint = point; }
                targetPressed = true;
                m.Result = IntPtr.Zero;
                return;
            }
            if (targetPressed || onTarget)
            {
                bool activate = targetPressed && secondDown && onTarget;
                targetPressed = false;
                secondDown = false;
                if (activate || !onTarget) ResetGesture();
                if (activate && IsHandleCreated && !IsDisposed)
                    BeginInvoke((Action)(() => SettingsRightDoubleClick?.Invoke(this, EventArgs.Empty)));
                m.Result = IntPtr.Zero;
                return;
            }
            ResetGesture();
        }
        base.WndProc(ref m);
    }

    private void ResetGesture()
    {
        firstDown = null;
        targetPressed = false;
        secondDown = false;
    }
}
