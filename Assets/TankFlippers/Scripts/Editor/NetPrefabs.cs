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
            EnsureHashes();
        }

        /// <summary>
        /// Netcode tells prefabs apart by GlobalObjectIdHash. It works the hash out in OnValidate and only marks the prefab dirty,
        /// so the files kept a 0. An editor started with a warm Library loads that 0 and nobody spawns ("Play Solo" does nothing).
        /// This writes the real hash (the same formula, so builds and the editor agree) into the files.
        /// </summary>
        public static void EnsureHashes()
        {
            var noType = Type.GetType("Unity.Netcode.NetworkObject, Unity.Netcode.Runtime");
            if (noType == null || EditorApplication.isPlayingOrWillChangePlaymode) return;
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic
                | System.Reflection.BindingFlags.Public;
            var field = noType.GetField("GlobalObjectIdHash", any);
            var validate = noType.GetMethod("OnValidate", any);
            if (field == null || validate == null)
            {
                Debug.LogWarning("[TFSetup] Netcode changed: check the prefab hashes by hand");
                return;
            }
            foreach (var tn in Types)
            {
                string path = Dir + "/TF_" + tn.Substring(6) + ".prefab";
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (p == null) continue;
                var no = p.GetComponent(noType);
                validate.Invoke(no, null);
                uint hash = (uint)field.GetValue(no);
                if (hash == 0)
                {
                    Debug.LogError("[TFSetup] " + path + " has no network hash: players can't spawn");
                    continue;
                }
                if (File.ReadAllText(path).Contains("  GlobalObjectIdHash: " + hash)) continue;
                EditorUtility.SetDirty(no);
                AssetDatabase.SaveAssetIfDirty(p);
                Debug.Log("[TFSetup] " + path + " hash=" + hash + " saved");
            }
        }
    }

    [InitializeOnLoad]
    static class TFNetPrefabCheck
    {
        static TFNetPrefabCheck() { EditorApplication.delayCall += NetPrefabs.EnsureHashes; }
    }
}
