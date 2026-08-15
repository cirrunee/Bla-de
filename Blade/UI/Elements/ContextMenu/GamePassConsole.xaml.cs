using Blade.Integrations;
using Blade.UI.Elements.Base;
using Blade.UI.ViewModels.ContextMenu;

namespace Blade.UI.Elements.ContextMenu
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
