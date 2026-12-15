# Mavi Kırmızı Savaş: Claude Code görev dosyası

## Ne yapıyoruz
TikTok canlı yayınında izleyicilerin yorum, beğeni ve hediyeyle yönettiği iki taraflı kale savaşı.
Oyun yayıncının PC'sinde açık durur, OBS veya TikTok LIVE Studio pencereyi yayına basar. İzleyici oyunu telefonuna kurmaz.

    TikTok yayını -> TikFinity Desktop -> ws://127.0.0.1:21213/ -> Unity oyunu -> OBS -> TikTok yayını

## Teknik kararlar
- Unity 2D, C#, Windows build, dikey 1080x1920 pencere.
- Olay kaynağı ilk sürümde TikFinity. `ILiveEventSource` arayüzünün arkasında dursun, sonra değiştirilebilsin.
- Aynı arayüzün bir de sahte kaynağı olsun: yayın açmadan test için.
- `mavi-kirmizi-savas.html` çalışan prototip. Kurallar ve sayılar için referans al, kodunu birebir çevirme.

## Oyun kuralları
- Kırmızı kale üstte, mavi kale altta. Birlikler karşı kaleye yürür, yolda düşmanla savaşır.
- Yoruma "mavi" veya "kırmızı" yazan o tarafa geçer. İlk katılımda bedava 1 asker alır.
- Yazım esnek: büyük/küçük harf, "kirmizi", "blue", "red". Türkçe I/ı/İ/i dönüşümüne dikkat.
- Taraf seçmeden hediye atan, o an zayıf olan tarafa yazılır.
- Beğeni, izleyicinin kendi kalesini onarır.
- Birliğin üstünde gönderenin adı yazar. En çok katkı veren 3 kişi ekranda durur.
- Kalesi yıkılan kaybeder. Süre biterse canı çok olan kazanır. 8 saniye sonra yeni raund başlar.

## Hediye tablosu (başlangıç değerleri)
| Birlik | En az jeton | Can | Hasar | Hız | Menzil | Vuruş aralığı (sn) |
|---|---|---|---|---|---|---|
| Asker | 1 | 50 | 9 | 100 | 36 | 0.7 |
| Okçu | 5 | 60 | 16 | 75 | 260 | 1.0 |
| Şövalye | 20 | 220 | 26 | 85 | 50 | 0.8 |
| Dev (alan hasarı) | 100 | 900 | 60 | 45 | 80 | 1.1 |

Hız ve menzil 1080x1920 piksel sahneye göre. Kale canı 1500, raund 240 sn, taraf başına en fazla 120 birlik, fazlası sırada bekler.
Bütün sayılar ScriptableObject'te dursun.

## TikFinity olayları
Mesaj biçimi: `{"event":"gift","data":{...}}`. Kullanılacak olaylar: `chat`, `gift`, `like`.
Prototipin beklediği alanlar: `uniqueId`, `nickname`, `comment`, `likeCount`, `giftName`, `giftType`, `diamondCount`, `repeatCount`, `repeatEnd`.
**Bu alan adları gerçek yayında doğrulanmadı.** İlk iş, ham JSON'u dosyaya loglayıp bunları kontrol et.
- Seri hediye (`giftType` 1): `repeatEnd` gelene kadar sayma, gelince `repeatCount` kadar bir kez say.
- Bağlantı koparsa 3 saniyede bir yeniden dene, oyun durmasın.
- WebSocket mesajlarını ana thread'e kuyrukla aktar.

## Prototipten çıkan denge sorunları
Sahte izleyicilerle simülasyon sonucu:
- Eşit takımda (20'ye 20) 60 raund: mavi 29, kırmızı 31. Taraflar adil.
- 23'e 17 takımda 30 raund: kalabalık taraf 28 kazandı. Küçük fark bile sonucu belirliyor.
- Raundlar ortalama 44 saniye sürdü, 240 değil. Kale canını 8000 yapmak bunu ancak 67 saniyeye çıkardı.

Çözüm önerisi: geride kalan tarafa destek ver (kale canı düşünce kale ok atsın, az kişilik tarafın birlikleri biraz daha güçlü çıksın).
Hedef: ortalama raund 2-3 dakika, 23'e 17'de kalabalık taraf en fazla %65 kazansın.

## Yapım sırası
1. Sahne, kaleler, birlikler, savaş. Sahte olay kaynağı ve test butonlarıyla.
   Bitti sayılır: sahte izleyicilerle 10 raund hatasız döner.
2. Denge. Hızlandırılmış simülasyon testi yaz, yukarıdaki hedefi tuttur.
3. TikFinity bağlantısı ve ham olay logu.
   Bitti sayılır: gerçek yorum taraf seçtirir, 5'li seri hediye tam 5 birlik çıkarır.
4. Performans: 240 birlikte 60 FPS. Object pooling kullan.
5. Görsel, ses, büyük hediye için özel giriş animasyonu.

## Tema sistemi (Eren, 24 Aralık 2026)
Oyun kuralları, birlik değerleri ve TikFinity bağlantısı temadan etkilenmez. Tema yalnız adı ve görseli değiştirir.
- Her tema bir ScriptableObject: iki taraf adı, iki renk, yoruma yazılacak kelimeler, 4 birliğin (asker, okçu, şövalye, dev) adı ve görseli, kale ve arka plan.
- Tema, raund başlamadan bir menüden seçilir. Görseller gelene kadar geçici şekil kullanılır.
- Tema veya eşleşme değişince taraf seçimleri sıfırlanır.
- Yorum eşleştirme büyük/küçük harf ve Türkçe karakter farkına bakmaz: "SELCUKLU" = "selçuklu".
- İlk tema olan Mavi-Kırmızı varsayılan olarak durur.

### Temalar (birlik sırası: asker / okçu / şövalye / dev)
1. **Şehirler:** 81 il turnuvası. İki il eşleşir, yoruma il adını yazan o tarafa katılır. Birlikler bütün illerde ortak, renk ve il adı değişir.
2. **Takımlar:** Sarı-Lacivert vs Sarı-Kırmızı. Kelimeler: "lacivert" / "kırmızı". Kulüp adı, logo ve forma yok.
3. **Tarih:** Osmanlı (kırmızı) vs Selçuklu (turkuaz). Kelimeler: "osmanlı" / "selçuklu".
   - Osmanlı: yeniçeri / tüfekçi / sipahi / şahi topu
   - Selçuklu: gulam / okçu / atlı / çift başlı kartal
   - Sonra aynı temayla Türk devletleri turnuvası: Osmanlı, Selçuklu, Göktürk, Hun, Timur, Memlük, Babür, Altın Orda.
4. **Ada Savaşı:** Ünlüler vs Gönüllüler. Kelimeler: "ünlüler" / "gönüllüler". İki tarafta da: meşaleli / mızrakçı / sal / hindistan cevizi atan goril. Survivor adı, logosu ve yarışmacıları yok.
5. **Telefon:** iPhone'cular vs Androidciler. Kelimeler: "ayfon", "iphone" / "android". İki tarafta da: şarj kablosu / kulaklık / powerbank / tuşlu eski telefon. Logo yok.
6. **Altın vs Dolar.** Kelimeler: "altın" / "dolar". Ekranda sürekli "Yatırım tavsiyesi değildir" yazar.
   - Altın: gram / çeyrek / yarım / külçe
   - Dolar: banknot / deste / para çantası / kasa

### Turnuva (1 ve 3 için)
- Elemeli tablo. Kazanan üst tura çıkar; takım sayısı 2'nin kuvveti değilse bazıları ilk turu bay geçer.
- Beraberlikte raund tekrarlanır.
- Durum diske kaydedilir, oyun kapanınca kaybolmaz.
- Sıradaki eşleşme ekranda görünür.

### Tema sırası (her aşamadan sonra dur, nasıl test edileceğini söyle)
- A. Tema sistemi ve Osmanlı-Selçuklu
- B. Takımlar, Ada Savaşı, Telefon, Altın vs Dolar
- C. Turnuva, Türk devletleri ve Şehirler

## Şimdilik yapma
RPG modu, hesap/veritabanı, mobil sürüm, çok platform desteği.

## Yayından önce Eren'in bakacağı şeyler
- Hesabın canlı yayın ve hediye alma şartları.
- TikTok'un etkileşimli oyun ve hediye teşviki kuralları. Bu dosya hazırlanırken kontrol edilmedi.
