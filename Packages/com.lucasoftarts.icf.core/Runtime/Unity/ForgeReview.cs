// Copyright (c) 2026 Lucasoft Arts.
using System.Collections.Generic;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>Where the review buttons lead.</summary>
    public static class ForgeReview
    {
        private const string Publisher = "https://assetstore.unity.com/publishers/162590";

        // shortcut: only the themes on sale as of 2026-12-16; add a theme's Asset Store id when it is published.
        private static readonly Dictionary<string, int> StoreIds = new Dictionary<string, int>
        {
            { "", 436268 }, // the Core (Starter Pack)
            { "Age of Gunpowder", 418102 },
            { "Alien Swarm", 419840 },
            { "Ancient Armies", 421642 },
            { "Animals", 419200 },
            { "Apocalypse", 418758 },
            { "Beasts", 419132 },
            { "Christmas", 420682 },
            { "Cozy Life", 419106 },
            { "Cyberpunk", 418460 },
            { "Fantasy", 418854 },
            { "Horror", 420686 },
            { "Modern Army", 421036 },
            { "Pirates", 418798 },
            { "Shogun", 420696 },
            { "Space Empire", 418628 },
            { "Steampunk", 418458 },
            { "Superheroes", 420294 },
            { "Vikings", 421644 },
            { "Wasteland", 418540 },
            { "Wild West", 420704 },
        };

        /// <summary>The reviews on a theme's Asset Store page ("": the Core's); the publisher's page for any other name or null.</summary>
        public static string Url(string theme) =>
            theme != null && StoreIds.TryGetValue(theme, out int id) ? "https://assetstore.unity.com/packages/slug/" + id + "#reviews" : Publisher;
    }
}
