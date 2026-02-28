using JZNB.AOI.Model;
using JZNB.AOI.Model.RecipeModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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

namespace JZNB.AOI.Controls.Views.Map.Test
{
    /// <summary>
    /// 高性能晶圆图显示控件
    /// </summary>
    public partial class WaferMapControl : UserControl
    {
        public WaferMapControl()
        {
            InitializeComponent();
        }

        


        #region 依赖属性

        /// <summary>
        /// 当前Recipe
        /// </summary>
        public MeasureRecipe CurrentRecipe
        {
            get { return (MeasureRecipe)GetValue(CurrentRecipeProperty); }
            set { SetValue(CurrentRecipeProperty, value); }
        }


        public static readonly DependencyProperty CurrentRecipeProperty =
            DependencyProperty.Register(
                nameof(CurrentRecipe), 
                typeof(MeasureRecipe),
                typeof(WaferMapControl), 
                new PropertyMetadata(null));

        /// <summary>
        /// 是否显示晶圆边界
        /// </summary>
        public bool ShowWaferBoundary
        {
            get => (bool)GetValue(ShowWaferBoundaryProperty);
            set => SetValue(ShowWaferBoundaryProperty, value);
        }

        public static readonly DependencyProperty ShowWaferBoundaryProperty =
            DependencyProperty.Register("ShowWaferBoundary", typeof(bool), typeof(WaferMapControl),
                new PropertyMetadata(true));


        /// <summary>
        /// 是否启用多选
        /// </summary>
        public bool EnableMultiSelect
        {
            get { return (bool)GetValue(EnableMultiSelectProperty); }
            set { SetValue(EnableMultiSelectProperty, value); }
        }

        public static readonly DependencyProperty EnableMultiSelectProperty =
            DependencyProperty.Register(nameof(EnableMultiSelect), typeof(bool), typeof(WaferMapControl), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));


        /// <summary>
        /// 选中的Unit列表
        /// </summary>
        public ObservableCollection<UnitInfo> SelectedUnitLists
        {
            get => (ObservableCollection<UnitInfo>)GetValue(SelectedDiesProperty);
            set => SetValue(SelectedDiesProperty, value);
        }

        public static readonly DependencyProperty SelectedDiesProperty =
            DependencyProperty.Register("SelectedUnitLists", typeof(ObservableCollection<UnitInfo>), typeof(WaferMapControl),
                new PropertyMetadata(new ObservableCollection<UnitInfo>()));



        /// <summary>
        /// 当前选择的Unit
        /// </summary>
        public UnitInfo SelectUnit
        {
            get { return (UnitInfo)GetValue(SelectUnitProperty); }
            set { SetValue(SelectUnitProperty, value); }
        }
        public static readonly DependencyProperty SelectUnitProperty =
            DependencyProperty.Register(nameof(SelectUnit), typeof(UnitInfo), typeof(WaferMapControl), new PropertyMetadata(null));


        /// <summary>
        /// 是否启用选中Unit 后  移动到Unit中心位置上面
        /// </summary>
        public bool EnableMoveSelectUnit
        {
            get { return (bool)GetValue(EnableMoveSelectUnitProperty); }
            set { SetValue(EnableMoveSelectUnitProperty, value); }
        }

        public static readonly DependencyProperty EnableMoveSelectUnitProperty =
            DependencyProperty.Register(nameof(EnableMoveSelectUnit), typeof(bool), typeof(WaferMapControl), new FrameworkPropertyMetadata(false,FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));




        /// <summary>
        /// Wafer显示控件宽
        /// </summary>
        public int ShowWaferControlWidth
        {
            get { return (int)GetValue(ShowWaferControlWidthProperty); }
            set { SetValue(ShowWaferControlWidthProperty, value); }
        }


        public static readonly DependencyProperty ShowWaferControlWidthProperty =
            DependencyProperty.Register(nameof(ShowWaferControlWidth), typeof(int), typeof(WaferMapControl), new PropertyMetadata(800));

        /// <summary>
        /// Wafer显示控件高
        /// </summary>
        public int ShowWaferControlHeight
        {
            get { return (int)GetValue(ShowWaferControlHeightProperty); }
            set { SetValue(ShowWaferControlHeightProperty, value); }
        }


        public static readonly DependencyProperty ShowWaferControlHeightProperty =
            DependencyProperty.Register(nameof(ShowWaferControlHeight), typeof(int), typeof(WaferMapControl), new PropertyMetadata(800));


        #endregion
    }
}
