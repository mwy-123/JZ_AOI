using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Recipe;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;

namespace JZNB.AOI.Controls.Views.Recipe
{
    /// <summary>
    /// SelectRecipeTreeView.xaml 的交互逻辑
    /// </summary>
    public partial class SelectRecipeTreeView : UserControl
    {
        public SelectRecipeTreeView()
        {
            InitializeComponent();
            var vm = NavService.Services!.GetRequiredService<SelectRecipeTreeViewModel>();
            this.DataContext = vm;

            WeakReferenceMessenger.Default.Register<string, string>(this, Commons.TOKEN_CLEAR_SELECT, (obj, str) =>
            {
                DeselectAllTreeViewItems(RecipeDirectoryTreeView);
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
