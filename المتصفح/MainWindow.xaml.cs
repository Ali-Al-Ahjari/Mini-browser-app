using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using المتصفح.Models;
using المتصفح.Services;

namespace المتصفح
{
    /// <summary>
    /// المتصفح الحديث - النافذة الرئيسية
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly ObservableCollection<BrowserTab> _tabs;
        private readonly StorageService _storageService;
        private BrowserTab _currentTab;
        private string _homePage = "https://www.google.com";
        private string _searchEngine = "https://www.google.com/search?q=";

        public MainWindow()
        {
            InitializeComponent();
            _tabs = new ObservableCollection<BrowserTab>();
            _storageService = new StorageService();
            
            // تحميل الإعدادات
            LoadSettings();
            
            // إنشاء التبويب الأول
            CreateNewTab(_homePage);
        }

        #region إدارة التبويبات

        private async void CreateNewTab(string url = null)
        {
            try
            {
                var tab = new BrowserTab
                {
                    Url = url ?? _homePage,
                    Title = "جارِ التحميل..."
                };

                // إنشاء WebView2
                var webView = new WebView2
                {
                    DefaultBackgroundColor = System.Drawing.Color.FromArgb(30, 30, 30) // Dark gray background
                };
                webView.PreviewKeyDown += WebView_PreviewKeyDown;

                tab.WebView = webView;

                // ربط الأحداث
                webView.NavigationStarting += (s, e) => OnNavigationStarting(tab, e);
                webView.NavigationCompleted += (s, e) => OnNavigationCompleted(tab, e);
                webView.SourceChanged += (s, e) => OnSourceChanged(tab, e);
                webView.CoreWebView2InitializationCompleted += (s, e) => OnWebViewInitialized(tab, e);

                _tabs.Add(tab);
                RefreshTabsUI();
                SelectTab(tab);

                // تهيئة WebView2
                try
                {
                    await webView.EnsureCoreWebView2Async();
                    webView.Source = new Uri(NormalizeUrl(tab.Url));
                }
                catch (Exception ex)
                {
                    tab.Title = "تعذر فتح التبويب";
                    RefreshTabsUI();
                    MessageBox.Show($"خطأ في تهيئة WebView2: {ex.Message}\nتأكد من تثبيت WebView2 Runtime.", "خطأ", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"حدث خطأ غير متوقع أثناء إنشاء التبويب: {ex.Message}", "خطأ", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SelectTab(BrowserTab tab)
        {
            if (_currentTab != null)
            {
                _currentTab.IsSelected = false;
            }

            _currentTab = tab;
            _currentTab.IsSelected = true;

            // تحديث WebView المعروض
            WebViewContainer.Children.Clear();
            if (tab.WebView != null)
            {
                WebViewContainer.Children.Add(tab.WebView);
            }

            // تحديث شريط العنوان
            AddressBar.Text = tab.Url;

            // تحديث حالة أزرار التنقل
            UpdateNavigationButtons();

            // تحديث واجهة التبويبات
            RefreshTabsUI();
        }

        private void CloseTab(BrowserTab tab)
        {
            if (tab == null)
            {
                return;
            }

            if (_tabs.Count == 1)
            {
                // إذا كان هذا آخر تبويب، أعد استخدامه بدل الإغلاق لتجنب حالة قائمة فارغة
                tab.Title = "جارِ التحميل...";
                SelectTab(tab);
                Navigate(_homePage);
                return;
            }

            int index = _tabs.IndexOf(tab);
            _tabs.Remove(tab);
            
            // تنظيف WebView
            tab.WebView?.Dispose();

            // اختيار التبويب السابق أو التالي
            if (_tabs.Count == 0)
            {
                return;
            }

            if (tab == _currentTab)
            {
                int newIndex = Math.Min(index, _tabs.Count - 1);
                SelectTab(_tabs[newIndex]);
            }

            RefreshTabsUI();
        }

        private void RefreshTabsUI()
        {
            TabsPanel.Children.Clear();

            foreach (var tab in _tabs)
            {
                var tabBorder = CreateTabUI(tab);
                TabsPanel.Children.Add(tabBorder);
            }
        }

        private Border CreateTabUI(BrowserTab tab)
        {
            var border = new Border
            {
                Background = tab.IsSelected 
                    ? (Brush)FindResource("TabActiveBrush") 
                    : (Brush)FindResource("SecondaryBrush"),
                CornerRadius = new CornerRadius(8, 8, 0, 0),
                Margin = new Thickness(1, 0, 1, 0),
                Padding = new Thickness(12, 6, 8, 6),
                MinWidth = 120,
                MaxWidth = 240,
                Cursor = Cursors.Hand
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // عنوان التبويب
            var title = new TextBlock
            {
                Text = TruncateText(tab.Title, 20),
                Foreground = (Brush)FindResource("TextBrush"),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(title, 0);

            // زر الإغلاق
            var closeButton = new Button
            {
                Content = "✕",
                FontSize = 10,
                Width = 20,
                Height = 20,
                Background = Brushes.Transparent,
                Foreground = (Brush)FindResource("TextSecondaryBrush"),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 0, 0)
            };
            closeButton.Click += (s, e) =>
            {
                e.Handled = true;
                CloseTab(tab);
            };
            Grid.SetColumn(closeButton, 1);

            grid.Children.Add(title);
            grid.Children.Add(closeButton);
            border.Child = grid;

            // النقر على التبويب
            border.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ClickCount == 1)
                {
                    SelectTab(tab);
                }
            };

            // تأثير التمرير
            border.MouseEnter += (s, e) =>
            {
                if (!tab.IsSelected)
                {
                    border.Background = (Brush)FindResource("TabHoverBrush");
                }
            };
            border.MouseLeave += (s, e) =>
            {
                if (!tab.IsSelected)
                {
                    border.Background = (Brush)FindResource("SecondaryBrush");
                }
            };

            return border;
        }

        #endregion

        #region أحداث WebView2

        private void OnNavigationStarting(BrowserTab tab, CoreWebView2NavigationStartingEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                tab.IsLoading = true;
                LoadingIndicator.Visibility = Visibility.Visible;

                if (tab == _currentTab)
                {
                    AddressBar.Text = e.Uri;
                }
            });
        }

        private void OnNavigationCompleted(BrowserTab tab, CoreWebView2NavigationCompletedEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                tab.IsLoading = false;
                LoadingIndicator.Visibility = Visibility.Collapsed;

                // تحديث العنوان
                if (tab.WebView?.CoreWebView2 != null)
                {
                    tab.Title = tab.WebView.CoreWebView2.DocumentTitle;
                    if (string.IsNullOrEmpty(tab.Title))
                    {
                        tab.Title = tab.Url;
                    }
                }

                UpdateNavigationButtons();
                RefreshTabsUI();

                // إضافة إلى السجل
                if (e.IsSuccess && tab.WebView?.Source != null)
                {
                    _storageService.AddToHistory(new HistoryItem(tab.Title, tab.WebView.Source.ToString()));
                }
            });
        }

        private void OnSourceChanged(BrowserTab tab, CoreWebView2SourceChangedEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                if (tab.WebView != null)
                {
                    tab.Url = tab.WebView.Source?.ToString() ?? "";
                    if (tab == _currentTab)
                    {
                        AddressBar.Text = tab.Url;
                    }
                }
            });
        }

        private void OnWebViewInitialized(BrowserTab tab, CoreWebView2InitializationCompletedEventArgs e)
        {
            if (e.IsSuccess && tab.WebView?.CoreWebView2 != null)
            {
                // إعدادات إضافية
                tab.WebView.CoreWebView2.Settings.IsStatusBarEnabled = false;
            }
        }

        #endregion

        #region التنقل

        private void Navigate(string url)
        {
            if (_currentTab?.WebView != null)
            {
                try
                {
                    _currentTab.WebView.Source = new Uri(NormalizeUrl(url));
                }
                catch (Exception)
                {
                    // إذا فشل التحويل إلى URI، ابحث في Google
                    SearchWeb(url);
                }
            }
        }

        private void SearchWeb(string query)
        {
            string searchUrl = BuildSearchUrl(query);
            if (_currentTab?.WebView != null)
            {
                _currentTab.WebView.Source = new Uri(searchUrl);
            }
        }

        private string NormalizeUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return _homePage;

            url = url.Trim();

            // إذا كان رابطاً كاملاً
            if (url.StartsWith("http://") || url.StartsWith("https://"))
                return url;

            // إذا كان يبدو كرابط
            if (url.Contains(".") && !url.Contains(" "))
                return "https://" + url;

            // وإلا، ابحث عنه
            return BuildSearchUrl(url);
        }

        private string BuildSearchUrl(string query)
        {
            string encodedQuery = Uri.EscapeDataString(query ?? string.Empty);
            if (string.IsNullOrWhiteSpace(_searchEngine))
            {
                return $"https://www.google.com/search?q={encodedQuery}";
            }

            if (_searchEngine.Contains("{query}"))
            {
                return _searchEngine.Replace("{query}", encodedQuery);
            }

            return _searchEngine + encodedQuery;
        }

        private void UpdateNavigationButtons()
        {
            if (_currentTab?.WebView?.CoreWebView2 != null)
            {
                BackButton.IsEnabled = _currentTab.WebView.CanGoBack;
                ForwardButton.IsEnabled = _currentTab.WebView.CanGoForward;
            }
            else
            {
                BackButton.IsEnabled = false;
                ForwardButton.IsEnabled = false;
            }
        }

        #endregion

        #region معالجات الأحداث - أزرار التنقل

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentTab?.WebView?.CanGoBack == true)
            {
                _currentTab.WebView.GoBack();
            }
        }

        private void ForwardButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentTab?.WebView?.CanGoForward == true)
            {
                _currentTab.WebView.GoForward();
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            _currentTab?.WebView?.Reload();
        }

        private void HomeButton_Click(object sender, RoutedEventArgs e)
        {
            Navigate(_homePage);
            MainMenuPopup.IsOpen = false;
        }

        private void NewTab_Click(object sender, RoutedEventArgs e)
        {
            CreateNewTab(_homePage);
        }

        #endregion

        #region معالجات الأحداث - شريط العنوان

        private void AddressBar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter || e.Key == Key.Return)
            {
                Navigate(AddressBar.Text);
                e.Handled = true;
            }
        }

        private void AddressBar_GotFocus(object sender, RoutedEventArgs e)
        {
            AddressBar.SelectAll();
        }

        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            Navigate(AddressBar.Text);
        }

        #endregion

        #region معالجات الأحداث - المفضلة والسجل

        private void BookmarkButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentTab != null)
            {
                var bookmark = new BookmarkItem(_currentTab.Title, _currentTab.Url);
                _storageService.AddBookmark(bookmark);
                MessageBox.Show("تمت الإضافة إلى المفضلة!", "المفضلة", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void ShowBookmarks_Click(object sender, RoutedEventArgs e)
        {
            MainMenuPopup.IsOpen = false;
            LoadBookmarksUI();
            BookmarksPopup.IsOpen = true;
        }

        private void LoadBookmarksUI()
        {
            BookmarksList.Children.Clear();
            var bookmarks = _storageService.LoadBookmarks();

            if (bookmarks.Count == 0)
            {
                BookmarksList.Children.Add(new TextBlock
                {
                    Text = "لا توجد مفضلات",
                    Foreground = (Brush)FindResource("TextSecondaryBrush"),
                    Margin = new Thickness(12, 8, 12, 8)
                });
                return;
            }

            foreach (var bookmark in bookmarks.Take(20))
            {
                var btn = new Button
                {
                    Content = TruncateText(bookmark.Title, 30),
                    Tag = bookmark,
                    Style = (Style)FindResource("TransparentButtonStyle"),
                    HorizontalContentAlignment = HorizontalAlignment.Left
                };
                btn.Click += (s, e) =>
                {
                    Navigate(bookmark.Url);
                    BookmarksPopup.IsOpen = false;
                };
                BookmarksList.Children.Add(btn);
            }
        }

        private void HistoryButton_Click(object sender, RoutedEventArgs e)
        {
            LoadHistoryUI();
            HistoryPopup.IsOpen = true;
        }

        private void ShowHistory_Click(object sender, RoutedEventArgs e)
        {
            MainMenuPopup.IsOpen = false;
            LoadHistoryUI();
            HistoryPopup.IsOpen = true;
        }

        private void LoadHistoryUI()
        {
            HistoryList.Children.Clear();
            var history = _storageService.LoadHistory();

            if (history.Count == 0)
            {
                HistoryList.Children.Add(new TextBlock
                {
                    Text = "السجل فارغ",
                    Foreground = (Brush)FindResource("TextSecondaryBrush"),
                    Margin = new Thickness(12, 8, 12, 8)
                });
                return;
            }

            foreach (var item in history.Take(20))
            {
                var btn = new Button
                {
                    Content = TruncateText(item.Title, 35),
                    Tag = item,
                    Style = (Style)FindResource("TransparentButtonStyle"),
                    HorizontalContentAlignment = HorizontalAlignment.Left
                };
                btn.Click += (s, e) =>
                {
                    Navigate(item.Url);
                    HistoryPopup.IsOpen = false;
                };
                HistoryList.Children.Add(btn);
            }
        }

        private void ClearHistory_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("هل تريد مسح سجل التصفح؟", "تأكيد", 
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            
            if (result == MessageBoxResult.Yes)
            {
                _storageService.ClearHistory();
                LoadHistoryUI();
            }
        }

        #endregion

        #region معالجات الأحداث - القائمة والإعدادات

        private void MenuButton_Click(object sender, RoutedEventArgs e)
        {
            MainMenuPopup.IsOpen = !MainMenuPopup.IsOpen;
        }

        private void DownloadsButton_Click(object sender, RoutedEventArgs e)
        {
            // فتح مجلد التحميلات
            string downloadsPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "\\Downloads";
            System.Diagnostics.Process.Start("explorer.exe", downloadsPath);
        }

        private async void FindInPage_Click(object sender, RoutedEventArgs e)
        {
            await OpenFindInPageAsync();
        }

        private void CopyUrl_Click(object sender, RoutedEventArgs e)
        {
            MainMenuPopup.IsOpen = false;
            if (_currentTab != null)
            {
                Clipboard.SetText(_currentTab.Url);
                MessageBox.Show("تم نسخ الرابط!", "نسخ");
            }
        }

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            MainMenuPopup.IsOpen = false;

            var settings = _storageService.LoadSettings();
            string currentHomePage = ReadSettingString(settings, "HomePage", _homePage);
            string currentSearchEngine = ReadSettingString(settings, "SearchEngine", _searchEngine);

            string newHomePage = Prompt("الإعدادات", "الصفحة الرئيسية:", currentHomePage);
            if (newHomePage == null)
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(newHomePage))
            {
                _homePage = newHomePage.Trim();
                settings["HomePage"] = _homePage;
            }

            string newSearchEngine = Prompt("الإعدادات", "محرك البحث (ضع {query} أو ينتهي بـ =):", currentSearchEngine);
            if (newSearchEngine != null && !string.IsNullOrWhiteSpace(newSearchEngine))
            {
                _searchEngine = newSearchEngine.Trim();
                settings["SearchEngine"] = _searchEngine;
            }

            _storageService.SaveSettings(settings);
            MessageBox.Show("تم حفظ الإعدادات.", "الإعدادات", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        #endregion

        #region التحكم في النافذة

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                MaximizeButton_Click(sender, e);
            }
            else
            {
                DragMove();
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            if (WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
            }
            else
            {
                WindowState = WindowState.Maximized;
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            // تنظيف كل التبويبات
            foreach (var tab in _tabs)
            {
                tab.WebView?.Dispose();
            }
            Close();
        }

        #endregion

        #region اختصارات لوحة المفاتيح

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (HandleKeyboardShortcut(key, Keyboard.Modifiers))
            {
                e.Handled = true;
            }
        }

        private void WebView_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (HandleKeyboardShortcut(key, Keyboard.Modifiers))
            {
                e.Handled = true;
            }
        }

        private bool HandleKeyboardShortcut(Key key, ModifierKeys modifiers)
        {
            if (modifiers == ModifierKeys.Control && key == Key.T)
            {
                CreateNewTab(_homePage);
                return true;
            }

            if (modifiers == ModifierKeys.Control && key == Key.W)
            {
                if (_currentTab != null)
                {
                    CloseTab(_currentTab);
                }
                return true;
            }

            if (modifiers == ModifierKeys.Control && key == Key.L)
            {
                AddressBar.Focus();
                AddressBar.SelectAll();
                return true;
            }

            if (modifiers == ModifierKeys.Control && key == Key.D)
            {
                BookmarkButton_Click(this, new RoutedEventArgs());
                return true;
            }

            if (modifiers == ModifierKeys.Control && key == Key.H)
            {
                HistoryButton_Click(this, new RoutedEventArgs());
                return true;
            }

            if (modifiers == ModifierKeys.Control && key == Key.F)
            {
                _ = OpenFindInPageAsync();
                return true;
            }

            if (key == Key.F5)
            {
                RefreshButton_Click(this, new RoutedEventArgs());
                return true;
            }

            if (modifiers == ModifierKeys.Alt && key == Key.Left)
            {
                BackButton_Click(this, new RoutedEventArgs());
                return true;
            }

            if (modifiers == ModifierKeys.Alt && key == Key.Right)
            {
                ForwardButton_Click(this, new RoutedEventArgs());
                return true;
            }

            if (modifiers == ModifierKeys.Control && key == Key.Tab)
            {
                if (_tabs.Count == 0 || _currentTab == null)
                {
                    return true;
                }

                int currentIndex = _tabs.IndexOf(_currentTab);
                int nextIndex = (currentIndex + 1) % _tabs.Count;
                SelectTab(_tabs[nextIndex]);
                return true;
            }

            if (modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && key == Key.Tab)
            {
                if (_tabs.Count == 0 || _currentTab == null)
                {
                    return true;
                }

                int currentIndex = _tabs.IndexOf(_currentTab);
                int prevIndex = (currentIndex - 1 + _tabs.Count) % _tabs.Count;
                SelectTab(_tabs[prevIndex]);
                return true;
            }

            return false;
        }

        #endregion

        #region مساعدات

        private async Task OpenFindInPageAsync()
        {
            MainMenuPopup.IsOpen = false;

            if (_currentTab?.WebView == null)
            {
                return;
            }

            string query = Prompt("البحث في الصفحة", "أدخل كلمة البحث:");
            if (string.IsNullOrWhiteSpace(query))
            {
                return;
            }

            string script = $"window.find({JsonSerializer.Serialize(query)});";
            try
            {
                await _currentTab.WebView.ExecuteScriptAsync(script);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"تعذر البحث في الصفحة: {ex.Message}", "خطأ",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadSettings()
        {
            var settings = _storageService.LoadSettings();
            _homePage = ReadSettingString(settings, "HomePage", _homePage);
            _searchEngine = ReadSettingString(settings, "SearchEngine", _searchEngine);

            if (string.IsNullOrWhiteSpace(_homePage))
            {
                _homePage = "https://www.google.com";
            }

            if (string.IsNullOrWhiteSpace(_searchEngine))
            {
                _searchEngine = "https://www.google.com/search?q=";
            }
        }

        private string TruncateText(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (text.Length <= maxLength) return text;
            return text.Substring(0, maxLength - 3) + "...";
        }

        private string Prompt(string title, string message, string defaultValue = "")
        {
            var dialog = new Window
            {
                Title = title,
                Width = 420,
                Height = 180,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ResizeMode = ResizeMode.NoResize,
                WindowStyle = WindowStyle.ToolWindow,
                Owner = this,
                Background = (Brush)FindResource("PrimaryBrush"),
                Foreground = (Brush)FindResource("TextBrush")
            };

            var layout = new Grid { Margin = new Thickness(12) };
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var textBlock = new TextBlock
            {
                Text = message,
                Margin = new Thickness(0, 0, 0, 8)
            };

            var input = new TextBox
            {
                Text = defaultValue ?? string.Empty,
                Margin = new Thickness(0, 0, 0, 12)
            };
            input.Style = (Style)FindResource("AddressBarStyle");

            var buttonsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            var okButton = new Button
            {
                Content = "موافق",
                MinWidth = 80,
                Margin = new Thickness(0, 0, 8, 0),
                IsDefault = true
            };
            okButton.Style = (Style)FindResource("TransparentButtonStyle");

            var cancelButton = new Button
            {
                Content = "إلغاء",
                MinWidth = 80,
                IsCancel = true
            };
            cancelButton.Style = (Style)FindResource("TransparentButtonStyle");

            okButton.Click += (_, __) =>
            {
                dialog.DialogResult = true;
                dialog.Close();
            };
            cancelButton.Click += (_, __) =>
            {
                dialog.DialogResult = false;
                dialog.Close();
            };

            buttonsPanel.Children.Add(okButton);
            buttonsPanel.Children.Add(cancelButton);

            Grid.SetRow(textBlock, 0);
            Grid.SetRow(input, 1);
            Grid.SetRow(buttonsPanel, 2);
            layout.Children.Add(textBlock);
            layout.Children.Add(input);
            layout.Children.Add(buttonsPanel);

            dialog.Content = layout;
            bool? result = dialog.ShowDialog();
            return result == true ? input.Text : null;
        }

        private string ReadSettingString(Dictionary<string, object> settings, string key, string fallback)
        {
            if (settings == null || !settings.TryGetValue(key, out var value) || value == null)
            {
                return fallback;
            }

            if (value is string textValue)
            {
                return textValue;
            }

            if (value is JsonElement element && element.ValueKind == JsonValueKind.String)
            {
                return element.GetString();
            }

            return value.ToString();
        }

        #endregion
    }
}
