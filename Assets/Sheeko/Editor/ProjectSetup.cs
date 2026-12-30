using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Sheeko.EditorTools
{
    /// <summary>
    /// Makes everything that is generated rather than written: the scene, the render pipeline, the atlases and the
    /// player settings. It is safe to run again. From a terminal: -executeMethod Sheeko.EditorTools.ProjectSetup.Run
    /// </summary>
    public static class ProjectSetup
    {
        const string ScenePath = Folders.Root + "/Sheeko.unity";
        const string RendererPath = Folders.Generated + "/Renderer2D.asset", PipelinePath = Folders.Generated + "/Pipeline.asset";
        const string ApkPath = "Builds/SheekoSheeko.apk", BundlePath = "Builds/SheekoSheeko.aab";

        [InitializeOnLoadMethod]
        static void Remind()
        {
            if (!File.Exists(ScenePath)) Debug.LogWarning("Sheeko: choose Sheeko > Set up project to create the scene and settings.");
        }

        [MenuItem("Sheeko/Set up project", priority = 0)]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Folders.Generated);
            AssetDatabase.Refresh();
            LibraryBuilder.Refresh();
            SetUpPipeline();
            SetUpAtlases();
            SetUpPlayer();
            var restart = SetUpInputAndSound();
            SetUpScene();
            AssetDatabase.SaveAssets();
            LibraryBuilder.CheckContent();
            Debug.Log("Sheeko: the project is ready. Open " + ScenePath + " and press Play." + (restart ? " Restart Unity first, so the new input setting takes effect." : ""));
        }

        static void SetUpPipeline()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }
            // the app is all interface, so the camera does as little as possible
            pipeline.supportsHDR = false;
            pipeline.msaaSampleCount = 1;
            pipeline.supportsCameraDepthTexture = false;
            pipeline.supportsCameraOpaqueTexture = false;
            pipeline.shadowDistance = 0;
            EditorUtility.SetDirty(pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.vSyncCount = 0;
        }

        static void SetUpAtlases()
        {
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            foreach (var name in new[] { "Words", "Scene", "Ui" })
            {
                var path = Folders.Generated + "/" + name + ".spriteatlasv2";
                if (!File.Exists(path))
                {
                    var atlas = new SpriteAtlasAsset();
                    atlas.Add(new Object[] { AssetDatabase.LoadAssetAtPath<DefaultAsset>(Folders.Root + "/Art/" + name) });
                    SpriteAtlasAsset.Save(atlas, path);
                    AssetDatabase.ImportAsset(path);
                }
                var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
                importer.includeInBuild = true;
                var packing = importer.packingSettings;
                packing.enableRotation = false; // interface pictures cannot be drawn from a turned sprite
                packing.enableTightPacking = false;
                packing.padding = 8;
                importer.packingSettings = packing;
                var texture = importer.textureSettings;
                texture.generateMipMaps = true;
                importer.textureSettings = texture;
                // this small one has the soft glow, which shows blocks when it is compressed
                var format = name == "Ui" ? TextureImporterFormat.RGBA32 : TextureImporterFormat.ASTC_6x6;
                foreach (var platform in new[] { "Android", "iPhone" })
                    importer.SetPlatformSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = 2048, format = format });
                importer.SaveAndReimport();
            }
        }

        static void SetUpPlayer()
        {
            // Unity makes an id from the company name, so look before changing the name. An id you chose is kept
            var id = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            var noId = string.IsNullOrEmpty(id) || id.IndexOf("DefaultCompany", StringComparison.OrdinalIgnoreCase) >= 0;
            PlayerSettings.companyName = "Sheeko Sheeko";
            PlayerSettings.productName = "Sheeko Sheeko";
            // the design's colours and see-through layers were made in this space
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SplashScreen.show = false; // it would keep the child waiting for seconds
            PlayerSettings.SplashScreen.backgroundColor = new Color32(0x43, 0x20, 0x6a, 255);

            var android = NamedBuildTarget.Android;
            if (noId) PlayerSettings.SetApplicationIdentifier(android, "com.sheekosheeko.kids");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Folders.Root + "/Art/Icon/app_icon.png");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            SetUpAndroidIcon();

            // no usage statistics may leave a child's device
            Change("ProjectSettings/ProjectSettings.asset", "submitAnalytics", p => p.boolValue = false, p => p.boolValue);
        }

        /// <summary>
        /// Android 8 and later cut their own shape out of a two-layer icon, and Unity's logo is shown when there is none.
        /// The icon is made smaller, so the shape does not cut the camel, and its edges are stretched to fill the rest.
        /// </summary>
        static void SetUpAndroidIcon()
        {
            const string from = Folders.Root + "/Art/Icon/app_icon.png", to = Folders.Root + "/Art/Icon/app_icon_android.png";
            const int size = 1024;
            const float scale = 0.78f;
            var source = new Texture2D(2, 2) { wrapMode = TextureWrapMode.Clamp };
            source.LoadImage(File.ReadAllBytes(from));
            var picture = new Texture2D(size, size, TextureFormat.RGB24, false);
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                    picture.SetPixel(x, y, source.GetPixelBilinear(((x + 0.5f) / size - 0.5f) / scale + 0.5f, ((y + 0.5f) / size - 0.5f) / scale + 0.5f));
            File.WriteAllBytes(to, picture.EncodeToPNG());
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(to);

            var layer = AssetDatabase.LoadAssetAtPath<Texture2D>(to);
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
            foreach (var i in icons) i.SetTextures(layer, layer, null); // behind, in front, and no one-colour version
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive, icons);
        }

        /// <summary>Returns true when Unity must restart.</summary>
        static bool SetUpInputAndSound()
        {
            Change("ProjectSettings/AudioManager.asset", "m_RequestedDSPBufferSize", p => p.intValue = 256, p => p.intValue != 256); // the lowest delay
            Change("ProjectSettings/AudioManager.asset", "m_DSPBufferSize", p => p.intValue = 256, p => p.intValue != 256);
            return Change("ProjectSettings/ProjectSettings.asset", "activeInputHandler", p => p.intValue = 1, p => p.intValue != 1);
        }

        static bool Change(string file, string property, Action<SerializedProperty> set, Func<SerializedProperty, bool> needed)
        {
            var asset = AssetDatabase.LoadAllAssetsAtPath(file).FirstOrDefault();
            var settings = asset != null ? new SerializedObject(asset) : null;
            var p = settings?.FindProperty(property);
            if (p == null)
            {
                Debug.LogWarning("Sheeko: this Unity version has no setting called " + property + ". Please check it by hand.");
                return false;
            }
            if (!needed(p)) return false;
            set(p);
            settings.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        static void SetUpScene()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            var isNew = !File.Exists(ScenePath);
            var scene = isNew ? NewScene() : EditorSceneManager.OpenScene(ScenePath); // a scene you changed is kept
            var app = scene.GetRootGameObjects().Select(g => g.GetComponentInChildren<App.App>(true)).FirstOrDefault(a => a != null);
            if (app == null) throw new InvalidOperationException(ScenePath + " has no object with the App script. Delete the scene and run this again.");
            // load the library only now: opening a scene unloads assets, and a link to an unloaded asset is saved as empty
            var library = AssetDatabase.LoadAssetAtPath<App.AssetLibrary>(Folders.Library);
            var fields = new SerializedObject(app);
            var link = fields.FindProperty("assets");
            if (isNew || link.objectReferenceValue != library)
            {
                link.objectReferenceValue = library;
                fields.ApplyModifiedPropertiesWithoutUndo();
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save " + ScenePath);
            }
            if (library == null || new SerializedObject(app).FindProperty("assets").objectReferenceValue == null) throw new InvalidOperationException("The scene has no link to " + Folders.Library + ".");
        }

        static Scene NewScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = App.Palette.Ink;
            camera.cullingMask = 0; // the interface draws itself

            new GameObject("App").AddComponent<App.App>();
            return scene;
        }

        [MenuItem("Sheeko/Build test APK", priority = 40)]
        public static void BuildApk() => Build(ApkPath, false);

        /// <summary>The file Google Play wants. Sign it with your own key first, in Project Settings > Player > Publishing Settings.</summary>
        [MenuItem("Sheeko/Build store bundle", priority = 41)]
        public static void BuildBundle() => Build(BundlePath, true);

        static void Build(string path, bool bundle)
        {
            if (!File.Exists(ScenePath)) Run();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            EditorUserBuildSettings.buildAppBundle = bundle;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = path, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.CompressWithLz4HC // the phone unpacks it much faster than the usual zip, so the app starts sooner
            });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException(path + " was not built: " + report.summary.result);
            Debug.Log("Sheeko: built " + path + " (" + new FileInfo(path).Length / 1048576f + " MB)");
        }
    }
}
