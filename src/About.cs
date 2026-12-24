using System.Reflection;
using System.Runtime.Versioning;
[assembly: AssemblyTitle("Port Manager")]
[assembly: AssemblyProduct("Port Manager for GTA V story mode")]
[assembly: AssemblyVersion(Build.Version)]
[assembly: TargetFramework(".NETFramework,Version=v4.8")]

/// <summary>Raise this and "manager" > "version" in ports.json together; a test compares them.</summary>
public static class Build { public const string Version = "0.1"; }
