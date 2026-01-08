using System.Windows;
using SASMotion.ViewModels; // 引用 ViewModels 命名空间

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
    }
}
