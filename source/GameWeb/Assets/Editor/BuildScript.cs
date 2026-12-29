using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tsukikage.EditorTools
{
    public static class BuildScript
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Build/Prepare Scene")]
        public static void PrepareScene()
        {
            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Build] scene prepared");
        }

        /// <summary>渲染 3D 模型预览图（供核对脸部/服装/比例），本质转调 Preview3D。</summary>
        [MenuItem("Build/Preview Models")]
        public static void PreviewModels()
        {
            Preview3D.Run();
        }

        /// <summary>模拟游戏 StageUI 合成（验证描边）+ 待机手臂角度。</summary>
        [MenuItem("Build/Preview Compose")]
        public static void PreviewComposeStage()
        {
            PreviewCompose.Run();
        }

        /// <summary>逐动作穿模检测：锁姿势 + 量骨骼间距 + 批量渲染正视图。</summary>
        [MenuItem("Build/Action Check")]
        public static void ActionCheckAll()
        {
            ActionCheck.Run();
        }

        /// <summary>最小验证：单姿势渲染 + 骨骼/蒙皮诊断。</summary>
        [MenuItem("Build/Quick Pose")]
        public static void QuickPoseRun()
        {
            QuickPose.Run();
        }

        /// <summary>轴向标定：渲 X/Y/Z 三轴对照图。</summary>
        [MenuItem("Build/Axis Probe")]
        public static void AxisProbeRun()
        {
            AxisProbe.Run();
        }

        [MenuItem("Build/Windows")]
        public static void BuildWindows()
        {
            PrepareScene();
            ApplyCommonSettings();
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;

            string outDir = @"D:\galagame\Build_Win_431";
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);
            string exe = Path.Combine(outDir, "月影缘结.exe");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[Build] Windows result: " + report.summary.result + " size=" + report.summary.totalSize);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
            // V4.2.8：随包附带兜底朗读器 TsukiVoice.exe（系统中文语音 + 按声线/情绪调整语速音高）
            string helper = @"D:\galagame\VoiceTool\TsukiVoice\TsukiVoice.exe";
            if (File.Exists(helper))
            {
                File.Copy(helper, Path.Combine(outDir, "TsukiVoice.exe"), true);
                Debug.Log("[Build] TsukiVoice.exe copied");
            }
            else Debug.LogWarning("[Build] TsukiVoice.exe not found: " + helper);
            // V4.2.9：随包附带 edge-tts 运行时（嵌入式 Python + edge_tts + miniaudio + 合成服务脚本）
            string edgeSrc = @"D:\galagame\VoiceTool\EdgeRuntime";
            string edgeDst = Path.Combine(outDir, "EdgeVoice");
            if (Directory.Exists(edgeSrc))
            {
                CopyDir(edgeSrc, edgeDst);
                Debug.Log("[Build] EdgeVoice runtime copied -> " + edgeDst);
            }
            else Debug.LogWarning("[Build] EdgeRuntime not found: " + edgeSrc);
            EditorApplication.Exit(0);
        }

        private static void CopyDir(string src, string dst)
        {
            Directory.CreateDirectory(dst);
            foreach (var f in Directory.GetFiles(src))
            {
                File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
            }
            foreach (var d in Directory.GetDirectories(src))
            {
                string name = Path.GetFileName(d);
                if (name == "__pycache__") continue;
                CopyDir(d, Path.Combine(dst, name));
            }
        }

        private static void ConfigureAndroidTools()
        {
            string root = @"D:\AndroidTools";
            EditorPrefs.SetString("AndroidSDKRoot", Path.Combine(root, "SDK"));
            EditorPrefs.SetString("AndroidNDKRoot", Path.Combine(root, "NDK"));
            EditorPrefs.SetString("AndroidJavaRoot", Path.Combine(root, "OpenJDK"));
            EditorPrefs.SetString("AndroidGradleRoot", Path.Combine(root, "gradle"));

            var t = Type.GetType("UnityEditor.Android.AndroidExternalToolsSettings, UnityEditor.Android.Extensions");
            if (t != null)
            {
                SetStatic(t, "sdkRootPath", Path.Combine(root, "SDK"));
                SetStatic(t, "ndkRootPath", Path.Combine(root, "NDK"));
                SetStatic(t, "jdkRootPath", Path.Combine(root, "OpenJDK"));
                SetStatic(t, "gradlePath", Path.Combine(root, "gradle"));
                var prop = t.GetProperty("ndkRootPath", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                Debug.Log("[Build] ndkRootPath now = " + (prop != null ? "" + prop.GetValue(null) : "?"));
            }
            Debug.Log("[Build] Android tools configured: " + root);
        }

        private static void SetStatic(Type t, string name, string value)
        {
            var p = t.GetProperty(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (p != null && p.CanWrite)
            {
                try { p.SetValue(null, value); }
                catch (Exception e) { Debug.LogWarning("[Build] set " + name + " failed: " + e.Message); }
            }
        }

        [MenuItem("Build/Android")]
        public static void BuildAndroid()
        {
            ConfigureAndroidTools();
            PrepareScene();
            ApplyCommonSettings();
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.tsukikage.enmusubi");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.bundleVersionCode = 431;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.Mono2x);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;

            string outDir = @"D:\galagame\Build_Android_431";
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);
            string apk = Path.Combine(outDir, "月影缘结.apk");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = apk,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[Build] Android result: " + report.summary.result + " size=" + report.summary.totalSize);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
            EditorApplication.Exit(0);
        }

        // 仅用于本机 x86_64 模拟器实机验证；发布包仍使用 ARMv7 / ARM64。
        [MenuItem("Build/Android x86_64 Test")]
        public static void BuildAndroidX64Test()
        {
            ConfigureAndroidTools();
            PrepareScene();
            ApplyCommonSettings();
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.tsukikage.enmusubi");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.bundleVersionCode = 426;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.Mono2x);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.X86_64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;

            string outDir = @"D:\galagame\Build_Android_x64test";
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);
            string apk = Path.Combine(outDir, "月影缘结-x64test.apk");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = apk,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[Build] Android x64 test result: " + report.summary.result + " size=" + report.summary.totalSize);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
            EditorApplication.Exit(0);
        }

        [MenuItem("Build/Android ARM64 IL2CPP")]
        public static void BuildAndroidArm64()
        {
            ConfigureAndroidTools();
            PrepareScene();
            ApplyCommonSettings();
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.tsukikage.enmusubi");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.bundleVersionCode = 431;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;

            string outDir = @"D:\galagame\Build_Android_arm64_431";
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);
            string apk = Path.Combine(outDir, "月影缘结-arm64.apk");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = apk,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[Build] Android ARM64 result: " + report.summary.result + " size=" + report.summary.totalSize);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
            EditorApplication.Exit(0);
        }

        [MenuItem("Build/WebGL")]
        public static void BuildWebGL()
        {
            PrepareScene();
            ApplyCommonSettings();
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.WebGL, ScriptingImplementation.IL2CPP);
            // Brotli 压缩 + JS 解压兜底：体积约减半，且任何静态服务器（不配置 Content-Encoding）都能直接跑。
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;

            string outDir = @"D:\galagame\Build_WebGL_431";
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[Build] WebGL result: " + report.summary.result + " size=" + report.summary.totalSize);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
            EditorApplication.Exit(0);
        }

        private static void ApplyCommonSettings()
        {
            PlayerSettings.companyName = "Tsukikage Studio";
            PlayerSettings.productName = "月影缘结";
            PlayerSettings.bundleVersion = "4.3.1";
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            QualitySettings.vSyncCount = 1;
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowFullscreenSwitch = true;
        }
    }
}

