/*
 * Copyright (c) 2026 AbyssMoth
 * Author: RimuruDev
 * Licensed under the MIT License. See LICENSE in the package root for license information.
 */

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AbyssMoth
{
    internal enum SpriteReferenceAssetKind
    {
        Scene = 0,
        Prefab = 1,
        Asset = 2,
        AnimationClip = 3
    }

    internal readonly struct SpriteReferenceMatch
    {
        public SpriteReferenceMatch(
            string assetPath,
            string objectPath,
            string propertyPath,
            SpriteReferenceAssetKind kind)
        {
            AssetPath = assetPath ?? string.Empty;
            ObjectPath = objectPath ?? string.Empty;
            PropertyPath = propertyPath ?? string.Empty;
            Kind = kind;
        }

        public string AssetPath { get; }
        public string ObjectPath { get; }
        public string PropertyPath { get; }
        public SpriteReferenceAssetKind Kind { get; }
    }

    internal sealed class SpriteReferenceReplacementReport
    {
        private const int DefaultMaxAssetsInConsoleReport = 512;

        private readonly List<SpriteReferenceMatch> matches = new();
        private readonly Dictionary<string, int> perAssetCounts = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SpriteReferenceAssetKind> perAssetKinds = new(StringComparer.OrdinalIgnoreCase);

        public SpriteReferenceReplacementReport(Sprite sourceSprite, Sprite replacementSprite, bool replacementMode)
        {
            SourceSprite = sourceSprite;
            ReplacementSprite = replacementSprite;
            ReplacementMode = replacementMode;
        }

        public Sprite SourceSprite { get; }
        public Sprite ReplacementSprite { get; }
        public bool ReplacementMode { get; }
        public bool Cancelled { get; private set; }
        public IReadOnlyList<SpriteReferenceMatch> Matches => matches;
        public int MatchCount => matches.Count;
        public int AssetCount => perAssetCounts.Count;

        public void MarkCancelled() =>
            Cancelled = true;

        public void AddMatch(
            string assetPath,
            string objectPath,
            string propertyPath,
            SpriteReferenceAssetKind kind)
        {
            var normalizedAssetPath = assetPath ?? string.Empty;
            matches.Add(new SpriteReferenceMatch(normalizedAssetPath, objectPath, propertyPath, kind));

            if (perAssetCounts.TryGetValue(normalizedAssetPath, out var count))
                perAssetCounts[normalizedAssetPath] = count + 1;
            else
                perAssetCounts[normalizedAssetPath] = 1;

            perAssetKinds[normalizedAssetPath] = kind;
        }

        public string BuildSummary(SpriteReferenceReplacementLanguage language) =>
            SpriteReferenceReplacementLocalization.BuildSummary(language, ReplacementMode, MatchCount, AssetCount, Cancelled);

        public string BuildConsoleReport(
            SpriteReferenceReplacementLanguage language,
            int maxAssets = DefaultMaxAssetsInConsoleReport)
        {
            var texts = SpriteReferenceReplacementLocalization.GetTexts(language);
            var builder = new StringBuilder(capacity: 4096);

            builder.AppendLine(texts.ConsoleHeader);
            builder.AppendLine(BuildSummary(language));
            builder.AppendLine(
                SpriteReferenceReplacementLocalization.Format(
                    texts.ConsoleSourceFormat,
                    SpriteReferenceReplacementLocalization.GetAssetPathOrFallback(SourceSprite, language)));

            if (ReplacementMode)
            {
                builder.AppendLine(
                    SpriteReferenceReplacementLocalization.Format(
                        texts.ConsoleReplacementFormat,
                        SpriteReferenceReplacementLocalization.GetAssetPathOrFallback(ReplacementSprite, language)));
            }

            if (perAssetCounts.Count <= 0)
                return builder.ToString();

            builder.AppendLine(texts.ConsoleAssetsHeader);

            var entries = new List<KeyValuePair<string, int>>(perAssetCounts);
            entries.Sort(static (a, b) =>
            {
                var byCount = b.Value.CompareTo(a.Value);
                return byCount != 0
                    ? byCount
                    : string.CompareOrdinal(a.Key, b.Key);
            });

            var limit = Mathf.Min(maxAssets, entries.Count);
            for (var i = 0; i < limit; i++)
            {
                var entry = entries[i];
                var kind = perAssetKinds.TryGetValue(entry.Key, out var value)
                    ? value.ToString()
                    : "Unknown";

                builder.AppendLine($"- [{kind}] {entry.Key} -> {entry.Value}");
            }

            if (entries.Count > limit)
            {
                builder.AppendLine(
                    SpriteReferenceReplacementLocalization.Format(
                        texts.ConsoleMoreAssetsFormat,
                        entries.Count - limit));
            }

            return builder.ToString();
        }
    }

    internal static class SpriteReferenceReplacementService
    {
        private const string AssetsPathPrefix = "Assets/";
        private const string RootAnimationBindingPath = "(root)";
        private const int HierarchyPathCapacity = 16;
        private static readonly string[] AssetSearchFolders = { "Assets" };

        public static SpriteReferenceReplacementReport Scan(
            Sprite sourceSprite,
            SpriteReferenceReplacementLanguage language) =>
            Execute(sourceSprite, replacementSprite: null, replace: false, language);

        public static SpriteReferenceReplacementReport Replace(
            Sprite sourceSprite,
            Sprite replacementSprite,
            SpriteReferenceReplacementLanguage language) =>
            Execute(sourceSprite, replacementSprite, replace: true, language);

        private static SpriteReferenceReplacementReport Execute(
            Sprite sourceSprite,
            Sprite replacementSprite,
            bool replace,
            SpriteReferenceReplacementLanguage language)
        {
            var texts = SpriteReferenceReplacementLocalization.GetTexts(language);
            var report = new SpriteReferenceReplacementReport(sourceSprite, replacementSprite, replace);

            if (sourceSprite == null)
                return report;

            if (replace && replacementSprite == null)
                return report;

            var undoGroup = -1;
            var undoRecordedObjects = new HashSet<int>();
            var originalSceneSetup = Array.Empty<SceneSetup>();
            var restoreSceneSetup = false;

            if (replace)
            {
                Undo.IncrementCurrentGroup();
                undoGroup = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName(texts.UndoName);
            }

            try
            {
                var scenePaths = CollectAssetPaths("t:Scene");
                var prefabPaths = CollectAssetPaths("t:Prefab");
                var skipPaths = new HashSet<string>(scenePaths, StringComparer.OrdinalIgnoreCase);
                skipPaths.UnionWith(prefabPaths);

                var otherAssetPaths = CollectOtherAssetPaths(skipPaths);
                var totalSteps = Mathf.Max(1, scenePaths.Count + prefabPaths.Count + otherAssetPaths.Count);
                var currentStep = 0;

                if (scenePaths.Count > 0)
                {
                    originalSceneSetup = EditorSceneManager.GetSceneManagerSetup();
                    restoreSceneSetup = true;

                    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    {
                        report.MarkCancelled();
                        return report;
                    }
                }

                for (var i = 0; i < scenePaths.Count; i++)
                {
                    var scenePath = scenePaths[i];
                    if (DisplayProgress(texts, texts.ProgressScenes, scenePath, currentStep, totalSteps))
                    {
                        report.MarkCancelled();
                        return report;
                    }

                    ProcessScene(
                        scenePath,
                        sourceSprite,
                        replacementSprite,
                        replace,
                        texts.UndoName,
                        undoRecordedObjects,
                        report);

                    currentStep++;
                }

                for (var i = 0; i < prefabPaths.Count; i++)
                {
                    var prefabPath = prefabPaths[i];
                    if (DisplayProgress(texts, texts.ProgressPrefabs, prefabPath, currentStep, totalSteps))
                    {
                        report.MarkCancelled();
                        return report;
                    }

                    ProcessPrefab(
                        prefabPath,
                        sourceSprite,
                        replacementSprite,
                        replace,
                        texts.UndoName,
                        undoRecordedObjects,
                        report);

                    currentStep++;
                }

                for (var i = 0; i < otherAssetPaths.Count; i++)
                {
                    var assetPath = otherAssetPaths[i];
                    if (DisplayProgress(texts, texts.ProgressAssets, assetPath, currentStep, totalSteps))
                    {
                        report.MarkCancelled();
                        return report;
                    }

                    ProcessAsset(
                        assetPath,
                        sourceSprite,
                        replacementSprite,
                        replace,
                        texts.UndoName,
                        undoRecordedObjects,
                        report);

                    currentStep++;
                }

                if (replace)
                    AssetDatabase.SaveAssets();

                return report;
            }
            finally
            {
                if (restoreSceneSetup)
                    EditorSceneManager.RestoreSceneManagerSetup(originalSceneSetup);

                EditorUtility.ClearProgressBar();

                if (replace && undoGroup >= 0)
                    Undo.CollapseUndoOperations(undoGroup);
            }
        }

        private static void ProcessScene(
            string scenePath,
            Sprite sourceSprite,
            Sprite replacementSprite,
            bool replace,
            string undoName,
            HashSet<int> undoRecordedObjects,
            SpriteReferenceReplacementReport report)
        {
            if (string.IsNullOrWhiteSpace(scenePath))
                return;

            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
                return;

            var sceneModified = false;
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                var root = roots[i];
                sceneModified |= ProcessHierarchy(
                    root,
                    scenePath,
                    SpriteReferenceAssetKind.Scene,
                    sourceSprite,
                    replacementSprite,
                    replace,
                    undoName,
                    undoRecordedObjects,
                    report);
            }

            if (!replace || !sceneModified)
                return;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void ProcessPrefab(
            string prefabPath,
            Sprite sourceSprite,
            Sprite replacementSprite,
            bool replace,
            string undoName,
            HashSet<int> undoRecordedObjects,
            SpriteReferenceReplacementReport report)
        {
            if (string.IsNullOrWhiteSpace(prefabPath))
                return;

            var prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            if (prefabRoot == null)
                return;

            try
            {
                var modified = ProcessHierarchy(
                    prefabRoot,
                    prefabPath,
                    SpriteReferenceAssetKind.Prefab,
                    sourceSprite,
                    replacementSprite,
                    replace,
                    undoName,
                    undoRecordedObjects,
                    report);

                if (replace && modified)
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static void ProcessAsset(
            string assetPath,
            Sprite sourceSprite,
            Sprite replacementSprite,
            bool replace,
            string undoName,
            HashSet<int> undoRecordedObjects,
            SpriteReferenceReplacementReport report)
        {
            if (string.IsNullOrWhiteSpace(assetPath))
                return;

            var assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (assets.Length == 0)
                return;

            for (var i = 0; i < assets.Length; i++)
            {
                var asset = assets[i];
                if (asset == null || ShouldSkipAssetObject(asset))
                    continue;

                if (asset is AnimationClip animationClip)
                {
                    ProcessAnimationClip(
                        assetPath,
                        animationClip,
                        sourceSprite,
                        replacementSprite,
                        replace,
                        undoName,
                        undoRecordedObjects,
                        report);

                    continue;
                }

                ProcessSerializedObject(
                    asset,
                    assetPath,
                    ResolveAssetObjectPath(asset),
                    SpriteReferenceAssetKind.Asset,
                    sourceSprite,
                    replacementSprite,
                    replace,
                    undoName,
                    undoRecordedObjects,
                    report);
            }
        }

        private static bool ProcessHierarchy(
            GameObject root,
            string assetPath,
            SpriteReferenceAssetKind kind,
            Sprite sourceSprite,
            Sprite replacementSprite,
            bool replace,
            string undoName,
            HashSet<int> undoRecordedObjects,
            SpriteReferenceReplacementReport report)
        {
            var modified = false;
            var transforms = root.GetComponentsInChildren<Transform>(includeInactive: true);
            for (var i = 0; i < transforms.Length; i++)
            {
                var current = transforms[i];

                modified |= ProcessSerializedObject(
                    current.gameObject,
                    assetPath,
                    BuildObjectPath(current.gameObject),
                    kind,
                    sourceSprite,
                    replacementSprite,
                    replace,
                    undoName,
                    undoRecordedObjects,
                    report);

                var components = current.GetComponents<Component>();
                for (var j = 0; j < components.Length; j++)
                {
                    var component = components[j];
                    if (component == null)
                        continue;

                    modified |= ProcessSerializedObject(
                        component,
                        assetPath,
                        BuildObjectPath(component),
                        kind,
                        sourceSprite,
                        replacementSprite,
                        replace,
                        undoName,
                        undoRecordedObjects,
                        report);
                }
            }

            return modified;
        }

        private static bool ProcessSerializedObject(
            UnityEngine.Object targetObject,
            string assetPath,
            string objectPath,
            SpriteReferenceAssetKind kind,
            Sprite sourceSprite,
            Sprite replacementSprite,
            bool replace,
            string undoName,
            HashSet<int> undoRecordedObjects,
            SpriteReferenceReplacementReport report)
        {
            if (targetObject == null || sourceSprite == null)
                return false;

            SerializedObject serializedObject;
            try
            {
                serializedObject = new SerializedObject(targetObject);
            }
            catch
            {
                return false;
            }

            var iterator = serializedObject.GetIterator();
            var modified = false;
            const bool EnterChildren = true;

            while (iterator.Next(EnterChildren))
            {
                if (iterator.propertyType != SerializedPropertyType.ObjectReference)
                    continue;

                if (iterator.objectReferenceValue != sourceSprite)
                    continue;

                if (ShouldSkipPrefabInstanceProperty(targetObject, iterator))
                    continue;

                report.AddMatch(assetPath, objectPath, iterator.propertyPath, kind);

                if (!replace)
                    continue;

                RecordUndo(targetObject, undoRecordedObjects, undoName);
                iterator.objectReferenceValue = replacementSprite;
                modified = true;
            }

            if (!replace || !modified)
                return modified;

            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(targetObject);
            return true;
        }

        private static void ProcessAnimationClip(
            string assetPath,
            AnimationClip animationClip,
            Sprite sourceSprite,
            Sprite replacementSprite,
            bool replace,
            string undoName,
            HashSet<int> undoRecordedObjects,
            SpriteReferenceReplacementReport report)
        {
            if (animationClip == null || sourceSprite == null)
                return;

            var bindings = AnimationUtility.GetObjectReferenceCurveBindings(animationClip);
            if (bindings.Length == 0)
                return;

            for (var i = 0; i < bindings.Length; i++)
            {
                var binding = bindings[i];
                var keyframes = AnimationUtility.GetObjectReferenceCurve(animationClip, binding);
                if (keyframes == null || keyframes.Length == 0)
                    continue;

                var changed = false;
                for (var keyIndex = 0; keyIndex < keyframes.Length; keyIndex++)
                {
                    if (keyframes[keyIndex].value != sourceSprite)
                        continue;

                    var clipObjectPath = string.IsNullOrWhiteSpace(binding.path)
                        ? RootAnimationBindingPath
                        : binding.path;

                    var propertyPath = $"{binding.propertyName} [{binding.type.Name}] key:{keyIndex}";

                    report.AddMatch(
                        assetPath,
                        $"{animationClip.name} [AnimationClipCurve/{clipObjectPath}]",
                        propertyPath,
                        SpriteReferenceAssetKind.AnimationClip);

                    if (!replace)
                        continue;

                    RecordUndo(animationClip, undoRecordedObjects, undoName);

                    var keyframe = keyframes[keyIndex];
                    keyframe.value = replacementSprite;
                    keyframes[keyIndex] = keyframe;
                    changed = true;
                }

                if (!replace || !changed)
                    continue;

                AnimationUtility.SetObjectReferenceCurve(animationClip, binding, keyframes);
                EditorUtility.SetDirty(animationClip);
            }
        }

        private static bool ShouldSkipPrefabInstanceProperty(UnityEngine.Object targetObject, SerializedProperty property)
        {
            var gameObject = targetObject switch
            {
                Component component => component.gameObject,
                GameObject directGameObject => directGameObject,
                _ => null
            };

            if (gameObject == null || !PrefabUtility.IsPartOfPrefabInstance(gameObject))
                return false;

            return !property.prefabOverride;
        }

        private static void RecordUndo(
            UnityEngine.Object targetObject,
            HashSet<int> undoRecordedObjects,
            string undoName)
        {
            if (targetObject == null)
                return;

            var instanceId = targetObject.GetInstanceID();
            if (!undoRecordedObjects.Add(instanceId))
                return;

            Undo.RecordObject(targetObject, undoName);
        }

        private static List<string> CollectAssetPaths(string filter)
        {
            var guids = AssetDatabase.FindAssets(filter, AssetSearchFolders);
            var paths = new List<string>(guids.Length);

            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrWhiteSpace(path))
                    continue;

                paths.Add(path);
            }

            paths.Sort(StringComparer.OrdinalIgnoreCase);
            return paths;
        }

        private static List<string> CollectOtherAssetPaths(HashSet<string> skipPaths)
        {
            var result = new List<string>(capacity: 1024);
            var paths = AssetDatabase.GetAllAssetPaths();

            for (var i = 0; i < paths.Length; i++)
            {
                var path = paths[i];
                if (string.IsNullOrWhiteSpace(path))
                    continue;

                if (!path.StartsWith(AssetsPathPrefix, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (skipPaths != null && skipPaths.Contains(path))
                    continue;

                if (AssetDatabase.IsValidFolder(path))
                    continue;

                if (ShouldSkipAssetPath(path))
                    continue;

                result.Add(path);
            }

            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        private static bool ShouldSkipAssetPath(string assetPath)
        {
            var mainType = AssetDatabase.GetMainAssetTypeAtPath(assetPath);
            if (mainType == null)
                return true;

            if (mainType == typeof(SceneAsset) || mainType == typeof(GameObject))
                return true;

            if (mainType == typeof(Texture2D) ||
                mainType == typeof(Sprite) ||
                mainType == typeof(MonoScript) ||
                mainType == typeof(DefaultAsset) ||
                mainType == typeof(Shader) ||
                mainType == typeof(TextAsset) ||
                mainType == typeof(AudioClip))
            {
                return true;
            }

            return false;
        }

        private static bool ShouldSkipAssetObject(UnityEngine.Object asset) =>
            asset is Sprite or Texture2D or MonoScript or DefaultAsset;

        private static bool DisplayProgress(
            SpriteReferenceReplacementTexts texts,
            string stage,
            string assetPath,
            int currentStep,
            int totalSteps)
        {
            var progress = Mathf.Clamp01(totalSteps <= 0
                ? 0f
                : (currentStep + 1f) / totalSteps);

            var label = $"{stage}: {assetPath}";
            return EditorUtility.DisplayCancelableProgressBar(
                texts.ProgressTitle,
                label,
                progress);
        }

        private static string ResolveAssetObjectPath(UnityEngine.Object asset)
        {
            if (asset == null)
                return string.Empty;

            return $"{asset.name} [{asset.GetType().Name}]";
        }

        private static string BuildObjectPath(UnityEngine.Object targetObject)
        {
            switch (targetObject)
            {
                case GameObject gameObject:
                    return BuildHierarchyPath(gameObject.transform);
                case Component component:
                    return $"{BuildHierarchyPath(component.transform)} [{component.GetType().Name}]";
                default:
                    return ResolveAssetObjectPath(targetObject);
            }
        }

        private static string BuildHierarchyPath(Transform transform)
        {
            if (transform == null)
                return string.Empty;

            var names = new List<string>(HierarchyPathCapacity);
            var current = transform;
            while (current != null)
            {
                names.Add(current.name);
                current = current.parent;
            }

            names.Reverse();
            return string.Join("/", names);
        }
    }
}
#endif
