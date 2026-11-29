using System.Collections.Generic;

namespace Deadzone.Core
{
    public static partial class Loc
    {
        private static readonly Dictionary<string, string[]> RecruitmentTable = new Dictionary<string, string[]>
        {
            { "recruit.title", new[] { "Kahraman Alımı", "Hero Recruitment" } },
            { "recruit.single", new[] { "1 Alım · 1 Bilet", "1 Recruit · 1 Ticket" } },
            { "recruit.ten", new[] { "10 Alım · 10 Bilet", "10 Recruits · 10 Tickets" } },
            { "recruit.daily", new[] { "Ücretsiz Günlük Alım", "Free Daily Recruit" } },
            { "recruit.daily.used", new[] { "Günlük alım kullanıldı", "Daily recruit used" } },
            { "recruit.daily.reset", new[] { "Günlük alım 00.00 UTC’de yenilenir.", "Daily recruitment resets at 00:00 UTC." } },
            { "recruit.daily.reward", new[] { "Günlük alım ayrıca {0} bilet kazandırır.", "The daily recruit also awards {0} ticket(s)." } },
            { "recruit.daily.shards", new[] { "Günlük alım, kilitli kahramanlara açılana kadar en fazla {0} parça verir.", "The daily recruit grants up to {0} shards per locked hero toward unlocking them." } },
            { "recruit.ticket", new[] { "Alım Bileti", "Recruitment Ticket" } },
            { "recruit.ticket.count", new[] { "Bilet: {0}", "Tickets: {0}" } },
            { "recruit.ticket.help", new[] { "Kahraman Alımı ekranında kullanılır.", "Use in the Hero Recruitment screen." } },
            { "recruit.shard.help", new[] { "Bu kahramanı açmak veya yıldızını yükseltmek için kullanılır.", "Used to unlock this hero or raise their star rank." } },
            { "recruit.shard.marcus", new[] { "Marcus Parçası", "Marcus Shard" } },
            { "recruit.shard.raven", new[] { "Raven Parçası", "Raven Shard" } },
            { "recruit.shard.viktor", new[] { "Viktor Parçası", "Viktor Shard" } },
            { "recruit.shard.nyx", new[] { "Nyx Parçası", "Nyx Shard" } },
            { "recruit.shard.engineer", new[] { "Engineer Parçası", "Engineer Shard" } },
            { "recruit.shard.mira", new[] { "Mira Parçası", "Mira Shard" } },
            { "recruit.odds", new[] { "Nadirlik olasılıkları", "Rank odds" } },
            { "recruit.results", new[] { "Alım Sonuçları", "Recruitment Results" } },
            { "recruit.new", new[] { "Kadroya katıldı", "Joined roster" } },
            { "recruit.duplicate", new[] { "+{0} parça", "+{0} shards" } },
            { "recruit.unlock", new[] { "Parçalarla Aç", "Unlock With Shards" } },
            { "recruit.shards", new[] { "Parça: {0} / {1}", "Shards: {0} / {1}" } },
            { "recruit.unlocked", new[] { "{0} kadroya katıldı.", "{0} joined the roster." } },
            { "hero.progression", new[] { "Yıldız ve Yetenek", "Stars and Skills" } },
            { "hero.star", new[] { "Yıldız Geliştirme", "Star Upgrade" } },
            { "hero.star.rank", new[] { "Yıldız: {0} / {1}", "Stars: {0} / {1}" } },
            { "hero.star.raise", new[] { "Yıldız Yükselt", "Raise Star Rank" } },
            { "hero.skill", new[] { "Yetenek Geliştirme", "Skill Upgrade" } },
            { "hero.skill.level", new[] { "{0} · Sv. {1}/{2}", "{0} · Lv. {1}/{2}" } },
            { "hero.skill.requirement", new[] { "Sonraki seviye için kahraman seviyesi {0} gerekir.", "Next upgrade requires hero level {0}." } },
            { "hero.skill.cost", new[] { "Geliştirme maliyeti: {0}", "Upgrade cost: {0}" } },
            { "hero.skill.book.cost", new[] { "Geliştirme için {0} adet yetenek kitabı gerekir.", "Requires {0} ability book(s) for upgrade." } },
            { "hero.skill.raise", new[] { "Yetenek Yükselt", "Upgrade Skill" } },
            { "hero.progression.no_tickets", new[] { "Yetersiz alım bileti", "Not enough recruitment tickets" } },
            { "hero.progression.no_shards", new[] { "Yetersiz kahraman parçası", "Not enough hero shards" } },
            { "hero.progression.max_stars", new[] { "Azami yıldız", "Maximum star rank" } },
            { "hero.progression.max_skill", new[] { "Azami yetenek seviyesi", "Maximum skill level" } },
            { "hero.progression.full", new[] { "Ödül için envanterde yer yok.", "Inventory is full for this reward." } },
            { "hero.progression.refresh", new[] { "İşlem uygulanamadı. Bilgiler güncellendi.", "Action unavailable. The view was updated." } },
            { "ability.nyx_triage", new[] { "Saha Müdahalesi", "Field Triage" } },
            { "ability.nyx_triage.desc", new[] { "Birlik sağlığını %{0} artırır.", "Raises troop health by {0}%." } },
            { "ability.nyx_resolve", new[] { "Saha Direnci", "Field Resilience" } },
            { "ability.nyx_resolve.desc", new[] { "Savunmayı %{0} artırır.", "Raises defense by {0}%." } },
            { "ability.engineer_reinforce", new[] { "Takviye", "Reinforce" } },
            { "ability.engineer_reinforce.desc", new[] { "Birlik savunmasını %{0} artırır.", "Raises troop defense by {0}%." } },
            { "ability.engineer_support", new[] { "Teknik Destek", "Technical Support" } },
            { "ability.engineer_support.desc", new[] { "Liderliği %{0} artırır.", "Raises leadership by {0}%." } },
            { "ability.mira_scan", new[] { "Hava Taraması", "Aerial Scan" } },
            { "ability.mira_scan.desc", new[] { "Birlik saldırısını %{0} artırır.", "Raises troop attack by {0}%." } },
            { "ability.mira_watch", new[] { "Gözcü Drone", "Watcher Drone" } },
            { "ability.mira_watch.desc", new[] { "Kritik vuruş şansını %{0} artırır.", "Raises critical hit chance by {0}%." } }
        };
    }
}
