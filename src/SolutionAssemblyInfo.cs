using System.Reflection;
using System.Runtime.InteropServices;

#if DEBUG

[assembly: AssemblyConfiguration("Debug")]
[assembly: AssemblyDescription("Debug build")]
#else
[assembly: AssemblyConfiguration("Release")]
[assembly: AssemblyDescription("Release build")]
#endif

[assembly: AssemblyTitle("TrapShack Shell")]
[assembly: AssemblyCompany("TrapShack")]
[assembly: AssemblyProduct("TrapShack Shell")]
[assembly: AssemblyCopyright("The MIT License (MIT)")]
[assembly: AssemblyTrademark("")]
[assembly: AssemblyCulture("")]
[assembly: ComVisible(false)]
[assembly: AssemblyVersion("1.0.1")]
[assembly: AssemblyFileVersion("1.0.1")]
[assembly: AssemblyInformationalVersion("1.0.1")]
