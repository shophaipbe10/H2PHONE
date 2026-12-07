using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace H2.Server.Android.Services.Box;

internal sealed class WindowsSerialPort : IDisposable
{
    private readonly SafeFileHandle _handle;

    public WindowsSerialPort(string portName)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("BOX cần chạy server trên Windows.");
        _handle = CreateFile($@"\\.\{portName}", 0xC0000000, 0, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (_handle.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error(), $"Không mở được {portName}");
        try
        {
            Dcb settings = new() { Length = (uint)Marshal.SizeOf<Dcb>() };
            if (!GetCommState(_handle, ref settings)) ThrowLastError();
            settings.BaudRate = 115200;
            settings.Flags |= 1; // binary mode
            settings.ByteSize = 8;
            settings.Parity = 0;
            settings.StopBits = 0;
            if (!SetCommState(_handle, ref settings)) ThrowLastError();
            CommTimeouts timeouts = new() { ReadIntervalTimeout = 50, ReadTotalTimeoutConstant = 100,
                WriteTotalTimeoutConstant = 1000 };
            if (!SetCommTimeouts(_handle, ref timeouts)) ThrowLastError();
        }
        catch { _handle.Dispose(); throw; }
    }

    public void Write(byte[] data)
    {
        if (!WriteFile(_handle, data, (uint)data.Length, out uint written, IntPtr.Zero) || written != data.Length)
            ThrowLastError();
    }

    public int Read(byte[] buffer)
    {
        if (!ReadFile(_handle, buffer, (uint)buffer.Length, out uint count, IntPtr.Zero)) ThrowLastError();
        return (int)count;
    }

    public void Dispose() => _handle.Dispose();

    private static void ThrowLastError() => throw new Win32Exception(Marshal.GetLastWin32Error());

    [StructLayout(LayoutKind.Sequential)]
    private struct Dcb
    {
        public uint Length, BaudRate, Flags;
        public ushort Reserved, XonLimit, XoffLimit;
        public byte ByteSize, Parity, StopBits;
        public sbyte XonChar, XoffChar, ErrorChar, EofChar, EvtChar;
        public ushort Reserved1;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CommTimeouts
    {
        public uint ReadIntervalTimeout, ReadTotalTimeoutMultiplier, ReadTotalTimeoutConstant;
        public uint WriteTotalTimeoutMultiplier, WriteTotalTimeoutConstant;
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security,
        uint creation, uint flags, IntPtr template);
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCommState(SafeFileHandle handle, ref Dcb state);
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetCommState(SafeFileHandle handle, ref Dcb state);
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetCommTimeouts(SafeFileHandle handle, ref CommTimeouts timeouts);
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReadFile(SafeFileHandle handle, byte[] buffer, uint length, out uint read, IntPtr overlapped);
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WriteFile(SafeFileHandle handle, byte[] buffer, uint length, out uint written, IntPtr overlapped);
}
