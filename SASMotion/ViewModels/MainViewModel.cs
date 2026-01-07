using SASMotion.Models;
using System;
using System.Collections.ObjectModel; // 用于绑定列表
using System.IO.Ports;              // 用于获取串口列表
using System.Linq;                  // 用于排序
using System.Threading.Tasks;       // 用于后台线程
using System.Windows.Input;         // 用于命令接口
using System.Diagnostics; // 引入调试工具箱

namespace SASMotion.ViewModels
{
    public class MainViewModel : NotificationObject
    {
        // --- 1. 核心成员变量 ---
        private readonly MotionDriver _driver;
        private bool _isMonitoring = false; // 后台监控开关

        // --- 2. 构造函数 (初始化) ---
        public MainViewModel()
        {
            _driver = new MotionDriver();

            // 2.1 初始化命令
            // 连接/断开
            ConnectCommand = new RelayCommand(obj => ConnectOrDisconnect());
            // 刷新串口
            RefreshPortsCommand = new RelayCommand(obj => ScanPorts());
            // 运动控制
            JogForwardCommand = new RelayCommand(obj => JogAxis(1, true));
            JogBackwardCommand = new RelayCommand(obj => JogAxis(1, false));
            StopCommand = new RelayCommand(obj => StopAxis(1));

            // 2.2 初始设置
            ScanPorts();      // 软件启动时扫一下串口
            BaudRate = 115200; // 设置默认波特率
        }

        // --- 3. 界面绑定的属性 (使用 SetProperty 自动通知) ---

        // 串口列表
        public ObservableCollection<string> PortList { get; set; } = new ObservableCollection<string>();

        // 波特率列表
        public ObservableCollection<int> BaudRateList { get; set; } = new ObservableCollection<int> { 9600, 19200, 38400, 57600, 115200 };

        // 当前选中的串口
        private string _portName = "";
        public string PortName
        {
            get => _portName;
            set => SetProperty(ref _portName, value);
        }

        // 当前波特率
        private int _baudRate;
        public int BaudRate
        {
            get => _baudRate;
            set => SetProperty(ref _baudRate, value);
        }

        // 连接状态
        private bool _isConnected;
        public bool IsConnected
        {
            get => _isConnected;
            set
            {
                if (SetProperty(ref _isConnected, value))
                {
                    // 当 IsConnected 变化时，顺便通知按钮文字也变一下
                    RaisePropertyChanged(nameof(ConnectButtonText));
                }
            }
        }

        // 按钮显示的文字 (动态变化)
        public string ConnectButtonText => IsConnected ? "断开连接" : "连接设备";

        // 状态栏消息
        private string _statusMessage = "准备就绪";
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        // 第1轴实时位置
        private double _axis1Pos;
        public double Axis1Pos
        {
            get => _axis1Pos;
            set => SetProperty(ref _axis1Pos, value);
        }

        // --- 4. 命令定义 (Commands) ---
        public ICommand ConnectCommand { get; private set; }
        public ICommand RefreshPortsCommand { get; private set; }
        public ICommand JogForwardCommand { get; private set; }
        public ICommand JogBackwardCommand { get; private set; }
        public ICommand StopCommand { get; private set; }

        // --- 5. 业务逻辑方法 ---

        // 逻辑：扫描串口
        private void ScanPorts()
        {
            string[] ports = SerialPort.GetPortNames();
            PortList.Clear();

            // 排序后加入列表
            foreach (var p in ports.OrderBy(x => x))
            {
                PortList.Add(p);
            }

            // 智能选择
            if (PortList.Count > 0)
            {
                // 如果当前没选，或者选的那个不在新列表里，就默认选第一个
                if (string.IsNullOrEmpty(PortName) || !PortList.Contains(PortName))
                {
                    PortName = PortList[0];
                }
                StatusMessage = $"扫描完成，发现 {PortList.Count} 个串口";
            }
            else
            {
                StatusMessage = "未检测到串口，请检查连接";
            }
        }

        // 逻辑：连接或断开
        //private void ConnectOrDisconnect()
        //{
        //    if (IsConnected)
        //    {
        //        // --- 断开逻辑 ---
        //        _isMonitoring = false; // 1. 停止监控
        //        _driver.Disconnect();  // 2. 断开硬件
        //        IsConnected = false;   // 3. 更新状态
        //        StatusMessage = "已断开连接";
        //    }
        //    else
        //    {
        //        // --- 连接逻辑 ---
        //        if (string.IsNullOrEmpty(PortName))
        //        {
        //            StatusMessage = "请先选择串口！";
        //            return;
        //        }

        //        try
        //        {
        //            bool success = _driver.Connect(PortName, BaudRate);
        //            if (success)
        //            {
        //                IsConnected = true;
        //                StatusMessage = $"成功连接到 {PortName}";
        //                StartMonitoring(); // 连接成功后，启动监控
        //            }
        //            else
        //            {
        //                StatusMessage = "连接失败，请检查被占用或参数错误";
        //            }
        //        }
        //        catch (Exception ex)
        //        {
        //            StatusMessage = $"连接异常: {ex.Message}";
        //        }
        //    }
        //}

        private void ConnectOrDisconnect()
        {
            if (IsConnected)
            {
                _isMonitoring = false;
                _driver.Disconnect();
                IsConnected = false;
                StatusMessage = "已断开连接";
            }
            else
            {
                if (string.IsNullOrEmpty(PortName)) return;

                try
                {
                    bool success = _driver.Connect(PortName, BaudRate);
                    if (success)
                    {
                        IsConnected = true;
                        StatusMessage = $"成功连接到 {PortName}";

                        // ========== 核心修改：连接成功后弹出参数窗口 ==========

                        // 1. 在 UI 线程运行窗口 (防止跨线程报错)
                        System.Windows.Application.Current.Dispatcher.Invoke(() =>
                        {
                            var paramVM = new ParameterSettingViewModel(_driver);
                            var paramWindow = new ParameterWindow();
                            paramWindow.DataContext = paramVM;

                            // 设置主窗口为父窗口，使其居中
                            paramWindow.Owner = System.Windows.Application.Current.MainWindow;

                            // 绑定关闭事件
                            paramVM.RequestClose += () => paramWindow.Close();

                            // 模态显示 (必须关掉参数窗口才能操作主界面)
                            paramWindow.ShowDialog();
                        });
                        // ====================================================

                        StartMonitoring();
                    }
                    else
                    {
                        StatusMessage = "连接失败，请检查串口占用";
                    }
                }
                catch (Exception ex)
                {
                    StatusMessage = $"连接异常: {ex.Message}";
                }
            }
        }


        // 逻辑：后台监控位置
        //private void StartMonitoring()
        //{
        //    _isMonitoring = true;
        //    Task.Run(async () =>
        //    {
        //        while (_isMonitoring && IsConnected)
        //        {
        //            // 假设 MotionDriver 有 GetPosition 方法
        //            // 如果 MotionDriver 还没写这个方法，这里会报错，我们下一步解决
        //            double pos = _driver.GetPosition(1);

        //            // 更新界面 (自动切回 UI 线程，或者通过 SetProperty 通知)
        //            Axis1Pos = pos;

        //            await Task.Delay(100); // 休息100毫秒
        //        }
        //    });
        //}

        // ==========================================
        // ★★★ 新增：自动刷新开关 ★★★
        // ==========================================
        private bool _isAutoRefresh = true; // 默认打钩
        public bool IsAutoRefresh
        {
            get => _isAutoRefresh;
            set => SetProperty(ref _isAutoRefresh, value);
        }

        // ★★★ 新增：刷新间隔 (毫秒) ★★★
        private int _refreshInterval = 100; // 默认 100ms
        public int RefreshInterval
        {
            get => _refreshInterval;
            set => SetProperty(ref _refreshInterval, value);
        }


        // 修改 StartMonitoring 方法
        private void StartMonitoring()
        {
            _isMonitoring = true;
            Task.Run(async () =>
            {
                while (_isMonitoring && IsConnected)
                {
                    // 1. 如果没勾选自动刷新，就休息
                    if (!IsAutoRefresh)
                    {
                        await Task.Delay(200);
                        continue;
                    }

                    try
                    {
                        // 2. 读位置 (假设读第1轴，或者您可以遍历读所有轴)
                        // 注意：如果之前是单轴代码，这里读单轴；
                        // 如果之前改成了 Axes 列表，这里应该是 foreach(var axis in Axes) axis.RefreshPosition();
                        // 这里为了演示，保持您刚才贴的代码逻辑：
                        double pos = _driver.GetPosition(1);
                        Axis1Pos = pos;
                    }
                    catch { }

                    // ★★★ 核心修改：使用动态时间 ★★★
                    // 为了安全，限制最小延时 10ms，防止设成 0 把 CPU 跑满
                    int delay = RefreshInterval < 10 ? 10 : RefreshInterval;

                    // ★★★ 新增这一行 ★★★
                    //Debug.WriteLine($"[后台线程] 实时监控中，当前 Delay = {delay} ms");
                    await Task.Delay(delay);
                }
            });
        }


        // 逻辑：点动
        private void JogAxis(int axisIndex, bool isForward)
        {
            if (!IsConnected) return;

            double dist = isForward ? 5.0 : -5.0; // 模拟点动距离
            try
            {
                _driver.MoveAxisRelative(axisIndex, dist);
                StatusMessage = $"轴 {axisIndex} 正在移动...";
            }
            catch (Exception ex)
            {
                StatusMessage = $"移动指令失败: {ex.Message}";
            }
        }

        // 逻辑：停止
        private void StopAxis(int axisIndex)
        {
            if (!IsConnected) return;
            _driver.StopAll();
            StatusMessage = $"轴 {axisIndex} 已停止";
        }
    }
}