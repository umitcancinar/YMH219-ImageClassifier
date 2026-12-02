using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Vision;

namespace Ymh219ImageClassifier;

public sealed class ImageData
{
    public string ImagePath { get; set; } = "";
    public string Label { get; set; } = "";
}

public sealed class ClassifierTrainer
{
    public const int Epochs = 12;
    public const int BatchSize = 4;

    public void Train(string datasetDirectory, string modelPath, string labelsPath, string workspacePath)
    {
        var samples = LoadSamples(datasetDirectory);
        var groups = samples.GroupBy(sample => sample.Label, StringComparer.OrdinalIgnoreCase).ToList();
        if (groups.Count < 2)
        {
            throw new InvalidOperationException(
                "Eğitim için en az iki kategori klasörü gerekir. Örnek: dataset/daire ve dataset/kare.");
        }

        var trainImages = new List<ImageData>();
        var validationImages = new List<ImageData>();
        foreach (var group in groups)
        {
            var ordered = group.OrderBy(sample => sample.ImagePath, StringComparer.OrdinalIgnoreCase).ToList();
            if (ordered.Count < 4)
            {
                throw new InvalidOperationException($"'{group.Key}' kategorisinde en az 4 görüntü olmalı.");
            }

            int validationCount = Math.Max(2, ordered.Count / 5);
            validationImages.AddRange(ordered.Take(validationCount));
            trainImages.AddRange(ordered.Skip(validationCount));
        }

        var ml = new MLContext(seed: 1);
        IDataView trainData = ml.Data.LoadFromEnumerable(trainImages);
        IDataView validationData = ml.Data.LoadFromEnumerable(validationImages);

        // Etiketler anahtara, dosyalar ham bayta çevrilir. ImageClassificationTrainer bu iki sütunu ister.
        var preprocessing = ml.Transforms.Conversion
            .MapValueToKey(outputColumnName: "LabelAsKey", inputColumnName: nameof(ImageData.Label))
            .Append(ml.Transforms.LoadRawImageBytes(
                outputColumnName: "Image",
                imageFolder: datasetDirectory,
                inputColumnName: nameof(ImageData.ImagePath)));

        ITransformer prepared = preprocessing.Fit(trainData);
        IDataView trainSet = prepared.Transform(trainData);
        IDataView validationSet = prepared.Transform(validationData);

        Directory.CreateDirectory(workspacePath);
        var options = new ImageClassificationTrainer.Options
        {
            FeatureColumnName = "Image",
            LabelColumnName = "LabelAsKey",
            ValidationSet = validationSet,
            Arch = ImageClassificationTrainer.Architecture.MobilenetV2,
            Epoch = Epochs,
            BatchSize = BatchSize,
            LearningRate = 0.01f,
            WorkspacePath = workspacePath,
            TestOnTrainSet = false
        };

        // Önceden eğitilmiş MobileNetV2'nin son katmanı bu veri setiyle yeniden eğitilir.
        IEstimator<ITransformer> pipeline = ml.MulticlassClassification.Trainers
            .ImageClassification(options)
            .Append(ml.Transforms.Conversion.MapKeyToValue(outputColumnName: "PredictedLabel"));

        ITransformer model = pipeline.Fit(trainSet);

        string? modelDirectory = Path.GetDirectoryName(modelPath);
        if (!string.IsNullOrEmpty(modelDirectory))
        {
            Directory.CreateDirectory(modelDirectory);
        }

        ml.Model.Save(model, trainSet.Schema, modelPath);

        VBuffer<ReadOnlyMemory<char>> keys = default;
        trainSet.Schema["LabelAsKey"].GetKeyValues(ref keys);
        File.WriteAllLines(labelsPath, keys.DenseValues().Select(value => value.ToString()));
    }

    private static List<ImageData> LoadSamples(string datasetDirectory)
    {
        if (!Directory.Exists(datasetDirectory))
        {
            throw new DirectoryNotFoundException("Veri klasörü bulunamadı: " + datasetDirectory);
        }

        var samples = new List<ImageData>();
        foreach (string folder in Directory.GetDirectories(datasetDirectory))
        {
            string label = Path.GetFileName(folder);
            if (label.StartsWith('.'))
            {
                continue;
            }

            foreach (string file in Directory.GetFiles(folder))
            {
                string extension = Path.GetExtension(file).ToLowerInvariant();
                if (extension is not ".png" and not ".jpg" and not ".jpeg")
                {
                    continue;
                }

                samples.Add(new ImageData { ImagePath = file, Label = label });
            }
        }

        if (samples.Count == 0)
        {
            throw new InvalidOperationException("Veri klasöründe etiketli PNG veya JPEG görüntü yok.");
        }

        return samples;
    }
}
