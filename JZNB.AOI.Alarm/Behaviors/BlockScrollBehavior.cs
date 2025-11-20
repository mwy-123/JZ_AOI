using Microsoft.Xaml.Behaviors;
using System.Windows;
using System.Windows.Input;

namespace JZNB.AOI.Alarm.Behaviors
{
    public class BlockScrollBehavior : Behavior<FrameworkElement>
    {
        protected override void OnAttached()
        {
            base.OnAttached();
            var el = AssociatedObject;
            el.AddHandler(UIElement.PreviewMouseWheelEvent, new MouseWheelEventHandler(OnPreviewMouseWheel), true);
            el.AddHandler(UIElement.PreviewKeyDownEvent, new KeyEventHandler(OnPreviewKeyDown), true);
            el.RequestBringIntoView += OnRequestBringIntoView;
        }

        protected override void OnDetaching()
        {
            var el = AssociatedObject;
            el.RemoveHandler(UIElement.PreviewMouseWheelEvent, new MouseWheelEventHandler(OnPreviewMouseWheel));
            el.RemoveHandler(UIElement.PreviewKeyDownEvent, new KeyEventHandler(OnPreviewKeyDown));
            el.RequestBringIntoView -= OnRequestBringIntoView;
            base.OnDetaching();
        }

        private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e) => e.Handled = true;

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            var k = e.Key;
            if (k == Key.Up || k == Key.Down ||
                k == Key.Left || k == Key.Right ||
                k == Key.PageUp || k == Key.PageDown ||
                k == Key.Home || k == Key.End ||
                k == Key.Space)
            {
                e.Handled = true;
            }
        }

        private void OnRequestBringIntoView(object sender, RequestBringIntoViewEventArgs e) => e.Handled = true;
    }
}