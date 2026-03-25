using Microsoft.Win32;
using System;
using System.Runtime.InteropServices;

class ProxyHelper
{
    [DllImport("wininet.dll", SetLastError = true)]
    private static extern bool InternetSetOption(IntPtr hInternet, int dwOption, IntPtr lpBuffer, int dwBufferLength);

    private const int INTERNET_OPTION_SETTINGS_CHANGED = 39;
    private const int INTERNET_OPTION_REFRESH = 37;

    public static void SetProxy(bool enable, string proxy = "127.0.0.1:8080")
    {
        RegistryKey reg = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Internet Settings", true);

        if (enable)
        {
            reg.SetValue("ProxyEnable", 1);
            reg.SetValue("ProxyServer", proxy);
        }
        else
        {
            reg.SetValue("ProxyEnable", 0);
        }

        // Refresh supaya langsung ke-apply
        InternetSetOption(IntPtr.Zero, INTERNET_OPTION_SETTINGS_CHANGED, IntPtr.Zero, 0);
        InternetSetOption(IntPtr.Zero, INTERNET_OPTION_REFRESH, IntPtr.Zero, 0);
    }
}