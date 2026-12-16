using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TF
{
    /// <summary>Creates the (visual-less) network prefabs. Visuals are generated at runtime.</summary>
    public static class NetPrefabs
    {
        static readonly string[] Types = { "TF.NetGame", "TF.NetPlayer" };
        const string Dir = "Assets/TankFlippers/Resources/NetPrefabs";

        public static void Create()
        {
            var noType = Type.GetType("Unity.Netcode.NetworkObject, Unity.Netcode.Runtime");
            if (noType == null) { Debug.LogWarning("[TFSetup] Netcode not available yet"); return; }
            Directory.CreateDirectory(Dir);
            var asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "Assembly-CSharp");
            foreach (var tn in Types)
            {
                var t = asm?.GetType(tn);
                if (t == null) { Debug.LogWarning("[TFSetup] type missing " + tn); continue; }
                string name = "TF_" + tn.Substring(6);
                string path = Dir + "/" + name + ".prefab";
                var go = new GameObject(name);
                go.AddComponent(noType);
                go.AddComponent(t);
                PrefabUtility.SaveAsPrefabAsset(go, path);
                UnityEngine.Object.DestroyImmediate(go);
                Debug.Log("[TFSetup] prefab " + path);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            // log hashes
            foreach (var tn in Types)
            {
                string path = Dir + "/TF_" + tn.Substring(6) + ".prefab";
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (p == null) continue;
                var no = p.GetComponent(noType);
                var f = noType.GetField("GlobalObjectIdHash", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                Debug.Log("[TFSetup] " + path + " hash=" + (f != null ? f.GetValue(no) : "?"));
            }
        }
    }
}
