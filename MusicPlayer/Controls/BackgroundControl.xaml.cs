using System.Windows.Controls;
using MusicPlayer.ViewModels;
using MusicPlayer.Services;

namespace MusicPlayer.Controls
{
    public partial class BackgroundControl : UserControl
    {
        // 获取ViewModel
        private BackgroundViewModel? _viewModel;
        
        internal BackgroundViewModel? ViewModel => _viewModel;
        
        public BackgroundControl()
        {
            InitializeComponent();
            
            // 通过依赖注入容器获取ViewModel实例
            _viewModel = ServiceLocator.GetService<BackgroundViewModel>();
            DataContext = _viewModel;
            
            Loaded += BackgroundControl_Loaded;
            Unloaded += BackgroundControl_Unloaded;
        }
        
        private void BackgroundControl_Loaded(object sender, System.Windows.RoutedEventArgs e)
        {
            // 移除事件订阅避免内存泄漏
            Loaded -= BackgroundControl_Loaded;
        }
        
        private void BackgroundControl_Unloaded(object sender, System.Windows.RoutedEventArgs e)
        {
            // 移除事件订阅
            Unloaded -= BackgroundControl_Unloaded;
            
            // 清理ViewModel资源
            if (_viewModel is System.IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }
}