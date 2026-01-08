using SASMotion.ViewModels;
using SASMotion.ViewModels.Windows;
using System.Windows;
using System.Windows.Controls; // 需要添加这个命名空间来使用Button
using System.Windows.Input;    // 需要添加这个命名空间来使用MouseButtonEventArgs

namespace SASMotion.Views
{
    /// <summary>
    /// MainWindow.xaml 的交互逻辑
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // --- 关键代码 ---
            // 将窗口的数据上下文 (DataContext) 设置为我们的 MainViewModel
            // 这样，XAML 里的 {Binding ...} 才能找到源头
            this.DataContext = new ViewModels.Windows.MainViewModel();
        }

        private void BtnJogPos_Down(object sender, MouseButtonEventArgs e)
        {
            // 获取当前按钮所在的那个"小卡片"的数据(ViewModel)
            var btn = sender as Button;
            var vm = btn?.DataContext as AxisControlViewModel;
            // 告诉它：开始正向跑！
            vm?.MouseDownJogPosCommand.Execute(null);
        }

        private void BtnJogNeg_Down(object sender, MouseButtonEventArgs e)
        {
            var btn = sender as Button;
            var vm = btn?.DataContext as AxisControlViewModel;
            // 告诉它：开始反向跑！
            vm?.MouseDownJogNegCommand.Execute(null);
        }

        private void BtnJog_Up(object sender, MouseButtonEventArgs e)
        {
            var btn = sender as Button;
            var vm = btn?.DataContext as AxisControlViewModel;
            // 告诉它：立刻停车！
            vm?.MouseUpStopCommand.Execute(null);
        }
    }
}
