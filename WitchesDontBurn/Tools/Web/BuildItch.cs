// Copy to Assets/Editor in an isolated Web project only, after platform setup.
// Start Unity with -batchmode -buildTarget WebGL -projectPath ... -executeMethod BuildItch.Run
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class BuildItch
{
    public static void Run()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL)
            || EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            throw new InvalidOperationException("Web build support or target missing.");
        if (File.Exists("Assets/RunFlow.cs") || Directory.Exists("WebCandidate"))
            throw new InvalidOperationException("Use a clean copy and a new output folder.");
        string[] scenes = { "Assets/Scenes/StartMenu.unity", "Assets/Player/playerTest.unity" };
        foreach (string scene in scenes) if (!File.Exists(scene)) throw new FileNotFoundException(scene);
        var version = PlayerSettings.bundleVersion;
        var compression = PlayerSettings.WebGL.compressionFormat;
        var fallback = PlayerSettings.WebGL.decompressionFallback;
        var template = PlayerSettings.WebGL.template;
        var width = PlayerSettings.defaultWebScreenWidth;
        var height = PlayerSettings.defaultWebScreenHeight;
        BuildReport report;
        try
        {
            PlayerSettings.bundleVersion = "1.1.4-rc1";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.template = "APPLICATION:Default";
            PlayerSettings.defaultWebScreenWidth = 960;
            PlayerSettings.defaultWebScreenHeight = 540;
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes, locationPathName = "WebCandidate", target = BuildTarget.WebGL,
                extraScriptingDefines = new[] { "PATROL_TOUCH" }
            });
        }
        finally
        {
            PlayerSettings.bundleVersion = version;
            PlayerSettings.WebGL.template = template;
            PlayerSettings.WebGL.compressionFormat = compression;
            PlayerSettings.WebGL.decompressionFallback = fallback;
            PlayerSettings.defaultWebScreenWidth = width;
            PlayerSettings.defaultWebScreenHeight = height;
        }
        if (report.summary.result != BuildResult.Succeeded || !File.Exists("WebCandidate/index.html"))
            throw new InvalidOperationException("Web build failed. Check player and sound bank logs.");
        EditorApplication.Exit(0);
    }
}