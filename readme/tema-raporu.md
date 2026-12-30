# Tema sadakati raporu

48 temanın hepsi render edilip bakıldı. Karşılaştırma genel bilgiye dayanıyor; referans ekran görüntüleriyle yan yana doğrulanmadı.
Sınır: logo ve telifli yazı tipi kullanılmıyor.

**Sonuç: ilk taramada "kısmen" ya da "uymuyor" denen 13 tema elden geçirildi.** Bu da genel bilgiye dayanıyor; gerçek arayüzlerle yan yana bakılmalı.

## Yapılan değişiklikler

| # | Tema | Değişiklik |
|---|---|---|
| 6 | Windows 10 | Keskin köşeler ve avatar |
| 17 | CS2 | Mavi/turuncu takım şeridi |
| 20 | Metin2 | Deri dokusu, bronz başlık ve butonlar, metal köşe plakaları |
| 24 | Among Us | Beyaz kalın çerçeveli butonlar, zarf yerine vizör |
| 25 | Roblox | Düz koyu zemin, beyaz butonlar |
| 26 | Zelda | Koyu diyalog kutusu, kıvrımlı altın çerçeve |
| 27 | Pokemon | Çift çerçeveli konuşma kutusu, sistem tarzı font |
| 30 | GTA | GTA V dili: siyah zemin, beyaz butonlar, yeşil şerit |
| 33 | macOS Aqua | Solda üç renkli düğme, ortalı başlık |
| 34 | Classic Mac | Solda kapatma kutusu, çizgili ortalı başlık, görünür buton çerçevesi |
| 35 | Amiga | Solda kapatma, sağda derinlik düğmesi, çizgili başlık |
| 36 | ICQ | Gri pencere, mavi başlık, yeşil yalnızca vurgu |
| 37 | Winamp | Siyah LCD panel, ekolayzır, altın başlık çizgileri |

Ayrıca Matrix yağmuru ve Synthwave güneşi soluklaştırıldı.

## Açık kalanlar

- Glass Aero ile Vista hâlâ neredeyse aynı.
- Renkler yalnızca tema yeniden seçilince güncellenir: kayıtlı ayarlardaki eski renkler korunur (Metin2, Roblox, Zelda, Pokemon, GTA, ICQ).
- `readme/temalar` görselleri eski çizimden kalma.

## Teknik not

Pencere başlığı `ExtraStyle.Chrome` ile seçilir (`PopupRenderer.Chrome.cs`). macOS'taki sarı ve yeşil düğmeler ile Amiga derinlik düğmesi yalnızca görünümdür, tıklanınca bir şey yapmaz.
