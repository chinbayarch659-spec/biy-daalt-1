using AvtobusApp;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace biy_daalt_1
{
    public partial class FrmAvtobus : Form
    {
        public FrmAvtobus()
        {
            InitializeComponent();
            Db.SetupTableForm(this, "Avtobus", "Автобус бүртгэл");
        }

        private void FrmAvtobus_Load(object sender, EventArgs e)
        {

        }
    }
}
