using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace JZNB.AOI.Service.Dialog
{
    public class DialogService:IDialogService
    {  
        public bool? ShowDialog(string title, string message)
        {
            var textBlock = new TextBlock
            {
                Text = message,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(20),
                FontSize = 14,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var btnOK = new Button
            {
                Content = "OK",
                Height = 40,
                Width = 80,
                Margin = new Thickness(10,10,10,5),
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var stackPanel = new StackPanel();
            stackPanel.Children.Add(textBlock);
            stackPanel.Children.Add(btnOK);

            var window = new Window
            {
                Title = title,
                Content = stackPanel,
                MinHeight = 150,
                MinWidth = 300,
                Background = new SolidColorBrush(Colors.AliceBlue),
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                SizeToContent = SizeToContent.WidthAndHeight,
                ResizeMode = ResizeMode.NoResize
            };


            btnOK.Click += (s, e) =>
            {
                window.DialogResult = true;
                window.Close();                
            };

            var owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(x => x.IsActive);
            if (owner != null)
            {
                window.Owner = owner;
                window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }

            return window.ShowDialog();
        }


        public void ShowWindow(string title, string message)
        {
            var textBlock = new TextBlock
            {
                Text = message,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(20),
                FontSize = 14,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var btnOK = new Button
            {
                Content = "OK",
                Height = 40,
                Width = 80,
                Margin = new Thickness(10, 10, 10, 5),
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var stackPanel = new StackPanel();
            stackPanel.Children.Add(textBlock);
            stackPanel.Children.Add(btnOK);

            var window = new Window
            {
                Title = title,
                Content = stackPanel,
                MinHeight = 150,
                MinWidth = 300,
                Background = new SolidColorBrush(Colors.AliceBlue),
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                SizeToContent = SizeToContent.WidthAndHeight,
                ResizeMode = ResizeMode.NoResize
            };


            btnOK.Click += (s, e) =>
            {
                window.DialogResult = true;
                window.Close();
            };

            var owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(x => x.IsActive);
            if (owner != null)
            {
                window.Owner = owner;
                window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }

            window.Show();
        }

    }
}
