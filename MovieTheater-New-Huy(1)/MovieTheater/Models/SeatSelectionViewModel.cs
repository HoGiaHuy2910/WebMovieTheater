using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MovieTheater.Models
{
    public class SeatSelectionViewModel
    {
        public List<string> Cities { get; set; }
        public List<string> CinemaLogos { get; set; }
        public int SelectedMovieID { get; set; }

        public string MovieName { get; set; }
        public string Genre { get; set; }
        public string PosterURL { get; set; }
        public DateTime? NearestShowtime { get; set; }
        public string MovieDescription { get; set; }
        public int Duration { get; set; }
    }
}