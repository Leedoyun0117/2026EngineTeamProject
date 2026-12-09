using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace KBG.EditorTools
{
    internal interface ISceneCatalogFile
    {
        void Save(string path, SceneCatalog catalog);
        SceneCatalog Load(string path);
    }

    [Serializable]
    internal sealed class SceneCatalog
    {
        public List<SceneEntry> scenes = new List<SceneEntry>();
    }

    [Serializable]
    internal sealed class SceneEntry
    {
        public string path;
        public int buildIndex;
    }

    internal abstract class SceneCatalogFile : ISceneCatalogFile
    {
        public void Save(string path, SceneCatalog catalog)
        {
            File.WriteAllText(path, Serialize(catalog));
        }

        public SceneCatalog Load(string path)
        {
            var catalog = Deserialize(File.ReadAllText(path));
            if (catalog?.scenes == null)
                throw new InvalidDataException("The file must contain a scenes list.");

            return catalog;
        }

        protected abstract string Serialize(SceneCatalog catalog);
        protected abstract SceneCatalog Deserialize(string text);
    }

    internal sealed class JsonSceneCatalogFile : SceneCatalogFile
    {
        protected override string Serialize(SceneCatalog catalog)
        {
            return JsonUtility.ToJson(catalog, true);
        }

        protected override SceneCatalog Deserialize(string text)
        {
            return JsonUtility.FromJson<SceneCatalog>(text);
        }
    }

    internal static class SceneCatalogMenu
    {
        private static readonly ISceneCatalogFile CatalogFile = new JsonSceneCatalogFile();

        [MenuItem("Tools/KBG/Export Build Scene List")]
        private static void Export()
        {
            string path = EditorUtility.SaveFilePanel("Export build scenes", "", "CursorScenes", "json");
            if (string.IsNullOrEmpty(path))
                return;

            var catalog = new SceneCatalog
            {
                scenes = EditorBuildSettings.scenes
                    .Where(scene => scene.enabled)
                    .Select((scene, index) => new SceneEntry { path = scene.path, buildIndex = index })
                    .ToList()
            };

            RunFileOperation("Export", () =>
            {
                CatalogFile.Save(path, catalog);
                Debug.Log($"Exported {catalog.scenes.Count} build scenes to {path}");
            });
        }

        [MenuItem("Tools/KBG/Read Build Scene List")]
        private static void Read()
        {
            string path = EditorUtility.OpenFilePanel("Read build scenes", "", "json");
            if (string.IsNullOrEmpty(path))
                return;

            RunFileOperation("Read", () =>
            {
                SceneCatalog catalog = CatalogFile.Load(path);
                Debug.Log(string.Join(Environment.NewLine, catalog.scenes
                    .Select(scene => $"{scene.buildIndex}: {scene.path}")));
            });
        }

        private static void RunFileOperation(string operation, Action action)
        {
            try
            {
                action();
            }
            catch (InvalidDataException ex)
            {
                Debug.LogError($"{operation} failed: {ex.Message}");
            }
            catch (IOException ex)
            {
                Debug.LogError($"{operation} failed: {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                Debug.LogError($"{operation} failed: {ex.Message}");
            }
            catch (ArgumentException ex)
            {
                Debug.LogError($"{operation} failed: {ex.Message}");
            }
        }
    }
}
