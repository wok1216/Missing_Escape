using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Batch entry point: -buildTarget WebGL -executeMethod WebQaBuild.Run
// -qaOutputRoot <new absolute directory outside the project>
public static class WebQaBuild
{
    public static void Run()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-qaOutputRoot");
        if (index < 0 || index + 1 >= args.Length || !Path.IsPathRooted(args[index + 1]))
            throw new ArgumentException("Supply an absolute -qaOutputRoot outside the project.");

        string root = Path.GetFullPath(args[index + 1]);
        string project = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).TrimEnd(Path.DirectorySeparatorChar);
        if (root.Equals(project, StringComparison.OrdinalIgnoreCase) ||
            root.StartsWith(project + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("QA output must be outside the project.");
        string output = Path.Combine(root, "WebGL");
        if (Directory.Exists(output))
            throw new IOException("Refusing to overwrite an existing WebGL output: " + output);
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            throw new InvalidOperationException("This Unity editor has no Web build support.");
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            throw new InvalidOperationException("Launch with -buildTarget WebGL so scripts import for the correct platform.");

        string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        if (scenes.Length != 5 || scenes[0] != "Assets/Scenes/HorrorRoom.unity" || scenes.Any(scene => !File.Exists(scene)))
            throw new InvalidOperationException("Expected the five enabled game scenes, starting with HorrorRoom.");

        const string fontPath = "Assets/Resources/Fonts/NanumGothic-Regular.ttf";
        TrueTypeFontImporter fontImporter = AssetImporter.GetAtPath(fontPath) as TrueTypeFontImporter;
        if (fontImporter == null) throw new InvalidOperationException("Bundled Korean font importer is missing.");
        if (!fontImporter.includeFontData || fontImporter.fontTextureCase != FontTextureCase.Dynamic)
        {
            fontImporter.includeFontData = true;
            fontImporter.fontTextureCase = FontTextureCase.Dynamic;
            fontImporter.SaveAndReimport();
        }
        if (!File.Exists("Assets/StreamingAssets/ThirdParty/NanumGothic-OFL.txt"))
            throw new InvalidOperationException("Font redistribution notice is missing.");

        Directory.CreateDirectory(root);
        WebGLCompressionFormat originalCompression = PlayerSettings.WebGL.compressionFormat;
        bool originalFallback = PlayerSettings.WebGL.decompressionFallback;
        bool succeeded = false;
        try
        {
            // First QA build prioritizes simple local HTTP hosting over download size.
            // No server-specific Content-Encoding setup is required for uncompressed files.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            string summary = "Unity: " + Application.unityVersion + "\nVersion: " + PlayerSettings.bundleVersion + "\nResult: " + report.summary.result +
                "\nBytes: " + report.summary.totalSize + "\nDuration: " + report.summary.totalTime +
                "\nScenes:\n" + string.Join("\n", scenes) + "\nBrowser/play verification: not executed\n";
            File.WriteAllText(Path.Combine(root, "build-summary.txt"), summary);
            succeeded = report.summary.result == BuildResult.Succeeded;
            if (!succeeded) throw new InvalidOperationException("Web QA build failed: " + report.summary.result);
            Debug.Log("[WebQaBuild] Build succeeded: " + output + ". Browser QA is still required.");
        }
        finally
        {
            PlayerSettings.WebGL.compressionFormat = originalCompression;
            PlayerSettings.WebGL.decompressionFallback = originalFallback;
            if (!succeeded && Directory.Exists(output)) Directory.Delete(output, true);
        }
    }
}
