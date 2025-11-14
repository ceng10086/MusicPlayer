using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using MusicPlayer.ViewModels;
using MusicPlayer.Services;
using System.Windows.Media;
using System;
namespace MusicPlayer.Controls
{
    public partial class CenterContentControl : UserControl
    {
        private bool _isManualScroll = false;
        
        // 获取ViewModel
        private CenterContentViewModel? _viewModel;
        
        internal CenterContentViewModel? ViewModel => _viewModel;
        
        public CenterContentControl()
        {
            InitializeComponent();
            
            // 通过依赖注入容器获取ViewModel实例
            _viewModel = ServiceLocator.GetService<CenterContentViewModel>();
            DataContext = _viewModel;
            
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // 移除事件订阅避免内存泄漏
            Loaded -= OnLoaded;
            
            if (_viewModel != null)
            {
                _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            }
            
            // 为ListBox的ScrollViewer添加ScrollChanged事件监听
            AttachScrollViewerListener();
        }
        
        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            // 移除事件订阅
            Unloaded -= OnUnloaded;
            
            // 清理ViewModel资源
            if (_viewModel is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        private void AttachScrollViewerListener()
        {
            // 在UI完成渲染后查找ScrollViewer并添加事件
            Dispatcher.InvokeAsync(() =>
            {
                var scrollViewer = GetScrollViewer(LyricsListBox);
                if (scrollViewer != null)
                {
                    scrollViewer.ScrollChanged += LyricsListBox_ScrollChanged;
                }
            }, System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(CenterContentViewModel.CurrentLyricLine))
            {
                // 当前歌词行发生变化时，自动滚动到选中项
                var currentLyric = ((CenterContentViewModel)sender).CurrentLyricLine; 
                
                if (currentLyric != null)
                {
                    // 立即触发滚动，使用最直接的方式
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        AutoScrollToSelectedItem();
                    }));
                }
            }
            else if (e.PropertyName == nameof(CenterContentViewModel.Lyrics))
            {
                
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    ResetScrollPosition();
                }));
            }
        }

        private void AutoScrollToSelectedItem()
        {
            if (_isManualScroll) return;
            
            if (LyricsListBox?.SelectedItem != null)
            {
                // 使用Dispatcher确保UI更新完成后再滚动
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    try
                    {
                        var scrollViewer = GetScrollViewer(LyricsListBox);
                        if (scrollViewer != null)
                        {
                            // 参考项目的两阶段滚动算法
                            // 第一阶段：确保当前歌词行在视图中
                            LyricsListBox.ScrollIntoView(LyricsListBox.SelectedItem);
                            
                            // 第二阶段：精确定位到中心位置
                            var container = LyricsListBox.ItemContainerGenerator.ContainerFromItem(LyricsListBox.SelectedItem) as ListBoxItem;
                            if (container != null)
                            {
                                // 获取当前歌词项在ScrollViewer中的实际位置
                                var transform = container.TransformToAncestor(scrollViewer);
                                var itemPosition = transform.Transform(new Point(0, 0));
                                
                                // 计算中心偏移量：视口高度的一半减去歌词项高度的一半
                                var centerOffset = (scrollViewer.ViewportHeight / 2) - (container.ActualHeight / 2);
                                
                                // 计算目标滚动偏移量
                                var targetOffset = scrollViewer.VerticalOffset + itemPosition.Y - centerOffset;
                                
                                // 执行滚动到目标位置
                                scrollViewer.ScrollToVerticalOffset(Math.Max(0, targetOffset));
                            }
                        }
                    }
                    catch
                    {
                        // 忽略任何滚动错误
                    }
                }));
            }
        }
        


        private static ScrollViewer? GetScrollViewer(DependencyObject depObj)
        {
            if (depObj is ScrollViewer viewer)
                return viewer;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(depObj); i++)
            {
                var child = VisualTreeHelper.GetChild(depObj, i);
                var result = GetScrollViewer(child);
                if (result != null)
                    return result;
            }
            return null;
        }

        private void ResetScrollPosition()
        {
            var scrollViewer = GetScrollViewer(LyricsListBox);
            if (scrollViewer != null)
            {
                scrollViewer.ScrollToTop();
            }
        }

        private void LyricsListBox_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            // 标记用户手动滚动的状态
            if (e.VerticalChange != 0 && !_isManualScroll)
            {
                _isManualScroll = true;
                
                // 3秒后重置手动滚动状态
                var timer = new System.Windows.Threading.DispatcherTimer();
                timer.Interval = TimeSpan.FromSeconds(3);
                timer.Tick += (s, args) =>
                {
                    _isManualScroll = false;
                    timer.Stop();
                };
                timer.Start();
            }
        }
    }
}