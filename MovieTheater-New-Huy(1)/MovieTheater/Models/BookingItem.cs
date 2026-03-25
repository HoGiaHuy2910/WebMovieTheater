using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MovieTheater.Models
{
	public class BookingItem
	{
        public string MovieName { get; set; }
        public string Showtime { get; set; }
        public string Room { get; set; }
        public string Seat { get; set; }
    }
}