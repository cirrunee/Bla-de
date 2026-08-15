using Qstrap.Integrations;
using Qstrap.UI.Elements.Base;
using Qstrap.UI.ViewModels.ContextMenu;

namespace Qstrap.UI.Elements.ContextMenu
{
    public partial class GamePassConsole
    {
        public GamePassConsole(long userId)
        {
            InitializeComponent();
            var vm = new GamePassConsoleViewModel();
            DataContext = vm;
            vm.LoadGamePassesCommand.Execute(userId);
        }
    }
}
