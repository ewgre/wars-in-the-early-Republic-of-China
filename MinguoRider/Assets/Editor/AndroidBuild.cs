#if UNITY_ANDROID
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

/// <summary>Android 版：內容和手機網頁版一樣，包成 Google Play 用的 AAB 和直接安裝用的 APK。看 make_android.ps1。</summary>
public static class AndroidBuild
{
    static string Env(string k) => Environment.GetEnvironmentVariable(k) ?? "";
    public static void Player()
    {
        var tools = Env("MINGUO_TOOLS"); AndroidExternalToolsSettings.sdkRootPath = tools + "/sdk"; AndroidExternalToolsSettings.ndkRootPath = tools + "/ndk"; AndroidExternalToolsSettings.jdkRootPath = tools + "/jdk";
        Build.Setup(); WebBuild.Shrink(); EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        foreach (var id in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(id); if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue; var ps = ti.GetPlatformTextureSettings("Android");
            var f = path.EndsWith("map.png") ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6; int size = path.StartsWith("Assets/Resources/HD2/Ship/") ? 1024 : ti.maxTextureSize;
            if (ps.overridden && ps.format == f && ps.maxTextureSize == size) continue; ps.overridden = true; ps.format = f; ps.maxTextureSize = size; ti.SetPlatformTextureSettings(ps); ti.SaveAndReimport();
        }
        var t = NamedBuildTarget.Android; PlayerSettings.SetApplicationIdentifier(t, "com.ting.minguo"); PlayerSettings.bundleVersion = Env("MINGUO_VER"); PlayerSettings.Android.bundleVersionCode = int.Parse(Env("MINGUO_CODE"));
        PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26; PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
        PlayerSettings.SetManagedStrippingLevel(t, ManagedStrippingLevel.Low); PlayerSettings.stripEngineCode = false; PlayerSettings.SplashScreen.show = false; PlayerSettings.runInBackground = false; PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
        Icons(t); var g = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]); g.FindProperty("m_FogStripping").intValue = 1; g.FindProperty("m_FogKeepLinear").boolValue = true; g.FindProperty("m_FogKeepExp").boolValue = g.FindProperty("m_FogKeepExp2").boolValue = false; g.FindProperty("m_InstancingStripping").intValue = 2; g.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
        // 簽章資料只從環境變數讀，不寫進專案
        PlayerSettings.Android.useCustomKeystore = true; PlayerSettings.Android.keystoreName = Env("MINGUO_KEY"); PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = Env("MINGUO_PASS"); PlayerSettings.Android.keyaliasName = "minguo";
        UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.None;
        foreach (var kind in new[] { "apk", "aab" })
        {
            EditorUserBuildSettings.buildAppBundle = kind == "aab"; var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Main.unity" }, locationPathName = Env("MINGUO_OUT") + "/minguo." + kind, target = BuildTarget.Android, options = Env("MINGUO_DEV") == "1" ? BuildOptions.Development : BuildOptions.None });
            Debug.Log("BUILD " + kind + " " + r.summary.result + " errors=" + r.summary.totalErrors); if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) { EditorApplication.Exit(1); return; }
        }
    }
    static void Icons(NamedBuildTarget t)
    {
        Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/Icon/" + n + ".png");
        foreach (var k in PlayerSettings.GetSupportedIconKinds(t)) { var a = PlayerSettings.GetPlatformIcons(t, k); foreach (var i in a) { if (i.maxLayerCount > 1) i.SetTextures(T("back"), T("front")); else i.SetTextures(T("icon")); } PlayerSettings.SetPlatformIcons(t, k, a); }
    }
}

/// <summary>遊戲本身不連網：沒有內購時把 Unity 自動加的網路權限拿掉；有內購時 Google 的付款元件要用，所以留著。震動要另外寫上去。</summary>
public class AndroidRights : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 0;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string f = path + "/src/main/AndroidManifest.xml", s = File.ReadAllText(f); if (!s.Contains("xmlns:tools")) s = s.Replace("<manifest ", "<manifest xmlns:tools=\"http://schemas.android.com/tools\" ");
        if (Environment.GetEnvironmentVariable("MINGUO_DEV") != "1" && Environment.GetEnvironmentVariable("MINGUO_IAP") != "1") foreach (var p in new[] { "INTERNET", "ACCESS_NETWORK_STATE" }) { s = System.Text.RegularExpressions.Regex.Replace(s, "\\s*<uses-permission[^>]*android.permission." + p + "\"[^>]*/>", ""); s = s.Replace("</manifest>", "  <uses-permission android:name=\"android.permission." + p + "\" tools:node=\"remove\" />\n</manifest>"); }
        if (!s.Contains("permission.VIBRATE")) s = s.Replace("</manifest>", "  <uses-permission android:name=\"android.permission.VIBRATE\" />\n</manifest>"); File.WriteAllText(f, s);
    }
}
#endif
