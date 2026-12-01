#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using EcosDeLaCripta.AR;
using EcosDeLaCripta.Ritual;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Vuforia;

public static class RitualARBuild
{
    private const string ScenePath = "Assets/Scenes/RitualAR.unity";
    private static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Entregables/RitualAR"));

    [MenuItem("Ecos Ritual AR/Preparar escena")]
    public static void CreateScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        const string configPath = "Assets/Resources/VuforiaConfiguration.asset";
        AssetDatabase.ImportAsset(configPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        var config = AssetDatabase.LoadAssetAtPath<VuforiaConfiguration>(configPath);
        // Los campos YAML no contienen necesariamente la clave pública en texto plano.
        // Solo el getter del SDK interpreta correctamente el formato de Vuforia 11.
        if (config == null || string.IsNullOrWhiteSpace(config.Vuforia.LicenseKey))
            throw new InvalidOperationException("Ejecuta Tools/PrepareRitualAR.ps1 para instalar tu configuración local de Vuforia.");
        string license = config.Vuforia.LicenseKey;
        if (license.StartsWith("uf0L", StringComparison.Ordinal) || license.StartsWith("ufoL", StringComparison.Ordinal) ||
            license.StartsWith("\"", StringComparison.Ordinal) || license.Contains("\\n") || license.Contains("\n"))
            throw new InvalidOperationException("La licencia no está decodificada correctamente. Restaura la configuración del laboratorio.");
        var active = VuforiaConfiguration.Instance;
        if (active != config) active.Vuforia.LicenseKey = license;
        var serializedConfig = new SerializedObject(config);
        serializedConfig.FindProperty("deviceTracker.autoImportArcore").boolValue = false;
        serializedConfig.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(config);
        PlayerSettings.Android.bundleVersionCode = 3;
        IncludeRuntimeShaders();

        const string markerPath = "Assets/Shared/Resources/RitualSeal.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(markerPath);
        importer.isReadable = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 1024;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Factory("CreateARCamera");
        var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = 10f;
        var target = Factory("CreateImageTarget").GetComponent<ImageTargetBehaviour>();
        target.name = "SelloDelPacto";
        Texture2D image = AssetDatabase.LoadAssetAtPath<Texture2D>(markerPath);
        var serialized = new SerializedObject(target);
        serialized.FindProperty("mImageTargetType").intValue = 3;
        serialized.FindProperty("mRuntimeTexture").objectReferenceValue = image;
        serialized.FindProperty("mWidth").floatValue = 0.22f;
        serialized.FindProperty("mHeight").floatValue = 0.22f;
        serialized.FindProperty("mAspectRatio").floatValue = 1f;
        serialized.FindProperty("mTrackableName").stringValue = "EgidaDeLasAlmas";
        serialized.FindProperty("mInitializedInEditor").boolValue = true;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        new GameObject("RitualAR", typeof(RitualARController)).GetComponent<RitualARController>().Configure(target);
        var handler = target.GetComponent<DefaultObserverEventHandler>();
        if (handler != null) handler.enabled = false;
        // Garantizar que el shader utilizado por los modelos creados en ejecución llegue al APK.
        Directory.CreateDirectory("Assets/Resources");
        const string materialPath = "Assets/Resources/RitualMaterial.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(materialPath) == null)
            AssetDatabase.CreateAsset(new Material(Shader.Find("Sprites/Default")), materialPath);
        PlayerSettings.productName = "Ecos de la Cripta - Ritual AR";
        PlayerSettings.companyName = "Ecos de la Cripta";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.unsa.ecosdelacripta.ritual");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(configPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        var saved = AssetDatabase.LoadAssetAtPath<VuforiaConfiguration>(configPath);
        if (saved.Vuforia.LicenseKey != license || VuforiaConfiguration.Instance.Vuforia.LicenseKey != license)
            throw new InvalidOperationException("La licencia cambió al guardar o no coincide con la instancia activa de Vuforia.");
    }

    private static GameObject Factory(string method)
    {
        Type type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Vuforia.EditorClasses.GameObjectFactory")).First(t => t != null);
        return (GameObject)type.GetMethod(method, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, null);
    }

    private static void IncludeRuntimeShaders()
    {
        // La interfaz se crea por código, por lo que no hay Graphic serializado en la escena
        // que conserve automáticamente UI/Default durante el stripping del jugador Android.
        var shaders = new HashSet<Shader>();
        Shader ui = Shader.Find("UI/Default");
        Shader sprites = Shader.Find("Sprites/Default");
        if (ui == null || sprites == null) throw new InvalidOperationException("Falta un shader requerido por la interfaz o el escudo.");
        shaders.Add(ui);
        shaders.Add(sprites);
        shaders.Add(UnityEngine.UI.Graphic.defaultGraphicMaterial.shader);
        Shader etc = Shader.Find("UI/DefaultETC1");
        if (etc != null) shaders.Add(etc);
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
        var included = settings.FindProperty("m_AlwaysIncludedShaders");
        for (int i = 0; i < included.arraySize; i++)
            if (included.GetArrayElementAtIndex(i).objectReferenceValue is Shader shader && shader.name != "GUI/Text Shader") shaders.Add(shader);
        // Text de uGUI utiliza UI/Default; el shader interno del Font pertenece a
        // unity default resources y no debe copiarse como un material de la app.
        const string internalFontMaterial = "Assets/Resources/Runtime_GUI_Text Shader.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(internalFontMaterial) != null) AssetDatabase.DeleteAsset(internalFontMaterial);
        included.arraySize = shaders.Count;
        int index = 0;
        foreach (Shader shader in shaders)
        {
            if (shader == null || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Shader inválido en la interfaz del ritual.");
            included.GetArrayElementAtIndex(index++).objectReferenceValue = shader;
            string path = "Assets/Resources/Runtime_" + shader.name.Replace('/', '_') + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) == null)
                AssetDatabase.CreateAsset(new Material(shader), path);
        }
        settings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    // Se ejecuta en un segundo proceso para detectar cambios que queden ocultos por la caché del singleton.
    public static void AuditLicense()
    {
        var config = AssetDatabase.LoadAssetAtPath<VuforiaConfiguration>("Assets/Resources/VuforiaConfiguration.asset");
        string license = config.Vuforia.LicenseKey;
        string actual;
        using (var sha = SHA256.Create())
            actual = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(license))).Replace("-", "").Substring(0, 16);
        Match expected = Regex.Match(File.ReadAllText(Path.Combine(Output, "ValidacionAndroid.txt")), @"huella=([A-F0-9]{16})");
        bool valid = expected.Success && actual == expected.Groups[1].Value;
        File.WriteAllText(Path.Combine(Output, "AuditoriaLicencia.txt"),
            $"Coincide tras cerrar y reabrir Unity: {valid}\nLongitud de la clave decodificada: {license.Length}\n");
        if (!valid) throw new InvalidOperationException("La clave cambió después de recargar Unity.");
    }

    [MenuItem("Ecos Ritual AR/Crear APK Android")]
    public static void Build()
    {
        Directory.CreateDirectory(Output);
        try
        {
            CreateScene();
            Validate();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, target = BuildTarget.Android,
                locationPathName = Path.Combine(Output, "EcosDeLaCripta_RitualAR.apk"), options = BuildOptions.None
            });
            File.AppendAllText(Path.Combine(Output, "ValidacionAndroid.txt"),
                $"\nAPK: {report.summary.result}\nErrores: {report.summary.totalErrors}\nBytes: {report.summary.totalSize}\n" +
                "Pendiente de prueba física: reconocimiento del sello en monitor y cámara en Moto G31.\n");
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Falló la compilación Android.");
            // Renderizar la vista previa después de exportar evita mantener recursos
            // gráficos internos en uso mientras Unity serializa los shaders del APK.
            Preview();
            string errorPath = Path.Combine(Output, "ErrorAndroid.txt");
            if (File.Exists(errorPath)) File.Delete(errorPath);
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(Output, "ErrorAndroid.txt"), ex.ToString());
            Debug.LogException(ex);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }

    private static void Validate()
    {
        var graphics = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
        var included = graphics.FindProperty("m_AlwaysIncludedShaders");
        bool hasUI = Enumerable.Range(0, included.arraySize).Any(i =>
            (included.GetArrayElementAtIndex(i).objectReferenceValue as Shader)?.name == "UI/Default");
        if (!hasUI) throw new Exception("UI/Default no está protegido del stripping de Android.");
        if (UnityEngine.Object.FindFirstObjectByType<VuforiaBehaviour>() == null ||
            UnityEngine.Object.FindFirstObjectByType<RitualARController>() == null ||
            UnityEngine.Object.FindFirstObjectByType<ImageTargetBehaviour>().GetRuntimeTargetTexture() == null)
            throw new Exception("Falta cámara, controlador o imagen de seguimiento.");
        var puzzle = new RitualPuzzle();
        if (puzzle.Begin("abc123") || !puzzle.Begin("123456") || puzzle.RewardCode != "") throw new Exception("Validación de desafío falló.");
        puzzle.Tick(10f);
        if (puzzle.Ready || puzzle.Select(0)) throw new Exception("El ritual avanzó sin seguimiento.");
        puzzle.Tracking = true;
        puzzle.Tick(5f);
        if (puzzle.Select((puzzle.Sequence[0] + 1) % 3) || puzzle.Progress != 0 || puzzle.Ready)
            throw new Exception("Una respuesta incorrecta no reinició la secuencia.");
        puzzle.Tick(2f);
        puzzle.Tick(5f);
        if (!puzzle.Select(puzzle.Sequence[0])) throw new Exception("No acepta la primera runa correcta.");
        puzzle.Tracking = false;
        puzzle.Tick(20f);
        if (puzzle.Select(puzzle.Sequence[1]) || puzzle.Progress != 1) throw new Exception("Perder tracking no pausó el ritual.");
        puzzle.Tracking = true;
        puzzle.Select(puzzle.Sequence[1]);
        puzzle.Select(puzzle.Sequence[2]);
        if (!puzzle.Solved || !RitualProtocol.Verify("123456", puzzle.RewardCode) ||
            RitualProtocol.Verify("654321", puzzle.RewardCode)) throw new Exception("La recompensa no quedó vinculada.");
        File.WriteAllText(Path.Combine(Output, "ValidacionAndroid.txt"),
            "OK: ARCamera, ImageTarget original y controlador presentes.\n" +
            "OK: shaders de interfaz, fuente y escudo incluidos explícitamente en GraphicsSettings y Resources.\n" +
            "OK: desafío válido, bloqueo sin tracking, secuencia errónea, pausa/reanudación y recompensa vinculada.\n");
        string license = AssetDatabase.LoadAssetAtPath<VuforiaConfiguration>("Assets/Resources/VuforiaConfiguration.asset").Vuforia.LicenseKey;
        using (var sha = SHA256.Create())
        {
            string fingerprint = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(license))).Replace("-", "").Substring(0, 16);
            File.AppendAllText(Path.Combine(Output, "ValidacionAndroid.txt"),
                $"OK: licencia leída por el SDK y preservada al guardar; longitud={license.Length}; huella={fingerprint}.\n");
        }
    }

    private static void Preview()
    {
        var controller = UnityEngine.Object.FindFirstObjectByType<RitualARController>();
        typeof(RitualARController).GetMethod("BuildUI", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(controller, null);
        var canvas = GameObject.Find("RitualAR_UI").GetComponent<Canvas>();
        var camera = new GameObject("PreviewCamera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = RitualUI.Ink;
        camera.cullingMask = 1 << 5;
        foreach (Transform child in canvas.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 5;
        var render = RenderTexture.GetTemporary(1080, 1920, 24);
        RenderTexture previous = RenderTexture.active;
        camera.targetTexture = render;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1f;
        Canvas.ForceUpdateCanvases();
        camera.Render();
        RenderTexture.active = render;
        var image = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
        image.Apply();
        File.WriteAllBytes(Path.Combine(Output, "InicioAR.png"), image.EncodeToPNG());
        RenderTexture.active = previous;
        camera.targetTexture = null;
        RenderTexture.ReleaseTemporary(render);
        UnityEngine.Object.DestroyImmediate(image);
        UnityEngine.Object.DestroyImmediate(camera.gameObject);
        UnityEngine.Object.DestroyImmediate(canvas.gameObject);
    }
}
#endif
