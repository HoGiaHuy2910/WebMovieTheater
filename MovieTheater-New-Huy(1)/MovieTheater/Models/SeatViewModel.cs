using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MovieTheater.Models
{
	public class SeatViewModel
	{
        public int SeatID { get; set; }
        public char SeatRow { get; set; }
        public int SeatNumber { get; set; }
        public int? CustomerID { get; set; }
        public string CustomerName { get; set; }
    }
}