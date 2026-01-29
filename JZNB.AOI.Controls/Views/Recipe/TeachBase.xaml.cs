using HandyControl.Controls;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using System.Windows;
using System.Windows.Controls;




namespace JZNB.AOI.Controls.Views.Recipe
{
    public partial class TeachBase : UserControl
    {
        public TeachBase(string tip, TeachButton boxButton)
        {
            InitializeComponent();
            Init(tip, boxButton);
            Unloaded += (s, e) =>
            {
                OnUnload?.Invoke();
            };

        }

        public event Action OnOkClicked;
        public event Action OnNextClicked;
        public event Action OnCancelClicked;
        public event Action OnYesClicked;
        public event Action OnNoClicked;
        public event Action OnUnload;
        public void Init(string tip, TeachButton boxButton)
        {
            var tipString = Utils.TryFindResource(tip, tip);
            TipText.Text = tipString;
            SetButton(boxButton);

        }

        private void SetButton(TeachButton boxButton)
        {
            NextButton.Visibility = Visibility.Collapsed;
            OKButton.Visibility = Visibility.Collapsed;
            CancelButton.Visibility = Visibility.Collapsed;
            YesButton.Visibility = Visibility.Collapsed;
            NoButton.Visibility = Visibility.Collapsed;

            switch (boxButton)
            {
                case TeachButton.Next:
                    NextButton.Visibility = Visibility.Visible;
                    break;
                case TeachButton.NextCancel:
                    NextButton.Visibility = Visibility.Visible;
                    CancelButton.Visibility = Visibility.Visible;
                    NextButton.Click += (s, e) =>
                    {
                        OnNextClicked?.Invoke();
                    };
                    CancelButton.Click += (s, e) =>
                    {
                        OnCancelClicked?.Invoke();
                    };
                    break;
                case TeachButton.OK:
                    OKButton.Visibility = Visibility.Visible;
                    OKButton.Click += (s, e) =>
                    {
                        OnOkClicked?.Invoke();
                    };
                    break;
                case TeachButton.OKCancel:
                    OKButton.Visibility = Visibility.Visible;
                    CancelButton.Visibility = Visibility.Visible;
                    OKButton.Click += (s, e) =>
                    {
                        OnOkClicked?.Invoke();
                    };
                    CancelButton.Click += (s, e) =>
                    {
                        OnCancelClicked?.Invoke();
                    };
                    break;
                case TeachButton.YesNo:
                    YesButton.Visibility = Visibility.Visible;
                    NoButton.Visibility = Visibility.Visible;
                    break;
                case TeachButton.YesNoCancel:
                    YesButton.Visibility = Visibility.Visible;
                    NoButton.Visibility = Visibility.Visible;
                    CancelButton.Visibility = Visibility.Visible;
                    break;
            }
        }
    }
}