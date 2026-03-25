using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MovieTheater.Models
{
    public class TicketViewModel
    {
        public int TicketID { get; set; }
        public string SeatNumber { get; set; }
        public DateTime? BookingTime { get; set; }
        public decimal Price { get; set; }
        public string Status { get; set; }
    }

}