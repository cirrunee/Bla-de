using Blade.Integrations;
using Blade.UI.Elements.Base;
using Blade.UI.ViewModels.ContextMenu;

namespace Blade.UI.Elements.ContextMenu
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
