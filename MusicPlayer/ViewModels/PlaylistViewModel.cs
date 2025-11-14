using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using MusicPlayer.Core.Models;
using MusicPlayer.Core.Services;
using MusicPlayer.Services;

namespace MusicPlayer.ViewModels
{
    /// <summary>
    /// 播放列表视图模型 - 负责播放列表管理逻辑
    /// 使用共享的播放列表管理服务作为唯一可信源
    /// </summary>
    public class PlaylistViewModel : INotifyPropertyChanged
    {
        private readonly IMessagingService _messagingService;
        private readonly IPlaylistManagerService _playlistManagerService;
        private readonly IPlaylistService _playlistService;
        private readonly ObservableCollection<Song> _filteredPlaylist = new();
        private string _searchText = string.Empty;
        private bool _isPlaylistCollapsed = false;
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// 播放列表（共享的，从PlaylistManagerService获取）
        /// </summary>
        public ObservableCollection<Song> Playlist => _playlistManagerService.Playlist;

        /// <summary>
        /// 当前歌曲（共享的，从PlaylistManagerService获取）
        /// </summary>
        public Core.Models.Song? CurrentSong
        {
            get => _playlistManagerService.CurrentSong;
            set
            {
                if (value != null)
                {
                    // 只设置唯一可信源中的当前歌曲，不直接播放
                    // 播放逻辑由PlayerStateService处理
                    _playlistManagerService.CurrentSong = value;
                }
            }
        }

        /// <summary>
        /// 过滤后的播放列表
        /// </summary>
        public ObservableCollection<Song> FilteredPlaylist => _filteredPlaylist;

        /// <summary>
        /// 搜索文本
        /// </summary>
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (_searchText != value)
                {
                    _searchText = value;
                    OnPropertyChanged(nameof(SearchText));
                    // 更新过滤后的播放列表
                    UpdateFilteredPlaylist();
                    // 发送搜索文本变化消息
                    _messagingService.Send(new SearchTextChangedMessage(value));
                }
            }
        }

        /// <summary>
        /// 播放选中歌曲命令
        /// </summary>
        public ICommand PlaySelectedSongCommand { get; }

        /// <summary>
        /// 删除选中歌曲命令
        /// </summary>
        public ICommand DeleteSelectedSongCommand { get; }

        /// <summary>
        /// 清空播放列表命令
        /// </summary>
        public ICommand ClearPlaylistCommand { get; }

        /// <summary>
        /// 添加播放列表
        /// </summary>
        public ICommand AddMusicCommand { get; }

        /// <summary>
        /// 切换播放列表显示/隐藏命令
        /// </summary>
        public ICommand TogglePlaylistCommand { get; }

        /// <summary>
        /// 播放列表是否折叠
        /// </summary>
        public bool IsPlaylistCollapsed
        {
            get => _isPlaylistCollapsed;
            set
            {
                if (_isPlaylistCollapsed != value)
                {
                    _isPlaylistCollapsed = value;
                    OnPropertyChanged(nameof(IsPlaylistCollapsed));
                }
            }
        }

        public PlaylistViewModel(IMessagingService messagingService, IPlaylistManagerService playlistManagerService)
        {
            _messagingService = messagingService;
            _playlistManagerService = playlistManagerService;
            
            // 通过ServiceLocator获取PlaylistService实例
            _playlistService = ServiceLocator.GetService<IPlaylistService>();
            
            PlaySelectedSongCommand = new RelayCommand<Song>(ExecutePlaySelectedSong);
            DeleteSelectedSongCommand = new RelayCommand<Song>(ExecuteDeleteSelectedSong);
            ClearPlaylistCommand = new RelayCommand(ExecuteClearPlaylist);
            AddMusicCommand = new RelayCommand(ExecuteAddMusic);
            TogglePlaylistCommand = new RelayCommand(ExecuteTogglePlaylist);
            
            // 初始化过滤后的播放列表
            UpdateFilteredPlaylist();
            
            // 监听播放列表变化消息，保持数据同步
            _messagingService.Register<CurrentSongChangedMessage>(this, (r, m) =>
            {
                CurrentSong = m.Value;
                OnPropertyChanged(nameof(CurrentSong));
            });
            
            // 监听播放列表更新消息，同步更新过滤后的播放列表
            _messagingService.Register<PlaylistUpdatedMessage>(this, (r, m) =>
            {
                UpdateFilteredPlaylist();
            });
        }

        /// <summary>
        /// 执行播放选中歌曲操作
        /// </summary>
        private void ExecutePlaySelectedSong(Song? song)
        {
            if (song != null)
            {
                _messagingService.Send(new PlaySelectedSongMessage(song));
            }
        }

        /// <summary>
        /// 执行删除选中歌曲操作
        /// </summary>
        private void ExecuteDeleteSelectedSong(Song? song)
        {
            if (song != null)
            {
                _playlistManagerService.RemoveSong(song);
                // 歌曲删除由播放列表管理服务处理，无需手动发送消息
            }
        }

        /// <summary>
        /// 执行添加音乐命令
        /// </summary>
        private void ExecuteAddMusic()
        {
            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Multiselect = true,
                Filter = "音乐文件|*.mp3;*.wav;*.flac;*.m4a;*.ogg;*.oga;*.aac;*.wma|所有文件|*.*"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                foreach (var file in openFileDialog.FileNames)
                {
                    var song = _playlistService.ExtractSongInfo(file);
                    if (song != null)
                    {
                        // 使用播放列表管理服务添加歌曲
                        _playlistManagerService.AddSong(song);
                    }
                }
                
                // 更新过滤后的播放列表
                UpdateFilteredPlaylist();
            }
        }

        /// <summary>
        /// 执行清空播放列表操作
        /// </summary>
        private void ExecuteClearPlaylist()
        {
            _playlistManagerService.ClearPlaylist();
            UpdateFilteredPlaylist();
        }

        /// <summary>
        /// 更新过滤后的播放列表
        /// </summary>
        private void UpdateFilteredPlaylist()
        {
            _filteredPlaylist.Clear();
            
            if (string.IsNullOrWhiteSpace(_searchText))
            {
                // 如果没有搜索文本，显示所有歌曲
                foreach (var song in Playlist)
                {
                    _filteredPlaylist.Add(song);
                }
            }
            else
            {
                // 根据搜索文本过滤歌曲
                var searchTextLower = _searchText.ToLower();
                foreach (var song in Playlist)
                {
                    if (song.Title?.ToLower().Contains(searchTextLower) == true ||
                        song.Artist?.ToLower().Contains(searchTextLower) == true ||
                        song.Album?.ToLower().Contains(searchTextLower) == true)
                    {
                        _filteredPlaylist.Add(song);
                    }
                }
            }
            
            OnPropertyChanged(nameof(FilteredPlaylist));
        }

        /// <summary>
        /// 执行切换播放列表显示/隐藏操作
        /// </summary>
        private void ExecuteTogglePlaylist()
        {
            IsPlaylistCollapsed = !IsPlaylistCollapsed;
        }

       

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}