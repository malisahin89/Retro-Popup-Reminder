using System.Globalization;
using System.Resources;

namespace RetroPopup.Properties
{
    /// <summary>
    /// Uygulama genelinde kullanılan çok dilli dizgiler.
    /// Varsayılan dil İngilizce (Strings.en.resx); neutral (Strings.resx) = Türkçe yedek.
    /// Yeni dil eklemek için Strings.xx.resx dosyası ekleyip SupportedLanguages listesine kodu ekleyin.
    /// </summary>
    public static class Strings
    {
        public const string DefaultLanguageCode = "en";

        /// <summary>Desteklenen diller; DisplayName dilin kendi adıyla (autonym) yazılır.</summary>
        public static readonly (string Code, string DisplayName)[] SupportedLanguages =
        {
            (DefaultLanguageCode, "English"),
            ("tr", "Türkçe"),
            ("de", "Deutsch"),
            ("fr", "Français"),
            ("ru", "Русский"),
        };

        private static readonly ResourceManager _rm =
            new("RetroPopup.Properties.Strings", typeof(Strings).Assembly);

        /// <summary>
        /// Aktif arayüz kültürü. Yalnızca UI kültürünü değiştirir; sayı/tarih biçimini etkilemez.
        /// </summary>
        public static CultureInfo? Culture
        {
            get => CultureInfo.CurrentUICulture;
            set
            {
                if (value == null) return;
                CultureInfo.CurrentUICulture = value;
                CultureInfo.DefaultThreadCurrentUICulture = value;
            }
        }

        /// <summary>Dil kodunu desteklenen bir koda indirger; bilinmeyen kod varsayılan (İngilizce) olur.</summary>
        public static string NormalizeLanguageCode(string? code)
        {
            if (string.IsNullOrWhiteSpace(code)) return DefaultLanguageCode;
            string trimmed = code.Trim();
            foreach (var lang in SupportedLanguages)
            {
                if (string.Equals(lang.Code, trimmed, StringComparison.OrdinalIgnoreCase))
                    return lang.Code;
            }
            return DefaultLanguageCode;
        }

        /// <summary>Uygulama dilini koda göre ayarlar ("tr", "en"...).</summary>
        public static void ApplyLanguage(string? code)
        {
            string normalized = NormalizeLanguageCode(code);
            Culture = CultureInfo.GetCultureInfo(normalized);
        }

        /// <summary>Aktif arayüz dilinin desteklenen kod karşılığı.</summary>
        public static string CurrentLanguageCode =>
            NormalizeLanguageCode(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

        /// <summary>Kaynaktan dizgi getirir; anahtar bulunamazsa anahtarın kendisini döndürür.</summary>
        public static string Get(string key) => _rm.GetString(key) ?? key;

        /// <summary>Biçemli dizgi getirir: Get("SnoozeHour", 2) → "2 hours"</summary>
        public static string Get(string key, params object?[] args) =>
            string.Format(CultureInfo.CurrentCulture, _rm.GetString(key) ?? key, args);

        /// <summary>
        /// Değer, desteklenen dillerden herhangi birindeki varsayılan çeviriyle aynıysa
        /// aktif dildeki varsayılan çeviriyi döndürür; kullanıcı metni değiştirmemişse
        /// dil değişiminde otomatik çevrilmesini sağlar.
        /// </summary>
        public static string LocalizeDefault(string key, string? value)
        {
            string current = Get(key);
            if (string.IsNullOrWhiteSpace(value)) return current;

            string trimmed = value.Trim();
            foreach (var lang in SupportedLanguages)
            {
                string? localized = _rm.GetString(key, CultureInfo.GetCultureInfo(lang.Code));
                if (!string.IsNullOrEmpty(localized) &&
                    string.Equals(trimmed, localized, StringComparison.Ordinal))
                {
                    return current;
                }
            }
            return value;
        }

        /// <summary>Birden fazla anahtardan biriyle eşleşen varsayılan metni aktif dile çevirir.</summary>
        public static string LocalizeDefault(string[] keys, string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return value ?? string.Empty;

            string trimmed = value.Trim();
            foreach (var lang in SupportedLanguages)
            {
                var culture = CultureInfo.GetCultureInfo(lang.Code);
                foreach (string key in keys)
                {
                    string? localized = _rm.GetString(key, culture);
                    if (!string.IsNullOrEmpty(localized) &&
                        string.Equals(trimmed, localized, StringComparison.Ordinal))
                    {
                        return Get(keys[0]);
                    }
                }
            }
            return value;
        }
    }
}
