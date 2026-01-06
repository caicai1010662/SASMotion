using System;
using System.Windows.Input;

namespace SASMotion.ViewModels
{
    // 这是一个标准的"命令"实现，负责把界面的点击事件转发给代码逻辑
    public class RelayCommand : ICommand
    {
        // Action 表示要执行的方法
        // object? 表示参数可能是空的
        private readonly Action<object?> _execute;

        // Predicate 表示判断是否可以执行（比如：机器运行时，"启动"按钮应该变灰不能点）
        private readonly Predicate<object?>? _canExecute;

        // 构造函数
        public RelayCommand(Action<object?> execute, Predicate<object?>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        // 判断命令是否可执行
        public bool CanExecute(object? parameter)
        {
            return _canExecute == null || _canExecute(parameter);
        }

        // 真正执行命令
        public void Execute(object? parameter)
        {
            _execute(parameter);
        }

        // 这是一个 WPF 特有的黑科技
        // 它会监听界面的风吹草动，自动刷新按钮的可用状态
        public event EventHandler? CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }
    }
}


