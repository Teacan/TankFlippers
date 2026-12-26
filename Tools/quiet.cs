// quiet.exe <program> <arguments…>: runs a program on a desktop of its own in a window station of its own (like a service: no screen, no mouse, no
// keyboard). So it can neither come to the front of what somebody is playing nor let go of the mouse lock of that game: even without a window, Unity
// does the first when it starts and the second when it quits.
// Waits for the program and returns its exit code; if this one is stopped, the program stops too. Made by quiet() in env.sh.
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

static class Quiet
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Startup
    {
        public int cb;
        public string reserved, desktop, title;
        public int x, y, w, h, cw, ch, fill, flags;
        public short show, cbReserved2;
        public IntPtr reserved2, stdIn, stdOut, stdErr;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Info
    {
        public IntPtr process, thread;
        public int pid, tid;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Limits
    {
        public long userTime, jobTime;
        public uint flags;
        public UIntPtr minSet, maxSet;
        public uint active;
        public UIntPtr affinity;
        public uint priority, scheduling;
        public ulong io0, io1, io2, io3, io4, io5;
        public UIntPtr processMemory, jobMemory, peakProcess, peakJob;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr mode, int flags, uint access, IntPtr security);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateWindowStation(string name, int flags, uint access, IntPtr security);
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SetProcessWindowStation(IntPtr station);
    [DllImport("user32.dll")]
    static extern IntPtr GetProcessWindowStation();
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool GetUserObjectInformation(IntPtr h, int what, System.Text.StringBuilder s, int size, out int need);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CreateProcess(string app, System.Text.StringBuilder line, IntPtr ps, IntPtr ts, bool inherit, uint flags, IntPtr env,
        string dir, ref Startup si, out Info pi);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern IntPtr CreateJobObject(IntPtr security, IntPtr name);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool SetInformationJobObject(IntPtr job, int what, ref Limits l, int size);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
    [DllImport("kernel32.dll")]
    static extern IntPtr GetStdHandle(int which);
    [DllImport("kernel32.dll")]
    static extern uint ResumeThread(IntPtr thread);
    [DllImport("kernel32.dll")]
    static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("kernel32.dll")]
    static extern bool GetExitCodeProcess(IntPtr p, out int code);

    /// <summary>A place without a screen, a mouse and a keyboard: "station\\desktop". It is gone again when the last program in it has ended.</summary>
    static string Desktop()
    {
        var home = GetProcessWindowStation();
        var station = CreateWindowStation(null, 0, 0x10000000, IntPtr.Zero);
        if (station == IntPtr.Zero || !SetProcessWindowStation(station)) throw new Win32Exception();
        var desk = CreateDesktop("TankFlippersTests", IntPtr.Zero, IntPtr.Zero, 0, 0x10000000, IntPtr.Zero);
        int error = Marshal.GetLastWin32Error(), need;
        SetProcessWindowStation(home);
        if (desk == IntPtr.Zero) throw new Win32Exception(error);
        var name = new System.Text.StringBuilder(256);
        if (!GetUserObjectInformation(station, 2, name, 512, out need)) throw new Win32Exception();
        return name + "\\TankFlippersTests";
    }

    static int Main()
    {
        // everything behind the first word of the command line, exactly as it came in
        string all = Environment.CommandLine;
        int end = all.StartsWith("\"") ? all.IndexOf('"', 1) + 1 : all.IndexOf(' ');
        string line = end > 0 && end < all.Length ? all.Substring(end).Trim() : "";
        if (line == "")
        {
            Console.Error.WriteLine("quiet.exe <program> <arguments>");
            return 2;
        }
        try
        {
            var si = new Startup { desktop = Desktop(), flags = 0x100, stdIn = GetStdHandle(-10), stdOut = GetStdHandle(-11),
                stdErr = GetStdHandle(-12) };
            si.cb = Marshal.SizeOf(si);
            // stops with us, but what it starts itself (a compiler server, the licence client) may live on
            var job = CreateJobObject(IntPtr.Zero, IntPtr.Zero);
            var l = new Limits { flags = 0x2000 | 0x1000 };
            if (!SetInformationJobObject(job, 9, ref l, Marshal.SizeOf(l))) throw new Win32Exception();
            Info pi;
            if (!CreateProcess(null, new System.Text.StringBuilder(line), IntPtr.Zero, IntPtr.Zero, true, 4, IntPtr.Zero, null, ref si, out pi))
                throw new Win32Exception();
            AssignProcessToJobObject(job, pi.process);
            ResumeThread(pi.thread);
            WaitForSingleObject(pi.process, 0xffffffff);
            int code;
            GetExitCodeProcess(pi.process, out code);
            return code;
        }
        catch (Win32Exception e)
        {
            Console.Error.WriteLine("quiet.exe: " + e.Message);
            return 3;
        }
    }
}
