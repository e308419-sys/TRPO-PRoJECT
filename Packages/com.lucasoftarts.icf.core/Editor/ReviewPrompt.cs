// Copyright (c) 2026 Lucasoft Arts.
using UnityEditor;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    /// <summary>
    /// Asks for an Asset Store review after a few successful exports. Never on import or load, and the browser opens only
    /// on the user's click (Asset Store submission guideline 2.5.1.d).
    /// </summary>
    public static class ReviewPrompt
    {
        public const string Key = "LucasoftArts.ICF.ReviewExports";
        public const int ExportsBeforeAsking = 3;
        private const int Never = -1;

        /// <summary>Call after an export has succeeded.</summary>
        public static void Exported()
        {
            if (CountExport())
                EditorApplication.delayCall += Ask; // outside the window's OnGUI
        }

        /// <summary>Counts an export; true when it is time to ask (the count then starts over, so Later asks again).</summary>
        public static bool CountExport()
        {
            int count = EditorPrefs.GetInt(Key, 0);
            if (count == Never)
                return false;
            bool ask = ++count >= ExportsBeforeAsking;
            EditorPrefs.SetInt(Key, ask ? 0 : count);
            return ask;
        }

        private static void Ask()
        {
            // Closing the dialog counts as the cancel button: Later.
            int answer = EditorUtility.DisplayDialogComplex("2D Infinite Character Forge",
                "Are you enjoying the 2D Infinite Character Forge?\n\nWe would love it if you could leave a review on the Asset Store. Your feedback keeps this project alive and helps us keep upgrading it. Thank you!",
                "Leave a Review", "Later", "Don't Ask Again");
            if (answer == 1)
                return;
            EditorPrefs.SetInt(Key, Never);
            if (answer != 0)
                return;
            // With several themes installed there is no telling which one to review: the publisher's page lists them all.
            var themes = ForgeCreatorThemes.All;
            UnityEngine.Application.OpenURL(ForgeReview.Url(themes.Count == 0 ? "" : themes.Count == 1 ? themes[0].Name : null));
        }
    }
}
