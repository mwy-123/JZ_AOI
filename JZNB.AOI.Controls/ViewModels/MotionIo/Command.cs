using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace JZNB.AOI.Controls.ViewModels.MotionIo
{
    public class Command : ICommand
    {
        #region 私有字段
        private readonly Action _execute;
        private readonly Func<bool> _canExecute;
        private readonly Action<object> _executeWithParameter;
        private readonly Func<object, bool> _canExecuteWithParameter;
        #endregion

        #region 构造函数
        /// <summary>
        /// 初始化RelayCommand类的新实例（无参数）
        /// </summary>
        /// <param name="execute">执行命令时调用的委托</param>
        public Command(Action execute)
            : this(execute, null)
        {
            _execute = execute;
        }

        /// <summary>
        /// 初始化RelayCommand类的新实例（无参数，带CanExecute判断）
        /// </summary>
        /// <param name="execute">执行命令时调用的委托</param>
        /// <param name="canExecute">判断命令是否可执行的委托</param>
        public Command(Action execute, Func<bool> canExecute)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }
        /// <summary>
        /// 初始化RelayCommand类的新实例（带参数）
        /// </summary>
        /// <param name="execute">执行命令时调用的委托（带参数）</param>
        public Command(Action<object> execute)
            : this(execute, null)
        {
            _executeWithParameter = execute;
        }

        /// <summary>
        /// 初始化RelayCommand类的新实例（带参数，带CanExecute判断）
        /// </summary>
        /// <param name="execute">执行命令时调用的委托（带参数）</param>
        /// <param name="canExecute">判断命令是否可执行的委托（带参数）</param>
        public Command(Action<object> execute, Func<object, bool> canExecute)
        {
            _executeWithParameter = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecuteWithParameter = canExecute;
        }
        #endregion

        #region ICommand接口实现
        /// <summary>
        /// 当命令可执行状态改变时发生
        /// </summary>
        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        /// <summary>
        /// 确定命令是否可以在其当前状态下执行
        /// </summary>
        /// <param name="parameter">命令使用的数据。如果命令不需要数据，则该对象可以为 null。</param>
        /// <returns>如果可以执行此命令，则为 true；否则为 false。</returns>
        public bool CanExecute(object parameter)
        {
            if (parameter == null)
            {
                return _canExecute == null || _canExecute();
            }
            else
            {
                return _canExecuteWithParameter == null || _canExecuteWithParameter(parameter);
            }
        }

        /// <summary>
        /// 在调用命令时执行
        /// </summary>
        /// <param name="parameter">命令使用的数据。如果命令不需要数据，则该对象可以为 null。</param>
        public void Execute(object parameter)
        {
            if (parameter == null)
            {
                _execute?.Invoke();
            }
            else
            {
                _executeWithParameter?.Invoke(parameter);
            }
        }
        #endregion

        /// <summary>
        /// 手动触发CanExecuteChanged事件，通知UI更新命令状态
        /// </summary>
        public void RaiseCanExecuteChanged()
        {
            CommandManager.InvalidateRequerySuggested();
        }

    }
}
