using System;
using System.Drawing;
using System.Windows.Forms;
namespace Atm {
public class MainForm : Form {
  static readonly Color Ink = Color.FromArgb(28, 32, 36), Soft = Color.FromArgb(243, 244, 246), Accent = Color.FromArgb(16, 122, 87);
  readonly AtmController controller = new AtmController();
  readonly AudioNotifier audio = new AudioNotifier();
  readonly DocumentViewer docs = new DocumentViewer();
  readonly AnimationManager animation;
  TextBox tbCode = new TextBox(); ListBox lbItems = new ListBox(); Label lblTotal = new Label(), lblStatus = new Label();
  PictureBox picHint = new PictureBox(); Timer tmrAnimation = new Timer();
  FlowLayoutPanel panel = new FlowLayoutPanel();
  Button btnEnter, btnBalance, btnSum, btnAdd500, btnAdd1000, btnAdd5000, btnRemove, btnWithdraw, btnDeposit, btnTransfer, btnPay,
    btnOpen, btnRepair, btnClose, btnLoad, btnTake, btnDiag, btnMonitor, btnEject;

  T Put<T>(T c, int x, int y, int w, int h) where T : Control { c.SetBounds(x, y, w, h); Controls.Add(c); return c; }
  Button Btn(string name, string text, EventHandler onClick) {
    var b = new Button { Name = name, Text = text, Size = new Size(212, 52), Margin = new Padding(4) };
    b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; b.BackColor = Soft; b.ForeColor = Ink; b.Cursor = Cursors.Hand;
    b.Click += onClick; panel.Controls.Add(b); return b;
  }
  public MainForm() {
    Text = "Банкомат «Доверие+»"; ClientSize = new Size(820, 600); Font = new Font("Segoe UI", 11);
    BackColor = Color.White; ForeColor = Ink; KeyPreview = true; KeyDown += MainForm_KeyDown;
    FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
    Put(new Label { Text = "Доверие+", ForeColor = Accent, Font = new Font("Segoe UI", 20, FontStyle.Bold) }, 28, 22, 260, 44);
    Put(new Label { Text = "ПИН", ForeColor = Color.Gray, TextAlign = ContentAlignment.MiddleRight }, 500, 28, 60, 30);
    tbCode.UseSystemPasswordChar = true; tbCode.MaxLength = 4; tbCode.KeyPress += tbCode_KeyPress;
    tbCode.BorderStyle = BorderStyle.FixedSingle; tbCode.BackColor = Soft; tbCode.TextAlign = HorizontalAlignment.Center;
    Put(tbCode, 570, 30, 214, 28);
    lblTotal.Font = new Font("Segoe UI", 22); Put(lblTotal, 28, 88, 320, 48);
    lbItems.BorderStyle = BorderStyle.None; lbItems.BackColor = Soft; Put(lbItems, 32, 148, 300, 190);
    lblStatus.ForeColor = Color.DimGray; Put(lblStatus, 28, 354, 310, 96);
    Put(picHint, 32, 456, 300, 130);
    Put(panel, 348, 84, 448, 500);
    btnEnter = Btn("btnEnter", "Авторизация", btnEnter_Click);
    btnOpen = Btn("btnOpen", "Механическое открытие банкомата", btnOpen_Click);
    btnRepair = Btn("btnRepair", "Починка банкомата", btnRepair_Click);
    btnClose = Btn("btnClose", "Закрытие банкомата", btnClose_Click);
    btnBalance = Btn("btnBalance", "Проверить баланс", btnBalance_Click);
    btnPay = Btn("btnPay", "Платить по счетам", btnPay_Click);
    btnSum = Btn("btnSum", "Выбрать сумму", btnSum_Click);
    btnTransfer = Btn("btnTransfer", "Перевод денег", btnTransfer_Click);
    btnAdd500 = Btn("btnAdd500", "+ 500", btnAdd_Click); btnAdd500.Tag = 500;
    btnAdd1000 = Btn("btnAdd1000", "+ 1 000", btnAdd_Click); btnAdd1000.Tag = 1000;
    btnAdd5000 = Btn("btnAdd5000", "+ 5 000", btnAdd_Click); btnAdd5000.Tag = 5000;
    btnRemove = Btn("btnRemove", "Удалить", btnRemove_Click);
    btnWithdraw = Btn("btnWithdraw", "Выдать наличные", btnWithdraw_Click);
    btnDeposit = Btn("btnDeposit", "Внести наличные", btnDeposit_Click);
    btnLoad = Btn("btnLoad", "Загрузить кассету", btnLoad_Click);
    btnTake = Btn("btnTake", "Забирает кэш", btnTake_Click);
    btnDiag = Btn("btnDiag", "Техническая диагностика ПО", btnDiag_Click);
    btnMonitor = Btn("btnMonitor", "Следит за базаром банкомата", btnMonitor_Click);
    btnEject = Btn("btnEject", "Завершить сеанс", btnEject_Click);
    foreach (var b in new[] { btnEnter, btnWithdraw, btnDeposit }) { b.BackColor = Accent; b.ForeColor = Color.White; }
    animation = new AnimationManager(tmrAnimation, picHint, lblStatus);
    Reset("Здравствуйте! Введите ПИН и нажмите «Авторизация»");
    Shown += (s, e) => audio.PlayWelcome();
  }
  void UpdateView() {
    var role = controller.Role; bool client = role == Role.Client, sum = client && controller.Choosing;
    lbItems.Items.Clear();
    foreach (var n in controller.Order.Notes) lbItems.Items.Add("Купюра " + n + " руб.");
    lblTotal.Text = "Сумма: " + controller.Order.ComputeTotal() + " руб.";
    lblTotal.Visible = lbItems.Visible = sum;
    btnEnter.Visible = tbCode.Enabled = role == Role.None;
    btnOpen.Visible = role == Role.None && !controller.Opened;
    btnRepair.Visible = btnClose.Visible = role == Role.None && controller.Opened;
    btnClose.Enabled = controller.Repaired;
    btnBalance.Visible = btnPay.Visible = client;
    btnSum.Visible = btnTransfer.Visible = client && controller.BalanceChecked;
    foreach (var b in new[] { btnAdd500, btnAdd1000, btnAdd5000, btnRemove, btnWithdraw, btnDeposit }) b.Visible = sum;
    btnLoad.Visible = btnTake.Visible = role == Role.Collector;
    btnDiag.Visible = btnMonitor.Visible = role == Role.Admin;
    btnEject.Visible = role != Role.None;
  }
  void Result(bool ok, string good, string bad) {
    animation.Stop(); lblStatus.Text = ok ? good : bad; if (ok) audio.PlaySuccess(); else audio.PlayError(); UpdateView();
  }
  void Reset(string message) { controller.Eject(); tbCode.Clear(); docs.Hide(); UpdateView(); lblStatus.Text = message; animation.StartHint(); }
  bool Ask(string question) { return MessageBox.Show(question, "Подтверждение", MessageBoxButtons.YesNo) == DialogResult.Yes; }

  void btnEnter_Click(object s, EventArgs e) {
    bool ok = controller.CheckPin(tbCode.Text); tbCode.Clear();
    Result(ok, "Авторизация выполнена", controller.Blocked ? "Карта клиента заблокирована" : "Неверный ПИН");
  }
  void btnBalance_Click(object s, EventArgs e) { controller.BalanceChecked = true; Result(true, "Баланс: " + controller.Account.Balance + " руб.", ""); }
  void btnSum_Click(object s, EventArgs e) { controller.Choosing = true; Result(true, "Наберите сумму купюрами", ""); }
  void btnAdd_Click(object s, EventArgs e) { Result(controller.AddNote((int)((Button)s).Tag), "Купюра добавлена", "Лимит 20000 руб. за операцию"); }
  void btnRemove_Click(object s, EventArgs e) {
    int i = lbItems.SelectedIndex < 0 ? lbItems.Items.Count - 1 : lbItems.SelectedIndex;
    Result(controller.RemoveNote(i), "Купюра убрана", "Список пуст");
  }
  void btnWithdraw_Click(object s, EventArgs e) {
    var sum = controller.Order.ComputeTotal();
    if (sum == 0) { Result(false, "", "Сначала наберите сумму"); return; }
    if (!Ask("Выдать " + sum + " руб.?")) return;
    if (!controller.Withdraw()) { Result(false, "", "Недостаточно средств"); return; }
    animation.Stop(); UpdateView(); Enabled = false;
    animation.StartCount(() => { Enabled = true; audio.PlaySuccess(); lblStatus.Text = "Заберите деньги"; });
  }
  void btnDeposit_Click(object s, EventArgs e) {
    var sum = controller.Order.ComputeTotal();
    if (sum == 0) { Result(false, "", "Сначала наберите сумму"); return; }
    if (!Ask("Внести " + sum + " руб. на карту?")) return;
    bool ok = controller.Deposit();
    Result(ok, "Внесено " + sum + " руб. Баланс: " + controller.Account.Balance + " руб.", "Ошибка внесения");
  }
  void btnTransfer_Click(object s, EventArgs e) {
    var sum = controller.Order.ComputeTotal();
    if (sum == 0) { controller.Choosing = true; Result(true, "Наберите сумму и снова нажмите «Перевод денег»", ""); return; }
    if (!Ask("Перевести " + sum + " руб. получателю (учебный счёт)?")) return;
    bool ok = controller.Transfer();
    Result(ok, "Переведено " + sum + " руб.", "Недостаточно средств");
  }
  void btnPay_Click(object s, EventArgs e) {
    if (!Ask("Оплатить счёт за связь, " + AtmController.Bill + " руб.?")) return;
    Result(controller.PayBill(), "Счёт оплачен", "Недостаточно средств");
  }
  void btnOpen_Click(object s, EventArgs e) { controller.Opened = true; controller.Repaired = false; Result(true, "Корпус открыт. Инкассатор может авторизоваться", ""); }
  void btnRepair_Click(object s, EventArgs e) { controller.Repaired = true; Result(true, "Починка выполнена", ""); }
  void btnClose_Click(object s, EventArgs e) { controller.Opened = false; Result(true, "Банкомат закрыт", ""); }
  void btnLoad_Click(object s, EventArgs e) {
    var was = controller.Cassette.Amount; controller.Cassette.Refill();
    Result(true, "Кассета загружена. Было: " + was + " руб. Стало: " + controller.Cassette.Amount + " руб.", "");
  }
  void btnTake_Click(object s, EventArgs e) { Result(true, "Забрано из кассеты: " + controller.Cassette.TakeAll() + " руб.", ""); }
  void btnDiag_Click(object s, EventArgs e) {
    bool ok = System.IO.File.Exists(DocumentViewer.FilePath("help", "instruction.txt")) && System.IO.File.Exists(DocumentViewer.FilePath("media", "error.wav"));
    Result(ok, "Диагностика пройдена: файлы на месте", "Не найдены файлы программы");
  }
  void btnMonitor_Click(object s, EventArgs e) { Result(true, controller.Monitoring(), ""); }
  void btnEject_Click(object s, EventArgs e) { Reset("Сеанс завершён. До свидания!"); }
  void tbCode_KeyPress(object s, KeyPressEventArgs e) { e.Handled = !char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar); }
  void MainForm_KeyDown(object s, KeyEventArgs e) {
    switch (e.KeyCode) {
      case Keys.Enter: if (controller.Role != Role.None) return; btnEnter_Click(s, e); break;
      case Keys.Delete: if (!lbItems.Visible) return; btnRemove_Click(s, e); break;
      case Keys.F1: docs.Show("instruction.txt"); break;
      case Keys.F2: docs.Show("limits.txt"); break;
      case Keys.Escape: if (docs.IsOpen) docs.Hide(); else Reset("Операция отменена"); break;
      default: return;
    }
    e.Handled = true; e.SuppressKeyPress = true;
  }
  [STAThread] static void Main() { Application.EnableVisualStyles(); Application.Run(new MainForm()); }
}
}
