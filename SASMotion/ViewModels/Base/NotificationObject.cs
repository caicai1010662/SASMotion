using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SASMotion.ViewModels.Base
{
    /// <summary>
    /// 【MVVM基类】通知对象
    /// <para>作用：它是所有 ViewModel 的"老祖宗"。</para>
    /// <para>原理：当后台数据变化时，它负责大喊一声告诉界面(View)："嘿！数据变了，快刷新显示！"</para>
    /// </summary>
    public class NotificationObject : INotifyPropertyChanged
    {
        // 这是系统定义的"广播大喇叭"事件
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// 触发通知的方法（手动版）
        /// </summary>
        /// <param name="propertyName">属性的名字（不填会自动获取调用者的名字）</param>
        protected void RaisePropertyChanged([CallerMemberName] string propertyName = "")
        {
            // ?. 是空检查，如果没人订阅（View没打开），就不广播，省电
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        /// <summary>
        /// 【核心优化】设置属性值并通知
        /// <para>这是一个"智能赋值"方法，它做了两件事：</para>
        /// <para>1. 判断新旧值是不是一样，一样就不折腾了（提升性能）。</para>
        /// <para>2. 如果不一样，赋值，并自动通知界面。</para>
        /// </summary>
        /// <typeparam name="T">值的类型（int, string, bool...）</typeparam>
        /// <param name="storage">旧值（引用传递）</param>
        /// <param name="value">准备赋的新值</param>
        /// <param name="propertyName">属性名（编译器自动填）</param>
        /// <returns>如果值真的变了返回 true，没变返回 false</returns>
        protected bool SetProperty<T>(ref T storage, T value, [CallerMemberName] string propertyName = "")
        {
            // 1. 性能防线：如果新值和旧值相等，直接把活推掉
            if (EqualityComparer<T>.Default.Equals(storage, value))
                return false;

            // 2. 赋值
            storage = value;

            // 3. 通知界面
            RaisePropertyChanged(propertyName);
            return true;
        }
    }
}