/*
 * Copyright (c) 2026 AbyssMoth
 * Author: RimuruDev
 * Licensed under the MIT License. See LICENSE in the package root for license information.
 */

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace AbyssMoth
{
    public sealed class SpriteReferenceReplacementWindow : EditorWindow
    {
        private const string MenuItemPath = "AbyssMoth/Sprite Reference Replacer";
        private const int MaxVisibleMatches = 250;
        private const float WindowMinWidth = 640f;
        private const float WindowMinHeight = 420f;
        private const float SmallSpacing = 6f;
        private const float MediumSpacing = 8f;
        private const float LargeSpacing = 10f;
        private const float ActionButtonHeight = 30f;

        [SerializeField] private Sprite sourceSprite;
        [SerializeField] private Sprite replacementSprite;
        [SerializeField] private SpriteReferenceReplacementLanguage language = SpriteReferenceReplacementLocalization.DefaultLanguage;

        private SpriteReferenceReplacementReport lastReport;
        private Vector2 scroll;

        [MenuItem(MenuItemPath)]
        public static void OpenWindow()
        {
            var window = GetWindow<SpriteReferenceReplacementWindow>();
            window.minSize = new Vector2(WindowMinWidth, WindowMinHeight);
            window.UpdateWindowTitle();
            window.Show();
        }

        private void OnEnable() =>
            UpdateWindowTitle();

        private void OnGUI()
        {
            var texts = SpriteReferenceReplacementLocalization.GetTexts(language);

            EditorGUILayout.Space(SmallSpacing);
            EditorGUILayout.LabelField(texts.WindowHeader, EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(texts.Description, MessageType.Info);

            var selectedLanguage = (SpriteReferenceReplacementLanguage)EditorGUILayout.EnumPopup(
                texts.LanguageLabel,
                language);

            if (selectedLanguage != language)
            {
                language = selectedLanguage;
                texts = SpriteReferenceReplacementLocalization.GetTexts(language);
                UpdateWindowTitle();
            }

            sourceSprite = (Sprite)EditorGUILayout.ObjectField(
                texts.SourceSpriteLabel,
                sourceSprite,
                typeof(Sprite),
                allowSceneObjects: false);

            replacementSprite = (Sprite)EditorGUILayout.ObjectField(
                texts.ReplacementSpriteLabel,
                replacementSprite,
                typeof(Sprite),
                allowSceneObjects: false);

            EditorGUILayout.Space(MediumSpacing);

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginDisabledGroup(sourceSprite == null);
                if (GUILayout.Button(texts.ScanButton, GUILayout.Height(ActionButtonHeight)))
                    RunScan();
                EditorGUI.EndDisabledGroup();

                EditorGUI.BeginDisabledGroup(!CanReplace());
                if (GUILayout.Button(texts.ReplaceButton, GUILayout.Height(ActionButtonHeight)))
                    RunReplace();
                EditorGUI.EndDisabledGroup();
            }

            if (lastReport == null)
                return;

            EditorGUILayout.Space(LargeSpacing);
            EditorGUILayout.LabelField(texts.LastReportLabel, EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(lastReport.BuildSummary(language), MessageType.None);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(texts.CopyConsoleReportButton))
                    EditorGUIUtility.systemCopyBuffer = lastReport.BuildConsoleReport(language);

                if (GUILayout.Button(texts.ClearReportButton))
                    lastReport = null;
            }

            if (lastReport == null || lastReport.MatchCount <= 0)
                return;

            EditorGUILayout.Space(SmallSpacing);
            var visibleCount = Mathf.Min(MaxVisibleMatches, lastReport.MatchCount);
            EditorGUILayout.LabelField(
                SpriteReferenceReplacementLocalization.Format(
                    texts.MatchesPreviewFormat,
                    visibleCount,
                    lastReport.MatchCount),
                EditorStyles.boldLabel);

            using var scope = new EditorGUILayout.ScrollViewScope(scroll);
            scroll = scope.scrollPosition;

            for (var i = 0; i < visibleCount; i++)
            {
                var match = lastReport.Matches[i];
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField($"[{match.Kind}] {match.AssetPath}", EditorStyles.boldLabel);
                    EditorGUILayout.LabelField(texts.ObjectLabel, match.ObjectPath);
                    EditorGUILayout.LabelField(texts.PropertyLabel, match.PropertyPath);
                }
            }

            if (lastReport.MatchCount > visibleCount)
            {
                EditorGUILayout.HelpBox(
                    SpriteReferenceReplacementLocalization.Format(
                        texts.VisibleMatchesTruncatedFormat,
                        visibleCount),
                    MessageType.None);
            }
        }

        private bool CanReplace()
        {
            if (sourceSprite == null || replacementSprite == null)
                return false;

            return sourceSprite != replacementSprite;
        }

        private void RunScan()
        {
            lastReport = SpriteReferenceReplacementService.Scan(sourceSprite, language);
            Debug.Log(lastReport.BuildConsoleReport(language));
            Repaint();
        }

        private void RunReplace()
        {
            if (!CanReplace())
                return;

            var texts = SpriteReferenceReplacementLocalization.GetTexts(language);
            var sourcePath = SpriteReferenceReplacementLocalization.GetAssetPathOrFallback(sourceSprite, language);
            var replacementPath = SpriteReferenceReplacementLocalization.GetAssetPathOrFallback(replacementSprite, language);

            var confirmed = EditorUtility.DisplayDialog(
                texts.ReplaceDialogTitle,
                SpriteReferenceReplacementLocalization.Format(
                    texts.ReplaceDialogMessageFormat,
                    sourcePath,
                    replacementPath),
                texts.ReplaceDialogConfirmButton,
                texts.CancelButton);

            if (!confirmed)
                return;

            lastReport = SpriteReferenceReplacementService.Replace(sourceSprite, replacementSprite, language);
            Debug.Log(lastReport.BuildConsoleReport(language));
            Repaint();
        }

        private void UpdateWindowTitle() =>
            titleContent = new GUIContent(SpriteReferenceReplacementLocalization.GetTexts(language).WindowTitle);
    }
}
#endif
