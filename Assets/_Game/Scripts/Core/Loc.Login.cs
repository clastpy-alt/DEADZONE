using System.Collections.Generic;

namespace Deadzone.Core
{
    public static partial class Loc
    {
        // 7.txt §30–32: title/login screen (premium login flow). Only features that actually exist are labelled as such.
        private static readonly Dictionary<string, string[]> LoginTable = new Dictionary<string, string[]>
        {
            { "login.dev", new[] { "GELİŞTİRME SÜRÜMÜ", "DEVELOPMENT BUILD" } },
            { "login.version", new[] { "Sürüm {0}", "Version {0}" } },
            { "login.account", new[] { "Hesaba Giriş Yap", "Sign In" } },
            { "login.account.title", new[] { "Hesap Girişi", "Account Sign-In" } },
            { "login.account.body", new[] {
                "Hesap girişi geliştirme modunda kullanılamıyor. İlerlemen bu cihazda saklanıyor; çevrimiçi hesaplar sunucu bağlantısı hazır olduğunda açılacak.",
                "Account sign-in is unavailable in development mode. Your progress is saved on this device; online accounts will open when the backend is connected." } },
            { "login.guest", new[] { "Misafir Olarak Başla", "Play as Guest" } },
            { "login.server", new[] { "Sunucu Seçimi", "Server Selection" } },
            { "login.server.title", new[] { "Sunucu Seçimi", "Server Selection" } },
            { "login.server.note", new[] {
                "Seçim bu cihaza kaydedilir; sunucuya katılma sunucu bağlantısı gerektirir.",
                "The choice is saved on this device; joining a server requires the online backend." } },
            { "login.server.selected", new[] { "Seçili: {0}", "Selected: {0}" } },
            { "login.server.recommended", new[] { "Önerilen", "Recommended" } },
            { "login.server.open", new[] { "Açık", "Open" } },
            { "login.server.full", new[] { "Dolu", "Full" } },
            { "login.server.maintenance", new[] { "Bakımda", "Maintenance" } },
            { "login.settings", new[] { "Ayarlar", "Settings" } },
            { "login.support", new[] { "Destek", "Support" } }
        };
    }
}
