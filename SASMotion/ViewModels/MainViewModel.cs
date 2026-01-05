using SASMotion.Models;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input; // 这一行如果报错，可能是因为还没定义 Command，先忽略

namespace SASMotion.ViewModels
{
    public class MainViewModel : NotificationObject
    {
        // 引用我们的驱动引擎
        private readonly MotionDriver _driver;

        // 【新增】第1轴的实时位置
        private double _axis1Pos;
        public double Axis1Pos
        {
            get { return _axis1Pos; }
            set { _axis1Pos = value; RaisePropertyChanged(); }
        }

        // 【新增】运动指令
        public ICommand JogForwardCommand { get; private set; }
        public ICommand JogBackwardCommand { get; private set; }
        public ICommand StopCommand { get; private set; }

        // 【新增】后台任务取消令牌
        private bool _isMonitoring = false;




        // 构造函数
        public MainViewModel()
        {
            _driver = new MotionDriver();

            // 初始化一些默认值
            PortName = "COM5"; // 默认填好，方便你调试
            BaudRate = 115200;

            // 【新增】初始化命令：当按钮被点击时，执行 ConnectOrDisconnect 函数
            ConnectCommand = new RelayCommand(obj => ConnectOrDisconnect());

            // 【新增】初始化运动指令
            // 参数 "1" 代表轴号 1
            JogForwardCommand = new RelayCommand(obj => JogAxis(1, true));  // true = 正向
            JogBackwardCommand = new RelayCommand(obj => JogAxis(1, false)); // false = 负向
            StopCommand = new RelayCommand(obj => StopAxis(1));

        }

        // 点动逻辑
        private void JogAxis(int axisIndex, bool isForward)
        {
            if (!IsConnected) return;
            // 点动：这里简单用 "相对移动一个很大距离" 来模拟按住不放，
            // 或者如果驱动支持 jogright/jogleft 更好。
            // 根据你之前的 WinForms 经验，我们直接发 Jog 指令（需去 MotionDriver 确认有没有 Jog 方法，如果没有，暂时用相对移动代替）

            // 假设 MotionDriver 里还没写 Jog，我们暂时用相对移动 10mm 测试
            double dist = isForward ? 5.0 : -5.0;
            try
            {
                _driver.MoveAxisRelative(axisIndex, dist);
                StatusMessage = $"轴 {axisIndex} 正在移动...";
            }
            catch (System.Exception ex)
            {
                StatusMessage = $"移动失败: {ex.Message}";
            }
        }

        // 停止逻辑
        private void StopAxis(int axisIndex)
        {
            if (!IsConnected) return;
            _driver.StopAll(); // 暂时先停所有，安全第一
            StatusMessage = $"轴 {axisIndex} 已停止";
        }

        // --- 界面绑定的属性 (Properties) ---

        // 这是一个命令，界面上的按钮会绑定它
        public ICommand ConnectCommand { get; private set; }

        private string _portName;
        public string PortName
        {
            get { return _portName; }
            set { _portName = value; RaisePropertyChanged(); }
        }

        private int _baudRate;
        public int BaudRate
        {
            get { return _baudRate; }
            set { _baudRate = value; RaisePropertyChanged(); }
        }

        private bool _isConnected;
        public bool IsConnected
        {
            get { return _isConnected; }
            set
            {
                _isConnected = value;
                RaisePropertyChanged();
                // 连接状态变了，按钮的文字也要变
                RaisePropertyChanged(nameof(ConnectButtonText));
            }
        }

        // 按钮上显示的字：连接 OR 断开
        public string ConnectButtonText => IsConnected ? "断开连接" : "连接设备";

        // 信息日志 (显示在界面下方)
        private string _statusMessage = "准备就绪";
        public string StatusMessage
        {
            get { return _statusMessage; }
            set { _statusMessage = value; RaisePropertyChanged(); }
        }

        // --- 后台监控轴位置的逻辑 ---
        // 启动后台监控任务，当连接成功后调用这个方法，这样可以持续更新轴位置到界面，不需要用户手动刷新。
        // 这个方法会启动一个后台线程，定时读取轴位置并更新到 Axis1Pos 属性。
        // 这样界面绑定了 Axis1Pos 的控件就会自动刷新显示最新位置。
        // 注意：这个方法假设 MotionDriver 有一个 GetPosition(int axisIndex) 方法，可以读取指定轴的位置。
        // StartMonitoring 函数
        private void StartMonitoring()
        {
            _isMonitoring = true;

            // 开启一个后台线程
            Task.Run(async () =>
            {
                while (_isMonitoring && IsConnected)
                {
                    // 1. 读取 1 轴位置
                    double pos = _driver.GetPosition(1);

                    // 2. 更新界面 (ViewModel 会自动通知界面刷新)
                    Axis1Pos = pos;

                    // 3. 休息 100ms，避免卡死 CPU
                    await Task.Delay(100);
                }
            });
        }

        // 记得在断开连接时把监控关掉
        // 在 Disconnect 的地方加上：_isMonitoring = false;




        // --- 核心操作逻辑 ---

        // 连接/断开 逻辑
        // ConnectOrDisconnect方法
        public void ConnectOrDisconnect()
        {
            if (IsConnected)
            {
                // 如果已经连了，就断开
                _driver.Disconnect();
                IsConnected = false;
                StatusMessage = "已断开连接";
            }
            else
            {
                // 如果没连，就尝试连接
                try
                {
                    bool success = _driver.Connect(PortName, BaudRate);
                    if (success)
                    {
                        IsConnected = true;
                        StatusMessage = $"成功连接到 {PortName}";

                        // 【新增】连接成功后，启动后台监控
                        StartMonitoring();
                    }
                    else
                    {
                        StatusMessage = "连接失败，请检查串口";
                    }
                }
                catch (System.Exception ex)
                {
                    StatusMessage = $"连接错误: {ex.Message}";
                }
            }
        }
    }
}
