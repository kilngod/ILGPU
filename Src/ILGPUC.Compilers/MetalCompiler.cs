// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: MetalCompiler.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

namespace ILGPUC.Compilers;

/// <summary>
/// Compiler wrapper for Apple Metal, using <c>xcrun metal</c> to compile Metal Shading
/// Language source to an intermediate <c>.air</c> file and then linking it into a
/// <c>.metallib</c> Metal library.
/// </summary>
/// <remarks>
/// Initializes a new <see cref="MetalCompiler"/> with a custom <c>xcrun</c> path and
/// SDK name.
/// </remarks>
/// <param name="xcrunPath">The absolute path to the <c>xcrun</c> tool.</param>
/// <param name="sdk">
/// The Apple SDK name to pass to <c>xcrun -sdk</c> (e.g. <c>macosx</c> or
/// <c>iphoneos</c>).
/// </param>
public sealed class MetalCompiler(
    string xcrunPath = MetalCompiler.DefaultXcrunPath,
    string sdk = MetalCompiler.DefaultSdk) : CompilerBase(xcrunPath)
{
    private const string DefaultXcrunPath = "/usr/bin/xcrun";
    private const string DefaultSdk = "macosx";
    private string? _developerDirectory;

    /// <inheritdoc/>
    public override CompilationTarget Target => CompilationTarget.Metal;

    /// <inheritdoc/>
    protected override ToolchainComponent[] GetToolchainComponents()
    {
        ToolchainComponent[]? lastComponents = null;
        foreach (var developerDirectory in GetDeveloperDirectories())
        {
            var environment = CreateDeveloperEnvironment(developerDirectory);
            ToolchainComponent[] components =
            [
                CheckTool(
                    "xcrun",
                    ExecutablePath,
                    "--version",
                    environment: environment),
                CheckTool(
                    "metal",
                    ExecutablePath,
                    $"-sdk {sdk} metal --version",
                    environment: environment),
                CheckTool(
                    "metallib",
                    ExecutablePath,
                    $"-sdk {sdk} metallib --version",
                    environment: environment),
            ];

            lastComponents = components;
            if (components.All(component => component.Available))
            {
                _developerDirectory = developerDirectory;
                return components;
            }
        }

        return lastComponents ?? [];
    }

    /// <summary>
    /// Compiles the Metal source code in <paramref name="request"/> in two steps:
    /// first to an intermediate <c>.air</c> file, then linked into a <c>.metallib</c>,
    /// which is returned as a base-64-encoded string on success.
    /// </summary>
    /// <param name="request">
    /// The compilation request containing source and options.
    /// </param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A <see cref="CompilationResult"/> describing the outcome.</returns>
    public override async Task<CompilationResult> CompileAsync(
        CompileRequest request,
        CancellationToken ct)
    {
        var tempDir = CreateTempDirectory();
        try
        {
            var inputFile = Path.Combine(tempDir, "input.metal");
            await File.WriteAllTextAsync(inputFile, request.SourceCode, ct)
                .ConfigureAwait(false);

            var airFile = Path.Combine(tempDir, "output.air");
            var optFlag = $"-O{(int)request.OptimizationLevel}";
            var includes = BuildIncludeArgs(request);
            var directives = BuildDirectiveArgs(request);

            // Step 1: .metal -> .air
            // Metal's `metal` driver is a clang-derived front-end and accepts
            // the standard -O<N> flag spelling.
            var compileArgs =
                $"-sdk {sdk} metal -c \"{inputFile}\" -o \"{airFile}\"" +
                $" {optFlag}{includes}{directives}";
            var (exitCode, stdout, stderr) = await RunProcessAsync(
                ExecutablePath,
                compileArgs,
                tempDir,
                ct,
                CreateDeveloperEnvironment(_developerDirectory)).ConfigureAwait(false);

            if (exitCode != 0)
            {
                return new CompilationResult
                {
                    Success = false,
                    StdOut = stdout,
                    StdErr = stderr,
                    ExitCode = exitCode,
                    Target = CompilationTarget.Metal,
                    OutputType = request.OutputType,
                };
            }

            // Step 2: .air -> .metallib
            var metalLibFile = Path.Combine(tempDir, "output.metallib");
            var linkArgs = $"-sdk {sdk} metallib \"{airFile}\" -o \"{metalLibFile}\"";
            var (linkExitCode, linkStdout, linkStderr) = await RunProcessAsync(
                ExecutablePath,
                linkArgs,
                tempDir,
                ct,
                CreateDeveloperEnvironment(_developerDirectory)).ConfigureAwait(false);

            var combinedStdout = stdout + linkStdout;
            var combinedStderr = stderr + linkStderr;

            if (linkExitCode != 0)
            {
                return new CompilationResult
                {
                    Success = false,
                    StdOut = combinedStdout,
                    StdErr = combinedStderr,
                    ExitCode = linkExitCode,
                    Target = CompilationTarget.Metal,
                    OutputType = request.OutputType,
                };
            }

            var output = Base64EncodeFile(metalLibFile);

            return new CompilationResult
            {
                Success = true,
                Output = output,
                StdOut = combinedStdout,
                StdErr = combinedStderr,
                ExitCode = 0,
                Target = CompilationTarget.Metal,
                OutputType = request.OutputType,
            };
        }
        finally
        {
            CleanupTempDirectory(tempDir);
        }
    }

    /// <summary>
    /// Returns the Metal compiler version by invoking
    /// <c>xcrun -sdk &lt;sdk&gt; metal --version</c>, or <c>null</c> if unavailable.
    /// </summary>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>
    /// The first line of the Metal compiler version output, or <c>null</c>.
    /// </returns>
    public override async Task<string?> GetVersionAsync(CancellationToken ct)
    {
        if (!IsAvailable)
            return null;

        try
        {
            var (_, stdout, _) = await RunProcessAsync(
                ExecutablePath,
                $"-sdk {sdk} metal --version",
                workingDirectory: null,
                ct,
                CreateDeveloperEnvironment(_developerDirectory)).ConfigureAwait(false);
            return stdout.Trim().Split('\n')[0];
        }
        catch
        {
            return null;
        }
    }

    private IEnumerable<string?> GetDeveloperDirectories()
    {
        if (!OperatingSystem.IsMacOS())
            return [null];

        var candidates = new List<string?>();
        var configured = Environment.GetEnvironmentVariable("DEVELOPER_DIR");
        if (!string.IsNullOrWhiteSpace(configured))
            candidates.Add(configured);

        // Null tells xcrun to use the developer directory selected by
        // xcode-select. This is the normal and fastest path.
        candidates.Add(null);

        foreach (var root in GetXcodeRoots())
        {
            try
            {
                candidates.AddRange(
                    Directory.GetDirectories(root, "Xcode*.app")
                        .Select(path => Path.Combine(path, "Contents", "Developer"))
                        .Where(Directory.Exists)
                        .OrderByDescending(GetXcodeVersion)
                        .ThenBy(path => path, StringComparer.Ordinal));
            }
            catch (IOException)
            {
                // An unavailable applications directory is not a toolchain failure.
            }
            catch (UnauthorizedAccessException)
            {
                // An unreadable applications directory is not a toolchain failure.
            }
        }

        return candidates
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    private static IEnumerable<string> GetXcodeRoots()
    {
        yield return "/Applications";

        var userApplications = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Applications");
        if (Directory.Exists(userApplications))
            yield return userApplications;
    }

    private static Version GetXcodeVersion(string developerDirectory)
    {
        var appName = Directory.GetParent(developerDirectory)?.Parent?.Name;
        if (appName is null || !appName.StartsWith("Xcode", StringComparison.Ordinal))
            return new Version(0, 0);

        var versionText = appName["Xcode".Length..];
        if (versionText.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
            versionText = versionText[..^4];
        if (versionText.StartsWith(".", StringComparison.Ordinal))
            versionText = versionText[1..];

        return Version.TryParse(versionText, out var version)
            ? version
            : new Version(0, 0);
    }

    private static IReadOnlyDictionary<string, string>? CreateDeveloperEnvironment(
        string? developerDirectory) => developerDirectory is null
            ? null
            : new Dictionary<string, string>
            {
                ["DEVELOPER_DIR"] = developerDirectory,
            };
}
