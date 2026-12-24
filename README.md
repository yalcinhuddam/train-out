# Train Out

Unity 6000.4.0f1 • Built-in Render Pipeline • Gamma

Unity Hub’da bu klasörü aç. `Assets/TrainOut/Scenes/TrainOut.unity` sahnesinden Play’e bas. Game penceresinde bölüm önizlemeleriyle karşılaştırmak için 1164 × 1351 çözünürlük seçebilirsin. Kamera telefonun dikey ekranına kendiliğinden uyarlanır.

## Görsel önizleme

[Önceki oynanış kaydını izle](Validation/TrainOut-Finish.mp4) · [İlk bölümü aç](Validation/Level1.png) · [Telefon kadrajını gör](Validation/Portrait.png) · [Önceki bölüm galerisi](Validation/Levels.html)

Arşivdeki görüntüler ve videolar eski bölüm numaralarını kullanır. Yeni sırayı `Layouts.Order` belirler. Kayıtlı bölüm numarası korunur, o numaradaki bulmaca değişebilir.

Oyuncakların modelleri `Blender/TrainOut.blend` içinde. `ToyKit.cs` modelin ikinci UV kanalına yüzey türünü ve cam yansımasının konumunu yazar. `Porcelain.shader` lokomotif, kumanda, kiremit, ray ve kabloyu aynı ışık altında çizer. `Dashboard.shader` açık renk zemini, bölüm rozetini, kalpleri ve ayarlar simgesini ekran boyutuna göre çizer. 1. bölümde daha yakın bir kadraj kullanılır.

## Bölüm akışı

1. bölüm hareketi, 2. bölüm aynı raydaki sıralamayı, 3. bölüm kablo engelini öğretir. 6. bölüm aynı anda birden fazla tren gönderilebildiğini gösterir. Buz 7, viraj 9, kaya 12, ipucu 14, garaj 20, yakınlaştırma 25, anahtar ve kilit 30, katman 45, bağlı trenler 60, büyük lokomotif 80. bölümde açılır.

14. bölümden itibaren **HINT** düğmesi güvenli bir treni kısa süreliğine işaretler. İpucu ücretsizdir, hamle yapmaz ve sayacı başlatmaz. Hareket devam ediyorsa tahta durulana kadar bekler. Yakınlaştırılmış görünümde önce ekrandaki güvenli trenleri arar.

| Rozet | Bölümler |
| --- | --- |
| MEDIUM | 15, 17, 21, 25, 33, 37, 45, 49, 57, 61, 69, 71, 75, 77, 81, 83, 91, 97 |
| HARD | 23, 35, 47, 59, 73, 79, 85, 89, 92, 95 |
| SUPER HARD | 29, 41, 53, 65, 78, 88, 93, 99, 100 |

Zorluk rozetleri tasarım hedefini gösterir. Üç can kuralı tüm bölümlerde aynıdır. Uzun virajlarda ve kalabalık tahtalarda süre, trenler tek tek gönderildiğinde de düşünmeye zaman kalacak şekilde ayarlanmıştır.

## Oynanış

- Lokomotife veya kablosunun ucundaki küçük oyun kumandasına dokun. Tren rayın sonundaki kiremit tünele doğru ilerler. İlk geçerli hamleyle sayaç başlar. Bölüme göre 02:00 ile 03:00 arasında süren var.
- Küçük hedeflerin çevresinde ekran boyutuna göre ek dokunma payı var. 780 × 1688 çözünürlükte bu alanın yarıçapı 44 piksel. Doğrudan dokunduğun tren veya kumanda öncelikli. İki hedefin arasındaki boşluğa dokunursan erişim alanındaki en yakın hedef seçilir.
- Başka bir tren veya başka bir trene bağlı kablo yolu kesiyorsa tren engeli itip geri döner ve bir can eksilir.
- Farklı trenlere art arda tıklayabilir veya birkaç parmağınla aynı anda dokunabilirsin. Bağımsız trenler birlikte ilerler. Aynı rayda önce öndeki trene, ardından arkadakine dokunursan aralarında yeterli mesafe açıldığında arkadaki de hareket eder.
- Tren kendi kablosunu sürükler. Tren tünele girince kablo gerilir. Kumanda hafifçe havalanıp kabloyla birlikte tünele çekilir.
- Son tren ve kablosu tünele girdikten sonra ray, traversleriyle birlikte boş uçtan başlayarak rulo halinde toplanır. Rulo virajları takip ederek tünelde kaybolur. Bu sırada diğer trenlere dokunabilirsin.
- Dişli veya Esc oyunu duraklatır. R bölümü yeniden başlatır. 100 bölüm var. Sol üstteki mavi etiket bölüm numarasını gösterir. Main Camera üzerindeki Initial Level değeri 0–99 aralığındadır. Unity Play modunda sağ ve sol oklarla bölümler arasında geçebilirsin.
- Buzun üzerindeki beyaz sayı, trenin serbest kalması için kaç trenin daha çıkması gerektiğini gösterir. Son iki çıkışta çatlaklar artar. Sayaç sıfırlandığında buz parçalanır ve tren hemen hareket ettirilebilir.
- Garaj kapısının sayacı sıfıra inince kapı yukarı sarılır ve yeni raylar açılır. Garajdaki buzların geri sayımı o anda başlar.
- Tünel ağzındaki kaya o rayın çıkışını kapatır. Üzerindeki sayı her tren çıktığında bir azalır. Son üç çıkışa gelindiğinde kaya çatlamaya başlar ve sıfırda parçalanır.
- Anahtar işaretli çıkıştan geçen ilk tren, aynı renk kilidi açar. Kapalı kilide veya kayaya çarpan tren geri döner ve bir can kaybedersin.

- 25. bölümden itibaren iki parmakla yakınlaşabilir ve tahtayı kaydırabilirsin. Bilgisayarda fare tekerleğiyle imlecin çevresine yakınlaş, sağ tuşla sürükle. Yakınlaştırma isteğe bağlıdır.
- 45. bölümden itibaren katmanlı alanlarda son üst tren çıkınca mavi kapak ortadan açılır. Turkuaz alt katmandaki buz sayaçları sadece o katmandan çıkan trenleri sayar.
- 60. bölümden itibaren bazı trenlerin ortak kablosu var. Kabloya veya iki trenden birine dokun. İki çıkış da açıksa birlikte giderler. Engel varsa ikisi de durur ve bir can gider.

## İlerleme kaydı

Oyun ilk açılışta 1. bölümden başlar. Son tren çıkar çıkmaz bir sonraki bölüm cihazda kaydedilir. Raylar toplanırken veya sonuç ekranında oyunu kapatsan da bu kayıt korunur. Yarım kalan bölümü yeniden açtığında trenler başlangıç konumunda olur, üç can ve tam süreyle başlarsın.

Bir bölümü yeniden oynamak açtığın sonraki bölümü geri almaz. 70. bölümü tamamlayınca 71 açılır. Önceki sürümde 70’e kaydedilmiş bir oyun yine 70’ten başlar. 100. bölümü tamamladığında kayıt 100’de kalır. “Baştan oyna” veya “İlk bölüme dön” seçeneği kaydı 1. bölüme döndürür.

Unity’de kayıt akışını denemek için Main Camera üzerindeki Initial Level değerini 0 bırak. Farklı bir başlangıç değeriyle açılan önizlemeler, Play modunda ok tuşlarıyla yapılan bölüm geçişleri ve düzenleme modundaki testler kaydı değiştirmez. `TrainOut.ResumeLevel.v1` anahtarı bölümün sıfırdan başlayan indeksini yerel `PlayerPrefs` içinde tutar.

## Lokomotif

[Tek modeli üç açıdan gör](Validation/Locomotive.png) veya [pistonları yavaş çekimde izle](Validation/DomeTunnel.mp4). Tüm renkler ve ray yönleri aynı geometriyi paylaşır. `Blender/create_models.py` içindeki lokomotifin tekerlek pimleri başlangıçta en alt konumdadır. `Blender/export_models.py` TOY2 dosyasında her lokomotif köşesine bir hareket kodu ekler. Sabit gövde 0, arka ve ön tekerlekler 1 ve 2, iki tekerleği birleştiren kol ve pimler 3, piston mili 4, biyel kolu 5 kodunu taşır.

`Playfield.Roll` ray üzerindeki mesafeyi kamera açısına ve model ölçeğine göre düzeltir. `ToyKit.DrivePose` krankın açısını, pistonun doğrusal hareketini ve sabit uzunluktaki biyelin açısını hesaplar. `Porcelain.shader` her parçayı modelin kendi eksenlerinde hareket ettirir. Teker çapı veya mil konumu değişirse Blender ölçülerini, `ToyKit` sabitlerini ve shader içindeki dönme merkezlerini birlikte güncelle.

## Kumanda ve tünel

[Kumandayla oynanışı izle](Validation/Controllers.mp4). Blender’daki `Gamepad` modelinin alt gövdesi, iki tuşu ve kablo girişi trenin rengini alır. `Lead` kabloyu lokomotifin arka merkezine ve kumandanın üst çıkıntısına bağlar. Uçlar modelle birlikte döner. Ortak kablo iki lokomotifin arka merkezlerini birleştirir.

[Kubbeli tünelin yan görünümünü](Validation/DomeTunnel.png) `SideTunnel.cs` üretir. `TunnelSide.png` dosyasındaki 1824 × 862 piksellik görseli kaynak olarak kullanır. Kubbe, kemer, arka ayak ve iç yüzey için belirlenen sınırlar bu görselin piksel koordinatlarıdır. `TunnelPrint.shader` duvarları ve iç yüzeyi farklı derinliklere yerleştirir. Tren, kumanda, kablo ve raylar oyunun kendi modelleridir. Dikey ve çapraz çıkışlarda `Toys.bytes` içindeki `Tunnel` modeli rayın yönüne döner. Yandan görünümde kubbe ve kemer aynı oranda küçülür. Tünel yaklaşık 194 × 127 oyun birimidir. `Playfield.TunnelOffset` arkaları birbirine yaklaşan tünelleri ayırır ve bekleyen trene yer bırakır. [Tünel girişlerini yavaş çekimde izle](Validation/DomeTunnel.mp4).

## Buz görünümü

Buz ilk kez 7. bölümde görünür. Küp, trenin kameradaki dış hatlarına göre ortalanır. [Kırılma animasyonunu izle](Validation/Ice.mp4). `IceBlock.cs` trenin görüntüsünü, sayacı ve kırılan parçaları yönetir. `Resources/TrainOut/Frozen.shader` buz yüzeyini trenin ve kablonun önünde daha saydam çizer. `IceBlock.png` buz dokusudur. `IceNumbers.png` tek ve çift haneli sayaçları oluşturmak için kullanılan rakamları içerir.

`TrainOut.EditorTools.Studio.IcePreview` turuncu trenin geri sayımını ve serbest kalmasını sınar. Yakın çekimler `Validation/Ice3.png`, `Ice2.png`, `Ice1.png`, `IceBreak.png` ve `Ice0.png` dosyalarındadır.

## Kaya bariyeri

12. bölümde dört yeşil treni çıkar. Kaya kırılmaya başladığı anda kırmızı tren hareket edebilir. [Kayanın çatlamasını ve tünelin açılmasını izle](Validation/RockGate.mp4).

`Layouts.cs` içindeki `gate` değeri, rayı açmak için gereken toplam çıkış sayısıdır. `RockGate.cs` kaya modelini, sayacı ve parçaların hareketini yönetir. `Resources/TrainOut/Boulder.shader` çatlakları dört aşamada gösterir. `Studio.Check` içinde çalışan `CheckRock` geri sayımı, duraklatmayı, trenin kırılma sırasında hareket edebilmesini ve parçaların temizlenmesini sınar.

## Garaj kapısı

20. bölümde üç tren çıkınca mavi kapı açılır. Paneller kiremit çatının altına sarılırken alttan başlayarak üç tren görünür. [Oynanışı izle](Validation/GarageDoor.mp4) veya [açılışı yakından incele](Validation/GarageClose.mp4).

`Layouts.cs` içindeki `Panel` çağrısı sayacı ve kapının örttüğü alanı belirler. `GarageDoor.cs` panellerin sayısını bu alana göre ayarlar. Kapı açılırken görünür hâle gelen trenlere ve diğer raylardaki trenlere dokunabilirsin. `Studio.CheckGarage` geri sayımı, kapalı bölümde dokunmayı, duraklatmayı ve bağımsız hareketi sınar.

## Anahtar ve kilit

30. bölümde yeşil tren tünele girince mavi anahtar diğer raydaki kilide uçar. Anahtarın ucu deliğe oturur, anahtar döner ve kilidin kemeri açılır. [Açılışı ve ağır çekim yakın planı izle](Validation/KeyUnlock.mp4).

`Layouts.cs` içinde `key` ve `padlock` aynı sayıyla eşleşir. 1 mavi, 2 pembe, 3 yeşil, 4 mordur. Her çift kendi renginin açık ve koyu tonlarını kullanır. [Eşzamanlı açılışları izle](Validation/KeyPairs.mp4). 36. bölümde kilit garajın arkasındaysa anahtar kapı açılana kadar çatının üzerinde bekler.

`ToyMould.cs` kapı ve kilit parçalarının geometrisini üretir. `KeyGate.cs` uçuşu, dönüşü ve kilidin açılmasını yönetir. `Studio.CheckKeys` duraklatmayı, anahtarın kilide oturmasını, bekleyen treni ve iki rengin birlikte açılmasını sınar.

## Katmanlı platform

[Katman açılışını izle](Validation/LayerReveal.mp4).

45, 46, 48, 52, 54, 57, 58, 59, 65 ve 100. bölümlerde üstteki trenler bitince kapak 0,06 saniye bekler ve 0,8 saniyede iki yana çekilir. Alt trenler açılış tamamlanınca hareket ettirilebilir. Bağımsız raylar açılış boyunca kullanılabilir.

`LayerTray.cs` platformu iki kattaki raylara, tünellere, trenlere ve kablolara göre boyutlandırır. `LayerTray.shader` kenarları ve açılan kapakları çizer. `Studio.CheckLayers` son trenin çıkışını, kapakların hareketini, duraklatmayı ve alt kattaki trenlere dokunmayı sınar.

## Bağlı trenler

60. bölümde dört çift var. [Birlikte tünele girişlerini izle](Validation/CoupledTrains.mp4). Her çiftin iki lokomotifi arasında kendi renginde tek bir kablo var. Trenlerden birine ya da kabloya dokununca iki tren birlikte kalkar. Farklı mesafeleri aynı sürede alıp kendi tünellerine girerler.

60–64. bölümlerde toplam 19 çift var. `Studio.Check` ortak kabloya dokunmayı, iki çiftin aynı anda kalkmasını, duraklatmayı, kilitli ucu ve engellendiğinde çift başına tek can gitmesini sınar.

## Son 30 bölüm

`ExpressLayouts.cs` içindeki 71–99. bölümlerde tablet kaydındaki ray biçimleri ve mekanikler trenlerin boyutlarına göre yeniden düzenlendi. Kayıt 100. bölümün menüsünde bittiği için son bölüm özgün bir tasarım. Önceki bölümlerin sırası değişmedi. Unity'de 71, 80 ve 100 için Initial Level değerini sırasıyla 70, 79 ve 99 seç.

80. bölümdeki sarı lokomotifin geçişi için daha geniş bir boşluk gerekiyor. Kırmızı treni önce gönderirsen sarı trenin yolu açılır. `Studio.CheckWideEngine` aynı kablonun standart lokomotife izin verdiğini, büyük treni geri çevirdiğini ve yalnızca bir can eksilttiğini kontrol eder. Büyük tren tek başına kendi rayını kullanır. `Track.Gauge` lokomotifin, tünelin, dokunma alanının ve kabloya çarpma mesafesinin ölçeğini belirler.

90. bölümde bağlı trenler kavisli raylarda ilerler. `Piece` kablo uzunluğunu iki bağlantı noktasının aynı anda izleyeceği yol üzerinden hesaplar.

## Kablo kontrolü

Üçüncü bölümde soldaki sarı trene dokun. Kırmızı kabloyu gerip geri dönmeli. Önce sağdaki mavi treni, ardından kırmızıyı çıkar. Sarı trenin yolu açılır.

`Puzzle.Probe` ray boyunca trenin taradığı alanı diğer kabloların çizgi parçaları ve aynı raydaki trenlerle karşılaştırır. İlk teması seçer. Görünen kablo ile test edilen eğri aynı noktalardan oluşur. `CableImpact.cs` iki ucu sabit tutar. Kablo 0,15 saniyede gerilir, 0,04 saniye bekler ve tek sekmeyle toparlanır. Temastan itibaren hareket 0,51 saniyede biter. Hareket eden trene tekrar dokunmak ikinci bir hamle başlatmaz. Hareketli bir trenin kablosu yolu kesiyorsa dokunuş bekletilir ve hareket bitince yol yeniden kontrol edilir.

`Puzzle.cs` kablonun boyunu bağlantı noktasının ray boyunca kumandadan en uzağa gittiği mesafeye ve bölüm için gereken kavise göre belirler. `CableTow.cs` hareket sırasında gevşekliği bu boyu aşmadan azaltır. Kalkışta ve geri sekmede kablo hafifçe sallanır. Uzun kablolar daha yavaş salınır. Kablo gerildiğinde salınım durur. Tren kumandaya yaklaşıyorsa sonraki virajlara yetecek payı bırakıp fazlasını toplar. Çıkışta kablo düzleşir ve kumanda 55 milisaniye sonra hareket eder. Engellenen tren geri döndüğünde kablo da eski şeklini alır.

## Düzenleme

- `Assets/TrainOut/Scripts/Layouts.cs` içinde `LayoutId(index)` sıfırdan başlayan bölüm indeksini yerleşim numarasına, `IndexOf(id)` yerleşim numarasını bölüm indeksine çevirir. Koordinatlar sol üstten başlayan 400 × 580 birimlik tablet düzlemindedir. `Rail` düz, `Path` ara noktalı ray tanımlar. Son koordinat çıkıştır. `T` için renk, tren merkezi ve kumandanın kablo giriş noktası yeterlidir. Kablonun serbest boyu raydan hesaplanır. `ice` buz sayacıdır. `bow` kavisin yönünü ve en küçük boyunu, `lean` gevşekliğin hangi uca yakın duracağını belirler. `viaY` ile `bend` yalnızca bir rayı özellikle kesmek veya çevresinden geçmek gerektiğinde kullanılır. `Panel` sonrasındaki raylar o panjur açılana kadar gizlenir.
- `Top` çerçeve alanını başlatır. `Below` ile alt katmana, `Outside` ile bağımsız raylara geçilir. İki ayrı rayda aynı renkle yapılan iki `Couple` çağrısı bir çift oluşturur.
- `Blender/TrainOut.blend` düzenlenebilir modelleri içerir. `Blender/create_models.py` ilk model üretimi içindir. Yeniden çalıştırmak blend dosyasını ve `Assets/TrainOut/Art/Toys.bytes` dosyasını baştan oluşturur. Elle düzenlediğin blend dosyasını önceden ayrı kaydet.
- Model değişikliklerini oyuna aktarmak için TrainOut.blend açıkken Blender’ın Scripting sekmesinden `Blender/export_models.py` betiğini çalıştır. Bütün yönlerde tek `Engine` grubu kullanılır. Hareketli parçaların `drive` alanını koru. Aktarım sırasında parçaların kesişim gölgeleri köşe renklerine kaydedilir. Grup adlarını ve renklendirilen yüzeylerdeki 00BDFC malzemesini koru. Bu betik sadece Toys.bytes dosyasını günceller. Unity’de sahneyi yeniden aç.
- `Playfield.cs` renkleri ve kameraya göre model yönlerini ayarlar. `Lead.cs` kabloları üretir. `Porcelain.shader` sahne ışığı kullanmadan yüzey normalleriyle parlaklık ve hacim verir. `Penumbra.shader` yumuşak temas gölgelerini çizer.
- `TrainOut.EditorTools.Studio.Check` Unity batch modunda çalıştırıldığında ekran görüntülerini Validation klasörüne yazar ve her bölümü dokunma koordinatlarıyla sınar. `TrainOut.EditorTools.Studio.Build` macOS uygulamasını Builds klasörüne derler.


## Bölüm kontrolü

`Studio.Check` çalıştırıldığında `Validation/Level1.png` ile `Validation/Level100.png` başlangıç düzenlerini gösterir. Panjurlar veya katmanlar açıldığında ek olarak `LevelN-OpenX.png` kaydedilir. X, çıkan tren sayısıdır. Eski referans ve karşılaştırma dosyaları yalnızca sanat stilini değerlendirmek içindir.

`Studio.Check` çözüm sıralarını Unity konsoluna yazar. İlk 24 bölümün ulaşılabilir ara durumlarını tarar. 25–100 için kapılar açıldıkça kullanılabilen geçerli bir çıkış sırası arar. Birbirini örten iki katman aynı anda görünmediğinden aralarında çarpışma aranmaz. Bu tarama her olası hamle sırasını denemez.

Yerleşimler tablet kaydından uyarlanmıştır. Rayların dönüşleri, bazı kumanda konumları, buz değerleri ve kablo kavisleri trenlerin boyuna ve çözülebilirliğe göre ayarlanmıştır. Ortak metal pimler yakın yerleştirilmiş ayrı kumandalarla temsil edilir. Yeni bölümleri hızlıca incelemek için Unity’de Main Camera üzerindeki Initial Level değerini 24 yaparak Play modunu başlatabilirsin.
