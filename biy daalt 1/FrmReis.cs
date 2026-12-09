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
    public partial class FrmReis : Form
    {
        public FrmReis()
        {
            InitializeComponent();
            Db.SetupTableForm(this, "Reis", "Рейс бүртгэл");
        }

        private void FrmReis_Load(object sender, EventArgs e)
        {

        }
    }
}
