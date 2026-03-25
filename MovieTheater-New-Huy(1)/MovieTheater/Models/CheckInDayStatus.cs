using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MovieTheater.Models
{
	public class CheckInDayStatus
	{
        public int DayNumber { get; set; }
        public DateTime Date { get; set; }
        public bool IsToday { get; set; }
        public bool IsChecked { get; set; }
        public bool IsMissed { get; set; }
        public bool CanCheckIn { get; set; }
        public bool IsUpcoming { get; set; }
    }
}