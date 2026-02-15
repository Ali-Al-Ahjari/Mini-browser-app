using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using المتصفح.Models;

namespace المتصفح.Services
{
    /// <summary>
    /// خدمة لحفظ واسترجاع بيانات المتصفح
    /// </summary>
    public class StorageService
    {
        private readonly string _dataPath;
        private readonly string _bookmarksFile;
        private readonly string _historyFile;
        private readonly string _settingsFile;

        public StorageService()
        {
            _dataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "المتصفح");
            _bookmarksFile = Path.Combine(_dataPath, "bookmarks.json");
            _historyFile = Path.Combine(_dataPath, "history.json");
            _settingsFile = Path.Combine(_dataPath, "settings.json");

            // إنشاء مجلد البيانات إذا لم يكن موجوداً
            if (!Directory.Exists(_dataPath))
            {
                Directory.CreateDirectory(_dataPath);
            }
        }

        #region المفضلة

        public List<BookmarkItem> LoadBookmarks()
        {
            try
            {
                if (File.Exists(_bookmarksFile))
                {
                    string json = File.ReadAllText(_bookmarksFile);
                    return JsonSerializer.Deserialize<List<BookmarkItem>>(json) ?? new List<BookmarkItem>();
                }
            }
            catch (Exception)
            {
                // في حالة حدوث خطأ، إرجاع قائمة فارغة
            }
            return new List<BookmarkItem>();
        }

        public void SaveBookmarks(List<BookmarkItem> bookmarks)
        {
            try
            {
                string json = JsonSerializer.Serialize(bookmarks, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_bookmarksFile, json);
            }
            catch (Exception)
            {
                // تجاهل أخطاء الحفظ
            }
        }

        public void AddBookmark(BookmarkItem bookmark)
        {
            var bookmarks = LoadBookmarks();
            bookmarks.Add(bookmark);
            SaveBookmarks(bookmarks);
        }

        public void RemoveBookmark(string id)
        {
            var bookmarks = LoadBookmarks();
            bookmarks.RemoveAll(b => b.Id == id);
            SaveBookmarks(bookmarks);
        }

        #endregion

        #region السجل

        public List<HistoryItem> LoadHistory()
        {
            try
            {
                if (File.Exists(_historyFile))
                {
                    string json = File.ReadAllText(_historyFile);
                    return JsonSerializer.Deserialize<List<HistoryItem>>(json) ?? new List<HistoryItem>();
                }
            }
            catch (Exception)
            {
                // في حالة حدوث خطأ، إرجاع قائمة فارغة
            }
            return new List<HistoryItem>();
        }

        public void SaveHistory(List<HistoryItem> history)
        {
            try
            {
                string json = JsonSerializer.Serialize(history, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_historyFile, json);
            }
            catch (Exception)
            {
                // تجاهل أخطاء الحفظ
            }
        }

        public void AddToHistory(HistoryItem item)
        {
            var history = LoadHistory();
            // إزالة التكرارات للرابط نفسه
            history.RemoveAll(h => h.Url == item.Url);
            history.Insert(0, item);
            // الاحتفاظ بآخر 1000 عنصر فقط
            if (history.Count > 1000)
            {
                history = history.GetRange(0, 1000);
            }
            SaveHistory(history);
        }

        public void ClearHistory()
        {
            SaveHistory(new List<HistoryItem>());
        }

        #endregion

        #region الإعدادات

        public Dictionary<string, object> LoadSettings()
        {
            try
            {
                if (File.Exists(_settingsFile))
                {
                    string json = File.ReadAllText(_settingsFile);
                    return JsonSerializer.Deserialize<Dictionary<string, object>>(json) ?? GetDefaultSettings();
                }
            }
            catch (Exception)
            {
                // في حالة حدوث خطأ، إرجاع الإعدادات الافتراضية
            }
            return GetDefaultSettings();
        }

        public void SaveSettings(Dictionary<string, object> settings)
        {
            try
            {
                string json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_settingsFile, json);
            }
            catch (Exception)
            {
                // تجاهل أخطاء الحفظ
            }
        }

        private Dictionary<string, object> GetDefaultSettings()
        {
            return new Dictionary<string, object>
            {
                { "HomePage", "https://www.google.com" },
                { "SearchEngine", "https://www.google.com/search?q=" },
                { "DarkMode", true },
                { "ShowBookmarksBar", true }
            };
        }

        #endregion
    }
}
