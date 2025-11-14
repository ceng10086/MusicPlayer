using System.Windows;
using System.Windows.Input;
using MusicPlayer.ViewModels;
using MusicPlayer.Services;

namespace MusicPlayer.Controls
{
    public partial class TitleBarControl
    {
        // 获取ViewModel
        private TitleBarViewModel? _viewModel;
        
        public TitleBarViewModel? ViewModel => _viewModel;
        
        public TitleBarControl()
        {
            InitializeComponent();
            
            // 通过依赖注入容器获取ViewModel实例
            _viewModel = ServiceLocator.GetService<TitleBarViewModel>();
            DataContext = _viewModel;
            
            Loaded += TitleBarControl_Loaded;
            Unloaded += TitleBarControl_Unloaded;
        }
        
        private void TitleBarControl_Loaded(object sender, RoutedEventArgs e)
        {
            // 移除事件订阅避免内存泄漏
            Loaded -= TitleBarControl_Loaded;
        }
        
        private void TitleBarControl_Unloaded(object sender, RoutedEventArgs e)
        {
            // 移除事件订阅
            Unloaded -= TitleBarControl_Unloaded;
            
            // 清理ViewModel资源
            if (_viewModel is System.IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        protected override void OnInitialized(System.EventArgs e)
        {
            base.OnInitialized(e);
            
            // 现在使用消息机制，不再需要手动初始化窗口关联
        }

        // 窗口拖拽逻辑（视图相关，保留在代码后置）
        private void DragArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var window = Window.GetWindow(this);
            if (window != null)
            {
                window.DragMove();
                e.Handled = true;
            }
        }

        private void DragArea_MouseMove(object sender, MouseEventArgs e)
        {
            // 可保留为空或用于其他视图交互目的
        }

        // 双击标题栏最大化/还原（视图相关，保留在代码后置）
        private void DragArea_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left && e.ClickCount == 2)
            {
                ViewModel?.MaximizeOrRestoreCommand.Execute(null);
                e.Handled = true;
            }
        }
    }
}