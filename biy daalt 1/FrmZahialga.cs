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
    public partial class FrmZahialga : Form
    {
        public FrmZahialga()
        {
            InitializeComponent();
            Db.SetupTableForm(this, "Zahialga", "Захиалга бүртгэл");
        }

        private void FrmZahialga_Load(object sender, EventArgs e)
        {

        }
    }
}
