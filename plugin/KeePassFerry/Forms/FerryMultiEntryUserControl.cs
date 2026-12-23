using System.Windows.Forms;

namespace KeePassFerry.Forms
{
    public partial class FerryMultiEntryUserControl : UserControl
    {
        public FerryMultiEntryUserControl()
        {
            InitializeComponent();
            label1.Text = FerryText.T("The KeePassFerry settings of the selected entries differ. To view or change them, edit a single entry or only entries with identical settings.");
        }
    }
}
