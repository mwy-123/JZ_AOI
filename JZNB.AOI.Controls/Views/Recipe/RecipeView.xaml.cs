using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Recipe;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace JZNB.AOI.Controls.Views.Recipe
{
    /// <summary>
    /// RecipeView.xaml 的交互逻辑
    /// </summary>
    public partial class RecipeView : UserControl
    {
        public RecipeView()
        {
            InitializeComponent();
            DataContext = NavService.Services!.GetRequiredService<RecipeViewModel>();

            WeakReferenceMessenger.Default.Register<string, string>(this, Commons.TOKEN_CLEAR_SELECT, (obj, str) =>
            {
                DeselectAllTreeViewItems(tree);
            });
        }

        private void DeselectAllTreeViewItems(ItemsControl itemsControl)
        {
            if (itemsControl == null) return;

            foreach (var item in itemsControl.Items)
            {
                var treeViewItem = itemsControl.ItemContainerGenerator.ContainerFromItem(item) as TreeViewItem;
                if (treeViewItem != null)
                {
                    treeViewItem.IsSelected = false;

                    // 递归处理子项
                    if (treeViewItem.HasItems)
                    {
                        DeselectAllTreeViewItems(treeViewItem);
                    }
                }
            }
        }
    }
}
