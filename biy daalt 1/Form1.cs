using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using biy_daalt_1;

namespace AvtobusApp
{
    public partial class Form1 : Form
    {
        // Db.cs-д байсан ConnStr-ийг энэ файлын доор байгаа Db классаас авна
        private static readonly string ConnStr = Db.ConnStr;
        private const decimal DaatgalUne = 2000m;
        private const decimal HuuhdiinHuvi = 0.5m;


        private const string SqlHot =
            "SELECT HotID, Ner FROM Hot ORDER BY Ner";

        private const string SqlReis = @"
SELECT r.ReisID, r.AvtobusID, r.Une,
       CONVERT(varchar(16), r.YvahTsag, 120) AS Tsag
FROM Reis r
JOIN Zam z ON z.ZamID = r.ZamID
WHERE z.EhlehHotID = @Haanaas AND z.DuusahHotID = @Haashaa
ORDER BY r.YvahTsag";

        // zovhon zahialsan suudliig haruulna
        private const string SqlZahialsanSuudal = @"
SELECT s.SuudliinDugaar AS Dugaar
FROM Zahialga za
JOIN Suudal s ON s.SuudalID = za.SuudalID
WHERE za.ReisID = @ReisID
  AND ISNULL(za.Tolov, N'') <> N'Цуцлагдсан'";

        private const string SqlSuudalShalgah = @"
SELECT COUNT(*)
FROM Zahialga za WITH (UPDLOCK, HOLDLOCK)
JOIN Suudal s ON s.SuudalID = za.SuudalID
WHERE za.ReisID = @ReisID
  AND s.SuudliinDugaar = @Dugaar
  AND ISNULL(za.Tolov, N'') <> N'Цуцлагдсан'";

        private const string SqlInsertZahialga = @"
INSERT INTO Zahialga (HereglegchID, ReisID, SuudalID, ZahialsanOgnoo, Tolov)
VALUES ((SELECT TOP 1 HereglegchID FROM Hereglegch ORDER BY HereglegchID),
        @ReisID,
        (SELECT TOP 1 SuudalID FROM Suudal WHERE AvtobusID = @AvtobusID AND SuudliinDugaar = @Dugaar),
        GETDATE(),
        @Tolov);
SELECT CAST(SCOPE_IDENTITY() AS int);";

        private const string SqlInsertTolbor = @"
INSERT INTO Tolbor (ZahialgaID, Dun, Helber, TolsonOgnoo)
VALUES (@ZahialgaID, @Dun, @Helber, GETDATE())";

        // Тухайн рейс болон суудлын идэвхтэй захиалгыг цуцлах SQL
        private const string SqlTsutslahZahialga = @"
UPDATE za
SET za.Tolov = N'Цуцлагдсан'
FROM Zahialga za
JOIN Suudal s ON s.SuudalID = za.SuudalID
WHERE za.ReisID = @ReisID
  AND s.SuudliinDugaar = @Dugaar
  AND ISNULL(za.Tolov, N'') <> N'Цуцлагдсан';";

        // ===== DESIGNER CONTROL HOLBOLT =====
        private ComboBox cmbHaanaas => comboBox1;
        private ComboBox cmbHaashaa => comboBox2;
        private ComboBox cmbHezee => comboBox3;
        private FlowLayoutPanel _flpZorchigchid;
        private FlowLayoutPanel flpZorchigchid => _flpZorchigchid ?? (_flpZorchigchid = EnsurePassengerPanel());

        private Button _btnTsutslah;
        private ComboBox _cmbTsutslahSuudal;

        // ===== TUSLAH UTGUUD =====
        private readonly Dictionary<int, CheckBox> _suudal = new Dictionary<int, CheckBox>();
        private bool _loading;
        private int _reisId, _avtobusId;
        private decimal _baseUne;

        public Form1()
        {
            InitializeComponent();
            InitTablesMenu();
            WireNineTableButtons();

            if (cmbHaanaas != null) cmbHaanaas.SelectedIndexChanged += Zam_Changed;
            if (cmbHaashaa != null) cmbHaashaa.SelectedIndexChanged += Zam_Changed;
            if (cmbHezee != null) cmbHezee.SelectedIndexChanged += Hezee_Changed;
            if (btnZahialah != null) btnZahialah.Click += BtnZahialah_Click;
        }

        // Захиалга цуцлах ComboBox болон Button-ийг харагдахуйц зөв байрлалд үүсгэнэ
        private void EnsureCancelControls()
        {
            var foundBtn = Controls.Find("btnTsutslah", true).OfType<Button>().FirstOrDefault();
            var foundCmb = Controls.Find("cmbTsutslahSuudal", true).OfType<ComboBox>().FirstOrDefault();

            _cmbTsutslahSuudal = foundCmb ?? new ComboBox
            {
                Name = "cmbTsutslahSuudal",
                DropDownStyle = ComboBoxStyle.DropDownList,
                Size = new Size(110, 28)
            };

            _btnTsutslah = foundBtn ?? new Button
            {
                Name = "btnTsutslah",
                Text = "Захиалга цуцлах",
                Size = new Size(140, 28),
                BackColor = Color.MistyRose
            };

            Control targetParent = btnZahialah?.Parent ?? this;

            if (!targetParent.Controls.Contains(_cmbTsutslahSuudal))
            {
                _cmbTsutslahSuudal.Parent?.Controls.Remove(_cmbTsutslahSuudal);
                targetParent.Controls.Add(_cmbTsutslahSuudal);
            }

            if (!targetParent.Controls.Contains(_btnTsutslah))
            {
                _btnTsutslah.Parent?.Controls.Remove(_btnTsutslah);
                targetParent.Controls.Add(_btnTsutslah);
            }

            int x = (btnZahialah != null) ? btnZahialah.Right + 15 : 460;
            int y = (btnZahialah != null) ? btnZahialah.Top : 730;

            if (x + _cmbTsutslahSuudal.Width + _btnTsutslah.Width + 20 > targetParent.ClientSize.Width)
            {
                x = Math.Max(20, (btnZahialah != null) ? btnZahialah.Left : 280);
                y = (btnZahialah != null) ? btnZahialah.Bottom + 10 : 765;
            }

            _cmbTsutslahSuudal.Location = new Point(x, y);
            _btnTsutslah.Location = new Point(_cmbTsutslahSuudal.Right + 8, y);

            _cmbTsutslahSuudal.Visible = true;
            _btnTsutslah.Visible = true;
            _cmbTsutslahSuudal.BringToFront();
            _btnTsutslah.BringToFront();

            _btnTsutslah.Click -= BtnTsutslah_Click;
            _btnTsutslah.Click += BtnTsutslah_Click;
        }

        private sealed class TableBtnMap
        {
            public string[] Names;
            public string[] Texts;
            public Func<Form> Factory;
        }

        private void InitTablesMenu()
        {
            var menu = new MenuStrip();
            var root = new ToolStripMenuItem("Хүснэгтүүд (Удирдлага)");

            root.DropDownItems.Add("1. Автобус (Avtobus)", null, delegate { OpenTableForm(new FrmAvtobus()); });
            root.DropDownItems.Add("2. Хэрэглэгч (Hereglegch)", null, delegate { OpenTableForm(new FrmHereglegch()); });
            root.DropDownItems.Add("3. Хот (Hot)", null, delegate { OpenTableForm(new FrmHot()); });
            root.DropDownItems.Add("4. Жолооч (Jolooch)", null, delegate { OpenTableForm(new FrmJolooch()); });
            root.DropDownItems.Add("5. Рейс (Reis)", null, delegate { OpenTableForm(new FrmReis()); });
            root.DropDownItems.Add("6. Суудал (Suudal)", null, delegate { OpenTableForm(new FrmSuudal()); });
            root.DropDownItems.Add("7. Төлбөр (Tolbor)", null, delegate { OpenTableForm(new FrmTolbor()); });
            root.DropDownItems.Add("8. Захиалга (Zahialga)", null, delegate { OpenTableForm(new FrmZahialga()); });
            root.DropDownItems.Add("9. Зам / Чиглэл (Zam)", null, delegate { OpenTableForm(new FrmZam()); });

            menu.Items.Add(root);
            this.MainMenuStrip = menu;
            this.Controls.Add(menu);
            menu.BringToFront();
        }

        private void WireNineTableButtons()
        {
            var items = new List<TableBtnMap>
            {
                new TableBtnMap { Names = new[] { "btnAvtobus", "avtobus" }, Texts = new[] { "avtobus", "автобус" }, Factory = () => new FrmAvtobus() },
                new TableBtnMap { Names = new[] { "btnHereglegch", "Heregleg", "heregle", "hereglegch" }, Texts = new[] { "heregleg", "heregle", "хэрэглэгч", "hereglegch" }, Factory = () => new FrmHereglegch() },
                new TableBtnMap { Names = new[] { "btnHot", "hot" }, Texts = new[] { "hot", "хот" }, Factory = () => new FrmHot() },
                new TableBtnMap { Names = new[] { "btnJolooch", "jolooch" }, Texts = new[] { "jolooch", "жолооч" }, Factory = () => new FrmJolooch() },
                new TableBtnMap { Names = new[] { "btnReis", "reis" }, Texts = new[] { "reis", "рейс" }, Factory = () => new FrmReis() },
                new TableBtnMap { Names = new[] { "btnSuudal", "suudal" }, Texts = new[] { "suudal", "суудал" }, Factory = () => new FrmSuudal() },
                new TableBtnMap { Names = new[] { "btnTolbor", "tolbor" }, Texts = new[] { "tolbor", "төлбөр" }, Factory = () => new FrmTolbor() },
                new TableBtnMap { Names = new[] { "btnZahialga", "zahialga" }, Texts = new[] { "zahialga", "захиалга" }, Factory = () => new FrmZahialga() },
                new TableBtnMap { Names = new[] { "btnZam", "zam" }, Texts = new[] { "zam", "зам" }, Factory = () => new FrmZam() }
            };

            var allButtons = BugdButton(this).ToList();
            foreach (var item in items)
            {
                Button btn = allButtons.FirstOrDefault(b =>
                    item.Names.Any(n => string.Equals(b.Name, n, StringComparison.OrdinalIgnoreCase)))
                    ?? allButtons.FirstOrDefault(b =>
                    item.Texts.Any(t => string.Equals((b.Text ?? "").Trim(), t, StringComparison.OrdinalIgnoreCase)));

                if (btn == null) continue;
                btn.Visible = true;
                btn.BringToFront();
                var factory = item.Factory;
                btn.Click += delegate { OpenTableForm(factory()); };
            }
        }

        private void OpenTableForm(Form f)
        {
            using (f)
            {
                f.ShowDialog(this);
            }
            Safe(LoadHot);
        }

        private FlowLayoutPanel EnsurePassengerPanel()
        {
            var found = Controls.Find("flpZorchigchid", true).OfType<FlowLayoutPanel>().FirstOrDefault();
            if (found != null) return found;

            var panel = new FlowLayoutPanel
            {
                Name = "flpZorchigchid",
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true
            };

            if (panelZorchigch != null)
            {
                foreach (Control c in panelZorchigch.Controls)
                {
                    if (c is Panel) c.Visible = false;
                }
                panel.Location = new Point(5, 40);
                panel.Size = new Size(Math.Max(940, panelZorchigch.Width - 10), Math.Max(220, panelZorchigch.Height - 45));
                panelZorchigch.Controls.Add(panel);
            }
            else
            {
                panel.Location = new Point(40, 780);
                panel.Size = new Size(960, 220);
                panel.BorderStyle = BorderStyle.FixedSingle;
                Controls.Add(panel);
            }

            return panel;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Safe(delegate
            {
                EnsureCancelControls();

                if (flpZorchigchid != null) flpZorchigchid.Controls.Clear();

                Control seatParent = (Control)panelBus ?? this;
                foreach (var cb in BugdCheckBox(seatParent))
                {
                    int no = SuudalDugaar(cb);
                    if (no <= 0 || no > 45) continue;
                    _suudal[no] = cb;
                    cb.CheckedChanged += Suudal_CheckedChanged;
                    cb.Enabled = false;
                }

                LoadHot();
                UpdateSummary();
            });
        }

        private static DataTable Query(string sql, params SqlParameter[] ps)
        {
            var dt = new DataTable();
            using (var con = new SqlConnection(ConnStr))
            using (var cmd = new SqlCommand(sql, con))
            {
                if (ps != null && ps.Length > 0)
                    cmd.Parameters.AddRange(ps);
                using (var da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }

        private void LoadHot()
        {
            var dt1 = Query(SqlHot);
            var dt2 = dt1.Copy();

            _loading = true;
            try
            {
                if (cmbHaanaas != null)
                {
                    cmbHaanaas.DisplayMember = "Ner";
                    cmbHaanaas.ValueMember = "HotID";
                    cmbHaanaas.DataSource = dt1;
                    cmbHaanaas.SelectedIndex = -1;
                }

                if (cmbHaashaa != null)
                {
                    cmbHaashaa.DisplayMember = "Ner";
                    cmbHaashaa.ValueMember = "HotID";
                    cmbHaashaa.DataSource = dt2;
                    cmbHaashaa.SelectedIndex = -1;
                }
            }
            finally { _loading = false; }

            LoadReis();
        }

        private void Zam_Changed(object sender, EventArgs e)
        {
            if (_loading) return;
            Safe(LoadReis);
        }

        private void LoadReis()
        {
            _reisId = 0; _avtobusId = 0; _baseUne = 0;

            _loading = true;
            try
            {
                if (cmbHezee != null)
                {
                    cmbHezee.DataSource = null;

                    if (cmbHaanaas?.SelectedValue != null && cmbHaashaa?.SelectedValue != null)
                    {
                        var dt = Query(SqlReis,
                            new SqlParameter("@Haanaas", cmbHaanaas.SelectedValue),
                            new SqlParameter("@Haashaa", cmbHaashaa.SelectedValue));

                        cmbHezee.DisplayMember = "Tsag";
                        cmbHezee.ValueMember = "ReisID";
                        cmbHezee.DataSource = dt;
                        cmbHezee.SelectedIndex = -1;
                    }
                }
            }
            finally { _loading = false; }

            LoadSuudal();
        }

        private void Hezee_Changed(object sender, EventArgs e)
        {
            if (_loading) return;
            Safe(delegate
            {
                var v = cmbHezee?.SelectedItem as DataRowView;
                if (v == null)
                {
                    _reisId = 0; _avtobusId = 0; _baseUne = 0;
                }
                else
                {
                    _reisId = Convert.ToInt32(v["ReisID"]);
                    _avtobusId = Convert.ToInt32(v["AvtobusID"]);
                    _baseUne = Convert.ToDecimal(v["Une"]);
                }
                LoadSuudal();
            });
        }

        private void LoadSuudal()
        {
            _loading = true;
            try
            {
                ClearRows();
                var bookedSeats = new List<int>();

                foreach (var cb in _suudal.Values)
                {
                    cb.Checked = false;
                    cb.Enabled = _reisId > 0;
                }

                if (_reisId > 0)
                {
                    var dt = Query(SqlZahialsanSuudal, new SqlParameter("@ReisID", _reisId));
                    foreach (DataRow r in dt.Rows)
                    {
                        int no = Convert.ToInt32(r["Dugaar"]);
                        bookedSeats.Add(no);
                        CheckBox cb;
                        if (_suudal.TryGetValue(no, out cb))
                        {
                            cb.Checked = true;
                            cb.Enabled = false;
                        }
                    }
                }

                RefreshCancelSeatCombo(bookedSeats.OrderBy(x => x).ToList());
            }
            finally { _loading = false; }

            UpdateSummary();
        }

        private void RefreshCancelSeatCombo(List<int> bookedSeats)
        {
            if (_cmbTsutslahSuudal == null) return;
            _cmbTsutslahSuudal.Items.Clear();
            foreach (int seatNo in bookedSeats)
            {
                _cmbTsutslahSuudal.Items.Add(seatNo);
            }
            if (_cmbTsutslahSuudal.Items.Count > 0)
                _cmbTsutslahSuudal.SelectedIndex = 0;
        }

        private void BtnTsutslah_Click(object sender, EventArgs e)
        {
            if (_reisId == 0)
            {
                MessageBox.Show("Эхлээд чиглэл болон явах цагаа сонгоно уу.");
                return;
            }

            if (_cmbTsutslahSuudal?.SelectedItem == null)
            {
                MessageBox.Show("Цуцлах захиалгатай суудал олдсонгүй.");
                return;
            }

            int seatNo = Convert.ToInt32(_cmbTsutslahSuudal.SelectedItem);
            var confirm = MessageBox.Show(
                "#" + seatNo + " суудлын захиалгыг цуцлах уу?",
                "Захиалга цуцлах",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            try
            {
                int affected;
                using (var con = new SqlConnection(ConnStr))
                using (var cmd = new SqlCommand(SqlTsutslahZahialga, con))
                {
                    cmd.Parameters.AddWithValue("@ReisID", _reisId);
                    cmd.Parameters.AddWithValue("@Dugaar", seatNo);
                    con.Open();
                    affected = cmd.ExecuteNonQuery();
                }

                if (affected > 0)
                {
                    MessageBox.Show("#" + seatNo + " суудлын захиалга цуцлагдлаа.", "Амжилттай",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Цуцлах идэвхтэй захиалга олдсонгүй.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Захиалга цуцлахад алдаа гарлаа:\n" + ex.Message, "Алдаа",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            Safe(LoadSuudal);
        }

        private void Suudal_CheckedChanged(object sender, EventArgs e)
        {
            if (_loading) return;

            var cb = (CheckBox)sender;
            int no = SuudalDugaar(cb);
            if (cb.Checked) AddRow(no); else RemoveRow(no);
            UpdateSummary();
        }

        private IEnumerable<ZorchigchRow> Rows()
        {
            if (flpZorchigchid == null) return Enumerable.Empty<ZorchigchRow>();
            return flpZorchigchid.Controls.OfType<ZorchigchRow>();
        }

        private void AddRow(int no)
        {
            if (flpZorchigchid == null) return;
            if (Rows().Any(r => r.Dugaar == no)) return;

            var row = new ZorchigchRow(no);
            row.Changed += Row_Changed;
            row.SetUne(Tootsoo(row));
            flpZorchigchid.Controls.Add(row);
        }

        private void RemoveRow(int no)
        {
            if (flpZorchigchid == null) return;
            var row = Rows().FirstOrDefault(r => r.Dugaar == no);
            if (row == null) return;
            flpZorchigchid.Controls.Remove(row);
            row.Dispose();
        }

        private void ClearRows()
        {
            if (flpZorchigchid == null) return;
            foreach (var r in Rows().ToList())
            {
                flpZorchigchid.Controls.Remove(r);
                r.Dispose();
            }
        }

        private void Row_Changed(object sender, EventArgs e)
        {
            var row = (ZorchigchRow)sender;
            row.SetUne(Tootsoo(row));
            UpdateSummary();
        }

        private decimal Tootsoo(ZorchigchRow r)
        {
            decimal une = _baseUne;
            if (r.CmbNas.Text == "Хүүхэд") une *= HuuhdiinHuvi;
            if (r.CmbDaatgal.SelectedIndex == 1) une += DaatgalUne;
            return une;
        }

        private void UpdateSummary()
        {
            var seats = _suudal
                .Where(kv => kv.Value.Checked && kv.Value.Enabled)
                .Select(kv => kv.Key)
                .OrderBy(x => x);

            if (lblSongoson != null)
                lblSongoson.Text = "Сонгосон суудал: " + string.Join(", ", seats);

            decimal total = Rows().Sum(r => r.Une);
            if (lblNiit != null)
                lblNiit.Text = "Захиалгын дүн: " + total.ToString("N0", CultureInfo.InvariantCulture) + " ₮";
        }

        private void BtnZahialah_Click(object sender, EventArgs e)
        {
            if (_reisId == 0)
            {
                MessageBox.Show("Чиглэлээ сонгоно уу.");
                return;
            }

            var rows = Rows().OrderBy(r => r.Dugaar).ToList();
            if (rows.Count == 0)
            {
                MessageBox.Show("Суудлаа сонгоно уу.");
                return;
            }

            try
            {
                Zahialah(rows);
                MessageBox.Show("Захиалга амжилттай хийгдлээ.", "Амжилттай",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Захиалга хийхэд алдаа гарлаа:\n" + ex.Message, "Алдаа",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            Safe(LoadSuudal);
        }

        private void Zahialah(List<ZorchigchRow> rows)
        {
            using (var con = new SqlConnection(ConnStr))
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    try
                    {
                        foreach (var r in rows)
                        {
                            using (var chk = new SqlCommand(SqlSuudalShalgah, con, tx))
                            {
                                chk.Parameters.AddWithValue("@ReisID", _reisId);
                                chk.Parameters.AddWithValue("@Dugaar", r.Dugaar);
                                if ((int)chk.ExecuteScalar() > 0)
                                    throw new InvalidOperationException(
                                        "#" + r.Dugaar + " суудлыг өөр хүн захиалчихсан байна.");
                            }

                            int zahialgaId;
                            using (var cmd = new SqlCommand(SqlInsertZahialga, con, tx))
                            {
                                cmd.Parameters.AddWithValue("@ReisID", _reisId);
                                cmd.Parameters.AddWithValue("@AvtobusID", _avtobusId);
                                cmd.Parameters.AddWithValue("@Dugaar", r.Dugaar);
                                cmd.Parameters.AddWithValue("@Tolov", "Баталгаажсан");
                                zahialgaId = Convert.ToInt32(cmd.ExecuteScalar());
                            }

                            using (var payCmd = new SqlCommand(SqlInsertTolbor, con, tx))
                            {
                                payCmd.Parameters.AddWithValue("@ZahialgaID", zahialgaId);
                                payCmd.Parameters.AddWithValue("@Dun", r.Une);
                                payCmd.Parameters.AddWithValue("@Helber", "Карт");
                                payCmd.ExecuteNonQuery();
                            }
                        }
                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        private void Form1_Load(object sender, EventArgs e) { }
        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e) { }
        private void pictureBox2_Click(object sender, EventArgs e) { }
        private void checkBox19_CheckedChanged(object sender, EventArgs e) { }
        private void label7_Click(object sender, EventArgs e) { }
        private void label10_Click(object sender, EventArgs e) { }

        private void Safe(Action a)
        {
            try { a(); }
            catch (Exception ex)
            {
                MessageBox.Show("Алдаа гарлаа:\n" + ex.Message, "Алдаа",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static IEnumerable<Button> BugdButton(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                var btn = c as Button;
                if (btn != null) yield return btn;
                foreach (var x in BugdButton(c)) yield return x;
            }
        }

        private static IEnumerable<CheckBox> BugdCheckBox(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                var cb = c as CheckBox;
                if (cb != null) yield return cb;
                foreach (var x in BugdCheckBox(c)) yield return x;
            }
        }

        private static int SuudalDugaar(CheckBox cb)
        {
            int t;
            if (cb.Tag != null && int.TryParse(cb.Tag.ToString(), out t)) return t;
            var m = Regex.Match(cb.Name, @"\d+$");
            return m.Success ? int.Parse(m.Value) : 0;
        }
    }

    public class ZorchigchRow : Panel
    {
        public readonly int Dugaar;
        public readonly ComboBox CmbNas = new ComboBox();
        public readonly TextBox TxtRegister = new TextBox();
        public readonly CheckBox ChkGadaad = new CheckBox();
        public readonly TextBox TxtNer = new TextBox();
        public readonly ComboBox CmbDaatgal = new ComboBox();
        private readonly Label _lblDugaar = new Label();
        private readonly Label _lblUne = new Label();

        public decimal Une { get; private set; }
        public event EventHandler Changed;

        public ZorchigchRow(int dugaar)
        {
            Dugaar = dugaar;
            Size = new Size(930, 42);
            Margin = new Padding(0, 0, 0, 2);
            BorderStyle = BorderStyle.FixedSingle;

            _lblDugaar.Text = "#" + dugaar;
            _lblDugaar.SetBounds(20, 12, 50, 20);

            CmbNas.DropDownStyle = ComboBoxStyle.DropDownList;
            CmbNas.Items.AddRange(new object[] { "Том хүн", "Хүүхэд" });
            CmbNas.SelectedIndex = 0;
            CmbNas.SetBounds(75, 9, 110, 24);

            TxtRegister.SetBounds(195, 9, 100, 24);

            ChkGadaad.Text = "";
            ChkGadaad.SetBounds(340, 10, 22, 22);

            TxtNer.SetBounds(405, 9, 100, 24);

            CmbDaatgal.DropDownStyle = ComboBoxStyle.DropDownList;
            CmbDaatgal.Items.AddRange(new object[] { "Даатгалгүй", "Даатгалтай" });
            CmbDaatgal.SelectedIndex = 0;
            CmbDaatgal.SetBounds(545, 9, 110, 24);

            _lblUne.SetBounds(720, 12, 120, 20);

            Controls.AddRange(new Control[] { _lblDugaar, CmbNas, TxtRegister, ChkGadaad, TxtNer, CmbDaatgal, _lblUne });

            CmbNas.SelectedIndexChanged += delegate { OnChanged(); };
            CmbDaatgal.SelectedIndexChanged += delegate { OnChanged(); };
        }

        private void OnChanged()
        {
            var h = Changed;
            if (h != null) h(this, EventArgs.Empty);
        }

        public void SetUne(decimal une)
        {
            Une = une;
            _lblUne.Text = une.ToString("N0", CultureInfo.InvariantCulture) + " ₮";
        }
    }

    // ===== Db.cs-ээс шилжүүлсэн класс (өөрчлөлтгүй) =====
    public static class Db
    {
        public static readonly string ConnStr =
            @"Server=DESKTOP-SKOB600\SQLEXPRESS;Database=Avtobus;User Id=chinbayar;Password=1234;Encrypt=True;TrustServerCertificate=True;";

        public static void SetupTableForm(Form form, string tableName, string title)
        {
            form.Text = title + " (" + tableName + ")";
            form.Size = new Size(880, 520);
            form.StartPosition = FormStartPosition.CenterParent;

            var topPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 50,
                Padding = new Padding(10, 8, 10, 8),
                BackColor = Color.WhiteSmoke
            };

            var btnSave = new Button { Text = "Хадгалах", Width = 110, Height = 32, Left = 10, Top = 9 };
            var btnDelete = new Button { Text = "Устгах", Width = 110, Height = 32, Left = 130, Top = 9 };
            var btnRefresh = new Button { Text = "Шинэчлэх", Width = 110, Height = 32, Left = 250, Top = 9 };

            topPanel.Controls.AddRange(new Control[] { btnSave, btnDelete, btnRefresh });

            var dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White
            };

            form.Controls.Add(dgv);
            form.Controls.Add(topPanel);
            dgv.BringToFront();

            SqlDataAdapter da = null;
            DataTable dt = null;

            Action loadData = delegate
            {
                try
                {
                    da = new SqlDataAdapter("SELECT * FROM [" + tableName + "]", ConnStr);
                    var cb = new SqlCommandBuilder(da);
                    dt = new DataTable();
                    da.Fill(dt);
                    dgv.DataSource = dt;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Өгөгдөл уншихад алдаа гарлаа:\n" + ex.Message,
                        "Алдаа", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            btnRefresh.Click += delegate { loadData(); };

            btnSave.Click += delegate
            {
                try
                {
                    dgv.EndEdit();
                    form.Validate();
                    da.Update(dt);
                    MessageBox.Show("Амжилттай хадгалагдлаа!", "Амжилттай",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    loadData();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Хадгалахад алдаа гарлаа:\n" + ex.Message,
                        "Алдаа", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            btnDelete.Click += delegate
            {
                if (dgv.CurrentRow == null || dgv.CurrentRow.IsNewRow)
                {
                    MessageBox.Show("Устгах мөрөө сонгоно уу.");
                    return;
                }

                if (MessageBox.Show("Сонгосон мөрийг устгах уу?", "Баталгаажуулах",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                try
                {
                    dgv.Rows.Remove(dgv.CurrentRow);
                    da.Update(dt);
                    MessageBox.Show("Амжилттай устгагдлаа.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Устгахад алдаа гарлаа (өөр хүснэгттэй холбоотой байж магадгүй):\n" + ex.Message,
                        "Алдаа", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    loadData();
                }
            };

            form.Load += delegate { loadData(); };
        }
    }
}