using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace QuizCornlet;

internal static class WindowPlacement
{
    private const uint MonitorDefaultToNearest = 2;

    public static Rect GetWorkArea(Window window)
    {
        if (PresentationSource.FromVisual(window) is HwndSource source && source.CompositionTarget is { } target)
        {
            nint monitor = MonitorFromWindow(source.Handle, MonitorDefaultToNearest);
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (GetMonitorInfo(monitor, ref info))
            {
                var transform = target.TransformFromDevice;
                return new Rect(transform.Transform(new Point(info.WorkArea.Left, info.WorkArea.Top)),
                    transform.Transform(new Point(info.WorkArea.Right, info.WorkArea.Bottom)));
            }
        }

        return SystemParameters.WorkArea;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint MonitorFromWindow(nint window, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect WorkArea;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}
