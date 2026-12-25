// Spouštění s Windows a běh na pozadí (Ondřej 2026-12-10, volba 1a): hodnota v HKCU\…\Run jen po zapnutí volby,
// start s --hidden bez okna a bez ikony u hodin. Jedna instance drží místo na pozadí (mutex); další spuštění ji jen ukáže.
using System;
using System.Threading;
using Microsoft.Win32;

namespace PaintBoy.App
{
    static class Autostart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public static string ValueName = "PaintBoy";          // zkouška používá jiné jméno, ať nesahá na skutečné nastavení
        static bool Windows => Environment.OSVersion.Platform == PlatformID.Win32NT;

        public static string Command(string exe) => "\"" + exe + "\" --hidden";

        /// <summary>Zapíše nebo smaže hodnotu v Run (cesta k exe se obnoví při každém startu: přenosná složka se může přesunout).</summary>
        public static bool Apply(bool on, string exe)
        {
            if (!Windows) return false;
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (on) k.SetValue(ValueName, Command(exe));
                    else if (k.GetValue(ValueName) != null) k.DeleteValue(ValueName, false);
                }
                return true;
            }
            catch { return false; }
        }

        public static string Current()
        {
            if (!Windows) return null;
            try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k?.GetValue(ValueName) as string; }
            catch { return null; }
        }
    }

    /// <summary>Jedna instance na pozadí: drží pojmenovaný mutex a čeká na událost „ukaž se“ od dalšího spuštění.</summary>
    static class Resident
    {
        public static string MutexName = @"Local\PaintBoy.Resident", EventName = @"Local\PaintBoy.Show";
        static Mutex mutex;
        static EventWaitHandle showEvent;
        static RegisteredWaitHandle wait;

        public static bool Owner => mutex != null;

        public static bool TryOwn()
        {
            if (mutex != null) return true;
            try
            {
                var m = new Mutex(true, MutexName, out bool created);
                if (!created) { m.Dispose(); return false; }
                mutex = m;
                showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);
                return true;
            }
            catch { mutex = null; return false; }
        }

        /// <summary>Další spuštění: řekne instanci na pozadí, ať se ukáže. False = žádná neběží.</summary>
        public static bool SignalShow()
        {
            try { using (var e = EventWaitHandle.OpenExisting(EventName)) return e.Set(); }
            catch { return false; }
        }

        public static void Listen(Action onShow)
        {
            if (showEvent == null || wait != null) return;
            wait = ThreadPool.RegisterWaitForSingleObject(showEvent, (s, t) => onShow(), null, -1, false);
        }

        public static void Release()
        {
            try { wait?.Unregister(null); } catch { }      // konec programu, Windows po něm uklidí samy
            wait = null;
            try { mutex?.ReleaseMutex(); } catch { }      // zámek drží jiné vlákno nebo už je volný; s koncem procesu zmizí
            mutex?.Dispose(); mutex = null;
            showEvent?.Dispose(); showEvent = null;
        }
    }
}
