using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SurvivalTerminal.Editor
{
    /// <summary>
    /// Headless CI build entrypoints invoked by GitHub Actions (-executeMethod)
    /// to auto-configure URP, generate Dev_HD2D_Sandbox, and export WebGL or Android APK.
    /// </summary>
    public static class CIBuildPipeline
    {
        private const string SettingsRoot = "Assets/_Project/Settings";
        private const string RendererAssetPath = SettingsRoot + "/URP_HD2D_Renderer.asset";
        private const string PipelineAssetPath = SettingsRoot + "/URP_HD2D_Asset.asset";
        private const string SandboxScenePath = "Assets/_Project/Scenes/Dev_HD2D_Sandbox.unity";
        private const string WebGLOutputPath = "Builds/WebGL";
        private const string AndroidApkPath = "Builds/Android/SurvivalTerminal.apk";

        [MenuItem("Survival Terminal/CI: Configure URP Pipeline (Mobile)", priority = 40)]
        public static void ConfigureURPForMobileMenu()
        {
            EnsureURPPipelineConfigured(isMobileTarget: true);
        }

        public static void EnsureURPPipelineConfigured(bool isMobileTarget)
        {
            EnsureFolder(SettingsRoot);

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererAssetPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssignPostProcessData(rendererData);
                AssetDatabase.CreateAsset(rendererData, RendererAssetPath);
            }
            else
            {
                AssignPostProcessData(rendererData);
            }
            var rendererSO = new SerializedObject(rendererData);
            SetIntIfExists(rendererSO, "m_DepthPrimingMode", 0); // Disabled for WebGL/mobile compatibility
            rendererSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rendererData);

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineAssetPath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, PipelineAssetPath);
            }

            // Public URP Asset properties
            urpAsset.supportsHDR = true;
            urpAsset.supportsCameraDepthTexture = true;
            urpAsset.supportsCameraOpaqueTexture = true;
            urpAsset.shadowDistance = 50f;
            urpAsset.shadowCascadeCount = 2;
            urpAsset.maxAdditionalLightsCount = 8;
            urpAsset.msaaSampleCount = 1;
            urpAsset.useSRPBatcher = true;

            // Shadow & lighting fields exposed through SerializedObject for URP 14/17 compatibility
            var urpSO = new SerializedObject(urpAsset);
            SetBoolIfExists(urpSO, "m_MainLightShadowsSupported", true);
            SetIntIfExists(urpSO, "m_MainLightShadowmapResolution", isMobileTarget ? 1024 : 2048);
            SetIntIfExists(urpSO, "m_AdditionalLightsRenderingMode", 1); // PerPixel
            SetBoolIfExists(urpSO, "m_AdditionalLightShadowsSupported", !isMobileTarget);
            SetIntIfExists(urpSO, "m_AdditionalLightsShadowmapResolution", 1024);
            SetBoolIfExists(urpSO, "m_SoftShadowsSupported", true);
            urpSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urpAsset);

            // Bind URP asset to GraphicsSettings and every QualitySettings level
#if UNITY_6000_0_OR_NEWER
            GraphicsSettings.defaultRenderPipeline = urpAsset;
#else
            GraphicsSettings.renderPipelineAsset = urpAsset;
#endif
            int originalLevel = QualitySettings.GetQualityLevel();
            string[] names = QualitySettings.names;
            for (int i = 0; i < names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, applyExpensiveChanges: false);
                QualitySettings.renderPipeline = urpAsset;
            }
            if (names.Length > 0)
            {
                QualitySettings.SetQualityLevel(Mathf.Clamp(originalLevel, 0, names.Length - 1), applyExpensiveChanges: false);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[CIBuild] URP pipeline configured (mobile={isMobileTarget}) at {PipelineAssetPath}");
        }

        public static void BuildWebGL()
        {
            Debug.Log("[CIBuild] Starting Unity WebGL build...");
            PlayerSettings.colorSpace = ColorSpace.Linear;
            EnsureURPPipelineConfigured(isMobileTarget: true);
            M0SandboxSceneBuilder.BuildSandboxScene(mobileFriendlyPostProcess: true);
            RegisterSandboxSceneInBuildSettings();

            PlayerSettings.companyName = "SurvivalTerminal";
            PlayerSettings.productName = "Survival Terminal";
            PlayerSettings.bundleVersion = "0.4.0-anim";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.template = "PROJECT:SurvivalMobile";
#if UNITY_6000_0_OR_NEWER
            UnityEditor.WebGL.UserBuildSettings.codeOptimization = UnityEditor.WebGL.WasmCodeOptimization.BuildTimes;
#endif

            Directory.CreateDirectory(WebGLOutputPath);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { SandboxScenePath },
                locationPathName = WebGLOutputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            ExecuteBuild(options, "WebGL");
        }

        public static void BuildAndroid()
        {
            Debug.Log("[CIBuild] Starting Unity Android APK build...");
            PlayerSettings.colorSpace = ColorSpace.Linear;
            EnsureURPPipelineConfigured(isMobileTarget: true);
            M0SandboxSceneBuilder.BuildSandboxScene(mobileFriendlyPostProcess: true);
            RegisterSandboxSceneInBuildSettings();

            PlayerSettings.companyName = "SurvivalTerminal";
            PlayerSettings.productName = "Survival Terminal";
            PlayerSettings.bundleVersion = "0.4.0-anim";

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.survivalterminal.game");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildType = AndroidBuildType.Release;

            string androidDir = Path.GetDirectoryName(AndroidApkPath);
            if (!string.IsNullOrEmpty(androidDir))
            {
                Directory.CreateDirectory(androidDir);
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { SandboxScenePath },
                locationPathName = AndroidApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            ExecuteBuild(options, "Android APK");
        }

        private static void RegisterSandboxSceneInBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SandboxScenePath, enabled: true)
            };
        }

        private static void ExecuteBuild(BuildPlayerOptions options, string label)
        {
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log(
                $"[CIBuild] {label} finished with result={summary.result}, " +
                $"errors={summary.totalErrors}, warnings={summary.totalWarnings}, " +
                $"size={summary.totalSize / (1024f * 1024f):F2} MB, time={summary.totalTime.TotalSeconds:F1}s");

            if (summary.result != BuildResult.Succeeded)
            {
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }

        private static void AssignPostProcessData(UniversalRendererData rendererData)
        {
            string[] guids = AssetDatabase.FindAssets("t:PostProcessData");
            if (guids == null || guids.Length == 0)
            {
                Debug.LogWarning("[CIBuild] No PostProcessData asset found in project.");
                return;
            }

            var ppData = AssetDatabase.LoadAssetAtPath<PostProcessData>(AssetDatabase.GUIDToAssetPath(guids[0]));
            if (ppData == null)
            {
                return;
            }

            var rendererSO = new SerializedObject(rendererData);
            SerializedProperty prop = rendererSO.FindProperty("postProcessData");
            if (prop != null)
            {
                prop.objectReferenceValue = ppData;
                rendererSO.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetBoolIfExists(SerializedObject so, string propName, bool value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null && prop.propertyType == SerializedPropertyType.Boolean)
            {
                prop.boolValue = value;
            }
        }

        private static void SetIntIfExists(SerializedObject so, string propName, int value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null && (prop.propertyType == SerializedPropertyType.Integer || prop.propertyType == SerializedPropertyType.Enum))
            {
                prop.intValue = value;
            }
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
            string name = Path.GetFileName(folderPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
