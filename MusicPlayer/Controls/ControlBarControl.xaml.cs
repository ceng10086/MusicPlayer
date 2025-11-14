using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MusicPlayer.ViewModels;
using MusicPlayer.Services;

namespace MusicPlayer.Controls
{
    public partial class ControlBarControl : UserControl
    {
        // 获取ViewModel
        private ControlBarViewModel? _viewModel;
        private bool _isDragging = false;
        
        internal ControlBarViewModel? ViewModel => _viewModel;
        
        public ControlBarControl()
        {
            InitializeComponent();
            
            // 通过依赖注入容器获取ViewModel实例
            _viewModel = ServiceLocator.GetService<ControlBarViewModel>();
            DataContext = _viewModel;
            
            Loaded += ControlBarControl_Loaded;
            Unloaded += ControlBarControl_Unloaded;
        }

        private void ControlBarControl_Loaded(object sender, RoutedEventArgs e)
        {
            // 移除事件订阅避免内存泄漏
            Loaded -= ControlBarControl_Loaded;
        }
        
        private void ControlBarControl_Unloaded(object sender, RoutedEventArgs e)
        {
            // 移除事件订阅
            Unloaded -= ControlBarControl_Unloaded;
            
            // 清理ViewModel资源
            if (_viewModel is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        private void ProgressBar_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            // 当用户开始拖动滑块时，标记为正在拖动状态
            // 这样可以防止定时器更新干扰用户操作
            _isDragging = true;
        }

        private void ProgressBar_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            // 当用户释放滑块时，设置播放位置
            // 由于使用了双向绑定，进度条的值会自动更新到ViewModel
            // 这里只需要重置拖动状态
            _isDragging = false;
        }
        
        // 提供一个公共方法让ViewModel检查是否正在拖动
        public bool IsDragging => _isDragging;
        
        
    }
}