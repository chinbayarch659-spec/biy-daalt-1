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
    public partial class FrmZam : Form
    {
        public FrmZam()
        {
            InitializeComponent();
            Db.SetupTableForm(this, "Zam", "Зам / Чиглэл бүртгэл");
        }

        private void FrmZam_Load(object sender, EventArgs e)
        {

        }
    }
}
