using System;
using Microsoft.Extensions.DependencyInjection;
using MusicPlayer.Core.Services;
using MusicPlayer.ViewModels;
using CommunityToolkit.Mvvm.Messaging;

namespace MusicPlayer.Services
{
    /// <summary>
    /// 服务定位器 - 实现依赖注入容器的简化版本
    /// 提供全局服务注册和解析功能，遵循IoC（控制反转）原则
    /// </summary>
    public static class ServiceLocator
    {
        private static ServiceProvider? _serviceProvider;  // 服务提供者实例

        /// <summary>
        /// 初始化服务容器，注册所有必要的服务
        /// 应用程序启动时必须调用此方法
        /// </summary>
        public static void Initialize()
        {
            var services = new ServiceCollection();

            // 注册核心服务（单例模式：整个应用程序生命周期内只有一个实例）
            services.AddSingleton<Core.Services.IPlaylistService, Core.Services.PlaylistService>();
            services.AddSingleton<Core.Services.IPlaylistManagerService, PlaylistManagerService>();
            services.AddSingleton<Core.Services.IPlayerService, PlayerService>();
            
            // 注册状态管理服务（单例模式：作为唯一可信源）
            services.AddSingleton<PlayerStateService>(provider => 
                new PlayerStateService(
                    provider.GetRequiredService<Core.Services.IPlayerService>(),
                    provider.GetRequiredService<IPlaylistManagerService>()));
            
            // 注册消息服务 - 使用CommunityToolkit.Mvvm的WeakReferenceMessenger
            services.AddSingleton<IMessagingService>(provider => 
                new Core.Services.MessagingService(WeakReferenceMessenger.Default));
            
            // 注册视图模型（瞬时模式：每次请求都创建新实例）
            services.AddTransient<MainViewModel>(provider => 
                new MainViewModel(
                    provider.GetRequiredService<PlayerStateService>(),
                    provider.GetRequiredService<IPlaylistManagerService>(),
                    provider.GetRequiredService<IMessagingService>()));
            
            services.AddTransient<ControlBarViewModel>(provider => 
                new ControlBarViewModel(
                    provider.GetRequiredService<PlayerStateService>(),
                    provider.GetRequiredService<IMessagingService>()));
            
            services.AddTransient<BackgroundViewModel>();
            services.AddTransient<CenterContentViewModel>();
            services.AddTransient<PlaylistViewModel>(provider => 
                new PlaylistViewModel(
                    provider.GetRequiredService<IMessagingService>(),
                    provider.GetRequiredService<IPlaylistManagerService>()));
            services.AddTransient<TitleBarViewModel>();

            // 构建服务提供者
            _serviceProvider = services.BuildServiceProvider();
        }

        /// <summary>
        /// 获取指定类型的服务实例
        /// </summary>
        /// <typeparam name="T">服务类型</typeparam>
        /// <returns>服务实例</returns>
        /// <exception cref="InvalidOperationException">
        /// 当服务定位器未初始化或服务未注册时抛出异常
        /// </exception>
        public static T GetService<T>() where T : class
        {
            if (_serviceProvider == null)
            {
                throw new InvalidOperationException("服务定位器尚未初始化。请先调用Initialize()方法。");
            }

            return _serviceProvider.GetService<T>() ?? throw new InvalidOperationException($"类型为{typeof(T).Name}的服务未注册。");
        }

        /// <summary>
        /// 释放所有已注册的服务资源
        /// 应用程序退出时应该调用此方法
        /// </summary>
        public static void Dispose()
        {
            _serviceProvider?.Dispose();
            _serviceProvider = null;
        }
    }
}