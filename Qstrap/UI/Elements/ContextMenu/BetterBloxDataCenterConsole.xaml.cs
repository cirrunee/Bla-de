using Qstrap.Integrations;
using Qstrap.UI.Elements.Base;
using Qstrap.UI.ViewModels.ContextMenu;

namespace Qstrap.UI.Elements.ContextMenu
{
    public partial class BetterBloxDataCenterConsole
    {
        public BetterBloxDataCenterConsole()
        {
            InitializeComponent();
            var vm = new BetterBloxDataCenterConsoleViewModel();
            DataContext = vm;
        }
    }
}
