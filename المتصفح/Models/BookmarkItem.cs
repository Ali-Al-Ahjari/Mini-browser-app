using System;

namespace المتصفح.Models
{
    /// <summary>
    /// يمثل عنصر في المفضلة
    /// </summary>
    public class BookmarkItem
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Url { get; set; }
        public DateTime DateAdded { get; set; }
        public string FaviconUrl { get; set; }

        public BookmarkItem()
        {
            Id = Guid.NewGuid().ToString();
            DateAdded = DateTime.Now;
        }

        public BookmarkItem(string title, string url) : this()
        {
            Title = title;
            Url = url;
        }
    }
}
