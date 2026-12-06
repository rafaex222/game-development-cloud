using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class CloudBuild
{
    private static T Asset<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }
    private static Material Mat(string name, Color color)
    {
        var path = "Assets/Generated/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new Exception("URP Lit shader not found");
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.color = color;
        return mat;
    }
    private static GameObject Shape(PrimitiveType type, string name, Vector3 p, Vector3 s, Material mat)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.position = p;
        obj.transform.localScale = s;
        obj.GetComponent<Renderer>().sharedMaterial = mat;
        return obj;
    }
    public static void BuildAndroid()
    {
        Directory.CreateDirectory("Assets/Generated");
        AssetDatabase.Refresh();
        var renderer = Asset<UniversalRendererData>("Assets/Generated/Renderer.asset");
        var pipeline = Asset<UniversalRenderPipelineAsset>("Assets/Generated/Pipeline.asset");
        var so = new SerializedObject(pipeline);
        var list = so.FindProperty("m_RendererDataList");
        if (list == null) throw new Exception("URP renderer list not found");
        list.arraySize = 1;
        list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
        so.FindProperty("m_DefaultRendererIndex").intValue = 0;
        so.ApplyModifiedPropertiesWithoutUndo();
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;
        EditorUtility.SetDirty(pipeline);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var white = Mat("Ceramic", new Color(.85f,.92f,.96f));
        var blue = Mat("WaterBlue", new Color(.025f,.32f,.65f));
        var green = Mat("FreshGreen", new Color(.12f,.55f,.2f));
        Shape(PrimitiveType.Cube,"Platform",new Vector3(0,-.2f,0),new Vector3(7,.4f,6),white);
        Shape(PrimitiveType.Cube,"Pool",new Vector3(0,.02f,0),new Vector3(4.4f,.08f,3.4f),blue);
        foreach (float x in new[]{-2.8f,2.8f})
        {
            Shape(PrimitiveType.Cube,"Planter",new Vector3(x,.2f,0),new Vector3(.8f,.4f,4),white);
            foreach (float z in new[]{-1.3f,0,1.3f})
                Shape(PrimitiveType.Sphere,"Plant",new Vector3(x,.75f,z),new Vector3(.96f,1.44f,.96f),green);
        }
        var cam = new GameObject("Camera").AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.transform.position = new Vector3(8,8,-10);
        cam.transform.LookAt(new Vector3(0,.15f,0));
        cam.orthographic = true;
        cam.orthographicSize = 5.25f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.55f,.76f,.91f);
        var light = new GameObject("Sun").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.5f;
        light.transform.rotation = Quaternion.Euler(45,-35,0);
        RenderSettings.ambientLight = new Color(.5f,.5f,.5f);
        const string scenePath = "Assets/Generated/Demo.unity";
        if (!EditorSceneManager.SaveScene(scene, scenePath)) throw new Exception("Failed to save demo scene");
        EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(scenePath,true)};
        PlayerSettings.companyName = "Game Development Cloud";
        PlayerSettings.productName = "Unity Cloud Demo";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.rafaex222.cloudtest");
        PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.useCustomKeystore = false;
        EditorUserBuildSettings.buildAppBundle = false;
        AssetDatabase.SaveAssets();
        string output = null;
        var args = Environment.GetCommandLineArgs();
        for (int i=0;i<args.Length-1;i++) if(args[i]=="-customBuildPath") output=args[i+1];
        if (string.IsNullOrEmpty(output)) throw new Exception("Missing -customBuildPath");
        if (!output.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) output=Path.Combine(output,"UnityCloudDemo.apk");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[]{scenePath}, locationPathName = output, target = BuildTarget.Android,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed: "+report.summary.result);
        Debug.Log("APK built: "+output+" ("+report.summary.totalSize+" bytes)");
    }
}
