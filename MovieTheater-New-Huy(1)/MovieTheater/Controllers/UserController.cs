using MovieTheater.Models;
using PagedList;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Mvc;

namespace MovieTheater.Controllers
{
    public class UserController : Controller
    {
        dbMovieTheaterDataContext db = new dbMovieTheaterDataContext();

        [HttpGet]
        public ActionResult Register()
        {
            return View();
        }
        [HttpPost]
        public ActionResult Register(HttpPostedFileBase avatarFile, FormCollection collection, Customer c)
        {
            var name = collection["customer_name"];
            var username = collection["username"];
            var password = collection["password"];
            var confirmpassword = collection["confirmpassword"];
            var email = collection["email"];
            var numberphone = collection["numberphone"];
            var dob = collection["dob"];
            var address = collection["address"]; // ✅ Lấy Address từ form

            if (String.IsNullOrEmpty(username) || String.IsNullOrEmpty(password) || String.IsNullOrEmpty(confirmpassword))
            {
                ViewData["Error"] = "Please fill all required fields!";
            }
            else
            {
                // Check if username already exists
                var existingUser = db.Customers.FirstOrDefault(n => n.Username == username);
                if (existingUser != null)
                {
                    ViewData["Error"] = "Username already exists!";
                }
                else if (password != confirmpassword)
                {
                    ViewData["Error"] = "Password and Confirm Password must match!";
                }
                else
                {
                    c.CustomerName = name;
                    c.Username = username;
                    //c.PasswordHash = password;
                    c.PasswordHash = HashPassword(password);
                    c.Email = email;
                    c.PhoneNumber = numberphone;
                    c.Address = address; // ✅ Gán Address vào Customer
                    c.role = "customer";

                    if (DateTime.TryParse(dob, out DateTime date))
                    {
                        c.DoB = date;
                    }

                    // Xử lý file Avatar upload
                    if (avatarFile != null && avatarFile.ContentLength > 0)
                    {
                        string fileName = Path.GetFileName(avatarFile.FileName);
                        string path = Path.Combine(Server.MapPath("~/Content/images"), fileName);
                        avatarFile.SaveAs(path);
                        c.Avatar = "/Content/images/" + fileName;
                    }
                    else
                    {
                        c.Avatar = "/Content/images/default-avatar.jpg"; // ✅ Fix link mặc định
                    }

                    db.Customers.InsertOnSubmit(c);
                    db.SubmitChanges();

                    ViewData["Success"] = "Registration successful!";
                    return RedirectToAction("Login");
                }
            }
            return View();
        }


        [HttpGet]
        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public ActionResult Login(FormCollection collection)
        {
            var username = collection["username"];
            var password = collection["password"];

            // Kiểm tra tài khoản tồn tại trong database
            //Customer c = db.Customers.SingleOrDefault(n => n.Username == username && n.PasswordHash == password);
            string hashedPassword = HashPassword(password);
            Customer c = db.Customers.SingleOrDefault(n => n.Username == username && n.PasswordHash == hashedPassword);

            if (c != null)
            {
                ViewBag.ThongBao = "Congratulations on successful login";
                Session["User"] = c; // Lưu Customer vào session
                return RedirectToAction("HomeCarousel", "Home");
            }
            else
            {
                c = db.Customers.SingleOrDefault(n => n.Username == username && n.PasswordHash == password);
                if (c != null)
                {
                    ViewBag.ThongBao = "Congratulations on successful login";
                    Session["User"] = c; // Lưu Customer vào session
                    return RedirectToAction("HomeCarousel", "Home");
                }
                ViewBag.ThongBao = "Username or password is incorrect";
                return View();
            }
        }


        public ActionResult TicketHistory(string searchMovie, DateTime? searchDate, int page = 1, int pageSize = 5)
        {
            var user = (Customer)Session["User"];
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            int customerId = user.CustomerID;
            var now = DateTime.Now;
            var ticketHistoryQuery = from t in db.Tickets
                                     join st in db.Showtimes on t.ShowtimeID equals st.ShowtimeID
                                     join m in db.Movies on st.MovieID equals m.MovieID
                                     join r in db.Rooms on st.RoomID equals r.RoomID
                                     join c in db.Cinemas on r.CinemaID equals c.CinemaID
                                     join trans in db.Transactions on t.TransactionID equals trans.TransactionID
                                     where trans.CustomerID == customerId
                                     select new TicketHistoryViewModel
                                     {
                                         TicketID = t.TicketID,
                                         MovieName = m.MovieName,
                                         StartTime = st.StartTime,
                                         Seat = t.Seat.SeatRow + " " + t.Seat.SeatNumber,
                                         Price = t.Price,
                                         BookingTime = t.BookingTime,
                                         RoomName = r.RoomName,
                                         City = c.City,
                                         District = c.District,
                                         AddressDetail = c.AddressDetail,
                                         PaymentMethod = trans.PaymentMethod,
                                         //Status = st.StartTime > now ? "OnUse" : "Expired",
                                         ShowtimeID = st.ShowtimeID
                                     };

            // Lọc theo tên phim
            if (!string.IsNullOrEmpty(searchMovie))
            {
                ticketHistoryQuery = ticketHistoryQuery.Where(t => t.MovieName.Contains(searchMovie));
                ViewBag.SearchMovie = searchMovie;
            }

            // Lọc theo ngày đặt
            if (searchDate.HasValue)
            {
                ticketHistoryQuery = ticketHistoryQuery.Where(t => t.BookingTime.HasValue &&
                                                                   t.BookingTime.Value.Date == searchDate.Value.Date);
                ViewBag.SearchDate = searchDate.Value.ToString("yyyy-MM-dd");
            }

            // Sắp xếp mới nhất trước và phân trang
            var ticketHistoryPaged = ticketHistoryQuery
                .OrderByDescending(t => t.BookingTime)
                .ToPagedList(page, pageSize);

            return View(ticketHistoryPaged);
        }



        public ActionResult CancelTicket(int Ticketid)
        {
            var ticket = db.Tickets.FirstOrDefault(t => t.TicketID == Ticketid);
            var seatbooking = db.SeatBookings.FirstOrDefault(sb => sb.SeatID == ticket.SeatID && sb.ShowtimeID == ticket.ShowtimeID);
            var Seats = db.Seats.FirstOrDefault(s => s.SeatID == ticket.SeatID);
            //if (ticket == null || seatbooking == null || Seats == null)
            //{
            //    TempData["Error"] = "Vé không tồn tại.";
            //    return RedirectToAction("TicketHistory");
            //}


            // Lấy thêm thông tin showtime và transaction
            var showtime = db.Showtimes.FirstOrDefault(st => st.ShowtimeID == ticket.ShowtimeID);
            var transaction = db.Transactions.FirstOrDefault(b => b.TransactionID == ticket.TransactionID);

            if (showtime == null || transaction == null)
            {
                TempData["Error"] = "Dữ liệu vé không hợp lệ.";
                return RedirectToAction("TicketHistory");
            }


            // Tính trạng thái động
            string status = (showtime.StartTime > DateTime.Now) ? "OnUse" : "Expired" ;

            // Kiểm tra điều kiện hủy
            if (status != "OnUse" || transaction.PaymentMethod != "Banking")
            {
                TempData["Error"] = "Vé không đủ điều kiện hủy.";
                return RedirectToAction("TicketHistory");
            }

            try
            {
                db.Tickets.DeleteOnSubmit(ticket);
                db.SeatBookings.DeleteOnSubmit(seatbooking);
                db.SubmitChanges();

                TempData["Success"] = "Hủy vé thành công.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi lưu dữ liệu: " + ex.Message;
            }


            // GỬI MAIL - Y CHANG CÁCH THẦY EM LÀM
            try
            {
                var user = (Customer)Session["User"];

                if (user != null && !string.IsNullOrEmpty(user.Email))
                {
                    string contentCustomer = System.IO.File.ReadAllText(Server.MapPath("~/Content/templates/send3.html"));

                    contentCustomer = contentCustomer.Replace("{{MaDon}}", transaction.TransactionID.ToString());
                    contentCustomer = contentCustomer.Replace("{{NgayHuy}}", DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
                    contentCustomer = contentCustomer.Replace("{{TenKhachHang}}", user.CustomerName);
                    contentCustomer = contentCustomer.Replace("{{ThanhTien}}", ticket.Price.ToString("N0"));
                    contentCustomer = contentCustomer.Replace("{{TongTien}}", ticket.Price.ToString("N0"));
                    contentCustomer = contentCustomer.Replace("{{Phone}}", user.PhoneNumber);
                    contentCustomer = contentCustomer.Replace("{{Email}}", user.Email);
                    contentCustomer = contentCustomer.Replace("{{DiaChi}}", user.Address);
                    contentCustomer = contentCustomer.Replace("{{NgayDatHang}}", transaction.PurchaseDate.Value.ToString("dd/MM/yyyy HH:mm"));


                    // Render chi tiết vé hủy
                    string strSanPham = "";
                    strSanPham += "<tr>";
                    strSanPham += $"<td>{showtime.Movie.MovieName}</td>";
                    strSanPham += $"<td>{Seats.SeatRow+Seats.SeatNumber}</td>";
                    strSanPham += $"<td>{showtime.StartTime:dd/MM/yyyy HH:mm}</td>";
                    strSanPham += $"<td>{ticket.Price:N0} VND</td>";
                    strSanPham += "</tr>";

                    contentCustomer = contentCustomer.Replace("{{SanPham}}", strSanPham);

                    // GỌI GỬI MAIL
                    MovieTheater.Common.Common.SendMail("Movie Theater", "Xác nhận hủy vé #" + transaction.TransactionID, contentCustomer, user.Email);
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Hủy vé thành công nhưng gửi mail thất bại: " + ex.Message;
                return RedirectToAction("TicketHistory");
            }


            TempData["Success"] = "Hủy vé thành công.";
            return RedirectToAction("TicketHistory");
        }



        public ActionResult Logout()
        {
            // Xóa thông tin người dùng trong session
            Session["User"] = null;
            Session["Cart"] = null;

            // Điều hướng về trang Login
            return RedirectToAction("Login");
        }

        public ActionResult Account()
        {
            var user = (Customer)Session["User"];
            if (user == null)
                return RedirectToAction("Login", "User");

            var customer = db.Customers.FirstOrDefault(c => c.CustomerID == user.CustomerID);
            if (customer == null)
                return RedirectToAction("Login", "User");

            DateTime today = DateTime.Today;

            // Xác định ngày bắt đầu tuần này (thứ 2)
            int daysSinceMonday = ((int)today.DayOfWeek + 6) % 7; // đổi Chủ Nhật (0) thành 6
            DateTime startOfWeek = today.AddDays(-daysSinceMonday);
            DateTime endOfWeek = startOfWeek.AddDays(6);

            // Lấy các ngày đã check-in trong tuần hiện tại
            var receivedDates = db.CustomerCheckInHistories
                .Where(h => h.CustomerID == customer.CustomerID &&
                            h.CheckInDate >= startOfWeek && h.CheckInDate <= endOfWeek)
                .Select(h => h.CheckInDate.Date)
                .ToList();

            // Tạo danh sách trạng thái cho từng ngày trong tuần
            List<CheckInDayStatus> statusList = new List<CheckInDayStatus>();
            for (int i = 0; i < 7; i++)
            {
                DateTime date = startOfWeek.AddDays(i);

                statusList.Add(new CheckInDayStatus
                {
                    DayNumber = i + 1,
                    Date = date,
                    IsToday = date == today,
                    IsChecked = receivedDates.Contains(date),
                    IsMissed = date < today && !receivedDates.Contains(date),
                    CanCheckIn = date == today && !receivedDates.Contains(date),
                    IsUpcoming = date > today
                });
            }

            ViewBag.CheckInStatusList = statusList;
            ViewBag.CheckedInToday = receivedDates.Contains(today);
            ViewBag.DaysRemainingThisWeek = (endOfWeek - today).Days;

            return View(customer);
        }



        private int CalculateCheckInStreak(int customerId)
        {
            var checkInDates = db.CustomerCheckInHistories
                                 .Where(h => h.CustomerID == customerId)
                                 .Select(h => h.CheckInDate.Date)
                                 .Distinct()
                                 .ToList();

            if (checkInDates.Count == 0) return 0;

            checkInDates.Sort((a, b) => b.CompareTo(a)); // giảm dần

            int streak = 0;
            DateTime current = checkInDates[0]; // ngày gần nhất

            for (int i = 0; i < 7; i++)
            {
                DateTime expected = current.AddDays(-i);
                if (checkInDates.Contains(expected))
                {
                    streak++;
                }
                else
                {
                    break;
                }
            }

            return streak;
        }


        [HttpPost]
        public ActionResult DailyCheckIn()
        {
            var user = (Customer)Session["User"];
            if (user == null)
                return RedirectToAction("Login", "User");

            var customer = db.Customers.FirstOrDefault(c => c.CustomerID == user.CustomerID);
            if (customer == null)
                return RedirectToAction("Login", "User");

            DateTime today = DateTime.Today;

            bool alreadyCheckedIn = db.CustomerCheckInHistories
                .Any(h => h.CustomerID == customer.CustomerID && h.CheckInDate == today);

            if (alreadyCheckedIn)
            {
                TempData["Message"] = "Hôm nay bạn đã nhận thưởng rồi!";
                return RedirectToAction("Account");
            }

            // Chưa check-in → cho nhận thưởng
            db.CustomerCheckInHistories.InsertOnSubmit(new CustomerCheckInHistory
            {
                CustomerID = customer.CustomerID,
                CheckInDate = today
            });

            customer.Points += 10; // hoặc bao nhiêu tùy bạn

            db.SubmitChanges();
            Session["User"] = customer;

            int streak = CalculateCheckInStreak(customer.CustomerID);
            TempData["Message"] = $"Bạn đã nhận thưởng ngày {streak}!";

            return RedirectToAction("Account");
        }



        // Chỉnh sửa thông tin cá nhân
        public ActionResult EditProfile()
        {
            var user = (Customer)Session["User"];
            if (user == null)
            {
                return RedirectToAction("Login", "User");
            }

            return View(user);
        }

        // Lưu thông tin sau khi chỉnh sửa
        [HttpPost]
        public ActionResult EditProfile(Customer updatedUser, HttpPostedFileBase AvatarFile, string NewPassword)
        {
            if (ModelState.IsValid)
            {
                // Lấy user từ Session
                var sessionUser = (Customer)Session["User"];
                if (sessionUser != null)
                {
                    // Lấy đúng user trong database
                    var userInDb = db.Customers.SingleOrDefault(c => c.CustomerID == sessionUser.CustomerID);
                    if (userInDb != null)
                    {
                        // Cập nhật thông tin cơ bản
                        userInDb.CustomerName = updatedUser.CustomerName;
                        userInDb.Email = updatedUser.Email;
                        userInDb.PhoneNumber = updatedUser.PhoneNumber;
                        userInDb.DoB = updatedUser.DoB;
                        userInDb.Address = updatedUser.Address;

                        // Cập nhật avatar nếu có chọn file
                        if (AvatarFile != null && AvatarFile.ContentLength > 0)
                        {
                            string fileName = Path.GetFileName(AvatarFile.FileName);
                            string folderPath = Server.MapPath("~/Content/images/");

                            // Tạo thư mục nếu chưa tồn tại
                            if (!Directory.Exists(folderPath))
                            {
                                Directory.CreateDirectory(folderPath);
                            }

                            string filePath = Path.Combine(folderPath, fileName);
                            AvatarFile.SaveAs(filePath);
                            userInDb.Avatar = "/Content/images/" + fileName;
                        }

                        // Cập nhật mật khẩu nếu nhập mật khẩu mới
                        if (!string.IsNullOrEmpty(NewPassword))
                        {
                            userInDb.PasswordHash = NewPassword;  // Không mã hóa theo yêu cầu
                        }

                        db.SubmitChanges();

                        // Cập nhật lại session
                        Session["User"] = userInDb;

                        ViewBag.Message = "Information updated successfully!";
                        return View(userInDb);
                    }
                    else
                    {
                        ViewBag.Message = "User not found!";
                        return View(updatedUser);
                    }
                }
            }

            return View(updatedUser);
        }

        //public int GetCheckInStreak(DateTime lastCheckIn)
        //{
        //    var daysDiff = (DateTime.Now.Date - lastCheckIn.Date).Days;
        //    if (daysDiff <= 7) return 7 - daysDiff;  // Ví dụ còn 3 ngày thì tô 4 ngày đầu
        //    return 0;
        //}

        //public string ProcessUpload(HttpPostedFileBase file)
        //{
        //    if (file == null)
        //    {
        //        return "";
        //    }

        //    file.SaveAs(Server.MapPath("~/Content/images/" + file.FileName));
        //    return "/Content/images/" + file.FileName;
        //}

        // Hiển thị lịch sử giao dịch
        public ActionResult TransactionHistory(int page = 1, int pageSize = 5)
        {
            var user = (Customer)Session["User"];
            if (user == null)
            {
                return RedirectToAction("Login", "User");
            }

            var transactionsQuery = db.Transactions
                .Where(t => t.CustomerID == user.CustomerID)
                .OrderByDescending(t => t.PurchaseDate);

            var transactionsPaged = transactionsQuery.ToPagedList(page, pageSize);

            return View(transactionsPaged);
        }



        public static string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(password);
                byte[] hash = sha256.ComputeHash(bytes);

                StringBuilder sb = new StringBuilder();
                foreach (byte b in hash)
                    sb.Append(b.ToString("x2")); // chuyển byte thành chuỗi hex

                return sb.ToString();
            }
        }


        // Hiển thị Điều khoản và chính sách
        public ActionResult TermsAndConditions()
        {
            return View();
        }

        public ActionResult SavedMovies(string searchTitle, int? page)
        {
            var customer = Session["User"] as Customer;
            if (customer == null)
                return RedirectToAction("Login", "Account");

            var query = db.CustomerMovieActions
                .Where(a => a.CustomerID == customer.CustomerID && a.IsSaved == true)
                .Join(db.Movies,
                      a => a.MovieID,
                      m => m.MovieID,
                      (a, m) => new
                      {
                          Movie = m,
                          a.IsLiked,
                          a.IsSaved
                      });

            if (!string.IsNullOrEmpty(searchTitle))
            {
                query = query.Where(x => x.Movie.MovieName.Contains(searchTitle));
            }

            var viewModel = query
                .ToList()
                .Select(x => new MovieActionViewModel
                {
                    Movie = x.Movie,
                    IsLiked = x.IsLiked ?? false,
                    IsSaved = x.IsSaved ?? false,
                    LikeCount = db.CustomerMovieActions.Count(a => a.MovieID == x.Movie.MovieID && a.IsLiked == true)
                })
                .ToPagedList(page ?? 1, 6); // mỗi trang 6 phim

            return View(viewModel);
        }




        // GET: User
        public ActionResult Index()
        {
            return View();
        }
    }
}