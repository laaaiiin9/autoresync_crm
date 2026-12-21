using System;
using System.Collections.Generic;

namespace AutoResync.DTOs.Platform
{
    public sealed class PagedResultDto<T>
    {
        private int _totalPages;

        public List<T> Items { get; set; }
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }

        public int TotalPages
        {
            get
            {
                if (_totalPages > 0) return _totalPages;
                if (TotalCount <= 0 || PageSize <= 0) return 1;
                return (int)Math.Ceiling((double)TotalCount / PageSize);
            }
            set { _totalPages = value; }
        }

        public bool HasPreviousPage
        {
            get { return PageNumber > 1; }
            set { }
        }

        public bool HasNextPage
        {
            get { return PageNumber < TotalPages; }
            set { }
        }
    }
}
