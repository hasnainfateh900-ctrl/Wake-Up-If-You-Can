#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Fixes the Unity 6 warning:
//   GPUResidentDrawer "BatchRendererGroup Variants" setting must be "Keep All".
// It runs once when Unity loads (and from the menu Wake Up > Fix GPU Resident Drawer Warning):
//   1. Graphics settings: BatchRendererGroup Variants -> Keep All
//   2. Every URP asset in the project: GPU Resident Drawer -> Disabled
// Uses reflection so it compiles on any Unity 6 version.
[InitializeOnLoad]
public static class WakeUpFixGpuDrawer
{
    static WakeUpFixGpuDrawer()
    {
        EditorApplication.delayCall += () => Fix(false);
    }

    [MenuItem("Wake Up/Fix GPU Resident Drawer Warning")]
    static void FixFromMenu() { Fix(true); }

    static void Fix(bool report)
    {
        int changes = 0;

        // 1) Project Settings > Graphics > Shader Stripping > BatchRendererGroup Variants = Keep All
        //    In Unity 6 the C# property is read-only, so edit the saved setting (m_BrgStripping) directly.
        try
        {
            int keepAll = 2;   // BatchRendererGroupStrippingMode.KeepAll
            Type egs = FindType("UnityEditor.Rendering.EditorGraphicsSettings");
            PropertyInfo strip = egs == null ? null : egs.GetProperty("batchRendererGroupShaderStrippingMode", BindingFlags.Public | BindingFlags.Static);
            if (strip != null && strip.PropertyType.IsEnum && Enum.GetNames(strip.PropertyType).Contains("KeepAll"))
                keepAll = Convert.ToInt32(Enum.Parse(strip.PropertyType, "KeepAll"));

            UnityEngine.Object[] gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gs != null && gs.Length > 0 && gs[0] != null)
            {
                SerializedObject so = new SerializedObject(gs[0]);
                SerializedProperty p = so.FindProperty("m_BrgStripping");
                if (p != null && p.intValue != keepAll)
                {
                    p.intValue = keepAll;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    changes++;
                    Debug.Log("Wake Up: Graphics > BatchRendererGroup Variants set to Keep All.");
                }
            }
        }
        catch (Exception e) { Debug.Log("Wake Up: could not change BatchRendererGroup Variants automatically (" + e.Message + "). The GPU Resident Drawer is turned off below instead."); }

        // 2) Every URP asset: GPU Resident Drawer = Disabled
        Type urp = FindType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset");
        if (urp != null) try
        {
            PropertyInfo mode = urp.GetProperty("gpuResidentDrawerMode", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (string guid in AssetDatabase.FindAssets("t:" + urp.Name))
            {
                UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guid), urp);
                if (asset == null || mode == null || !mode.CanWrite || !mode.PropertyType.IsEnum) continue;
                object disabled = Enum.ToObject(mode.PropertyType, 0);   // 0 = Disabled
                if (Equals(mode.GetValue(asset), disabled)) continue;
                mode.SetValue(asset, disabled);
                EditorUtility.SetDirty(asset);
                changes++;
                Debug.Log("Wake Up: GPU Resident Drawer disabled on " + asset.name + ".");
            }
        }
        catch (Exception e) { Debug.Log("Wake Up: could not change the URP assets automatically (" + e.Message + ")."); }

        if (changes > 0)
        {
            AssetDatabase.SaveAssets();
            Debug.Log("Wake Up: GPU Resident Drawer warning fixed. Click Clear in the Console.");
        }
        else if (report)
        {
            Debug.Log("Wake Up: nothing to change - the settings are already correct.");
        }
    }

    static Type FindType(string fullName)
    {
        foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = null;
            try { t = a.GetType(fullName); } catch { }
            if (t != null) return t;
        }
        return null;
    }
}
#endif
