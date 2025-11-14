using System;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MusicPlayer.Core.Models
{
    /// <summary>
    /// 歌曲模型类 - 表示音频文件的基本信息和元数据
    /// 使用MVVM工具包实现属性变更通知，支持数据绑定
    /// </summary>
    public partial class Song : ObservableObject
    {
        /// <summary>音频文件完整路径</summary>
        [ObservableProperty]
        private string _filePath = string.Empty;
        
        /// <summary>歌曲标题</summary>
        [ObservableProperty]
        private string _title = string.Empty;
        
        /// <summary>艺术家/演唱者</summary>
        [ObservableProperty]
        private string _artist = string.Empty;
        
        /// <summary>专辑名称</summary>
        [ObservableProperty]
        private string _album = string.Empty;
        
        /// <summary>歌曲时长</summary>
        [ObservableProperty]
        private TimeSpan _duration;
        
        /// <summary>专辑封面图像（可选）</summary>
        [ObservableProperty]
        private BitmapImage? _albumArt;
    }
}