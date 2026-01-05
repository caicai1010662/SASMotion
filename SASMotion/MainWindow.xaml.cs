using System.Windows;
using SASMotion.ViewModels; // 引用 ViewModels

namespace SASMotion
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // 【关键一步】将界面的数据上下文设置为我们的 MainViewModel
            // 这样界面上的 {Binding ...} 才能找到数据
            // xuayo 
            this.DataContext = new MainViewModel();
        }
    }
}