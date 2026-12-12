namespace Ymh219ImageClassifier;

public sealed class MainForm : Form
{
    private readonly PictureBox _picture = new()
    {
        Dock = DockStyle.Fill,
        SizeMode = PictureBoxSizeMode.Zoom,
        BackColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle
    };

    private readonly Button _pickButton = new() { Text = "Görüntü seç", Dock = DockStyle.Fill, Height = 36 };
    private readonly Button _trainButton = new() { Text = "Modeli eğit", Dock = DockStyle.Fill, Height = 36 };
    private readonly Button _predictButton = new() { Text = "Tahmin et", Dock = DockStyle.Fill, Height = 36 };
    private readonly Label _predictionValue = new() { Text = "—", AutoSize = true, Font = new Font("Segoe UI", 16F, FontStyle.Bold) };
    private readonly Label _confidenceValue = new() { Text = "—", AutoSize = true };
    private readonly Label _scoresValue = new() { Text = "—", AutoSize = true, MaximumSize = new Size(320, 0) };
    private readonly Label _status = new()
    {
        Dock = DockStyle.Bottom,
        Height = 72,
        Padding = new Padding(12, 8, 12, 8),
        TextAlign = ContentAlignment.MiddleLeft
    };

    private readonly ImageClassifier _classifier = new();
    private string? _selectedPath;
    private bool _busy;

    public MainForm()
    {
        Text = "YMH 219 — Görüntü Sınıflandırma";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(960, 640);
        MinimumSize = new Size(860, 600);
        Font = new Font("Segoe UI", 10F);
        BackColor = Color.FromArgb(245, 246, 248);

        BuildLayout();
        _pickButton.Click += OnPickClick;
        _trainButton.Click += OnTrainClick;
        _predictButton.Click += OnPredictClick;
        TryLoadExistingModel();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _picture.Image?.Dispose();
        _classifier.Dispose();
        base.OnFormClosed(e);
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(16)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));

        var side = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 10,
            Padding = new Padding(16, 0, 0, 0)
        };
        side.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        side.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var intro = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Soldaki alana bir görüntü seçin. Model, dataset klasöründeki daire ve kare örnekleriyle eğitilir."
        };
        side.Controls.Add(intro, 0, 0);
        side.Controls.Add(_pickButton, 0, 1);
        side.Controls.Add(_trainButton, 0, 2);
        side.Controls.Add(_predictButton, 0, 3);
        side.Controls.Add(Caption("Tahmin"), 0, 4);
        side.Controls.Add(_predictionValue, 0, 5);
        side.Controls.Add(Caption("Güven"), 0, 6);
        side.Controls.Add(_confidenceValue, 0, 7);
        side.Controls.Add(Caption("Sınıf skorları"), 0, 8);
        side.Controls.Add(_scoresValue, 0, 9);

        root.Controls.Add(_picture, 0, 0);
        root.Controls.Add(side, 1, 0);
        Controls.Add(root);
        Controls.Add(_status);
    }

    private static Label Caption(string text)
    {
        return new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(71, 85, 105)
        };
    }

    private void TryLoadExistingModel()
    {
        try
        {
            if (!File.Exists(ProjectPaths.ModelFile()))
            {
                ShowStatus("Model henüz yok. Önce «Modeli eğit» düğmesine basın.", error: false);
                return;
            }

            _classifier.Load(ProjectPaths.ModelFile(), ProjectPaths.LabelsFile());
            ShowStatus("Kayıtlı model yüklendi. Bir görüntü seçebilirsiniz.", error: false);
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, error: true);
        }
    }

    private void OnPickClick(object? sender, EventArgs e)
    {
        if (_busy)
        {
            return;
        }

        using var dialog = new OpenFileDialog
        {
            Title = "Sınıflandırılacak görüntüyü seçin",
            Filter = "Görüntü dosyaları|*.png;*.jpg;*.jpeg",
            CheckFileExists = true,
            InitialDirectory = Directory.Exists(ProjectPaths.Dataset()) ? ProjectPaths.Dataset() : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        SelectImage(dialog.FileName);
    }

    private void SelectImage(string path)
    {
        try
        {
            ShowImage(path);
            _selectedPath = path;
            ClearPrediction();
        }
        catch (Exception ex)
        {
            _selectedPath = null;
            ClearPrediction();
            ShowStatus(ex.Message, error: true);
            MessageBox.Show(this, ex.Message, "Görüntü açılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!_classifier.IsReady)
        {
            ShowStatus("Görüntü gösterildi. Tahmin için önce modeli eğitin.", error: false);
            return;
        }

        try
        {
            PredictSelected();
        }
        catch (Exception ex)
        {
            ClearPrediction();
            ShowStatus(ex.Message, error: true);
            MessageBox.Show(this, ex.Message, "Tahmin başarısız", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async void OnTrainClick(object? sender, EventArgs e)
    {
        if (_busy)
        {
            return;
        }

        SetBusy(true);
        ShowStatus("Model eğitiliyor. İlk seferde MobileNet ağırlıkları indirilir; CPU'da birkaç dakika sürebilir.", error: false);
        try
        {
            var trainer = new ClassifierTrainer();
            await Task.Run(() => trainer.Train(
                ProjectPaths.Dataset(),
                ProjectPaths.ModelFile(),
                ProjectPaths.LabelsFile(),
                ProjectPaths.Workspace()));

            _classifier.Load(ProjectPaths.ModelFile(), ProjectPaths.LabelsFile());
            ShowStatus("Eğitim bitti. Bir görüntü seçip tahmin alabilirsiniz.", error: false);
            if (_selectedPath is not null)
            {
                try
                {
                    PredictSelected();
                }
                catch (Exception ex)
                {
                    ClearPrediction();
                    ShowStatus(ex.Message, error: true);
                    MessageBox.Show(this, ex.Message, "Tahmin başarısız", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, error: true);
            MessageBox.Show(this, ex.Message, "Eğitim başarısız", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void OnPredictClick(object? sender, EventArgs e)
    {
        if (_busy)
        {
            return;
        }

        try
        {
            PredictSelected();
        }
        catch (Exception ex)
        {
            ClearPrediction();
            ShowStatus(ex.Message, error: true);
            MessageBox.Show(this, ex.Message, "Tahmin başarısız", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void PredictSelected()
    {
        if (string.IsNullOrWhiteSpace(_selectedPath))
        {
            throw new InvalidOperationException("Önce bir görüntü seçin.");
        }

        if (!File.Exists(_selectedPath))
        {
            throw new FileNotFoundException("Seçilen dosya bulunamadı.", _selectedPath);
        }

        if (!_classifier.IsReady)
        {
            throw new FileNotFoundException("Model dosyası yok. Önce modeli eğitin.", ProjectPaths.ModelFile());
        }

        PredictionResult result = _classifier.Predict(_selectedPath);
        _predictionValue.Text = result.Label;
        _confidenceValue.Text = FormatScore(result.Confidence, result.Scores);
        _scoresValue.Text = result.Scores.Count == 0
            ? "Skor üretilmedi."
            : string.Join(Environment.NewLine, result.Scores.Select(score => $"{score.Name}: {FormatScore(score.Score, result.Scores)}"));
        ShowStatus("Tahmin tamamlandı.", error: false);
    }

    private void ShowImage(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Seçilen dosya bulunamadı.", path);
        }

        using var stream = File.OpenRead(path);
        using Image loaded = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
        Image? previous = _picture.Image;
        _picture.Image = new Bitmap(loaded);
        previous?.Dispose();
    }

    private void ClearPrediction()
    {
        _predictionValue.Text = "—";
        _confidenceValue.Text = "—";
        _scoresValue.Text = "—";
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _pickButton.Enabled = !busy;
        _trainButton.Enabled = !busy;
        _predictButton.Enabled = !busy;
        UseWaitCursor = busy;
    }

    private void ShowStatus(string message, bool error)
    {
        _status.Text = message;
        _status.ForeColor = error ? Color.FromArgb(153, 27, 27) : Color.FromArgb(21, 128, 61);
        _status.BackColor = error ? Color.FromArgb(254, 226, 226) : Color.FromArgb(220, 252, 231);
    }

    private static string FormatScore(float score, IReadOnlyList<ClassScore> scores)
    {
        bool probability = scores.Count > 0 && scores.All(item => item.Score is >= 0f and <= 1f);
        return probability ? score.ToString("P1") : score.ToString("0.000");
    }
}
