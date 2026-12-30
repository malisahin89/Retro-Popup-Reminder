# Tema sadakati raporu

48 temanın hepsi render edilip bakıldı. Karşılaştırma genel bilgiye dayanıyor; referans ekran görüntüleriyle yan yana doğrulanmadı.
Sınır: logo ve telifli yazı tipi kullanılmıyor.

**Sonuç: 35 uyuyor, 12 kısmen, 1 uymuyor.**

## Düzeltilmesi gerekenler

| # | Tema | Durum | Eksik | Öneri | Öncelik |
|---|---|---|---|---|---|
| 34 | Classic Mac | Uymuyor | Çizgili başlık çubuğu yok, kapatma kutusu sağda. Butonların çerçevesi görünmüyor (hata). | Yatay çizgili başlık, solda kare kutu, ortalı başlık, siyah çerçeveli yuvarlak buton | Yüksek |
| 33 | macOS Aqua | Kısmen | Solda kırmızı/sarı/yeşil düğmeler yok, başlık ortalı değil | Üç düğme solda, ortalı başlık | Yüksek |
| 35 | Amiga | Kısmen | Workbench pencere düğmeleri yok | Solda kapatma, sağda derinlik düğmesi, çizgili başlık | Orta |
| 27 | Pokemon | Kısmen | Oyunun çift çerçeveli konuşma kutusu hissi yok | Çift çerçeve, piksel tarzı sistem fontu | Orta |
| 36 | ICQ | Kısmen | Yeşil ağırlıklı, oysa ICQ gri Windows penceresiydi | Gri gövde, mavi başlık, yeşil yalnızca vurgu | Orta |
| 37 | Winamp | Kısmen | LCD alanı ve ekolayzır çubukları yok | Altın çizgili başlık, siyah LCD paneli | Orta |
| 6 | Windows 10 | Kısmen | Köşeler ve avatar yuvarlak | Keskin köşe | Düşük |
| 24 | Among Us | Kısmen | Yalnızca yıldız ve renk var | Beyaz kalın çerçeveli kare butonlar, vizör şekli | Düşük |
| 25 | Roblox | Kısmen | Dama deseni arayüzde yok | Düz koyu zemin, beyaz ana buton | Düşük |
| 26 | Zelda | Kısmen | Parşömen genel bir fantezi görünümü veriyor | Koyu yarı saydam diyalog kutusu, altın süs | Düşük |
| 30 | GTA | Kısmen | Vice City havasında; ad bütün seriyi çağrıştırıyor | Siyah/beyaz GTA V dili ya da adı netleştirmek | Düşük |
| 17 | CS2 | Kısmen | Genel koyu arayüz gibi | Turuncu/mavi takım şeridi | Düşük |
| 20 | Metin2 | Kısmen | Dota 2'ye çok benziyor | Ahşap/deri doku, metal köşeler | Düşük |

## Uyuyor (35)

Classic MSN, Windows XP, Vista, 7, 8, Glass Aero, 95, 11, Dark, Terminal, Neon, Sticky Note, Pixel, Sunset, Minecraft, PUBG, Dota 2, Fortnite, Valorant, League of Legends, Elden Ring, Cyberpunk, Windows 98, Windows ME, Game Boy, NES, Vaporwave, Synthwave, Paper, Blueprint, Matrix, Retro CRT, Pastel, Glassmorphism, Brutalist.

Küçük notlar:
- Glass Aero ile Vista neredeyse aynı.
- Matrix'te yağmur deseni, Synthwave'de güneş yazının okunmasını biraz zorlaştırıyor.

## Teknik not

Kapatma düğmesinin yeri (`CloseRect`) ve başlık hizası bütün temalarda ortak. Classic Mac, macOS ve Amiga için `ExtraStyle`'a "kapatma solda", "ortalı başlık" ve düğme stili seçenekleri eklenmeli. Tıklama alanı `CloseRect`'i kullandığı için onunla birlikte taşınır.
