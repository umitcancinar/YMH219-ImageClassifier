namespace Ymh219ImageClassifier;

public sealed class MainForm : Form
{
    public MainForm()
    {
        Text = "YMH 219 — Görüntü Sınıflandırma";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(960, 640);
        MinimumSize = new Size(800, 560);
        Font = new Font("Segoe UI", 10F);
        BackColor = Color.FromArgb(245, 246, 248);
    }
}
