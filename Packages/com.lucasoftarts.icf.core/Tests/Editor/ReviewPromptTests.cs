// Copyright (c) 2026 Lucasoft Arts.
using LucasoftArts.InfiniteCharacterForge.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace LucasoftArts.InfiniteCharacterForge.Tests
{
    public sealed class ReviewPromptTests
    {
        [Test]
        public void AsksOnEveryThirdExportUntilAnswered()
        {
            int saved = EditorPrefs.GetInt(ReviewPrompt.Key, 0);
            try
            {
                EditorPrefs.SetInt(ReviewPrompt.Key, 0);
                for (int i = 1; i <= 2 * ReviewPrompt.ExportsBeforeAsking; i++)
                    Assert.AreEqual(i % ReviewPrompt.ExportsBeforeAsking == 0, ReviewPrompt.CountExport(), "export " + i);

                EditorPrefs.SetInt(ReviewPrompt.Key, -1); // reviewed, or "Don't Ask Again"
                for (int i = 0; i <= ReviewPrompt.ExportsBeforeAsking; i++)
                    Assert.IsFalse(ReviewPrompt.CountExport());
            }
            finally
            {
                EditorPrefs.SetInt(ReviewPrompt.Key, saved);
            }
        }
    }
}
