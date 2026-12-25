using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TF
{
    public static class TFSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Tank Flippers/Setup Project")]
        public static void SetupProject()
        {
            Log("Setup start");
            EnsureFonts();
            ImportTMP();
            PlayerSettingsSetup();
            LayersSetup();
            RendererSetup();
            ShaderRefs();
            NetPrefabs.Create();
            SceneSetup();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Log("Setup done");
        }

        static void Log(string s) => Debug.Log("[TFSetup] " + s);

        // ------------------------------------------------------------------ fonts
        /// <summary>The Segoe UI fonts are Windows system fonts and may not be redistributed, so they are not in git.
        /// They are copied from the local Windows font folder; without them the UI falls back to Changa One.</summary>
        /// <summary>A build throws every camera effect out that no volume profile uses. The photo mode makes its profile while the game runs, so
        /// this one, which nothing else needs, says: keep blur and film grain.</summary>
        static void EnsurePhotoLook()
        {
            const string path = "Assets/TankFlippers/Resources/Materials/PhotoLook.asset";
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(path) != null) return;
            var p = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
            var dof = p.Add<UnityEngine.Rendering.Universal.DepthOfField>();
            dof.name = "DepthOfField";
            dof.mode.Override(UnityEngine.Rendering.Universal.DepthOfFieldMode.Bokeh);
            var grain = p.Add<UnityEngine.Rendering.Universal.FilmGrain>();
            grain.name = "FilmGrain";
            grain.intensity.Override(0.3f);
            AssetDatabase.AddObjectToAsset(dof, p);
            AssetDatabase.AddObjectToAsset(grain, p);
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
        }

        public static void EnsureFonts()
        {
            const string dir = "Assets/TankFlippers/Resources/Fonts";
            Directory.CreateDirectory(dir);
            bool any = false;
            var sources = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.Fonts),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "Fonts")
            };
            foreach (var f in new[] { "seguibl.ttf", "seguisb.ttf", "seguisym.ttf" })
            {
                var dst = Path.Combine(dir, f);
                if (File.Exists(dst)) continue;
                var src = sources.Select(d => Path.Combine(d, f)).FirstOrDefault(File.Exists);
                if (src != null)
                {
                    File.Copy(src, dst);
                    any = true;
                    Log("Copied system font " + f);
                }
                else Debug.LogWarning("[TFSetup] System font " + f + " not found - UI will use the fallback font");
            }
            if (any) AssetDatabase.Refresh();
        }

        // ------------------------------------------------------------------ TMP
        public static void ImportTMP()
        {
            if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            {
                Log("TMP already imported");
                return;
            }
            var dirs = Directory.GetDirectories("Library/PackageCache", "com.unity.ugui*");
            foreach (var d in dirs)
            {
                var pkg = Directory.GetFiles(d, "TMP Essential Resources.unitypackage", SearchOption.AllDirectories).FirstOrDefault();
                if (pkg != null)
                {
                    Log("Importing " + pkg);
                    AssetDatabase.ImportPackage(pkg, false);
                    AssetDatabase.Refresh();
                    return;
                }
            }
            Debug.LogWarning("[TFSetup] TMP essentials package not found");
        }

        // ------------------------------------------------------------------ player settings
        static void PlayerSettingsSetup()
        {
            PlayerSettings.companyName = "Tank Flippers Crew";
            PlayerSettings.productName = "Tank Flippers";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.usePlayerLog = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SplashScreen.show = false;
            Log("Player settings applied");
        }

        // ------------------------------------------------------------------ layers
        static void LayersSetup()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            string[] names = { null, null, null, null, null, null, null, null, "Glass", "Water", "Player", "Fish", "Prop", "ViewModel",
                "Interact", "LocalPlayer" };
            for (int i = 8; i < names.Length; i++) layers.GetArrayElementAtIndex(i).stringValue = names[i];
            tm.ApplyModifiedPropertiesWithoutUndo();
            // physics: fish/water don't collide with players; viewmodel collides with nothing
            for (int i = 0; i < 32; i++)
            {
                Physics.IgnoreLayerCollision(13, i, true);
                Physics.IgnoreLayerCollision(9, i, true);
                Physics.IgnoreLayerCollision(11, i, true);
            }
            Log("Layers set");
        }

        // ------------------------------------------------------------------ URP renderer + outline
        static void RendererSetup()
        {
            var rpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            if (rpAsset == null || rd == null) { Debug.LogError("[TFSetup] URP assets not found"); return; }

            // make PC the active pipeline for every quality level
            GraphicsSettings.defaultRenderPipeline = rpAsset;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = rpAsset;
            }
            QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1, false);

            var so = new SerializedObject(rpAsset);
            Set(so, "m_MSAA", 4);
            Set(so, "m_RequireDepthTexture", 1);
            Set(so, "m_RequireOpaqueTexture", 0);
            Set(so, "m_ShadowDistance", 35f);
            Set(so, "m_ShadowCascadeCount", 2);
            Set(so, "m_MainLightShadowmapResolution", 2048);
            Set(so, "m_AdditionalLightsRenderingMode", 1);
            Set(so, "m_AdditionalLightsPerObjectLimit", 8);
            Set(so, "m_SoftShadowsSupported", 1);
            Set(so, "m_SupportsHDR", 1);
            so.ApplyModifiedPropertiesWithoutUndo();

            var rso = new SerializedObject(rd);
            Set(rso, "m_RenderingMode", 0); // Forward
            Set(rso, "m_DepthPrimingMode", 0);
            rso.ApplyModifiedPropertiesWithoutUndo();

            // outline full screen pass
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/TankFlippers/Resources/Shaders/TF_Outline.shader");
            Directory.CreateDirectory("Assets/TankFlippers/Resources/Materials");
            const string matPath = "Assets/TankFlippers/Resources/Materials/TF_OutlineMat.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = shader;
            mat.SetFloat("_OutlineThickness", 1.5f);
            EditorUtility.SetDirty(mat);

            var existing = rd.rendererFeatures.FirstOrDefault(f => f != null && f.name == "TF Outline");
            if (existing == null)
            {
                var feat = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
                feat.name = "TF Outline";
                feat.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents;
                feat.requirements = ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal | ScriptableRenderPassInput.Color;
                feat.passMaterial = mat;
                feat.fetchColorBuffer = true;
                AssetDatabase.AddObjectToAsset(feat, rd);
                rd.rendererFeatures.Add(feat);
                AssetDatabase.SaveAssets();
                if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out string guid, out long localId))
                {
                    var rso2 = new SerializedObject(rd);
                    var map = rso2.FindProperty("m_RendererFeatureMap");
                    map.arraySize++;
                    map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
                    rso2.ApplyModifiedPropertiesWithoutUndo();
                }
                Log("Outline feature added");
            }
            else
            {
                var f = existing as FullScreenPassRendererFeature;
                if (f != null)
                {
                    f.passMaterial = mat;
                    f.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents;
                }
            }
            // tone down SSAO for the toon look
            foreach (var f in rd.rendererFeatures)
            {
                if (f == null) continue;
                if (f.GetType().Name.Contains("ScreenSpaceAmbientOcclusion"))
                {
                    var fso = new SerializedObject(f);
                    var s = fso.FindProperty("m_Settings");
                    if (s != null)
                    {
                        var inten = s.FindPropertyRelative("Intensity");
                        if (inten != null) inten.floatValue = 0.6f;
                        var rad = s.FindPropertyRelative("Radius");
                        if (rad != null) rad.floatValue = 0.25f;
                    }
                    fso.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            EditorUtility.SetDirty(rd);
            EditorUtility.SetDirty(rpAsset);
            Log("Renderer configured");
        }

        static void Set(SerializedObject so, string prop, float v)
        {
            var p = so.FindProperty(prop);
            if (p == null) { Debug.LogWarning("[TFSetup] missing property " + prop); return; }
            if (p.propertyType == SerializedPropertyType.Float) p.floatValue = v;
            else if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v > 0.5f;
            else if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = (int)v;
            else p.intValue = (int)v;
        }

        // ------------------------------------------------------------------ make sure runtime-loaded shaders end up in builds
        static void ShaderRefs()
        {
            Directory.CreateDirectory("Assets/TankFlippers/Resources/Materials");
            string[] shaders = { "TextMeshPro/Distance Field", "TextMeshPro/Mobile/Distance Field", "TextMeshPro/Bitmap", "UI/Default",
                "Sprites/Default" };
            foreach (var sn in shaders)
            {
                var sh = Shader.Find(sn);
                if (sh == null) { Debug.LogWarning("[TFSetup] shader not found: " + sn); continue; }
                string p = "Assets/TankFlippers/Resources/Materials/Ref_" + sn.Replace("/", "_").Replace(" ", "") + ".mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(p) == null) AssetDatabase.CreateAsset(new Material(sh), p);
            }
            Log("Shader refs ensured");
        }

        // ------------------------------------------------------------------ scene
        static void SceneSetup()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("GameRoot");
            go.AddComponent<GameRoot>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Log("Scene saved");
        }

        // ------------------------------------------------------------------ build
        [MenuItem("Tank Flippers/Build Windows")]
        public static void BuildWindows()
        {
            NetPrefabs.EnsureHashes();
            EnsureFonts();
            EnsurePhotoLook();
            string outDir = Environment.GetEnvironmentVariable("TF_BUILD_DIR");
            if (string.IsNullOrEmpty(outDir)) outDir = Path.GetFullPath("Build");
            Directory.CreateDirectory(outDir);
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(outDir, "TankFlippers.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Log("Build result: " + report.summary.result + " size " + report.summary.totalSize + " errors " + report.summary.totalErrors
                + " time " + report.summary.totalTime);
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(2);
        }
    }

    /// <summary>Copies the local system fonts as soon as the project is opened (fresh clone).</summary>
    [InitializeOnLoad]
    static class TFFontBootstrap
    {
        static TFFontBootstrap() { EditorApplication.delayCall += TFSetup.EnsureFonts; }
    }

    /// <summary>The game keeps caches (materials, textures, meshes) and events in statics. Unity's default of entering Play
    /// without a domain reload hands the second Play dead objects from the first one, and the world never loads.</summary>
    [InitializeOnLoad]
    static class TFPlayModeReload
    {
        static TFPlayModeReload()
        {
            if (EditorSettings.enterPlayModeOptionsEnabled && EditorSettings.enterPlayModeOptions != EnterPlayModeOptions.None)
                EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.None;
        }
    }
}
