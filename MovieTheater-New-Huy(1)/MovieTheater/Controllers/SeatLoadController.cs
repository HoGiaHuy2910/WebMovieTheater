using MovieTheater.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace MovieTheater.Controllers
{
    public class SeatLoadController : Controller
    {

        dbMovieTheaterDataContext db = new dbMovieTheaterDataContext();


        public ActionResult SeatSelection(int movieId)
        {
            if (Session["User"] == null || Session["User"].ToString() == "")
            {
                return RedirectToAction("Login", "User");
            }

            var cities = db.Cinemas.Select(c => c.City).Distinct().ToList();
            var logos = db.Cinemas.Select(c => c.CinemaLogo).Distinct().ToList(); // Logo đại diện thương hiệu

            // 🔍 Lấy thông tin phim
            var movie = db.Movies.FirstOrDefault(m => m.MovieID == movieId);

            // 🕒 Tìm suất chiếu gần nhất của phim
            var nearestShowtime = db.Showtimes
                .Where(s => s.MovieID == movieId && s.StartTime > DateTime.Now)
                .OrderBy(s => s.StartTime)
                .FirstOrDefault();

            var model = new SeatSelectionViewModel
            {
                SelectedMovieID = movieId,
                Cities = cities,
                CinemaLogos = logos,
                MovieName = movie?.MovieName,
                Genre = movie?.Genre,
                PosterURL = movie?.PosterURL,
                NearestShowtime = nearestShowtime?.StartTime,
                MovieDescription = movie?.Description,
                Duration = movie.Duration
            };

            return View(model);
        }




        public JsonResult GetCinemasByCity(string city, string logo, int movieId)
        {
            var cinemas = (from c in db.Cinemas
                           join r in db.Rooms on c.CinemaID equals r.CinemaID
                           join st in db.Showtimes on r.RoomID equals st.RoomID
                           where c.City == city && st.MovieID == movieId
                           select c).Distinct().ToList();

            // Nếu người dùng đã chọn logo
            if (!string.IsNullOrEmpty(logo))
            {
                // Normalize lại để khớp với DB
                logo = Url.Content(logo);
                cinemas = cinemas.Where(c => Url.Content(c.CinemaLogo) == logo).ToList();
            }

            // Trả về dữ liệu đã chuẩn hóa logo
            var result = cinemas.Select(c => new
            {
                c.CinemaID,
                c.CinemaName,
                CinemaLogo = Url.Content(c.CinemaLogo),
                c.AddressDetail,
                c.District,
                c.City,
                c.Latitude,
                c.Longitude
            }).ToList();


            return Json(result, JsonRequestBehavior.AllowGet);
        }




        public JsonResult GetShowtimesByCinema(int cinemaId, int movieId)
        {
            var now = DateTime.Now;

            var showtimes = (from st in db.Showtimes
                             join m in db.Movies on st.MovieID equals m.MovieID
                             join r in db.Rooms on st.RoomID equals r.RoomID
                             where r.CinemaID == cinemaId
                                   && st.MovieID == movieId
                                   && st.StartTime >= now
                             orderby st.StartTime
                             select new
                             {
                                 st.ShowtimeID,
                                 st.StartTime,
                                 st.EndTime,
                                 m.MovieName
                             })
                .ToList();

            return Json(showtimes, JsonRequestBehavior.AllowGet);
        }



        //public JsonResult GetSeatMap(int showtimeId)
        //{
        //    var showtime = db.Showtimes.FirstOrDefault(st => st.ShowtimeID == showtimeId);
        //    if (showtime == null) return Json(new { Seats = new List<object>() }, JsonRequestBehavior.AllowGet);

        //    var room = db.Rooms.FirstOrDefault(r => r.RoomID == showtime.RoomID);
        //    var cinema = db.Cinemas.FirstOrDefault(c => c.CinemaID == room.CinemaID);

        //    var seatMap = (from s in db.Seats
        //                   join sb in db.SeatBookings
        //                   on new { s.SeatID, ShowtimeID = showtimeId }
        //                   equals new { sb.SeatID, sb.ShowtimeID }
        //                   into gj
        //                   from subSeatBooking in gj.DefaultIfEmpty()
        //                   where s.RoomID == showtime.RoomID
        //                   select new
        //                   {
        //                       s.SeatID,
        //                       s.SeatRow,
        //                       s.SeatNumber,
        //                       s.SeatType,
        //                       s.Price,
        //                       ShowtimeID = showtimeId,
        //                       IsOccupied = subSeatBooking != null ? subSeatBooking.IsOccupied : false
        //                   }).ToList();

        //    return Json(new
        //    {
        //        Seats = seatMap,
        //        RoomName = room?.RoomName,
        //        CinemaName = cinema?.CinemaName
        //    }, JsonRequestBehavior.AllowGet);
        //}

        public JsonResult GetSeatMap(int showtimeId)
        {
            try
            {
                var showtime = db.Showtimes.FirstOrDefault(st => st.ShowtimeID == showtimeId);
                if (showtime == null)
                    return Json(new { error = true, message = "Showtime không tồn tại" }, JsonRequestBehavior.AllowGet);

                var room = db.Rooms.FirstOrDefault(r => r.RoomID == showtime.RoomID);
                var cinema = db.Cinemas.FirstOrDefault(c => c.CinemaID == room.CinemaID);

                var allSeats = db.Seats.Where(s => s.RoomID == room.RoomID).ToList();

                var bookedSeats = db.SeatBookings
                                    .Where(sb => sb.ShowtimeID == showtimeId)
                                    .ToDictionary(sb => sb.SeatID, sb => sb.IsOccupied);

                // ✅ Tạo từ điển ghế, mỗi key là "E1", "A10"...
                var seatDict = allSeats
                    .GroupBy(s => s.SeatRow + s.SeatNumber.ToString())
                    .ToDictionary(
                        g => g.Key,
                        g =>
                        {
                            var s = g.First(); // chỉ lấy 1 ghế nếu trùng key (ghế đôi)
                            return new
                            {
                                s.SeatID,
                                s.SeatRow,
                                s.SeatNumber,
                                s.SeatType,
                                s.Price,
                                IsOccupied = bookedSeats.ContainsKey(s.SeatID) ? bookedSeats[s.SeatID] : false
                            };
                        });

                // ✅ Parse Layout JSON
                var layout = new List<List<string>>();
                if (!string.IsNullOrEmpty(room.SeatLayout))
                {
                    layout = Newtonsoft.Json.JsonConvert.DeserializeObject<List<List<string>>>(room.SeatLayout);
                }

                return Json(new
                {
                    error = false,
                    Layout = layout,
                    Seats = seatDict,
                    RoomName = room.RoomName,
                    CinemaName = cinema.CinemaName
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = true,
                    message = ex.Message + (ex.InnerException != null ? " | " + ex.InnerException.Message : "")
                }, JsonRequestBehavior.AllowGet);
            }
        }






        // GET: SeatLoad
        //public ActionResult Index()
        //{
        //    var cities = db.Cinemas.Select(c => c.City).Distinct().ToList();
        //    ViewBag.Cities = cities;
        //    return View();
        //}
    }
}