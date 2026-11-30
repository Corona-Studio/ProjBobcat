using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using ProjBobcat.Class.Model;
using ProjBobcat.DefaultComponent.Launch.GameCore;
using BobcatFileInfo = ProjBobcat.Class.Model.FileInfo;

namespace ProjBobcat.Tests.ClassOrientedTests;

[TestClass]
public sealed class NativeExtractionTests
{
    private static string CreateNativeJar(string rootDir, string relativeLibPath, params (string EntryName, string Content)[] entries)
    {
        var fullPath = Path.Combine(rootDir, "libraries", relativeLibPath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        using var fs = File.Create(fullPath);
        using var archive = new ZipArchive(fs, ZipArchiveMode.Create);
        foreach (var (entryName, content) in entries)
        {
            var entry = archive.CreateEntry(entryName);
            if (entryName.EndsWith('/')) continue;
            using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
            writer.Write(content);
        }

        return relativeLibPath;
    }

    [TestMethod]
    public async Task ExtractsLwjgl3NestedNativesFlatAndSkipsMetadata()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "bobcat-natives-" + Guid.NewGuid().ToString("N"));
        var nativeRoot = Path.Combine(tempRoot, "natives");
        try
        {
            var jarPath = CreateNativeJar(
                tempRoot,
                "org/lwjgl/lwjgl/3.3.3/lwjgl-3.3.3-natives-linux-arm64.jar",
                ("META-INF/", ""),
                ("META-INF/MANIFEST.MF", "Manifest-Version: 1.0"),
                ("META-INF/versions/9/module-info.class", "bytecode"),
                ("linux/", ""),
                ("linux/arm64/org/lwjgl/liblwjgl.so", "arm64-lwjgl-so"),
                ("linux/arm64/org/lwjgl/liblwjgl.so.sha1", "deadbeef"),
                ("linux/arm64/org/lwjgl/liblwjgl.so.git", "commit"),
                ("linux/arm64/org/lwjgl/glfw/libglfw.so", "arm64-glfw-so"));

            var natives = new List<NativeFileInfo>
            {
                new()
                {
                    // MC 1.19+ manifests omit the extract block completely.
                    Extract = null,
                    FileInfo = new BobcatFileInfo { Path = jarPath }
                }
            };

            await DefaultGameCore.ExtractNativesAsync(tempRoot, nativeRoot, natives, Architecture.Arm64);

            Assert.IsTrue(File.Exists(Path.Combine(nativeRoot, "liblwjgl.so")));
            Assert.IsTrue(File.Exists(Path.Combine(nativeRoot, "libglfw.so")));
            Assert.AreEqual("arm64-lwjgl-so", await File.ReadAllTextAsync(Path.Combine(nativeRoot, "liblwjgl.so")));
            Assert.AreEqual("arm64-glfw-so", await File.ReadAllTextAsync(Path.Combine(nativeRoot, "libglfw.so")));

            // No nested subdirectories or metadata files should be left in java.library.path.
            Assert.IsEmpty(Directory.GetDirectories(nativeRoot));
            CollectionAssert.AreEquivalent(
                new[] { "liblwjgl.so", "libglfw.so" },
                Directory.GetFiles(nativeRoot).Select(Path.GetFileName).ToArray());
        }
        finally
        {
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }
    }

    [TestMethod]
    public async Task SkipsMismatchedArchitectureSubdirectoriesAndHonorsExcludes()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "bobcat-natives-" + Guid.NewGuid().ToString("N"));
        var nativeRoot = Path.Combine(tempRoot, "natives");
        try
        {
            var jarPath = CreateNativeJar(
                tempRoot,
                "org/lwjgl/lwjgl/3.3.3/lwjgl-3.3.3-multi.jar",
                ("windows/x64/org/lwjgl/lwjgl.dll", "x64-dll"),
                ("windows/arm64/org/lwjgl/lwjgl.dll", "arm64-dll"),
                ("excluded/ignored.dll", "ignored"),
                ("legacy_root.so", "legacy-so"));

            var natives = new List<NativeFileInfo>
            {
                new()
                {
                    Extract = new Extract { Exclude = ["excluded/"] },
                    FileInfo = new BobcatFileInfo { Path = jarPath }
                }
            };

            await DefaultGameCore.ExtractNativesAsync(tempRoot, nativeRoot, natives, Architecture.X64);

            Assert.AreEqual("x64-dll", await File.ReadAllTextAsync(Path.Combine(nativeRoot, "lwjgl.dll")));
            Assert.AreEqual("legacy-so", await File.ReadAllTextAsync(Path.Combine(nativeRoot, "legacy_root.so")));
            Assert.IsFalse(File.Exists(Path.Combine(nativeRoot, "ignored.dll")));
        }
        finally
        {
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }
    }

    [TestMethod]
    public async Task OverwritesExistingFilesCleanlyAndPreventsPathTraversal()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "bobcat-natives-" + Guid.NewGuid().ToString("N"));
        var nativeRoot = Path.Combine(tempRoot, "natives");
        try
        {
            Directory.CreateDirectory(nativeRoot);
            await File.WriteAllTextAsync(Path.Combine(nativeRoot, "liblwjgl.so"), "much-longer-stale-binary-content");

            var jarPath = CreateNativeJar(
                tempRoot,
                "org/lwjgl/lwjgl/3.3.3/lwjgl-3.3.3-natives-linux-arm64.jar",
                ("linux/arm64/org/lwjgl/liblwjgl.so", "short"),
                ("../../escaped.so", "safe"));

            var natives = new List<NativeFileInfo>
            {
                new() { FileInfo = new BobcatFileInfo { Path = jarPath } }
            };

            await DefaultGameCore.ExtractNativesAsync(tempRoot, nativeRoot, natives, Architecture.Arm64);

            Assert.AreEqual("short", await File.ReadAllTextAsync(Path.Combine(nativeRoot, "liblwjgl.so")));
            Assert.IsTrue(File.Exists(Path.Combine(nativeRoot, "escaped.so")));
            Assert.IsFalse(File.Exists(Path.Combine(tempRoot, "escaped.so")));
        }
        finally
        {
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }
    }
}
