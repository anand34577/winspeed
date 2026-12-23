using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace WinSpeed.Tests
{
    static class TestSetup
    {
        /// <summary>Keeps the tests (and anything they log) out of the real %APPDATA%\WinSpeed.</summary>
        [ModuleInitializer]
        internal static void UseTempDataFolder()
        {
            Settings.dataDir = Path.Combine(Path.GetTempPath(), "winspeed-tests");
            Directory.CreateDirectory(Settings.dataDir);
        }
    }
}

namespace System.Runtime.CompilerServices
{
    // not part of .NET Framework; the compiler only needs the name
    [AttributeUsage(AttributeTargets.Method)]
    sealed class ModuleInitializerAttribute : Attribute { }
}
