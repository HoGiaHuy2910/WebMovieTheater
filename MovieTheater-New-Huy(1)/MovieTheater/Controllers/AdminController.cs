using MovieTheater.Models;
using Newtonsoft.Json;
using PagedList;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace MovieTheater.Controllers
{
    public class AdminController : Controller
    {
        dbMovieTheaterDataContext db = new dbMovieTheaterDataContext();

        public ActionResult Statistics(int pageShowtime = 1, int pageMovie = 1, int pageRoom = 1,int pageCinema = 1 , int pageSeat = 1, string statType = "showtime")
        {
            
            // Lấy thông tin người dùng từ session
            var user = Session["User"] as Customer;

            // Kiểm tra xem người dùng có đăng nhập hay không
            if (user == null)
            {
                return RedirectToAction("Login", "User");  // Nếu người dùng chưa đăng nhập, chuyển đến trang đăng nhập
            }

            // Kiểm tra tên người dùng có chứa "/admin" không
            if (user.role != "admin")
            {
                return RedirectToAction("HomeCarousel", "Home");
            }

            int pageSize = 5;
            var showtimes = db.Showtimes.OrderBy(s => s.StartTime).ToPagedList(pageShowtime, pageSize);
            var movies = db.Movies.OrderBy(m => m.MovieName).ToPagedList(pageMovie, pageSize);
            var rooms = db.Rooms.OrderBy(r => r.RoomName).ToPagedList(pageRoom, pageSize);
            var cinemas = db.Cinemas.OrderBy(r => r.CinemaName).ToPagedList(pageCinema, pageSize);

            // Thống kê ghế
            int totalSeats = db.Seats.Count();
            int occupiedSeats = db.SeatBookings.Count(sb => sb.IsOccupied);
            int availableSeats = totalSeats - occupiedSeats;

            ViewBag.Showtimes = showtimes;
            ViewBag.Movies = movies;
            ViewBag.Rooms = rooms;
            ViewBag.Cinemas = cinemas;
            ViewBag.CurrentShowtimePage = pageShowtime;
            ViewBag.CurrentMoviePage = pageMovie;
            ViewBag.CurrentRoomPage = pageRoom;
            ViewBag.CurrentCinemaPage = pageCinema;
            ViewBag.StatType = statType;

            // Truyền thống kê ghế sang view
            ViewBag.TotalSeats = totalSeats;
            ViewBag.OccupiedSeats = occupiedSeats;
            ViewBag.AvailableSeats = availableSeats;

            System.Diagnostics.Debug.WriteLine("TotalSeats: " + totalSeats);
            System.Diagnostics.Debug.WriteLine("OccupiedSeats: " + occupiedSeats);
            System.Diagnostics.Debug.WriteLine("AvailableSeats: " + availableSeats);

            if (statType == "seat")
            {
                var seats = db.Seats
            .OrderBy(s => s.RoomID)
            .ThenBy(s => s.SeatRow)
            .ThenBy(s => s.SeatNumber)
            .ToPagedList(pageSeat, pageSize); // ← PHẢI gọi ToPagedList
                ViewBag.SeatList = seats;
            }

            return View();
        }


        public ActionResult ManageTickets(int showtimeId)
        {
            var ticketHistoryQuery = (from t in db.Tickets
                                      join st in db.Showtimes on t.ShowtimeID equals st.ShowtimeID
                                      join m in db.Movies on st.MovieID equals m.MovieID
                                      join r in db.Rooms on st.RoomID equals r.RoomID
                                      join c in db.Cinemas on r.CinemaID equals c.CinemaID
                                      join trans in db.Transactions on t.TransactionID equals trans.TransactionID
                                      where st.ShowtimeID == showtimeId
                                      select new
                                      {
                                          Ticket = t,
                                          Showtime = st,
                                          Movie = m,
                                          Room = r,
                                          Cinema = c,
                                          Transaction = trans
                                      })
                          .GroupBy(x => x.Ticket.SeatID) // group by seat
                          .Select(g => g.FirstOrDefault()) // select 1 vé duy nhất mỗi ghế
                          .Select(x => new TicketHistoryViewModel
                          {
                              TicketID = x.Ticket.TicketID,
                              MovieName = x.Movie.MovieName,
                              StartTime = x.Showtime.StartTime,
                              Seat = x.Ticket.Seat.SeatRow + " " + x.Ticket.Seat.SeatNumber,
                              Price = x.Ticket.Price,
                              BookingTime = x.Ticket.BookingTime,
                              RoomName = x.Room.RoomName,
                              City = x.Cinema.City,
                              District = x.Cinema.District,
                              AddressDetail = x.Cinema.AddressDetail,
                              PaymentMethod = x.Transaction.PaymentMethod,
                              Ispayment = x.Transaction.IsPayment,
                              Status = (x.Showtime.StartTime > DateTime.Now) ? "OnUse" : "Expired"
                          });


            ViewBag.ShowtimeID = showtimeId;
            return View(ticketHistoryQuery);
        }

        [HttpPost]
        public ActionResult TogglePaymentStatus(int ticketId)
        {
            var ticket = db.Tickets.FirstOrDefault(t => t.TicketID == ticketId);

            if (ticket == null)
            {
                return RedirectToAction("ManageTickets", "Admin", new { showtimeId = ticketId }); // Điều hướng nếu vé không tồn tại
            }

            var transaction = db.Transactions.FirstOrDefault(t => t.TransactionID == ticket.TransactionID);

            if (transaction != null)
            {
                transaction.IsPayment = true;
                db.SubmitChanges();
                return RedirectToAction("ManageTickets", "Admin", new { showtimeId = ticketId }); // Điều hướng đến trang chi tiết vé
            }
            else
            {
                return RedirectToAction("ManageTickets", "Admin", new { showtimeId = ticketId }); // Điều hướng nếu giao dịch không tồn tại
            }
        }

        public ActionResult Index(int? size, int? page)
        {

            // Lấy thông tin người dùng từ session
            var user = Session["User"] as Customer;

            // Kiểm tra xem người dùng có đăng nhập hay không
            if (user == null)
            {
                return RedirectToAction("Login", "User");  // Nếu người dùng chưa đăng nhập, chuyển đến trang đăng nhập
            }

            // Kiểm tra tên người dùng có chứa "/admin" không
            if (user.role == "admin")
            {

                // Dropdown chọn số lượng hiển thị

                List<SelectListItem> items = new List<SelectListItem>
    {
        new SelectListItem { Text = "3", Value = "3" },
        new SelectListItem { Text = "6", Value = "6" },
        new SelectListItem { Text = "12", Value = "12" },
        new SelectListItem { Text = "24", Value = "24" },
        new SelectListItem { Text = "48", Value = "48" }
    };
                foreach (var item in items)
                {
                    if (item.Value == size.ToString())
                        item.Selected = true;
                }

                ViewBag.size = items;
                ViewBag.currentSize = size;
                if (page == null) page = 1;

                int pageSize = (size ?? 3);
                int pageNum = page ?? 1;

                var movieList = db.Movies
                    .Where(m => m.Showtimes.Any(s => s.StartTime > DateTime.Now))
                    .Select(m => new MoviesonShowTimes
                    {
                        MovieID = m.MovieID,
                        MovieName = m.MovieName,
                        Genre = m.Genre,
                        PosterURL = m.PosterURL,
                        ShowtimeID = m.Showtimes
                            .Where(s => s.StartTime > DateTime.Now)
                            .OrderBy(s => s.StartTime)
                            .Select(s => s.ShowtimeID)
                            .FirstOrDefault(),
                        NearestShowtime = m.Showtimes
                            .Where(s => s.StartTime > DateTime.Now)
                            .OrderBy(s => s.StartTime)
                            .Select(s => s.StartTime)
                            .FirstOrDefault(),
                        Trailer = m.Trailer
                    })
                    .GroupBy(m => m.MovieID)               // ✅ Chặn trùng MovieID tại đây
                    .Select(g => g.FirstOrDefault())       // ✅ Lấy duy nhất 1 bản ghi
                    .OrderBy(m => m.NearestShowtime)
                    .ToList();

                return View(movieList.ToPagedList(pageNum, pageSize));
            }else
                return RedirectToAction("Home", "Home");
        }

        public string ProcessUpload(HttpPostedFileBase file)
        {
            if (file == null)
            {
                return "";
            }

            file.SaveAs(Server.MapPath("~/Content/images/" + file.FileName));
            return "/Content/images/" + file.FileName;
        }

        // GET: Edit Showtime
        public ActionResult Edit(int Showtimeid)
        {
            var showtime = db.Showtimes.FirstOrDefault(s => s.ShowtimeID == Showtimeid);
            if (showtime == null)
            {
                return HttpNotFound();
            }
            return View(showtime);
        }

        // POST: Edit Showtime
        [HttpPost]
        public ActionResult Edit(int Showtimeid, FormCollection collection)
        {
            var showtime = db.Showtimes.FirstOrDefault(s => s.ShowtimeID == Showtimeid);
            if (showtime == null)
            {
                return HttpNotFound();
            }

            try
            {
                // Lấy dữ liệu từ form
                var movieID = Convert.ToInt32(collection["MovieID"]);
                var roomID = Convert.ToInt32(collection["RoomID"]);
                var startTime = Convert.ToDateTime(collection["StartTime"]);
                var endTime = Convert.ToDateTime(collection["EndTime"]);

                // Kiểm tra thời gian hợp lệ
                if (startTime >= endTime)
                {
                    ViewData["Error"] = "End Time must be greater than Start Time!";
                }
                else
                {
                    // Cập nhật lại showtime
                    showtime.MovieID = movieID;
                    showtime.RoomID = roomID;
                    showtime.StartTime = startTime;
                    showtime.EndTime = endTime;

                    // Lưu thay đổi vào DB
                    db.SubmitChanges();

                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                ViewData["Error"] = "Error: " + ex.Message;
            }

            return View(showtime);
        }

        public ActionResult Create()
        {
            // Load danh sách thương hiệu (logo) duy nhất
            ViewBag.Brands = db.Cinemas
                              .Select(c => c.CinemaLogo)
                              .Distinct()
                              .ToList();

            // Load danh sách rạp đầy đủ (có thể lọc client-side hoặc server-side)
            ViewBag.Cinemas = db.Cinemas.ToList();

            // Load danh sách phòng (mặc định nếu chưa chọn rạp)
            ViewBag.Rooms = new SelectList(db.Rooms, "RoomID", "RoomName");

            // Trả về toàn bộ phim (gồm cả Poster + Duration)
            var movies = db.Movies.ToList();
            ViewBag.MoviesWithDuration = movies;

            return View();
        }

        [HttpPost]
        public ActionResult Create(FormCollection collection, Showtime showtime)
        {
            var E_roomID = Convert.ToInt32(collection["RoomID"]);
            var E_movieID = Convert.ToInt32(collection["MovieID"]);
            var E_startTime = Convert.ToDateTime(collection["StartTime"]);
            var E_endTime = Convert.ToDateTime(collection["EndTime"]);

            if (E_startTime >= E_endTime)
            {
                ViewData["Error"] = "Giờ kết thúc phải lớn hơn giờ bắt đầu.";
                return this.Create();
            }

            if (E_startTime == DateTime.MinValue || E_endTime == DateTime.MinValue)
            {
                ViewData["Error"] = "Start time and End time cannot be empty!";
            }
            else
            {
                showtime.RoomID = E_roomID;
                showtime.MovieID = E_movieID;
                showtime.StartTime = E_startTime;
                showtime.EndTime = E_endTime;

                db.Showtimes.InsertOnSubmit(showtime);
                db.SubmitChanges();

                return this.Create();
            }

            return this.Create();
        }

        public JsonResult GetRoomsByCinema(int cinemaId)
        {
            var rooms = db.Rooms
                          .Where(r => r.CinemaID == cinemaId)
                          .Select(r => new { r.RoomID, r.RoomName })
                          .ToList();

            return Json(rooms, JsonRequestBehavior.AllowGet);
        }

        public JsonResult CheckTimeConflict(int roomId, DateTime startTime)
        {
            var existShow = db.Showtimes
                .Where(s => s.RoomID == roomId &&
                            startTime >= s.StartTime &&
                            startTime < s.EndTime)
                .FirstOrDefault();

            if (existShow != null)
            {
                return Json(new
                {
                    hasConflict = true,
                    ExistStart = existShow.StartTime.ToString("HH:mm dd/MM"),
                    ExistEnd = existShow.EndTime.ToString("HH:mm dd/MM")
                }, JsonRequestBehavior.AllowGet);
            }

            return Json(new { hasConflict = false }, JsonRequestBehavior.AllowGet);
        }

        // GET: Edit Movie
        public ActionResult EditMovie(int MovieID)
        {
            var movie = db.Movies.FirstOrDefault(m => m.MovieID == MovieID);
            if (movie == null)
            {
                return HttpNotFound();
            }
            return View(movie);
        }

        // POST: Edit Movie
        [HttpPost]
        public ActionResult EditMovie(int MovieID, FormCollection collection)
        {
            var movie = db.Movies.FirstOrDefault(m => m.MovieID == MovieID);
            if (movie == null)
            {
                return HttpNotFound();
            }

            try
            {
                // Lấy dữ liệu từ form
                var movieName = collection["MovieName"];
                var genre = collection["Genre"];
                var duration = Convert.ToInt32(collection["Duration"]);
                var releaseDate = Convert.ToDateTime(collection["ReleaseDate"]);

                if (string.IsNullOrEmpty(movieName))
                {
                    ViewData["Error"] = "Movie Name cannot be empty!";
                }
                else
                {
                    // Gán lại giá trị
                    movie.MovieName = movieName;
                    movie.Genre = genre;
                    movie.Duration = duration;
                    movie.ReleaseDate = releaseDate;

                    UpdateModel(movie);
                    db.SubmitChanges();

                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                ViewData["Error"] = "Error: " + ex.Message;
            }

            return View(movie);
        }

        public ActionResult CreateMovie()
        {
            // Lấy danh sách thể loại duy nhất từ bảng Movie
            var genres = db.Movies.Select(m => m.Genre).Distinct().ToList();

            ViewBag.Genres = genres;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateMovie(Movie movie)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    db.Movies.InsertOnSubmit(movie);
                    db.SubmitChanges();
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    // Có thể log lỗi hoặc gán ViewBag.Error để hiển thị
                    ModelState.AddModelError("", "Đã xảy ra lỗi khi lưu phim: " + ex.Message);
                }
            }

            return View(movie);
        }

        // GET: Edit Room
        public ActionResult EditRoom(int RoomID)
        {
            var room = db.Rooms.FirstOrDefault(r => r.RoomID == RoomID);
            if (room == null)
            {
                return HttpNotFound();
            }
            return View(room);
        }

        // POST: Edit Room
        [HttpPost]
        public ActionResult EditRoom(int RoomID, FormCollection collection)
        {
            var room = db.Rooms.FirstOrDefault(r => r.RoomID == RoomID);
            if (room == null)
            {
                return HttpNotFound();
            }

            try
            {
                // Lấy dữ liệu từ form
                var roomName = collection["RoomName"];
                var seatCapacity = Convert.ToInt32(collection["SeatCapacity"]);

                if (string.IsNullOrEmpty(roomName))
                {
                    ViewData["Error"] = "Room Name cannot be empty!";
                }
                else
                {
                    // Gán lại giá trị
                    room.RoomName = roomName;
                    room.SeatCapacity = seatCapacity;

                    UpdateModel(room);
                    db.SubmitChanges();

                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                ViewData["Error"] = "Error: " + ex.Message;
            }

            return View(room);
        }

        public ActionResult DeleteMovie(int MovieID)
        {
            var D_movie = db.Movies.First(m => m.MovieID == MovieID);
            return View(D_movie);
        }

        [HttpPost]
        public ActionResult DeleteMovie(int MovieID, FormCollection collection)
        {
            var D_movie = db.Movies.First(m => m.MovieID == MovieID);
            db.Movies.DeleteOnSubmit(D_movie);
            db.SubmitChanges();
            return RedirectToAction("Index");
        }

        public ActionResult DeleteShowtime(int Showtimeid)
        {
            var D_showtime = db.Showtimes.First(s => s.ShowtimeID == Showtimeid);
            return View(D_showtime);
        }

        [HttpPost]
        public ActionResult DeleteShowtime(int Showtimeid, FormCollection collection)
        {
            var D_showtime = db.Showtimes.First(s => s.ShowtimeID == Showtimeid);
            db.Showtimes.DeleteOnSubmit(D_showtime);
            db.SubmitChanges();
            return RedirectToAction("Index");
        }

        // GET: Hiển thị trang xác nhận xóa
        public ActionResult DeleteCinema(int cinemaId)
        {
            var cinema = db.Cinemas.FirstOrDefault(c => c.CinemaID == cinemaId);
            if (cinema == null)
            {
                return HttpNotFound();
            }
            return View(cinema);
        }

        // POST: Xóa cinema sau khi xác nhận
        [HttpPost]
        public ActionResult DeleteCinema(int cinemaId, FormCollection collection)
        {
            var cinema = db.Cinemas.FirstOrDefault(c => c.CinemaID == cinemaId);
            if (cinema != null)
            {
                db.Cinemas.DeleteOnSubmit(cinema);
                db.SubmitChanges();
            }
            return RedirectToAction("Index");
        }

        [HttpGet]
        public ActionResult GetSeatMapView(int showtimeId)
        {
            var showtime = db.Showtimes.FirstOrDefault(st => st.ShowtimeID == showtimeId);
            if (showtime == null)
            {
                return HttpNotFound("Suất chiếu không tồn tại.");
            }

            var room = db.Rooms.FirstOrDefault(r => r.RoomID == showtime.RoomID);
            var cinema = db.Cinemas.FirstOrDefault(c => c.CinemaID == room.CinemaID);

            ViewBag.CinemaName = cinema?.CinemaName;
            ViewBag.RoomName = room?.RoomName;
            ViewBag.StartDate = showtime.StartTime.ToString("dd/MM/yyyy");
            ViewBag.StartTime = showtime.StartTime.ToString("HH:mm");
            ViewBag.ShowtimeId = showtimeId;

            return View("GetSeatMap", showtimeId); // không cần truyền model nếu đã dùng ViewBag
        }

        [HttpGet]
        public JsonResult GetSeatMapData(int showtimeId)
        {
            var showtime = db.Showtimes.FirstOrDefault(st => st.ShowtimeID == showtimeId);
            if (showtime == null)
                return Json(new { Seats = new List<object>() }, JsonRequestBehavior.AllowGet);

            var seatMap = (from s in db.Seats
                           join sb in db.SeatBookings
                           on new { s.SeatID, ShowtimeID = showtimeId }
                           equals new { sb.SeatID, sb.ShowtimeID }
                           into gj
                           from subSeatBooking in gj.DefaultIfEmpty()
                           where s.RoomID == showtime.RoomID
                           select new
                           {
                               s.SeatID,
                               s.SeatRow,
                               s.SeatNumber,
                               s.SeatType,
                               s.Price,
                               ShowtimeID = showtimeId,
                               IsOccupied = subSeatBooking != null && subSeatBooking.IsOccupied
                           }).OrderBy(s => s.SeatRow).ThenBy(s => s.SeatNumber).ToList();

            return Json(new
            {
                Seats = seatMap
            }, JsonRequestBehavior.AllowGet);
        }

        // GET: Admin/CreateCinema
        public ActionResult CreateCinema()
        {
            ViewBag.Logos = db.Cinemas.Select(c => c.CinemaLogo).Distinct().ToList();
            ViewBag.Brands = db.Cinemas
                .Select(c => System.IO.Path.GetFileNameWithoutExtension(c.CinemaLogo))
                .Distinct()
                .ToList();
            ViewBag.Cities = db.Cinemas.Select(c => c.City).Distinct().ToList();
            ViewBag.Districts = db.Cinemas.Select(c => c.District).Distinct().ToList();

            return View();
        }

        // POST: Admin/CreateCinema
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateCinema(Cinema cinema, string selectedLogo, HttpPostedFileBase newLogoFile)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    if (selectedLogo == "new" && newLogoFile != null && newLogoFile.ContentLength > 0)
                    {
                        cinema.CinemaLogo = ProcessUpload(newLogoFile); // Gọi hàm bạn đã viết
                    }
                    else
                    {
                        cinema.CinemaLogo = selectedLogo;
                    }

                    db.Cinemas.InsertOnSubmit(cinema);
                    db.SubmitChanges();

                    return RedirectToAction("Statistics");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Đã xảy ra lỗi khi thêm rạp: " + ex.Message);
                }
            }

            // Load lại logo khi có lỗi
            ViewBag.Logos = db.Cinemas.Select(c => c.CinemaLogo).Distinct().ToList();
            return View(cinema);
        }

        public ActionResult EditCinema(int id)
        {
            var cinema = db.Cinemas.FirstOrDefault(c => c.CinemaID == id);
            if (cinema == null)
            {
                return HttpNotFound();
            }

            var logos = db.Cinemas.Select(c => c.CinemaLogo).Distinct().ToList();
            var cities = db.Cinemas.Select(c => c.City).Distinct().ToList();
            var districts = db.Cinemas.Select(c => c.District).Distinct().ToList();

            ViewBag.Logos = logos;
            ViewBag.Cities = cities;
            ViewBag.Districts = districts;

            return View(cinema);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditCinema(Cinema cinema, string selectedLogo, HttpPostedFileBase newLogoFile)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Lấy dữ liệu rạp gốc từ DB
                    var existing = db.Cinemas.FirstOrDefault(c => c.CinemaID == cinema.CinemaID);
                    if (existing == null)
                        return HttpNotFound();

                    // Xử lý logo
                    if (selectedLogo == "new" && newLogoFile != null)
                    {
                        string path = ProcessUpload(newLogoFile);
                        existing.CinemaLogo = path;
                    }
                    else if (!string.IsNullOrEmpty(selectedLogo) && selectedLogo != "new")
                    {
                        existing.CinemaLogo = selectedLogo;
                    }

                    // Cập nhật các trường khác
                    existing.CinemaName = cinema.CinemaName;
                    existing.City = cinema.City;
                    existing.District = cinema.District;
                    existing.AddressDetail = cinema.AddressDetail;
                    existing.Latitude = cinema.Latitude;
                    existing.Longitude = cinema.Longitude;

                    db.SubmitChanges();
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi cập nhật rạp: " + ex.Message);
                }
            }

            // Nếu ModelState không hợp lệ hoặc có lỗi, load lại ViewBag
            ViewBag.Logos = db.Cinemas.Select(c => c.CinemaLogo).Distinct().ToList();
            ViewBag.Cities = db.Cinemas.Select(c => c.City).Distinct().ToList();
            ViewBag.Districts = db.Cinemas.Select(c => c.District).Distinct().ToList();

            return View(cinema);
        }

        public ActionResult EditLayout(int roomId)
        {
            var room = db.Rooms.FirstOrDefault(r => r.RoomID == roomId);
            if (room == null)
                return HttpNotFound();

            int seatCapacity = room.SeatCapacity;

            // 👉 Nếu layout đã có, dùng lại (sẽ được điều chỉnh bên dưới)
            var layout = new List<List<string>>();
            if (!string.IsNullOrEmpty(room.SeatLayout))
            {
                layout = JsonConvert.DeserializeObject<List<List<string>>>(room.SeatLayout);
            }

            // 👉 Tính kích thước vuông tối thiểu (√capacity làm tròn lên)
            int side = (int)Math.Ceiling(Math.Sqrt(seatCapacity));

            // 👉 Mở rộng layout thành ma trận vuông (side x side)
            for (int i = 0; i < side; i++)
            {
                if (i >= layout.Count)
                {
                    layout.Add(new List<string>());
                }

                var row = layout[i];

                while (row.Count < side)
                {
                    row.Add("null");
                }
            }

            // 👉 Load các ghế thực tế
            var seats = db.Seats
                            .Where(s => s.RoomID == roomId)
                            .Select(s => new
                            {
                                Code = s.SeatRow + s.SeatNumber.ToString(),
                                s.SeatType
                            }).ToList();

            var seatTypeMap = seats
                .GroupBy(s => s.Code)
                .ToDictionary(g => g.Key, g => g.First().SeatType);

            var usedCodes = layout
                            .SelectMany(row => row)
                            .Where(code => !string.IsNullOrEmpty(code) && code != "null")
                            .Distinct()
                            .ToList();

            var allSeatCodes = seats.Select(s => s.Code).ToList();
            var unusedSeats = allSeatCodes.Except(usedCodes).ToList();

            ViewBag.UnusedSeats = unusedSeats;


            // 👉 Truyền ViewBag
            ViewBag.Room = room;
            ViewBag.SeatLayout = layout;
            ViewBag.Capacity = seatCapacity;
            ViewBag.SeatTypeMap = seatTypeMap;

            return View();
        }

        [HttpPost]
        public ActionResult SaveLayout(int roomId, string layoutJson)
        {
            var room = db.Rooms.FirstOrDefault(r => r.RoomID == roomId);
            if (room == null)
                return Json(new { success = false });

            room.SeatLayout = layoutJson;
            db.SubmitChanges();

            // ✅ Cách đơn giản: redirect lại EditLayout để cập nhật UI
            return Json(new { success = true, redirectUrl = Url.Action("EditLayout", "Admin", new { roomId }) });
        }

        // GET: Admin/EditSeat
        public ActionResult EditSeat(int id)
        {
            var seat = db.Seats.FirstOrDefault(s => s.SeatID == id);
            if (seat == null) return HttpNotFound();
            return View(seat);
        }

        // POST: Admin/EditSeat
        [HttpPost]
        public ActionResult EditSeat(Seat seat)
        {
            var existing = db.Seats.FirstOrDefault(s => s.SeatID == seat.SeatID);
            if (existing == null) return HttpNotFound();
            if (ModelState.IsValid)
            {
                existing.Price = seat.Price;
                db.SubmitChanges();
                return RedirectToAction("Statistics", new { statType = "seat" });
            }
            return View(seat);
        }

        // GET: Admin/AddSeat
        public ActionResult AddSeat()
        {
            return View();
        }

        // POST: Admin/AddSeat
        [HttpPost]
        public ActionResult AddSeat(Seat seat)
        {
            if (ModelState.IsValid)
            {
                db.Seats.InsertOnSubmit(seat);
                db.SubmitChanges();
                return RedirectToAction("Statistics", new { statType = "seat" });
            }
            return View(seat);
        }

        // GET: Admin/DeleteSeat
        public ActionResult DeleteSeat(int id)
        {
            var seat = db.Seats.FirstOrDefault(s => s.SeatID == id);
            if (seat == null) return HttpNotFound();
            return View(seat);
        }

        // POST: Admin/DeleteSeat
        [HttpPost, ActionName("DeleteSeat")]
        public ActionResult ConfirmDeleteSeat(int id)
        {
            var seat = db.Seats.FirstOrDefault(s => s.SeatID == id);
            if (seat == null) return HttpNotFound();

            db.Seats.DeleteOnSubmit(seat);
            db.SubmitChanges();
            return RedirectToAction("Statistics", new { statType = "seat" });
        }

    }
}