using Microsoft.ML;
using Microsoft.ML.Data;

namespace Ymh219ImageClassifier;

public sealed class ModelInput
{
    [ColumnName("Image")]
    public byte[]? Image { get; set; }

    [ColumnName("LabelAsKey")]
    public uint LabelAsKey { get; set; }

    [ColumnName("ImagePath")]
    public string? ImagePath { get; set; }

    [ColumnName("Label")]
    public string? Label { get; set; }
}

public sealed class ModelOutput
{
    [ColumnName("PredictedLabel")]
    public string? PredictedLabel { get; set; }

    [ColumnName("Score")]
    public float[]? Score { get; set; }
}

public sealed record ClassScore(string Name, float Score);

public sealed record PredictionResult(string Label, float Confidence, IReadOnlyList<ClassScore> Scores);

public sealed class ImageClassifier : IDisposable
{
    private readonly MLContext _ml = new(seed: 1);
    private PredictionEngine<ModelInput, ModelOutput>? _engine;
    private string[] _labels = [];

    public bool IsReady => _engine is not null;

    public void Load(string modelPath, string labelsPath)
    {
        if (!File.Exists(modelPath))
        {
            throw new FileNotFoundException("Eğitilmiş model bulunamadı. Önce modeli eğitin.", modelPath);
        }

        _engine?.Dispose();
        ITransformer model = _ml.Model.Load(modelPath, out _);
        _engine = _ml.Model.CreatePredictionEngine<ModelInput, ModelOutput>(model);
        _labels = File.Exists(labelsPath)
            ? File.ReadAllLines(labelsPath).Where(line => line.Length > 0).ToArray()
            : [];
    }

    public PredictionResult Predict(string imagePath)
    {
        if (_engine is null)
        {
            throw new InvalidOperationException("Model yüklü değil. Önce modeli eğitin.");
        }

        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
        {
            throw new FileNotFoundException("Görüntü dosyası bulunamadı.", imagePath);
        }

        byte[] bytes = File.ReadAllBytes(imagePath);
        EnsureSupportedImage(imagePath, bytes);

        ModelOutput output = _engine.Predict(new ModelInput
        {
            Image = bytes,
            ImagePath = imagePath,
            LabelAsKey = 1
        });

        float[] scores = output.Score ?? [];
        var classScores = new List<ClassScore>(scores.Length);
        for (int index = 0; index < scores.Length; index++)
        {
            string name = index < _labels.Length ? _labels[index] : $"sınıf {index + 1}";
            classScores.Add(new ClassScore(name, scores[index]));
        }

        string label = output.PredictedLabel ?? "";
        float confidence = 0;
        ClassScore? matched = classScores.FirstOrDefault(score =>
            string.Equals(score.Name, label, StringComparison.OrdinalIgnoreCase));
        if (matched is not null)
        {
            confidence = matched.Score;
        }
        else if (classScores.Count > 0)
        {
            ClassScore best = classScores.MaxBy(score => score.Score)!;
            confidence = best.Score;
            if (string.IsNullOrWhiteSpace(label))
            {
                label = best.Name;
            }
        }

        if (string.IsNullOrWhiteSpace(label))
        {
            throw new InvalidOperationException("Model bir etiket döndürmedi.");
        }

        return new PredictionResult(label, confidence, classScores);
    }

    public void Dispose()
    {
        _engine?.Dispose();
        _engine = null;
    }

    private static void EnsureSupportedImage(string imagePath, byte[] bytes)
    {
        string extension = Path.GetExtension(imagePath).ToLowerInvariant();
        if (extension is not ".png" and not ".jpg" and not ".jpeg")
        {
            throw new InvalidDataException("Yalnızca PNG ve JPEG dosyaları kullanılabilir.");
        }

        bool png = bytes.Length > 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;
        bool jpeg = bytes.Length > 3 && bytes[0] == 0xFF && bytes[1] == 0xD8;
        if ((extension == ".png" && !png) || (extension is ".jpg" or ".jpeg" && !jpeg))
        {
            throw new InvalidDataException("Dosya geçerli bir görüntü değil.");
        }
    }
}
