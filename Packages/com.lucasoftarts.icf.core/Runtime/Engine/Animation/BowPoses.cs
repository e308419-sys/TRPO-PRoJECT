// Copyright (c) 2026 Lucasoft Arts.
namespace LucasoftArts.InfiniteCharacterForge
{
    public partial struct ForgePose
    {
        // Bow state for theme bows: set by a theme's FirearmPose hook, read by its weapon painter and Shots hook.

        /// <summary>The string is drawn back to the near hand (an arrow on it).</summary>
        public int BowDraw;
        /// <summary>The arrow has just left the bow and flies on.</summary>
        public int ArrowFlight;
        /// <summary>Reload: 1 = an arrow pulled from the quiver over the shoulder, 2 = brought forward to the string.</summary>
        public int ArrowInHand;
        /// <summary>An arrow rests on the string, not yet drawn.</summary>
        public bool ArrowNocked;
    }
}
