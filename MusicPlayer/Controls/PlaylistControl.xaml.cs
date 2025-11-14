using System.Windows.Controls;
using MusicPlayer.ViewModels;
using MusicPlayer.Services;

namespace MusicPlayer.Controls
{
    public partial class PlaylistControl : UserControl
    {
        // 获取ViewModel
        private PlaylistViewModel? _viewModel;
        
        internal PlaylistViewModel? ViewModel => _viewModel;
        
        public PlaylistControl()
        {
            InitializeComponent();
            
            // 通过依赖注入容器获取ViewModel实例
            _viewModel = ServiceLocator.GetService<PlaylistViewModel>();
            DataContext = _viewModel;
            
            Loaded += PlaylistControl_Loaded;
            Unloaded += PlaylistControl_Unloaded;
        }
        
        private void PlaylistControl_Loaded(object sender, System.Windows.RoutedEventArgs e)
        {
            // 移除事件订阅避免内存泄漏
            Loaded -= PlaylistControl_Loaded;
        }
        
        private void PlaylistControl_Unloaded(object sender, System.Windows.RoutedEventArgs e)
        {
            // 移除事件订阅
            Unloaded -= PlaylistControl_Unloaded;
            
            // 清理ViewModel资源
            if (_viewModel is System.IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }
}