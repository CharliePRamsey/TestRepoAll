using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

#if DEBUG
[assembly: AssemblyConfiguration("Debug")]
#else
[assembly: AssemblyConfiguration("Releease")]
#endif

[assembly: AssemblyTitle("SG.MSBuild")]
[assembly: AssemblyDescription("Custom MSBuild tasks for Schell Games applications.")]
[assembly: AssemblyCompany("Schell Games LLC")]
[assembly: AssemblyProduct("SG.MSBuild")]
[assembly: AssemblyCopyright("Copyright © Schell Games 2015")]

[assembly: Guid("28c81f68-02a4-49bd-8381-49b59717f51e")]
[assembly: ComVisible(false)]