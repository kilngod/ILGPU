using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using System.Threading;

namespace ILGPUC.Extensions;

#pragma warning disable CA1515 // Public contract for external build-time targets.
/// <summary>Build-time launch metadata from the canonical Roslyn analysis.</summary>
/// <param name="Method">The resolved closed kernel method.</param>
/// <param name="KernelName">The generated class stem selected by the common rewriter.</param>
/// <param name="IsGrouped">Whether the source specifies an explicit kernel configuration.</param>
/// <param name="HasKernelIndex">Whether the source forwards the grouped logical index.</param>
/// <param name="ParameterTypeNames">C# launch-side type names, excluding the index.</param>
public sealed record BuildKernelRequest(MethodInfo Method, string KernelName,
    bool IsGrouped, bool HasKernelIndex, IReadOnlyList<string> ParameterTypeNames);

/// <summary>Emits a target-owned compiled artifact, registration and launcher for a canonical launch site.</summary>
/// <remarks>Explicit trusted build extension. Unsupported inputs must fail; no runtime compiler is implied.</remarks>
public interface IBuildKernelSupplement
{
    /// <summary>Stable namespaced provider identity.</summary>
    string Id { get; }
    /// <summary>Returns generated C# using the shared rewriter's Launch signature and class name.</summary>
    string Generate(BuildKernelRequest request, CancellationToken cancellationToken);
}

internal static class BuildKernelSupplementLoader
{
    internal static IBuildKernelSupplement Load(string assemblyPath, string typeName)
    {
        string path = Path.GetFullPath(assemblyPath);
        var resolver = new AssemblyDependencyResolver(path);
        AssemblyLoadContext.Default.Resolving += (_, name) =>
        {
            string? dependency = resolver.ResolveAssemblyToPath(name);
            dependency ??= Path.Combine(Path.GetDirectoryName(path)!, name.Name + ".dll");
            return File.Exists(dependency) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(dependency) : null;
        };
        var type = AssemblyLoadContext.Default.LoadFromAssemblyPath(path).GetType(typeName, throwOnError: true)!;
        if (Activator.CreateInstance(type) is not IBuildKernelSupplement supplement || string.IsNullOrWhiteSpace(supplement.Id))
            throw new ArgumentException("The configured type must implement IBuildKernelSupplement with a nonempty identity.");
        return supplement;
    }
}
