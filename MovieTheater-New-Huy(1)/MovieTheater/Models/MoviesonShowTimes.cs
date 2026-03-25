using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MovieTheater.Models
{
	public class MoviesonShowTimes
	{
        public int? ShowtimeID { get; set; }
        public int MovieID { get; set; }
        public string MovieName { get; set; }
        public string Genre { get; set; }
        public string PosterURL { get; set; }
        public DateTime? NearestShowtime { get; set; }
        public string Trailer { get; set; }
        public decimal? Rating { get; set; } // ✅ Thêm Rating để lọc Most Popular
        public int TicketCount { get; set; } // ✅ Thêm số lượng vé đặt để lọc Most Viewed
                                             // ✅ Thêm mới:
        public int Duration { get; set; }
        public string Description { get; set; }
    }
}