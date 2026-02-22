using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Editor
{
    public class SkinCreator : EditorWindow
    {
        private const string TemplatePath = "Assets/Skins/Default";

        [MenuItem("Dragon Soul/Create Skin")]
        private static void CreateSkin()
        {
            var window = CreateInstance<SkinCreator>();
            var size = new Vector2(400, 200);
            window.minSize = size;
            window.maxSize = size;
            window.Show();
        }

        private string _skinName = "New";

        private void OnGUI()
        {
            GUILayout.FlexibleSpace();
            _skinName = EditorGUILayout.TextField("Skin name: ", _skinName);
            if (GUILayout.Button("Create"))
            {
                CreateSkin(_skinName);
            }

            if (GUILayout.Button("Cancel"))
            {
                Close();
            }

            GUILayout.FlexibleSpace();
        }

        private void CreateSkin(string skinName)
        {
            var skinPath = $"Assets/Skins/{skinName}";
            if (AssetDatabase.IsValidFolder(skinPath))
            {
                GUILayout.Label("Error", EditorStyles.helpBox);
                ShowNotification(new GUIContent($"The {skinPath} folder already exists."));
                return;
            }

            var oldPackables = GetOldPackables();
            AssetDatabase.CopyAsset(TemplatePath, skinPath);
            CreateAtlases(oldPackables, skinPath);
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            settings.AddLabel(skinName);
            var remoteGroup = settings.FindGroup("Default Remote Group");
            var preloadedPaths = new[] { "Battalions", "BattalionTokens", "Cards", "Dragons", "CardBack" };
            foreach (var guid in AssetDatabase.FindAssets("", new[] { skinPath }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.IsValidFolder(path)) continue;
                settings.CreateOrMoveEntry(guid, remoteGroup);
                var entry = settings.FindAssetEntry(guid);
                entry.address = AssetPathToAddress(path);
                if (path.StartsWith($"{skinPath}/SkinMetadata"))
                {
                    entry.SetLabel("Metadata", true);
                    var metaPath = Path.Combine(Application.dataPath, path.Replace("Assets/", ""));
                    File.WriteAllText(metaPath, skinName);
                }
                else
                {
                    entry.SetLabel(skinName, true);
                    if (preloadedPaths.Any(p => path.StartsWith($"{skinPath}/{p}")))
                    {
                        entry.SetLabel("Preloaded", true);
                    }
                }
            }

            AssetDatabase.Refresh();
            Close();
        }

        private static Dictionary<string, Object[]> GetOldPackables()
        {
            var oldPackables = new Dictionary<string, Object[]>();
            foreach (var guid in AssetDatabase.FindAssets("t:SpriteAtlas", new[] { TemplatePath }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var packables = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path).GetPackables();
                oldPackables[Path.GetFileNameWithoutExtension(path)] = packables;
            }

            return oldPackables;
        }

        private static void CreateAtlases(Dictionary<string, Object[]> oldPackables, string skinPath)
        {
            var atlases = AssetDatabase.FindAssets("t:SpriteAtlas", new[] { skinPath })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            foreach (var path in atlases)
            {
                var atlas = SpriteAtlasAsset.Load(path);
                var packables = oldPackables[AssetPathToAddress(path)];
                atlas.Remove(packables);
                SpriteAtlasAsset.Save(atlas, path);
            }

            AssetDatabase.Refresh();
            foreach (var path in atlases)
            {
                var atlas = SpriteAtlasAsset.Load(path);
                var packables = oldPackables[AssetPathToAddress(path)];
                var newPackables = packables.Select(packable =>
                    AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GetAssetPath(packable)
                        .Replace(TemplatePath, skinPath))).ToArray();
                atlas.Add(newPackables);
                var removedPath = path.Replace(".", "Removed.");
                AssetDatabase.MoveAsset(path, removedPath);
                SpriteAtlasAsset.Save(atlas, path);
                AssetDatabase.DeleteAsset(removedPath);
            }

            AssetDatabase.Refresh();
        }

        private static string AssetPathToAddress(string path)
        {
            return Path.GetFileNameWithoutExtension(path);
        }
    }
}