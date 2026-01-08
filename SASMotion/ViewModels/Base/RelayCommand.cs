using System;
using System.Windows.Input;

namespace SASMotion.ViewModels.Base
{
    /// <summary>
    /// 【MVVM基类】中继命令
    /// <para>作用：它是界面的"按钮"和后台"代码"之间的桥梁。</para>
    /// <para>原理：把界面的点击事件(Click)拦截下来，转发给 ViewModel 里的方法去执行。</para>
    /// </summary>
    public class RelayCommand : ICommand
    {
        // Action: 代表要执行的"那个方法"
        private readonly Action<object?> _execute;

        // Predicate: 代表"能不能执行"的判断逻辑（比如：运行中不能点设置）
        private readonly Predicate<object?>? _canExecute;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="execute">要执行的逻辑（必填）</param>
        /// <param name="canExecute">判断能否执行的逻辑（选填，不填就是一直能点）</param>
        public RelayCommand(Action<object?> execute, Predicate<object?>? canExecute = null)
        {
            // ?? throw ... 是防御性编程，防止有人创建命令却不给逻辑，导致程序崩溃
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        /// <summary>
        /// 系统会自动调用这个方法，询问：现在这个按钮能点吗？
        /// </summary>
        public bool CanExecute(object? parameter)
        {
            // 如果没设置限制(_canExecute为null)，那就默认都能点(true)
            return _canExecute == null || _canExecute(parameter);
        }

        /// <summary>
        /// 系统在按钮被点击时，调用这个方法：开始干活！
        /// </summary>
        public void Execute(object? parameter)
        {
            _execute(parameter);
        }

        /// <summary>
        /// 【黑科技】自动刷新按钮状态
        /// <para>当界面焦点变化、或者用户乱点时，通知系统重新检查一下 CanExecute，看看按钮是不是该变灰。</para>
        /// </summary>
        public event EventHandler? CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }
    }
}