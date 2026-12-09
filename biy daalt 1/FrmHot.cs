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
    public partial class FrmHot : Form
    {
        public FrmHot()
        {
            InitializeComponent();
            Db.SetupTableForm(this, "Hot", "Хот бүртгэл");
        }

        private void FrmHot_Load(object sender, EventArgs e)
        {

        }
    }
}
