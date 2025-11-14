using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;
using MusicPlayer.Core.Models;
using TagLib;

namespace MusicPlayer.Core.Services
{
    /// <summary>
    /// 播放列表服务 - 负责管理歌曲库和播放列表的读取、保存、解析功能
    /// 同时实现IPlaylistService和ILibraryService接口，提供完整的歌曲管理功能
    /// </summary>
    public class PlaylistService : IPlaylistService, ILibraryService
    {
        private readonly string _playlistPath;  // 播放列表文件路径

        /// <summary>
        /// 播放列表服务构造函数
        /// 初始化时自动设置播放列表文件路径
        /// </summary>
        public PlaylistService()
        {
            // 获取应用程序可执行文件所在目录
            var exeDirectory = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location) ?? Environment.CurrentDirectory;
            _playlistPath = Path.Combine(exeDirectory, "playlist.json");  // 播放列表保存为JSON格式
        }

        /// <summary>
        /// 保存播放列表到指定文件
        /// 将歌曲列表序列化为JSON格式并写入文件
        /// </summary>
        /// <param name="songs">要保存的歌曲列表</param>
        /// <param name="filePath">目标文件路径</param>
        public void SavePlaylist(List<Song> songs, string filePath)
        {
            // 将歌曲对象转换为可序列化的匿名对象
            var libraryData = songs.Select(s => new
            {
                FilePath = s.FilePath,       // 文件路径
                Title = s.Title,             // 歌曲标题
                Artist = s.Artist,           // 艺术家
                Album = s.Album,            // 专辑名称
                Duration = s.Duration.TotalSeconds  // 持续时间（秒）
            }).ToList();

            // 序列化为JSON格式（包含缩进以提高可读性）
            var json = JsonSerializer.Serialize(libraryData, new JsonSerializerOptions { WriteIndented = true });
            System.IO.File.WriteAllText(filePath, json);
        }

        public List<Song> LoadPlaylist(string filePath)
        {
            if (!System.IO.File.Exists(filePath))
                return new List<Song>();

            try
            {
                var json = System.IO.File.ReadAllText(filePath);
                var libraryData = JsonSerializer.Deserialize<List<dynamic>>(json);
                var songs = new List<Song>();

                if (libraryData != null)
                {
                    foreach (var item in libraryData)
                    {
                        var element = (JsonElement)item;
                        var songFilePath = element.GetProperty("FilePath").GetString();
                        
                        if (System.IO.File.Exists(songFilePath))
                        {
                            try
                            {
                                var tagFile = TagLib.File.Create(songFilePath);
                                var song = new Song
                                {
                                    FilePath = songFilePath,
                                    Title = element.GetProperty("Title").GetString() ?? "Unknown Title",
                                    Artist = element.GetProperty("Artist").GetString() ?? "Unknown Artist",
                                    Album = element.GetProperty("Album").GetString() ?? "Unknown Album",
                                    Duration = TimeSpan.FromSeconds(element.GetProperty("Duration").GetDouble()),
                                    AlbumArt = LoadAlbumArt(tagFile)
                                };
                                songs.Add(song);
                            }
                            catch (Exception) { /* ignore */ }
                        }
                    }
                }
                return songs;
            }
            catch (Exception)
            {
                return new List<Song>();
            }
        }
        
        public List<Song> LoadSongsFromFolder(string folderPath)
        {
            var songs = new List<Song>();
            // Focus on commonly supported formats
            var supportedFiles = new[] { ".mp3", ".wav", ".flac", ".m4a", ".ogg", ".oga", ".aac", ".wma" };

            foreach (var file in Directory.EnumerateFiles(folderPath, "*.*", SearchOption.AllDirectories)
                .Where(f => supportedFiles.Contains(Path.GetExtension(f).ToLower())))
            {
                var song = ExtractSongInfo(file);
                if (song != null)
                {
                    songs.Add(song);
                }
            }
            return songs;
        }

        public Song? ExtractSongInfo(string filePath)
        {
            try
            {
                var tagFile = TagLib.File.Create(filePath);
                var song = new Song
                {
                    FilePath = filePath,
                    Title = string.IsNullOrEmpty(tagFile.Tag.Title) ? Path.GetFileNameWithoutExtension(filePath) : tagFile.Tag.Title,
                    Artist = string.IsNullOrEmpty(tagFile.Tag.FirstPerformer) ? "Unknown Artist" : tagFile.Tag.FirstPerformer,
                    Album = string.IsNullOrEmpty(tagFile.Tag.Album) ? "Unknown Album" : tagFile.Tag.Album,
                    Duration = tagFile.Properties.Duration,
                    AlbumArt = LoadAlbumArt(tagFile)
                };
                return song;
            }
            catch (Exception)
            {
                // Ignore files that can't be loaded
                return null;
            }
        }

        private BitmapImage? LoadAlbumArt(TagLib.File tagFile)
        {
            if (tagFile.Tag.Pictures.Length > 0)
            {
                var picture = tagFile.Tag.Pictures[0];
                using (var ms = new MemoryStream(picture.Data.Data))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = ms;
                    bitmap.EndInit();
                    bitmap.Freeze(); // Important for performance and cross-thread access
                    return bitmap;
                }
            }
            return null;
        }

        public List<LyricLine> LoadLyrics(string filePath)
        {
            // 1. Check for external .lrc file first (preferred)
            var lrcPath = Path.ChangeExtension(filePath, ".lrc");
            if (System.IO.File.Exists(lrcPath))
            {
                return ParseLrc(System.IO.File.ReadAllText(lrcPath, Encoding.UTF8));
            }

            // 2. Check for external .srt file
            var srtPath = Path.ChangeExtension(filePath, ".srt");
            if (System.IO.File.Exists(srtPath))
            {
                return ParseSrt(System.IO.File.ReadAllText(srtPath, Encoding.UTF8));
            }

            // 3. Check for embedded lyrics
            try
            {
                var tagFile = TagLib.File.Create(filePath);
                if (!string.IsNullOrEmpty(tagFile.Tag.Lyrics))
                {
                    // Try to parse as LRC format first, then as plain text
                    var lrcLyrics = ParseLrc(tagFile.Tag.Lyrics);
                    if (lrcLyrics.Any())
                    {
                        return lrcLyrics;
                    }
                }
            }
            catch (Exception) { /* ignore */ }

            return new List<LyricLine>();
        }

        private List<LyricLine> ParseSrt(string srtContent)
        {
            var lyrics = new List<LyricLine>();
            
            // Split by double newlines to separate subtitle blocks
            var blocks = srtContent.Split(new string[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
            
            foreach (var block in blocks)
            {
                var lines = block.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                if (lines.Length >= 3)
                {
                    // Parse time line (line 1 after sequence number)
                    var timeLine = lines[1];
                    var timeMatch = Regex.Match(timeLine, @"(\d{2}):(\d{2}):(\d{2}),(\d{3})\s*-->\s*(\d{2}):(\d{2}):(\d{2}),(\d{3})");
                    
                    if (timeMatch.Success)
                    {
                        var startTime = new TimeSpan(0, 
                            int.Parse(timeMatch.Groups[1].Value), 
                            int.Parse(timeMatch.Groups[2].Value), 
                            int.Parse(timeMatch.Groups[3].Value))
                            .Add(TimeSpan.FromMilliseconds(int.Parse(timeMatch.Groups[4].Value)));
                        
                        // Combine all text lines (starting from line 2)
                        var textLines = lines.Skip(2).ToArray();
                        var text = string.Join("\n", textLines).Trim();
                        
                        if (!string.IsNullOrEmpty(text))
                        {
                            lyrics.Add(new LyricLine { Time = startTime, Text = text });
                        }
                    }
                }
            }
            
            return lyrics.OrderBy(l => l.Time).ToList();
        }

        private List<LyricLine> ParseLrc(string lrcContent)
        {
            var lyrics = new List<LyricLine>();
            var lines = lrcContent.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var tempLyrics = new Dictionary<TimeSpan, List<string>>();

            foreach (var line in lines)
            {
                // Support multiple time stamps in one line [00:12.34][00:56.78]歌词
                var timeMatches = Regex.Matches(line, @"\[(\d{2}):(\d{2})\.(\d{2,3})\]");
                var textMatch = Regex.Match(line, @"\[[\d:.]+\](.*)$");
                
                if (timeMatches.Count > 0 && textMatch.Success)
                {
                    var text = textMatch.Groups[1].Value.Trim();
                    
                    // Skip empty text and metadata lines
                    if (string.IsNullOrEmpty(text) || text.StartsWith("["))
                        continue;
                    
                    foreach (Match timeMatch in timeMatches)
                    {
                        var minutes = int.Parse(timeMatch.Groups[1].Value);
                        var seconds = int.Parse(timeMatch.Groups[2].Value);
                        var millisStr = timeMatch.Groups[3].Value;
                        
                        // Handle both 2-digit and 3-digit milliseconds
                        var milliseconds = millisStr.Length == 2 ? 
                            int.Parse(millisStr) * 10 : 
                            int.Parse(millisStr);
                        
                        var time = new TimeSpan(0, 0, minutes, seconds, milliseconds);
                        
                        // Group lyrics by time stamp
                        if (!tempLyrics.ContainsKey(time))
                        {
                            tempLyrics[time] = new List<string>();
                        }
                        tempLyrics[time].Add(text);
                    }
                }
            }

            // Convert grouped lyrics to LyricLine objects
            foreach (var kvp in tempLyrics.OrderBy(x => x.Key))
            {
                var time = kvp.Key;
                var texts = kvp.Value;
                
                // If multiple texts exist for the same timestamp, treat as bilingual
                if (texts.Count > 1)
                {
                    // Combine as bilingual lyrics (original + translation)
                    var combinedText = string.Join("\n", texts);
                    lyrics.Add(new LyricLine { Time = time, Text = combinedText });
                }
                else
                {
                    // Single text line
                    var text = texts[0];
                    
                    // Check for bilingual lyrics in single line (contains separators)
                    if (text.Contains("｜") || text.Contains("|"))
                    {
                        var separator = text.Contains("｜") ? '｜' : '|';
                        var parts = text.Split(new[] { separator }, 2);
                        if (parts.Length == 2)
                        {
                            var combinedText = parts[0].Trim() + "\n" + parts[1].Trim();
                            lyrics.Add(new LyricLine { Time = time, Text = combinedText });
                        }
                        else
                        {
                            lyrics.Add(new LyricLine { Time = time, Text = text });
                        }
                    }
                    else
                    {
                        lyrics.Add(new LyricLine { Time = time, Text = text });
                    }
                }
            }
            
            return lyrics;
        }

        public void SaveLibrary(List<Song> library)
        {
            SavePlaylist(library, _playlistPath);
        }

        public List<Song> LoadLibrary()
        {
            return LoadPlaylist(_playlistPath);
        }
    }
}