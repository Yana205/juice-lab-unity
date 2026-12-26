using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace JuiceLab.EditorTools
{
    /// <summary>
    /// Juice Lab ▸ Build: a WebGL build (a static site: host it on Vercel, itch.io or any file server) and an
    /// Android build (an APK to put on a phone).
    /// Batch mode: Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod JuiceLab.EditorTools.Build.WebGLFromCommandLine
    /// </summary>
    public static class Build
    {
        public const string WebOutput = "Builds/WebGL";
        public const string AndroidOutput = "Builds/Android/JuiceLab.apk";

        [MenuItem("Juice Lab/Build/WebGL (static site)", priority = 200)]
        public static void WebGLFromMenu() => WebGL();

        [MenuItem("Juice Lab/Build/Android (APK)", priority = 201)]
        public static void AndroidFromMenu() => Android();

        public static void WebGLFromCommandLine() => EditorApplication.Exit(WebGL() ? 0 : 1);

        public static void AndroidFromCommandLine() => EditorApplication.Exit(Android() ? 0 : 1);

        static bool WebGL()
        {
            // Gzip with a fallback that unpacks in the page, so it runs on hosts that cannot set response headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.template = "PROJECT:JuiceLab";
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
            EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC; // the textures a phone GPU reads directly
            return Run(BuildTarget.WebGL, WebOutput);
        }

        static bool Android()
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.High);
            EditorUserBuildSettings.buildAppBundle = false;
            return Run(BuildTarget.Android, AndroidOutput);
        }

        static bool Run(BuildTarget target, string output)
        {
            Common();
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = target,
                options = BuildOptions.None,
            });
            BuildSummary summary = report.summary;
            Debug.Log($"{target} build {summary.result}: {summary.totalSize / (1024f * 1024f):0.0} MB in {output}, {summary.totalErrors} errors, {summary.totalTime.TotalSeconds:0} s.");
            return summary.result == BuildResult.Succeeded;
        }

        /// <summary>Settings both builds share. They are stored in ProjectSettings, so they persist.</summary>
        static void Common()
        {
            PlayerSettings.productName = "Juice Lab";
            PlayerSettings.companyName = "YanaIfraimov";
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        }
    }
}
