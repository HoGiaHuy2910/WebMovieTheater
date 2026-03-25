using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MovieTheater.Models
{
    public class TicketHistoryViewModel
    {
        public int TicketID { get; set; }
        public string MovieName { get; set; }
        public DateTime StartTime { get; set; }
        public string Seat { get; set; }
        public decimal Price { get; set; }
        public DateTime? BookingTime { get; set; }
        public string RoomName { get; set; }
        public string City { get; set; }
        public string District { get; set; }
        public string AddressDetail { get; set; }
        public string PaymentMethod { get; set; }
        public bool? Ispayment { get; set; }
        public string Status { get; set; } // OnUse, Expired, Canceled
        public int ShowtimeID { get; set; }
    }

}