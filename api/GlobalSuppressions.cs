using System.Diagnostics.CodeAnalysis;

// Shared by all API projects through Directory.Build.targets.
[assembly: SuppressMessage("Style", "IDE0130", Justification = "Namespaces follow projects, independently of source folders.")]
[assembly: SuppressMessage("Style", "IDE0305", Justification = "Explicit collection conversions are allowed across API projects.")]
