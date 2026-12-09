using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace AvtobusApp
{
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