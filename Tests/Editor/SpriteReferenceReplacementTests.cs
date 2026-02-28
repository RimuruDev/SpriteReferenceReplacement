/*
 * Copyright (c) 2026 AbyssMoth
 * Author: RimuruDev
 * Licensed under the MIT License. See LICENSE in the package root for license information.
 */

using System;
using NUnit.Framework;

namespace AbyssMoth.Tests
{
    public sealed class SpriteReferenceReplacementLocalizationTests
    {
        [Test]
        public void DefaultLanguage_IsEnglish()
        {
            Assert.That(
                SpriteReferenceReplacementLocalization.DefaultLanguage,
                Is.EqualTo(SpriteReferenceReplacementLanguage.English));
        }

        [Test]
        public void RussianTexts_AreAvailable()
        {
            var texts = SpriteReferenceReplacementLocalization.GetTexts(SpriteReferenceReplacementLanguage.Russian);

            Assert.That(texts.ReplaceDialogTitle, Is.EqualTo("Замена ссылок на Sprite"));
            Assert.That(texts.ProgressScenes, Is.EqualTo("Сцены"));
        }
    }

    public sealed class SpriteReferenceReplacementReportTests
    {
        [Test]
        public void BuildSummary_UsesSelectedLanguage()
        {
            var report = new SpriteReferenceReplacementReport(null, null, replacementMode: false);
            report.AddMatch("Assets/Test.asset", "Target", "m_Sprite", SpriteReferenceAssetKind.Asset);
            report.MarkCancelled();

            Assert.That(
                report.BuildSummary(SpriteReferenceReplacementLanguage.English),
                Is.EqualTo("Scan result: 1 match in 1 asset [cancelled]"));

            Assert.That(
                report.BuildSummary(SpriteReferenceReplacementLanguage.Russian),
                Is.EqualTo("Результат сканирования: 1 совпадение в 1 ресурс [отменено]"));
        }

        [Test]
        public void BuildConsoleReport_SortsByDescendingCount_AndAppliesLimit()
        {
            var report = new SpriteReferenceReplacementReport(null, null, replacementMode: false);
            report.AddMatch("Assets/B.asset", "Target B", "m_Sprite", SpriteReferenceAssetKind.Asset);
            report.AddMatch("Assets/A.asset", "Target A", "m_Sprite", SpriteReferenceAssetKind.Prefab);
            report.AddMatch("Assets/B.asset", "Target B", "m_SpriteSecondary", SpriteReferenceAssetKind.Asset);

            var consoleReport = report.BuildConsoleReport(SpriteReferenceReplacementLanguage.English, 1);
            var firstAssetIndex = consoleReport.IndexOf("- [Asset] Assets/B.asset -> 2", StringComparison.Ordinal);
            var overflowIndex = consoleReport.IndexOf("- ... +1 more assets", StringComparison.Ordinal);

            Assert.That(firstAssetIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(overflowIndex, Is.GreaterThan(firstAssetIndex));
            Assert.That(consoleReport, Does.Not.Contain("Assets/A.asset"));
        }
    }
}
