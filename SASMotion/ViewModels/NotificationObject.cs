using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SASMotion.ViewModels
{
    // 这个类是所有 ViewModel 的“老祖宗”
    // 它负责通知界面："嘿，数据变了，请刷新显示！"
    public class NotificationObject : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        // 基础通知方法
        protected void RaisePropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        // 🔥 升级点：通用属性设置方法
        // 作用：自动判断值是否改变，如果变了才通知界面。
        // 好处：这就不用在每个属性里都写 if 语句了，代码量减少一半！
        protected bool SetProperty<T>(ref T storage, T value, [CallerMemberName] string propertyName = "")
        {
            // 如果新值和旧值一样，就不折腾了，直接返回
            if (EqualityComparer<T>.Default.Equals(storage, value))
                return false;

            // 只有值变了，才更新并通知
            storage = value;
            RaisePropertyChanged(propertyName);
            return true;
        }
    }
}

