using System.Windows;
using SASMotion.Models; // 引用刚才写的 Models

namespace SASMotion
{
    public partial class MainWindow : Window
    {
        // 实例化我们的驱动引擎
        private MotionDriver _driver = new MotionDriver();
        //ghskjacjk
        public MainWindow()
        {
            InitializeComponent();
        }

        // 当窗口加载完毕后执行
        // 注意：你可以双击界面设计器窗体边缘生成 Loaded 事件，或者直接在这里写 override
        protected override void OnContentRendered(EventArgs e)
        {
            base.OnContentRendered(e);

            // --- 引擎测试区 ---
            try
            {
                // 请把 "COM5" 改成你实际连接的串口号！！！
                // 请把 115200 改成你实际的波特率
                string port = "COM5";
                bool success = _driver.Connect(port, 115200);

                if (success)
                {
                    MessageBox.Show($"引擎启动成功！\n已连接到 {port}。", "测试通过");

                    // 还可以试着读一下 01 轴,也就是 R 轴的位置
                    double pos = _driver.GetPosition(1);
                    MessageBox.Show($"当前 1 轴位置: {pos}");

                    // 测试完断开
                    _driver.Disconnect();
                }
                else
                {
                    MessageBox.Show("连接失败，请检查串口号和线缆。", "测试失败");
                }
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"发生错误: {ex.Message}");
            }
        }
    }
}
