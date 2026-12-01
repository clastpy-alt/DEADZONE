using System.Collections.Generic;

namespace Deadzone.Core
{
    /// <summary>Eight world biomes from the 2026-12-01 open-world spec.</summary>
    public static partial class Loc
    {
        private static readonly Dictionary<string, string[]> WorldRegionTable = new Dictionary<string, string[]>
        {
            { "world.region.survivoroutskirts", new[] { "Hayatta Kalanların Bölgesi", "Survivor Outskirts" } },
            { "world.region.abandonedmetropolis", new[] { "Terk Edilmiş Metropol", "Abandoned Metropolis" } },
            { "world.region.industrialwasteland", new[] { "Endüstriyel Çorak Bölge", "Industrial Wasteland" } },
            { "world.region.quarantinezone", new[] { "Karantina Bölgesi", "Quarantine Zone" } },
            { "world.region.frozenfrontier", new[] { "Donmuş Sınır", "Frozen Frontier" } },
            { "world.region.desertbadlands", new[] { "Çöl Çoraklığı", "Desert Badlands" } },
            { "world.region.infectedforest", new[] { "Enfekte Orman", "Infected Forest" } },
            { "world.region.deadzonecore", new[] { "Ölü Bölge Çekirdeği", "Deadzone Core" } },
            { "net.server.eu01", new[] { "Avrupa 1", "Europe 1" } },
            { "net.server.eu02", new[] { "Avrupa 2", "Europe 2" } },
            { "net.server.na01", new[] { "Kuzey Amerika 1", "North America 1" } },
            { "net.server.ap01", new[] { "Asya 1", "Asia 1" } },
            { "net.region.eu", new[] { "Avrupa", "Europe" } },
            { "net.region.na", new[] { "Kuzey Amerika", "North America" } },
            { "net.region.ap", new[] { "Asya", "Asia" } },
            { "alliance.boss.titan", new[] { "TITAN", "TITAN" } },
            { "alliance.boss.venom", new[] { "VENOM", "VENOM" } },
            { "alliance.boss.frostborn", new[] { "FROSTBORN", "FROSTBORN" } },
            { "alliance.boss.abomination", new[] { "ABOMINATION", "ABOMINATION" } },
            { "alliance.boss.patientzero", new[] { "PATIENT ZERO", "PATIENT ZERO" } },
            { "alliance.element.earth", new[] { "Toprak", "Earth" } },
            { "alliance.element.toxin", new[] { "Toksin", "Toxin" } },
            { "alliance.element.frost", new[] { "Buz", "Frost" } },
            { "alliance.element.mutation", new[] { "Mutasyon", "Mutation" } },
            { "alliance.element.bio", new[] { "Biyolojik", "Bio" } },
            { "world.bookmark.add", new[] { "Yer İmi", "Bookmark" } },
            { "world.bookmark.remove", new[] { "İmi Kaldır", "Remove" } },
            { "world.bookmark.saved", new[] { "Yer imi güncellendi.", "Bookmark updated." } },
            { "world.bookmark.failed", new[] { "Yer imi eklenemedi (sınır dolu).", "Bookmark was not added (list full)." } }
        };
    }
}
