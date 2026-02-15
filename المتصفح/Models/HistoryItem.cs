using System;

namespace المتصفح.Models
{
    /// <summary>
    /// يمثل عنصر في سجل التصفح
    /// </summary>
    public class HistoryItem
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Url { get; set; }
        public DateTime VisitDate { get; set; }
        public string FaviconUrl { get; set; }

        public HistoryItem()
        {
            Id = Guid.NewGuid().ToString();
            VisitDate = DateTime.Now;
        }

        public HistoryItem(string title, string url) : this()
        {
            Title = title;
            Url = url;
        }
    }
}
