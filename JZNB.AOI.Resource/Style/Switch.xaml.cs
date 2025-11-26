using System.Windows;
using System.Windows.Controls;

namespace JZNB.AOI.Resource.Style
{
    public partial class Switch : UserControl
    {
        public Switch()
        {
            InitializeComponent();
        }

        public static readonly DependencyProperty IsOnProperty =
            DependencyProperty.Register(
                nameof(IsOn),
                typeof(bool),
                typeof(Switch),
                new FrameworkPropertyMetadata(
                    false,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault)); 

        public bool IsOn
        {
            get { return (bool)GetValue(IsOnProperty); }
            set { SetValue(IsOnProperty, value); }
        }
    }
}