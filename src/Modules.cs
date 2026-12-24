using System;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;
namespace Atm {
public class AudioNotifier {
  void Play(string f) { var p = DocumentViewer.FilePath("media", f); if (File.Exists(p)) new SoundPlayer(p).Play(); }
  public void PlayWelcome() { Play("welcome.wav"); }
  public void PlaySuccess() { Play("success.wav"); }
  public void PlayError() { Play("error.wav"); }
}
public class AnimationManager {
  readonly Timer timer; readonly PictureBox box; readonly Label hint; int frame; bool counting; Action finished;
  public AnimationManager(Timer t, PictureBox b, Label h) { timer = t; box = b; hint = h; timer.Interval = 150; timer.Tick += Tick; box.Paint += Draw; }
  public void StartCount(Action done) { counting = true; frame = 0; finished = done; timer.Start(); }
  public void StartHint() { counting = false; frame = 0; timer.Start(); box.Invalidate(); }
  public void Stop() { timer.Stop(); counting = false; hint.Visible = true; box.Invalidate(); }
  void Tick(object s, EventArgs e) {
    frame++;
    if (!counting) { hint.Visible = !hint.Visible; if (frame >= 12) Stop(); return; }
    box.Invalidate();
    if (frame >= 15) { Stop(); finished(); }
  }
  void Draw(object s, PaintEventArgs e) {
    if (!counting) return;
    for (int i = 0; i < frame; i++) e.Graphics.FillRectangle(i % 2 == 0 ? Brushes.SeaGreen : Brushes.DarkSeaGreen, 60, 95 - i * 5, 140, 4);
    e.Graphics.FillRectangle(Brushes.DimGray, 40, 102, 180, 5);
    e.Graphics.DrawString("Пересчёт купюр...", box.Font, Brushes.Black, 55, 110);
  }
}
public class DocumentViewer {
  Form window;
  public static string FilePath(string dir, string file) { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, dir, file); }
  public bool IsOpen { get { return window != null && !window.IsDisposed; } }
  public void Show(string file) {
    var p = FilePath("help", file);
    Hide();
    window = new Form { Text = "Документ", ClientSize = new Size(520, 300), StartPosition = FormStartPosition.CenterScreen, KeyPreview = true };
    window.Controls.Add(new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BackColor = Color.White, Font = new Font("Segoe UI", 12),
      Text = File.Exists(p) ? File.ReadAllText(p) : "Документ не найден: " + file });
    window.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) window.Close(); };
    window.Show();
  }
  public void Hide() { if (IsOpen) window.Close(); }
}
}
