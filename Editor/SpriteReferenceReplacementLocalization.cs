/*
 * Copyright (c) 2026 AbyssMoth
 * Author: RimuruDev
 * Licensed under the MIT License. See LICENSE in the package root for license information.
 */

#if UNITY_EDITOR
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace AbyssMoth
{
    internal enum SpriteReferenceReplacementLanguage
    {
        English = 0,
        Russian = 1
    }

    internal sealed class SpriteReferenceReplacementTexts
    {
        public string WindowTitle { get; set; } = string.Empty;
        public string WindowHeader { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string LanguageLabel { get; set; } = string.Empty;
        public string SourceSpriteLabel { get; set; } = string.Empty;
        public string ReplacementSpriteLabel { get; set; } = string.Empty;
        public string ScanButton { get; set; } = string.Empty;
        public string ReplaceButton { get; set; } = string.Empty;
        public string LastReportLabel { get; set; } = string.Empty;
        public string CopyConsoleReportButton { get; set; } = string.Empty;
        public string ClearReportButton { get; set; } = string.Empty;
        public string MatchesPreviewFormat { get; set; } = string.Empty;
        public string ObjectLabel { get; set; } = string.Empty;
        public string PropertyLabel { get; set; } = string.Empty;
        public string VisibleMatchesTruncatedFormat { get; set; } = string.Empty;
        public string ReplaceDialogTitle { get; set; } = string.Empty;
        public string ReplaceDialogMessageFormat { get; set; } = string.Empty;
        public string ReplaceDialogConfirmButton { get; set; } = string.Empty;
        public string CancelButton { get; set; } = string.Empty;
        public string SummaryFormat { get; set; } = string.Empty;
        public string SummaryScanPrefix { get; set; } = string.Empty;
        public string SummaryReplacePrefix { get; set; } = string.Empty;
        public string CancelledSuffix { get; set; } = string.Empty;
        public string ConsoleHeader { get; set; } = string.Empty;
        public string ConsoleSourceFormat { get; set; } = string.Empty;
        public string ConsoleReplacementFormat { get; set; } = string.Empty;
        public string ConsoleAssetsHeader { get; set; } = string.Empty;
        public string ConsoleMoreAssetsFormat { get; set; } = string.Empty;
        public string ProgressTitle { get; set; } = string.Empty;
        public string ProgressScenes { get; set; } = string.Empty;
        public string ProgressPrefabs { get; set; } = string.Empty;
        public string ProgressAssets { get; set; } = string.Empty;
        public string UndoName { get; set; } = string.Empty;
        public string NullValueToken { get; set; } = string.Empty;
        public string NonAssetToken { get; set; } = string.Empty;
    }

    internal static class SpriteReferenceReplacementLocalization
    {
        public const SpriteReferenceReplacementLanguage DefaultLanguage = SpriteReferenceReplacementLanguage.English;

        private static readonly SpriteReferenceReplacementTexts EnglishTexts = new()
        {
            WindowTitle = "Sprite Replace",
            WindowHeader = "Sprite Reference Replacer",
            Description =
                "Scans Scene, Prefab, Prefab Variant, AnimationClip, and other serializable assets for Sprite references. " +
                "During scan or replace it temporarily switches open scenes for safe processing, may ask to save modified scenes, " +
                "records Undo where possible, and writes a report to the Console.",
            LanguageLabel = "Language",
            SourceSpriteLabel = "Source Sprite",
            ReplacementSpriteLabel = "Replacement Sprite",
            ScanButton = "Scan References",
            ReplaceButton = "Replace References",
            LastReportLabel = "Last Report",
            CopyConsoleReportButton = "Copy Console Report",
            ClearReportButton = "Clear Report",
            MatchesPreviewFormat = "Matches Preview ({0}/{1})",
            ObjectLabel = "Object",
            PropertyLabel = "Property",
            VisibleMatchesTruncatedFormat =
                "Only the first {0} matches are shown in the window. The full aggregated report was written to the Console.",
            ReplaceDialogTitle = "Replace Sprite References",
            ReplaceDialogMessageFormat =
                "The tool will scan the entire project and replace every serialized reference to the selected Sprite.\n\n" +
                "From:\n{0}\n\nTo:\n{1}\n\n" +
                "It is safer to have a commit or backup before running replace.",
            ReplaceDialogConfirmButton = "Replace",
            CancelButton = "Cancel",
            SummaryFormat = "{0}: {1} in {2}",
            SummaryScanPrefix = "Scan result",
            SummaryReplacePrefix = "Replace result",
            CancelledSuffix = " [cancelled]",
            ConsoleHeader = "Sprite Reference Replacer",
            ConsoleSourceFormat = "Source: {0}",
            ConsoleReplacementFormat = "Replacement: {0}",
            ConsoleAssetsHeader = "Assets:",
            ConsoleMoreAssetsFormat = "- ... +{0} more assets",
            ProgressTitle = "Sprite Reference Replacer",
            ProgressScenes = "Scenes",
            ProgressPrefabs = "Prefabs",
            ProgressAssets = "Assets",
            UndoName = "Replace Sprite References",
            NullValueToken = "<null>",
            NonAssetToken = "<not an asset>"
        };

        private static readonly SpriteReferenceReplacementTexts RussianTexts = new()
        {
            WindowTitle = "Замена Sprite",
            WindowHeader = "Замена ссылок на Sprite",
            Description =
                "Ищет ссылки на Sprite в Scene, Prefab, Prefab Variant, AnimationClip и других сериализуемых asset-файлах. " +
                "Во время сканирования или замены временно переключает открытые сцены для безопасной обработки, может попросить " +
                "сохранить изменённые сцены, пишет Undo там, где это возможно, и выводит отчёт в Console.",
            LanguageLabel = "Язык",
            SourceSpriteLabel = "Исходный Sprite",
            ReplacementSpriteLabel = "Новый Sprite",
            ScanButton = "Сканировать ссылки",
            ReplaceButton = "Заменить ссылки",
            LastReportLabel = "Последний отчёт",
            CopyConsoleReportButton = "Скопировать отчёт",
            ClearReportButton = "Очистить отчёт",
            MatchesPreviewFormat = "Предпросмотр совпадений ({0}/{1})",
            ObjectLabel = "Объект",
            PropertyLabel = "Свойство",
            VisibleMatchesTruncatedFormat =
                "В окне показаны только первые {0} совпадений. Полный агрегированный отчёт записан в Console.",
            ReplaceDialogTitle = "Замена ссылок на Sprite",
            ReplaceDialogMessageFormat =
                "Тула пройдёт по всему проекту и заменит все сериализованные ссылки на выбранный Sprite.\n\n" +
                "От:\n{0}\n\nК:\n{1}\n\n" +
                "Перед заменой лучше иметь commit или backup.",
            ReplaceDialogConfirmButton = "Заменить",
            CancelButton = "Отмена",
            SummaryFormat = "{0}: {1} в {2}",
            SummaryScanPrefix = "Результат сканирования",
            SummaryReplacePrefix = "Результат замены",
            CancelledSuffix = " [отменено]",
            ConsoleHeader = "Замена ссылок на Sprite",
            ConsoleSourceFormat = "Исходный Sprite: {0}",
            ConsoleReplacementFormat = "Новый Sprite: {0}",
            ConsoleAssetsHeader = "Assets:",
            ConsoleMoreAssetsFormat = "- ... ещё {0} ресурсов",
            ProgressTitle = "Замена ссылок на Sprite",
            ProgressScenes = "Сцены",
            ProgressPrefabs = "Префабы",
            ProgressAssets = "Assets",
            UndoName = "Замена ссылок на Sprite",
            NullValueToken = "<null>",
            NonAssetToken = "<не asset>"
        };

        public static SpriteReferenceReplacementTexts GetTexts(SpriteReferenceReplacementLanguage language) =>
            language == SpriteReferenceReplacementLanguage.Russian
                ? RussianTexts
                : EnglishTexts;

        public static string Format(string format, params object[] args) =>
            string.Format(CultureInfo.InvariantCulture, format, args);

        public static string BuildSummary(
            SpriteReferenceReplacementLanguage language,
            bool replacementMode,
            int matchCount,
            int assetCount,
            bool cancelled)
        {
            var texts = GetTexts(language);
            var summaryPrefix = replacementMode
                ? texts.SummaryReplacePrefix
                : texts.SummaryScanPrefix;

            var summary = Format(
                texts.SummaryFormat,
                summaryPrefix,
                FormatMatchCount(language, matchCount),
                FormatAssetCount(language, assetCount));

            return cancelled
                ? string.Concat(summary, texts.CancelledSuffix)
                : summary;
        }

        public static string GetAssetPathOrFallback(
            Object asset,
            SpriteReferenceReplacementLanguage language)
        {
            var texts = GetTexts(language);
            if (asset == null)
                return texts.NullValueToken;

            var path = AssetDatabase.GetAssetPath(asset);
            return string.IsNullOrWhiteSpace(path)
                ? texts.NonAssetToken
                : path;
        }

        private static string FormatMatchCount(SpriteReferenceReplacementLanguage language, int value)
        {
            if (language == SpriteReferenceReplacementLanguage.Russian)
                return $"{value} {GetRussianPlural(value, "совпадение", "совпадения", "совпадений")}";

            return value == 1
                ? "1 match"
                : $"{value} matches";
        }

        private static string FormatAssetCount(SpriteReferenceReplacementLanguage language, int value)
        {
            if (language == SpriteReferenceReplacementLanguage.Russian)
                return $"{value} {GetRussianPlural(value, "ресурс", "ресурса", "ресурсов")}";

            return value == 1
                ? "1 asset"
                : $"{value} assets";
        }

        private static string GetRussianPlural(int value, string one, string few, string many)
        {
            var normalized = Mathf.Abs(value) % 100;
            if (normalized is >= 11 and <= 19)
                return many;

            var lastDigit = normalized % 10;
            return lastDigit switch
            {
                1 => one,
                >= 2 and <= 4 => few,
                _ => many
            };
        }
    }
}
#endif
