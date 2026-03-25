using System;
using System.IO;
using System.Runtime.InteropServices;

public static class SessionBypasser
{
    // --- 1. Struktur Data Win32 API ---
    [StructLayout(LayoutKind.Sequential)]
    public struct STARTUPINFO
    {
        public int cb;
        public string lpReserved;
        public string lpDesktop;
        public string lpTitle;
        public uint dwX;
        public uint dwY;
        public uint dwXSize;
        public uint dwYSize;
        public uint dwXCountChars;
        public uint dwYCountChars;
        public uint dwFillAttribute;
        public uint dwFlags;
        public short wShowWindow;
        public short cbReserved2;
        public IntPtr lpReserved2;
        public IntPtr hStdInput;
        public IntPtr hStdOutput;
        public IntPtr hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PROCESS_INFORMATION
    {
        public IntPtr hProcess;
        public IntPtr hThread;
        public uint dwProcessId;
        public uint dwThreadId;
    }

    // --- 2. Import Fungsi Inti Windows ---
    [DllImport("kernel32.dll")]
    private static extern uint WTSGetActiveConsoleSessionId();

    [DllImport("wtsapi32.dll", SetLastError = true)]
    private static extern bool WTSQueryUserToken(uint sessionId, out IntPtr Token);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern bool CreateProcessAsUser(
        IntPtr hToken,
        string lpApplicationName,
        string lpCommandLine,
        IntPtr lpProcessAttributes,
        IntPtr lpThreadAttributes,
        bool bInheritHandles,
        uint dwCreationFlags,
        IntPtr lpEnvironment,
        string lpCurrentDirectory,
        ref STARTUPINFO lpStartupInfo,
        out PROCESS_INFORMATION lpProcessInformation);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hHandle);

    // --- 3. Fungsi Utama Buka Layar ---
    public static void JalankanKeLayarUser(string exePath)
    {
        // Pastikan file exe-nya ada
        if (!File.Exists(exePath)) return;

        // Cari tahu sesi mana yang layarnya sedang menyala
        uint sessionId = WTSGetActiveConsoleSessionId();

        // Jika 0xFFFFFFFF, berarti tidak ada user yang sedang login di layar
        if (sessionId == 0xFFFFFFFF) return;

        IntPtr userToken = IntPtr.Zero;

        try
        {
            // Ambil "KTP" (Token) milik user yang sedang aktif di layar
            if (WTSQueryUserToken(sessionId, out userToken))
            {
                STARTUPINFO si = new STARTUPINFO();
                si.cb = Marshal.SizeOf(si);

                // PENTING: Arahkan wujudnya ke layar utama user
                si.lpDesktop = @"winsta0\default";

                PROCESS_INFORMATION pi = new PROCESS_INFORMATION();

                // PENTING: Set folder kerja ke lokasi exe berada
                string workingDir = Path.GetDirectoryName(exePath);

                // Eksekusi programnya!
                bool result = CreateProcessAsUser(
                    userToken,
                    exePath,
                    null,
                    IntPtr.Zero,
                    IntPtr.Zero,
                    false,
                    0,
                    IntPtr.Zero,
                    workingDir,
                    ref si,
                    out pi
                );

                if (result)
                {
                    // Bersihkan memori jika berhasil
                    CloseHandle(pi.hProcess);
                    CloseHandle(pi.hThread);
                }
            }
        }
        finally
        {
            // Pastikan token selalu ditutup agar tidak bocor memori
            if (userToken != IntPtr.Zero)
            {
                CloseHandle(userToken);
            }
        }
    }
}