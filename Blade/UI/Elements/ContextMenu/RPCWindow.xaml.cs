using System.Windows;
using Blade.UI.ViewModels;
using Blade.UI.ViewModels.ContextMenu;

namespace Blade.UI.Elements.ContextMenu
{
    public partial class RPCWindow
    {
        public RPCWindow()
        {
            InitializeComponent();
            DataContext = new RPCCustomizerViewModel();
        }
    }
}
