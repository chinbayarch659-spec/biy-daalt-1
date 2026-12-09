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
    public partial class FrmSuudal : Form
    {
        public FrmSuudal()
        {
            InitializeComponent();
            Db.SetupTableForm(this, "Suudal", "Суудал бүртгэл");
        }

        private void FrmSuudal_Load(object sender, EventArgs e)
        {

        }
    }
}
