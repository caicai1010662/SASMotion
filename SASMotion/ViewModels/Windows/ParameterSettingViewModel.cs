using SASMotion.Models;
using SASMotion.ViewModels.Base; // 引用刚才优化过的基类
using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

namespace SASMotion.ViewModels.Windows
{
    /// <summary>
    /// 【数据模型】表格里的一行数据
    /// </summary>
    public class AxisParamItem : NotificationObject
    {
        public int AxisIndex { get; set; } // 轴号数字 (1, 2...)
        public string AxisName { get; set; } = string.Empty; // 轴号显示 ("01", "02"...)

        // 单位：默认是空字符串(界面显示下划线)，读取成功后才显示 "mm"
        private string _selectedUnit = "";
        public string SelectedUnit
        {
            get => _selectedUnit;
            set => SetProperty(ref _selectedUnit, value);
        }

        // 细分 (Subdivision)
        private int _subdivision;
        public int Subdivision
        {
            get => _subdivision;
            set => SetProperty(ref _subdivision, value);
        }

        // 螺距 (Pitch)
        private float _pitch;
        public float Pitch
        {
            get => _pitch;
            set => SetProperty(ref _pitch, value);
        }

        // 加速系数
        private ushort _accel;
        public ushort Accel
        {
            get => _accel;
            set => SetProperty(ref _accel, value);
        }

        // 减速系数
        private ushort _decel;
        public ushort Decel
        {
            get => _decel;
            set => SetProperty(ref _decel, value);
        }
    }

    /// <summary>
    /// 【ViewModel】参数设置窗口的大脑
    /// <para>负责处理表格数据的读取、写入逻辑</para>
    /// </summary>
    public class ParameterSettingViewModel : NotificationObject
    {
        private readonly MotionDriver _driver;

        // 这是一个列表，界面上的表格会自动绑定它，自动生成 6 行
        public ObservableCollection<AxisParamItem> AxisParams { get; set; }

        public ICommand ReadCommand { get; } // 对应界面的"READ"按钮
        public ICommand SetCommand { get; }  // 对应界面的"APPLY"按钮

        // 构造函数：注入驱动器实例
        public ParameterSettingViewModel(MotionDriver driver)
        {
            _driver = driver;
            AxisParams = new ObservableCollection<AxisParamItem>();

            // 初始化 6 行空白数据
            for (int i = 1; i <= 6; i++)
            {
                AxisParams.Add(new AxisParamItem
                {
                    AxisIndex = i,
                    AxisName = i.ToString("D2"), // 格式化为 "01"
                    SelectedUnit = "",           // 初始为空
                    Subdivision = 0,
                    Pitch = 0
                });
            }

            // 绑定命令
            ReadCommand = new RelayCommand(obj => ReadAllParams());
            SetCommand = new RelayCommand(obj => WriteAllParams());
        }

        /// <summary>
        /// 逻辑：从硬件读取所有参数
        /// </summary>
        private void ReadAllParams()
        {
            if (!_driver.IsConnected)
            {
                MessageBox.Show("设备未连接，无法读取！", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // 遍历 6 行，逐个去读
                foreach (var item in AxisParams)
                {
                    // 调用底层驱动读取
                    var (div, pitch, acc, dec) = _driver.GetAxisParam(item.AxisIndex);

                    // 更新界面显示
                    item.Subdivision = div;
                    item.Pitch = pitch;
                    item.Accel = acc;
                    item.Decel = dec;
                    item.SelectedUnit = "mm"; // 读取成功，单位亮起
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"读取过程中发生错误: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 逻辑：将界面参数写入硬件并保存
        /// </summary>
        private void WriteAllParams()
        {
            if (!_driver.IsConnected) return;

            try
            {
                foreach (var item in AxisParams)
                {
                    // 1. 设置参数到内存
                    _driver.SetAxisParam(item.AxisIndex, item.Subdivision, item.Pitch, item.Accel, item.Decel);
                    // 2. 烧录到 Flash (掉电不丢)
                    _driver.SaveParamToFlash(item.AxisIndex);
                }
                MessageBox.Show("所有参数已成功下发并保存！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"写入失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}