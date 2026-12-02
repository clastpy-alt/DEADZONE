using System.Collections.Generic;

namespace Deadzone.Core
{
    public static partial class Loc
    {
        // 7.txt §31: short cinematic prologue (painted panels, skippable). Every line is TR/EN.
        private static readonly Dictionary<string, string[]> IntroTable = new Dictionary<string, string[]>
        {
            { "login.cinematic", new[] { "Sinematik", "Cinematic" } },
            { "intro.skip", new[] { "Atla", "Skip" } },
            { "intro.scene1.title", new[] { "Şehir düştü", "The city fell" } },
            { "intro.scene1.body", new[] { "Biyolojik felaket şehirleri sessizliğe gömdü. Sokaklar boş, gökyüzü külle kaplı.", "The biological disaster buried the cities in silence. The streets are empty, the sky covered in ash." } },
            { "intro.scene2.title", new[] { "Ordu toplandı", "The army regrouped" } },
            { "intro.scene2.body", new[] { "Hayatta kalan birlikler tahkim edilmiş karargâhlarda son savunmayı hazırlıyor.", "The surviving units prepare the last defense in fortified headquarters." } },
            { "intro.scene3.title", new[] { "Enfeksiyon yayıldı", "The infection spread" } },
            { "intro.scene3.body", new[] { "Enfekte sürüler harabelerde kol geziyor; her gölge bir tehdit.", "Infected hordes roam the ruins; every shadow is a threat." } },
            { "intro.scene4.title", new[] { "Son imparatorluk", "The last empire" } },
            { "intro.scene4.body", new[] { "Sen, son imparatorluğu yeniden kurmakla görevli komutansın.", "You are the commander tasked with rebuilding the last empire." } },
            { "intro.scene5.title", new[] { "DEADZONE", "DEADZONE" } },
            { "intro.scene5.body", new[] { "Son İmparatorluk seni bekliyor.", "The Last Empire awaits you." } }
        };
    }
}
