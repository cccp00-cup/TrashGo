using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace TrashGo
{
    /// <summary>
    /// 用户数据管理器 - 管理所有用户数据的保存和加载
    /// 版本号：26.9.7
    /// </summary>
    public class UserDataManager
    {
        private static readonly string AppDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), 
            "TrashGo");
        
        private static readonly string UserDataFile = Path.Combine(AppDataPath, "userdata.json");
        private static readonly string EncryptionKey = "TrashGo_Secure_Key_2024"; // 简单加密密钥

        // 用户数据容器
        public class UserData
        {
            public BrowserData Browser { get; set; } = new BrowserData();
            public BilibiliData Bilibili { get; set; } = new BilibiliData();
            public ServerData Server { get; set; } = new ServerData();
            public IdeData Ide { get; set; } = new IdeData();
            public DeepSeekData DeepSeek { get; set; } = new DeepSeekData();
            public GeneralSettings General { get; set; } = new GeneralSettings();
            public DateTime LastSaved { get; set; } = DateTime.Now;
            public string Version { get; set; } = "26.9.7";
        }

        // 浏览器数据
        public class BrowserData
        {
            public List<Bookmark> Bookmarks { get; set; } = new List<Bookmark>();
            public List<HistoryItem> History { get; set; } = new List<HistoryItem>();
            public string HomePage { get; set; } = "https://www.bing.com";
            public string SearchEngine { get; set; } = "Bing";
            public bool SavePasswords { get; set; } = false;
            public List<SavedPassword> Passwords { get; set; } = new List<SavedPassword>();
            public Dictionary<string, string> Cookies { get; set; } = new Dictionary<string, string>();
        }

        public class Bookmark
        {
            public string Title { get; set; } = "";
            public string Url { get; set; } = "";
            public string Folder { get; set; } = "";
            public DateTime AddedDate { get; set; } = DateTime.Now;
        }

        public class HistoryItem
        {
            public string Title { get; set; } = "";
            public string Url { get; set; } = "";
            public DateTime VisitTime { get; set; } = DateTime.Now;
            public int VisitCount { get; set; } = 1;
        }

        public class SavedPassword
        {
            public string Website { get; set; } = "";
            public string Username { get; set; } = "";
            public string Password { get; set; } = "";
            public DateTime SavedDate { get; set; } = DateTime.Now;
        }

        // 哔哩哔哩数据
        public class BilibiliData
        {
            public string AccessToken { get; set; } = "";
            public string RefreshToken { get; set; } = "";
            public string UserId { get; set; } = "";
            public string Username { get; set; } = "";
            public string Avatar { get; set; } = "";
            public DateTime TokenExpiry { get; set; } = DateTime.Now;
            public List<string> FavoriteVideos { get; set; } = new List<string>();
            public List<string> WatchLater { get; set; } = new List<string>();
            public Dictionary<string, double> VideoProgress { get; set; } = new Dictionary<string, double>();
            public bool IsLoggedIn { get; set; } = false;
        }

        // 服务端/内网穿透数据
        public class ServerData
        {
            public List<MinecraftServer> MinecraftServers { get; set; } = new List<MinecraftServer>();
            public List<FrpConfig> FrpConfigs { get; set; } = new List<FrpConfig>();
            public string LastServerPath { get; set; } = "";
            public string JavaPath { get; set; } = "";
            public int DefaultServerMemory { get; set; } = 2048;
            public bool AutoStartFrp { get; set; } = false;
        }

        public class MinecraftServer
        {
            public string Name { get; set; } = "";
            public string Path { get; set; } = "";
            public string Version { get; set; } = "";
            public int Memory { get; set; } = 2048;
            public string JavaArgs { get; set; } = "";
            public DateTime LastStarted { get; set; } = DateTime.Now;
            public int TotalStarts { get; set; } = 0;
        }

        public class FrpConfig
        {
            public string Name { get; set; } = "";
            public string ServerAddress { get; set; } = "";
            public int ServerPort { get; set; } = 7000;
            public string Token { get; set; } = "";
            public List<FrpTunnel> Tunnels { get; set; } = new List<FrpTunnel>();
            public bool IsEnabled { get; set; } = false;
        }

        public class FrpTunnel
        {
            public string Name { get; set; } = "";
            public string Type { get; set; } = "tcp"; // tcp, udp, http, https
            public int LocalPort { get; set; } = 0;
            public int RemotePort { get; set; } = 0;
            public string LocalAddress { get; set; } = "127.0.0.1";
            public string Domain { get; set; } = "";
        }

        // IDE数据
        public class IdeData
        {
            public List<string> RecentFiles { get; set; } = new List<string>();
            public List<string> RecentProjects { get; set; } = new List<string>();
            public string LastLanguage { get; set; } = "C#";
            public Dictionary<string, string> FileAssociations { get; set; } = new Dictionary<string, string>();
            public EditorSettings Editor { get; set; } = new EditorSettings();
            public bool AutoSave { get; set; } = true;
            public int AutoSaveInterval { get; set; } = 30;
        }

        public class EditorSettings
        {
            public int FontSize { get; set; } = 14;
            public string FontFamily { get; set; } = "Consolas";
            public bool ShowLineNumbers { get; set; } = true;
            public bool WordWrap { get; set; } = false;
            public bool ShowWhitespace { get; set; } = false;
            public string Theme { get; set; } = "Light";
            public bool AutoIndent { get; set; } = true;
            public bool HighlightCurrentLine { get; set; } = true;
        }

        // DeepSeek数据
        public class DeepSeekData
        {
            public string ApiKey { get; set; } = "";
            public string ApiEndpoint { get; set; } = "https://api.deepseek.com/v1";
            public string Model { get; set; } = "deepseek-chat";
            public int MaxTokens { get; set; } = 2048;
            public double Temperature { get; set; } = 0.7;
            public List<ChatHistory> ChatHistories { get; set; } = new List<ChatHistory>();
            public List<string> SystemPrompts { get; set; } = new List<string>();
            public bool SaveChatHistory { get; set; } = true;
        }

        public class ChatHistory
        {
            public string Id { get; set; } = Guid.NewGuid().ToString();
            public string Title { get; set; } = "";
            public List<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
            public DateTime CreatedDate { get; set; } = DateTime.Now;
            public DateTime LastModified { get; set; } = DateTime.Now;
        }

        public class ChatMessage
        {
            public string Role { get; set; } = "user"; // user, assistant, system
            public string Content { get; set; } = "";
            public DateTime Timestamp { get; set; } = DateTime.Now;
        }

        // 通用设置
        public class GeneralSettings
        {
            public string Theme { get; set; } = "Light";
            public double WindowOpacity { get; set; } = 1.0;
            public bool AutoStart { get; set; } = false;
            public bool MinimizeOnStart { get; set; } = false;
            public bool ShowSplashScreen { get; set; } = true;
            public bool EnableNotifications { get; set; } = true;
            public bool SoundEffects { get; set; } = true;
            public string DefaultPage { get; set; } = "Home";
            public string Language { get; set; } = "zh-CN";
            public bool RememberLogin { get; set; } = true;
            public bool ClearCacheOnExit { get; set; } = false;
            public string LogLevel { get; set; } = "Info";
        }

        // 当前加载的数据
        private static UserData? _currentData;
        private static readonly object _lock = new object();

        /// <summary>
        /// 获取当前用户数据（单例模式）
        /// </summary>
        public static UserData Current
        {
            get
            {
                lock (_lock)
                {
                    if (_currentData == null)
                    {
                        Load();
                    }
                    return _currentData!;
                }
            }
        }

        /// <summary>
        /// 加载用户数据
        /// </summary>
        public static void Load()
        {
            try
            {
                lock (_lock)
                {
                    if (!Directory.Exists(AppDataPath))
                    {
                        Directory.CreateDirectory(AppDataPath);
                    }

                    if (File.Exists(UserDataFile))
                    {
                        string encryptedJson = File.ReadAllText(UserDataFile);
                        string json = Decrypt(encryptedJson);
                        _currentData = JsonSerializer.Deserialize<UserData>(json, new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        }) ?? new UserData();
                    }
                    else
                    {
                        _currentData = new UserData();
                        Save(); // 创建默认数据文件
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载用户数据失败: {ex.Message}");
                _currentData = new UserData();
            }
        }

        /// <summary>
        /// 保存用户数据
        /// </summary>
        public static void Save()
        {
            try
            {
                lock (_lock)
                {
                    if (_currentData == null)
                    {
                        _currentData = new UserData();
                    }

                    _currentData.LastSaved = DateTime.Now;
                    _currentData.Version = "26.9.7";

                    if (!Directory.Exists(AppDataPath))
                    {
                        Directory.CreateDirectory(AppDataPath);
                    }

                    string json = JsonSerializer.Serialize(_currentData, new JsonSerializerOptions
                    {
                        WriteIndented = true
                    });
                    string encryptedJson = Encrypt(json);
                    File.WriteAllText(UserDataFile, encryptedJson);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存用户数据失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 导出用户数据到指定路径
        /// </summary>
        public static bool Export(string path)
        {
            try
            {
                lock (_lock)
                {
                    if (_currentData == null)
                    {
                        Load();
                    }

                    string json = JsonSerializer.Serialize(_currentData, new JsonSerializerOptions
                    {
                        WriteIndented = true
                    });
                    File.WriteAllText(path, json);
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"导出用户数据失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 从指定路径导入用户数据
        /// </summary>
        public static bool Import(string path)
        {
            try
            {
                lock (_lock)
                {
                    if (!File.Exists(path))
                    {
                        return false;
                    }

                    string json = File.ReadAllText(path);
                    var data = JsonSerializer.Deserialize<UserData>(json, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    if (data != null)
                    {
                        _currentData = data;
                        Save();
                        return true;
                    }
                    return false;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"导入用户数据失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 清除所有用户数据
        /// </summary>
        public static void ClearAll()
        {
            try
            {
                lock (_lock)
                {
                    _currentData = new UserData();
                    Save();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"清除用户数据失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取数据文件路径
        /// </summary>
        public static string GetDataFilePath()
        {
            return UserDataFile;
        }

        /// <summary>
        /// 获取数据文件大小
        /// </summary>
        public static long GetDataFileSize()
        {
            try
            {
                if (File.Exists(UserDataFile))
                {
                    return new FileInfo(UserDataFile).Length;
                }
            }
            catch { }
            return 0;
        }

        /// <summary>
        /// 简单加密
        /// </summary>
        private static string Encrypt(string plainText)
        {
            try
            {
                byte[] keyBytes = Encoding.UTF8.GetBytes(EncryptionKey.PadRight(32).Substring(0, 32));
                byte[] ivBytes = Encoding.UTF8.GetBytes("TrashGo_IV_2024!".Substring(0, 16));

                using (Aes aes = Aes.Create())
                {
                    aes.Key = keyBytes;
                    aes.IV = ivBytes;

                    using (var encryptor = aes.CreateEncryptor())
                    {
                        byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
                        byte[] encryptedBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
                        return Convert.ToBase64String(encryptedBytes);
                    }
                }
            }
            catch
            {
                // 加密失败返回原文
                return plainText;
            }
        }

        /// <summary>
        /// 简单解密
        /// </summary>
        private static string Decrypt(string cipherText)
        {
            try
            {
                byte[] keyBytes = Encoding.UTF8.GetBytes(EncryptionKey.PadRight(32).Substring(0, 32));
                byte[] ivBytes = Encoding.UTF8.GetBytes("TrashGo_IV_2024!".Substring(0, 16));

                using (Aes aes = Aes.Create())
                {
                    aes.Key = keyBytes;
                    aes.IV = ivBytes;

                    using (var decryptor = aes.CreateDecryptor())
                    {
                        byte[] cipherBytes = Convert.FromBase64String(cipherText);
                        byte[] plainBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
                        return Encoding.UTF8.GetString(plainBytes);
                    }
                }
            }
            catch
            {
                // 解密失败返回原文（可能是未加密的旧数据）
                return cipherText;
            }
        }
    }
}
