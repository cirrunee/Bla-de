using System.Windows;
using Qstrap.UI.ViewModels;
using Qstrap.UI.ViewModels.ContextMenu;

namespace Qstrap.UI.Elements.ContextMenu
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
