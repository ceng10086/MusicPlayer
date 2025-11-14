using System;
using CommunityToolkit.Mvvm.Messaging;

namespace MusicPlayer.Core.Services
{
    /// <summary>
    /// 统一的消息通信服务实现
    /// 封装CommunityToolkit.Mvvm的消息机制，提供统一的跨ViewModel通信能力
    /// </summary>
    public class MessagingService : IMessagingService
    {
        private readonly IMessenger _messenger;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="messenger">底层消息传递器实例</param>
        public MessagingService(IMessenger messenger)
        {
            _messenger = messenger ?? throw new ArgumentNullException(nameof(messenger));
        }

        /// <summary>
        /// 发送消息
        /// </summary>
        /// <typeparam name="TMessage">消息类型</typeparam>
        /// <param name="message">消息实例</param>
        public void Send<TMessage>(TMessage message) where TMessage : class
        {
            _messenger.Send(message);
        }

        /// <summary>
        /// 注册消息处理器
        /// </summary>
        /// <typeparam name="TMessage">消息类型</typeparam>
        /// <param name="recipient">接收者</param>
        /// <param name="handler">处理器</param>
        public void Register<TMessage>(object recipient, MessageHandler<object, TMessage> handler) where TMessage : class
        {
            _messenger.Register(recipient, handler);
        }

        /// <summary>
        /// 注销所有消息处理器
        /// </summary>
        /// <param name="recipient">接收者</param>
        public void Unregister(object recipient)
        {
            _messenger.UnregisterAll(recipient);
        }

        /// <summary>
        /// 检查是否已注册指定消息类型
        /// </summary>
        /// <typeparam name="TMessage">消息类型</typeparam>
        /// <param name="recipient">接收者</param>
        /// <returns>是否已注册</returns>
        public bool IsRegistered<TMessage>(object recipient) where TMessage : class
        {
            return _messenger.IsRegistered<TMessage>(recipient);
        }
    }
}