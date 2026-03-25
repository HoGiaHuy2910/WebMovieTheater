using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace MovieTheater.Models
{
    public class Cart
    {
        dbMovieTheaterDataContext db = new dbMovieTheaterDataContext();

        public int ShowtimeId { get; set; }

        [Display(Name = "Movie Name")]
        public string MovieName { get; set; }

        [Display(Name = "Start Time")]
        public DateTime StartTime { get; set; }

        [Display(Name = "End Time")]
        public DateTime EndTime { get; set; }

        [Display(Name = "Price")]
        public decimal Price { get; set; }

        [Display(Name = "City")]
        public string City { get; set; }

        [Display(Name = "District")]
        public string District { get; set; }

        [Display(Name = "Address Details")]
        public string AddressDetails { get; set; }

        [Display(Name = "Seat ID")]
        public int SeatId { get; set; }

        [Display(Name = "Seat Row")]
        public char Row { get; set; }

        [Display(Name = "Seat Number")]
        public int SeatNumber { get; set; }


        [Display(Name = "Room ID")]
        public int RoomId { get; set; }

        [Display(Name = "Quantity")]
        public int Quantity { get; set; }

        // Tổng = giá ghế vì mỗi seat 1 lần
        [Display(Name = "Total")]
        public decimal Total => Price;

        // Constructor lấy dữ liệu từ ShowtimeID và SeatID
        public Cart(int showtimeId, int seatId)
        {
            ShowtimeId = showtimeId;
            SeatId = seatId;

            var showtime = db.Showtimes.SingleOrDefault(s => s.ShowtimeID == showtimeId);
            var seat = db.Seats.SingleOrDefault(s => s.SeatID == seatId);

            if (showtime != null && seat != null)
            {
                MovieName = showtime.Movie.MovieName;
                StartTime = showtime.StartTime;
                EndTime = showtime.EndTime;
                Price = seat.Price;
                City = showtime.Room.Cinema.City;
                District = showtime.Room.Cinema.District;
                AddressDetails = showtime.Room.Cinema.AddressDetail;
                RoomId = showtime.Room.RoomID;
                Quantity = 1;
                Row = seat.SeatRow;
                SeatNumber = seat.SeatNumber;
            }
        }

        // Constructor mặc định
        public Cart() { }
    }

}
