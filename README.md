# YMH219-ImageClassifier

Nesne Tabanlı Programlama (YMH 219) ek uygulaması. ML.NET ile, seçilen bir görüntünün iki kategoriden hangisine ait olduğunu tahmin eden bir Windows Forms uygulaması.

Model Visual Studio Model Builder ile değil, `ClassifierTrainer` içindeki ML.NET koduyla eğitilir. Eğitim bitince uygulama aynı modeli `Predict` ile çağırır.

## Öğrenci

- Ad Soyad:
- Öğrenci Numarası:

## Kullanılan teknoloji / NuGet paketleri

- .NET 8 (`net8.0-windows`), C#, Windows Forms
- `Microsoft.ML` 4.0.3
- `Microsoft.ML.Vision` 4.0.3
- `Microsoft.ML.ImageAnalytics` 4.0.3
- `SciSharp.TensorFlow.Redist` 2.3.1

Transfer öğrenme omurgası MobileNetV2'dir. Eğitim CPU'da çalışır; ayrı bir GPU yolu yoktur.

## Veri seti ve eğitim ortamı

- Kategori sayısı: 2 (`daire`, `kare`)
- Görüntüler: `dataset/daire` ve `dataset/kare` altında 224×224 PNG, sınıfta 20 dosya
- Görüntüler sentetiktir. `dataset/generate_shapes.py` aynı dosyaları yeniden üretir
- Her sınıftan beşte biri doğrulama, kalanı eğitim kümesidir
- Epoch: 12, batch: 4, öğrenme hızı: 0.01
- Ortam: CPU. İlk eğitimde MobileNetV2 ağırlıkları indirilir; internet gerekir

## Kurulum ve çalıştırma

1. Windows 10 veya 11 (x64), Visual Studio 2022 ve .NET 8 SDK kurulu olsun. Masaüstü geliştirme iş yükü seçili olmalıdır.
2. Bu klasördeki `YMH219-ImageClassifier.sln` dosyasını açın.
3. NuGet paketleri internetten geri yüklenir. TensorFlow paketinin içinde Windows x64 yerel kütüphanesi vardır; ARM Windows bu paketle eğitmeyebilir.
4. Çözümü derleyin (Ctrl+Shift+B) ve F5 ile başlatın.
5. **Modeli eğit** düğmesine basın. İlk çalıştırma ağırlık indirdiği için birkaç dakika sürebilir. Model `models/image-classifier.zip` dosyasına yazılır.
6. **Görüntü seç** ile bir PNG veya JPEG seçin. Soldaki kutu görüntüyü gösterir; tahmin edilen etiket, güven ve sınıf skorları sağda güncellenir.
7. Denemek için `dataset/daire` veya `dataset/kare` içinden bir dosya seçilebilir.

## Uygulamanın temel özellikleri

- Etiketli klasörlerden modeli kodla eğitir
- Kullanıcı bir görüntü seçer
- Seçilen görüntü `PictureBox` içinde gösterilir
- Tahmin edilen etiket ve güven skoru arayüzde yazılır
- İki sınıfın skorları da listelenir
- Olmayan dosya, geçersiz görüntü ve eksik model için hata iletisi verilir

## Ekran görüntüleri

Bu bölüm kasıtlı olarak boş. Uygulama bu bilgisayarda çalıştırılmadığı için görüntü üretilmedi ve sahte dosya konulmadı. Windows'ta çalıştırdıktan sonra en az iki ekran görüntüsünü ekleyin:

1. `docs/screenshots/01-ana-pencere.png` — görüntü seçilmeden önceki ana pencere (henüz yok)
2. `docs/screenshots/02-tahmin.png` — PictureBox, tahmin edilen etiket ve güven skoru (henüz yok)

## Bilinen sınırlamalar / geliştirme notları

- Yalnızca daire ve kare sentetik şekilleri öğrenir. Gerçek fotoğraflarda sonuç güvenilir değildir.
- Eğitim CPU'dadır. `SciSharp.TensorFlow.Redist` 2.3.1 Windows x64 yerel kütüphanesini kullanır.
- İlk eğitim internet ister. Ağırlık inmezse eğitim hata verir.
- Veri seti küçüktür; doğrulama kümesi her sınıftan birkaç görüntüdür.
- Üretilen `models/image-classifier.zip`, `models/labels.txt` ve `models/workspace/` depoya konmaz.
- Ekran görüntüleri henüz eklenmedi.
