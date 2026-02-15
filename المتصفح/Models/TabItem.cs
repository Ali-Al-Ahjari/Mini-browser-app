using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Web.WebView2.Wpf;

namespace المتصفح.Models
{
    /// <summary>
    /// يمثل تبويب واحد في المتصفح
    /// </summary>
    public class BrowserTab : INotifyPropertyChanged
    {
        private string _id;
        private string _title;
        private string _url;
        private bool _isLoading;
        private bool _isSelected;
        private WebView2 _webView;

        public BrowserTab()
        {
            _id = Guid.NewGuid().ToString();
            _title = "تبويب جديد";
            _url = "https://www.google.com";
            _isLoading = false;
            _isSelected = false;
        }

        public string Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(); }
        }

        public string Title
        {
            get => _title;
            set { _title = value; OnPropertyChanged(); }
        }

        public string Url
        {
            get => _url;
            set { _url = value; OnPropertyChanged(); }
        }

        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(); }
        }

        public WebView2 WebView
        {
            get => _webView;
            set { _webView = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
