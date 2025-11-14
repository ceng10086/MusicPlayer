using System.ComponentModel;
using System.Windows;
using Wpf.Ui.Controls;
using MusicPlayer.ViewModels;
using MusicPlayer.Services;
using MusicPlayer.Core.Services;

namespace MusicPlayer;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : FluentWindow
{
    private readonly MainViewModel _mainViewModel;
    private readonly TitleBarViewModel _titleBarViewModel;
    private readonly ControlBarViewModel _controlBarViewModel;
    private readonly PlaylistViewModel _playlistViewModel;
    private readonly CenterContentViewModel _centerContentViewModel;
    private readonly BackgroundViewModel _backgroundViewModel;
    private readonly IMessagingService _messagingService;

    public MainWindow()
    {
        InitializeComponent();
        
        // 获取消息服务
        _messagingService = ServiceLocator.GetService<IMessagingService>();
        
        // 初始化视图模型（使用依赖注入）
        _mainViewModel = ServiceLocator.GetService<MainViewModel>();
        _titleBarViewModel = ServiceLocator.GetService<TitleBarViewModel>();
        _controlBarViewModel = ServiceLocator.GetService<ControlBarViewModel>();
        _playlistViewModel = ServiceLocator.GetService<PlaylistViewModel>();
        _centerContentViewModel = ServiceLocator.GetService<CenterContentViewModel>();
        _backgroundViewModel = ServiceLocator.GetService<BackgroundViewModel>();
        
        // 设置主数据上下文
        DataContext = _mainViewModel;
        
        // 订阅属性变化以处理歌词滚动
        _mainViewModel.PropertyChanged += ViewModel_PropertyChanged;
        
        // 注册消息处理器
        RegisterMessageHandlers();
    }

    /// <summary>
    /// 注册消息处理器
    /// </summary>
    private void RegisterMessageHandlers()
    {
        // 处理窗口状态变化消息
        _messagingService.Register<WindowStateMessage>(this, (r, m) =>
        {
            WindowState = m.Value;
            
            // 发送状态更新消息，通知TitleBarViewModel更新图标
            _messagingService.Send(new WindowStateChangedMessage(WindowState));
        });
        
        // 处理窗口关闭消息
        _messagingService.Register<Services.CloseWindowMessage>(this, (r, m) =>
        {
            Close();
            m.Reply(true); // 确认已处理
        });

        // 处理窗口最小化消息
        _messagingService.Register<Services.MinimizeWindowMessage>(this, (r, m) =>
        {
            WindowState = WindowState.Minimized;
            m.Reply(true); // 确认已处理
        });

        // 处理窗口最大化/还原切换消息
        _messagingService.Register<Services.ToggleMaximizeWindowMessage>(this, (r, m) =>
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            m.Reply(true); // 确认已处理
        });

        // 处理关闭应用程序消息
        _messagingService.Register<CloseApplicationMessage>(this, (r, m) =>
        {
            Application.Current.Shutdown();
            m.Reply(true);
        });
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        
        // 当窗口状态发生变化时，发送消息通知TitleBarViewModel
        _messagingService.Send(new WindowStateChangedMessage(WindowState));
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // 歌词滚动现在由CenterContentControl处理
    }

    protected override void OnInitialized(System.EventArgs e)
    {
        base.OnInitialized(e);
        
        // 发送初始状态消息（确保消息服务已初始化）
        if (_messagingService != null)
        {
            _messagingService.Send(new WindowStateChangedMessage(WindowState));
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        
        // 注销消息处理器
        _messagingService.Unregister(this);
    }

    // 提供ViewModel属性，用于XAML绑定
    public TitleBarViewModel TitleBarViewModel => _titleBarViewModel;
    public ControlBarViewModel ControlBarViewModel => _controlBarViewModel;
    public PlaylistViewModel PlaylistViewModel => _playlistViewModel;
    public CenterContentViewModel CenterContentViewModel => _centerContentViewModel;
    public BackgroundViewModel BackgroundViewModel => _backgroundViewModel;
}