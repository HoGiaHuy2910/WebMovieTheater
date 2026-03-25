using MovieTheater.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Newtonsoft.Json.Linq;
using VNPAY_CS_ASPX;
using QRCoder;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace MovieTheater.Controllers
{
    public class CartController : Controller
    {
        dbMovieTheaterDataContext db = new dbMovieTheaterDataContext();


        public List<Cart> getCart()
        {
            List<Cart> lstCart = Session["Cart"] as List<Cart>;
            if (lstCart == null)
            {
                lstCart = new List<Cart>();
                Session["Cart"] = lstCart;
            }
            return lstCart;
        }

        [HttpPost]
        public ActionResult AddCart(int showtimeId, int[] seatIDs, string strURL)
        {
            List<Cart> lstCart = getCart();

            foreach (int seatID in seatIDs)
            {
                // Check tránh trùng Seat
                Cart existingItem = lstCart.FirstOrDefault(n => n.ShowtimeId == showtimeId && n.SeatId == seatID);
                if (existingItem == null)
                {
                    Cart newItem = new Cart(showtimeId, seatID);
                    lstCart.Add(newItem);
                }
            }

            return Json(new { success = true });
        }



        private int sumQuantity()
        {
            int tsl = 0;
            List<Cart> lstCart = Session["Cart"] as List<Cart>;
            if (lstCart != null)
            {
                tsl = lstCart.Sum(n => n.Quantity);
            }
            return tsl;
        }

        private int sumProductQuantity()
        {
            int tsl = 0;
            List<Cart> lstCart = Session["Cart"] as List<Cart>;
            if (lstCart != null)
            {
                tsl = lstCart.Count;
            }
            return tsl;
        }

        private decimal Total()
        {
            decimal tt = 0;
            List<Cart> lstCart = Session["Cart"] as List<Cart>;
            if (lstCart != null)
            {
                tt = lstCart.Sum(n => n.Total);
            }
            return tt;
        }

        public ActionResult Cart()
        {
            List<Cart> lstCart = getCart();
            ViewBag.sumQuantity = sumQuantity();
            ViewBag.Total = Total();
            ViewBag.sumProductQuantity = sumProductQuantity();
            return View(lstCart);
        }

        public ActionResult CartPartial()
        {
            ViewBag.sumQuantity = sumQuantity();
            ViewBag.Total = Total();
            ViewBag.sumProductQuantity = sumProductQuantity();
            return PartialView();
        }

        public ActionResult CartDelete(int Showtimeid, int SeatID)
        {
            List<Cart> lstCart = getCart();
            Cart product = lstCart.SingleOrDefault(n => n.ShowtimeId == Showtimeid && n.SeatId == SeatID);
            if (product != null)
            {
                lstCart.Remove(product);
            }
            return RedirectToAction("Cart");
        }


        public ActionResult CartUpdate(int ShowtimeID, FormCollection collection)
        {
            List<Cart> lstCart = getCart();
            Cart product = lstCart.SingleOrDefault(n => n.ShowtimeId == ShowtimeID);
            if (product != null)
            {
                product.Quantity = int.Parse(collection["txtSoLg"].ToString());
            }
            return RedirectToAction("Cart");
        }

        public ActionResult AllCartDelete()
        {
            List<Cart> lstCart = getCart();
            lstCart.Clear();
            return RedirectToAction("Cart");
        }



        [HttpGet]
        public JsonResult FindCustomer(string keyword)
        {
            var customer = db.Customers
                .FirstOrDefault(c => c.Email == keyword || c.PhoneNumber == keyword);

            if (customer == null)
                return Json(null, JsonRequestBehavior.AllowGet);
            var user = (Customer)Session["User"];
            if (user.role == "customer")
            {
                Session["SelectedCustomer"] = null;
            }
            else if (user.role == "staff")
            {
                var selected = Session["SelectedCustomer"] as Customer;
                if (selected != null)
                {
                    ViewBag.SelectedCustomerName = selected.CustomerName;
                    ViewBag.SelectedCustomerId = selected.CustomerID;
                    ViewBag.UsePointsApplied = Session["UsePoints"] != null && (bool)Session["UsePoints"];
                }
            }
            return Json(new
            {
                customer.CustomerID,
                customer.CustomerName,
                customer.Email,
                customer.PhoneNumber,
                customer.Points
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult SelectCustomer(string emailOrPhone)
        {
            var customer = db.Customers.FirstOrDefault(c => c.Email == emailOrPhone || c.PhoneNumber == emailOrPhone);
            if (customer != null)
            {
                Session["SelectedCustomer"] = customer;
                return Json(new { success = true });
            }

            return Json(new { success = false, message = "Không tìm thấy khách hàng" });
        }

        [HttpPost]
        public ActionResult SetUsePoints(bool usePoints)
        {
            Session["UsePoints"] = usePoints;
            return Json(new { success = true });
        }

        [HttpGet]
        public JsonResult GetSelectedCustomer()
        {
            var customer = Session["SelectedCustomer"] as Customer;

            if (customer == null)
                return Json(new { success = false, message = "Chưa chọn khách hàng." }, JsonRequestBehavior.AllowGet);

            return Json(new
            {
                success = true,
                data = new
                {
                    customer.CustomerID,
                    customer.CustomerName,
                    customer.Email,
                    customer.PhoneNumber,
                    customer.Points
                }
            }, JsonRequestBehavior.AllowGet);
        }


        [HttpGet]
        public ActionResult PlaceOrder()
        {
            if (Session["User"] == null || Session["User"].ToString() == "")
            {
                return RedirectToAction("Login", "User");
            }
            if (Session["Cart"] == null)
            {
                return RedirectToAction("Home", "Book");
            }
            List<Cart> lstCart = getCart();
            var user = (Customer)Session["User"];
            if (user.role == "customer")
            {
                Session["SelectedCustomer"] = null;
            }
            else if (user.role == "staff")
            {
                var selected = Session["SelectedCustomer"] as Customer;
                if (selected != null)
                {
                    ViewBag.SelectedCustomerName = selected.CustomerName;
                    ViewBag.SelectedCustomerId = selected.CustomerID;
                    ViewBag.UsePointsApplied = Session["UsePoints"] != null && (bool)Session["UsePoints"];
                }
            }
            ViewBag.CustomerId = user.CustomerID;
            ViewBag.sumQuantity = sumQuantity();
            ViewBag.Total = Total();
            ViewBag.sumProductQuantity = sumProductQuantity();

            return View(lstCart);
        }

        [HttpPost]
        public ActionResult PlaceOrder(string PaymentMethod, string UsePoints)
        {
            Customer cus;

            var currentUser = (Customer)Session["User"];
            if (currentUser.role == "staff")
            {
                var selected = Session["SelectedCustomer"] as Customer;
                if (selected == null)
                    return Content("❌ Nhân viên chưa chọn khách hàng!");

                cus = selected;
            }
            else
            {
                cus = currentUser;
            }

            return HandlePlaceOrder(PaymentMethod, UsePoints, cus.CustomerID);
        }

        public ActionResult GenerateQRCode(string name, int customerId, decimal amount)
        {
            try
            {
                var cartList = Session["Cart"] as List<Cart>;
                if (cartList == null || !cartList.Any())
                    return Content("❌ Không tìm thấy giỏ hàng");

                // Tạo một danh sách các thông tin vé cần xác nhận
                var bookingSummary = cartList.Select(c => new
                {
                    MovieName = c.MovieName,
                    Showtime = c.StartTime.ToString("dd/MM/yyyy HH:mm"),
                    Room = "Phòng " + c.RoomId,
                    Seat = $"{c.Row}{c.SeatNumber}"
                }).ToList();

                // ✅ Serialize & Base64 encode
                string json = JsonConvert.SerializeObject(bookingSummary);
                string base64Data = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));


                string baseUrl = Request.Url.Scheme + "://" + Request.Url.Authority;
                if (Request.Url.Authority.Contains("localhost"))
                    baseUrl = "https://b2de98e1cd8c.ngrok-free.app"; // ngrok http https://localhost:44376 --host-header=localhost

                // Gọi trang QR/Confirm với customerId, amount, name
                string encodedName = HttpUtility.UrlEncode(name);
                string qrUrl = $"{baseUrl}/QR/Confirm?cid={customerId}&name={encodedName}&amount={amount}&data={HttpUtility.UrlEncode(base64Data)}";


                using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
                using (QRCodeData qrCodeData = qrGenerator.CreateQrCode(qrUrl, QRCodeGenerator.ECCLevel.Q))
                using (QRCode qrCode = new QRCode(qrCodeData))
                using (Bitmap qrCodeImage = qrCode.GetGraphic(20))
                using (MemoryStream ms = new MemoryStream())
                {
                    qrCodeImage.Save(ms, ImageFormat.Png);
                    return File(ms.ToArray(), "image/png");
                }
            }
            catch (Exception ex)
            {
                return Content("Lỗi tạo QR: " + ex.Message + "<br/><pre>" + ex.StackTrace + "</pre>");
            }
        }





        public ActionResult AutoPlaceOrder()
        {
            Customer cus;

            var currentUser = (Customer)Session["User"];
            if (currentUser.role == "staff")
            {
                var selected = Session["SelectedCustomer"] as Customer;
                if (selected == null)
                    return Content("Nhân viên chưa chọn khách hàng!");

                cus = selected;
            }
            else
            {
                cus = currentUser;
            }
            var usePoints = Session["UsePoints"] != null && (bool)Session["UsePoints"];
            QRController.qrScanned = false;
            // Gọi hàm chung
            return HandlePlaceOrder("Banking", usePoints.ToString().ToLower(), cus.CustomerID);
        }


        public ActionResult HandlePlaceOrder(string PaymentMethod, string UsePoints, int? SelectedCustomerId)
        {
            // Kiểm tra đăng nhập
            //var cus = db.Customers.FirstOrDefault(c => c.CustomerID == customerId);
            //var cus = (Customer)Session["User"];
            //ViewBag.CustomerId = cus.CustomerID;

            Customer cus;

            var currentUser = (Customer)Session["User"];
            if (currentUser.role == "staff")
            {
                if (SelectedCustomerId == null)
                    return Content("Chưa chọn khách hàng!");

                cus = db.Customers.FirstOrDefault(c => c.CustomerID == SelectedCustomerId);
                if (cus == null)
                    return Content("Không tìm thấy khách hàng đã chọn!");
            }
            else
            {
                cus = currentUser;
                if (cus == null)
                    return RedirectToAction("Login", "Account");
            }

            // Lấy giỏ hàng
            List<Cart> carts = getCart();

            // Lấy phương thức thanh toán
            string paymentMethod = PaymentMethod ?? "Cash";

            // Xử lý điểm tích lũy
            bool usePoints = UsePoints == "true";
            int usedPoints = 0;
            decimal discount = 0;
            decimal totalPrice = carts.Sum(c => c.Total);

            if (usePoints && cus.Points > 0)
            {
                usedPoints = Math.Min(cus.Points, 40);
                discount = usedPoints * 1000;
                if (totalPrice < discount)
                {
                    usedPoints = (int)(totalPrice / 1000);
                    discount = usedPoints * 1000;
                }
                totalPrice -= discount;
            }

            // Xử lý trạng thái thanh toán
            bool isPayment = false;
            if (paymentMethod == "Cash")
            {
                isPayment = false; // Thanh toán tại quầy => chưa thanh toán
            }
            else if (paymentMethod == "Banking")
            {
                isPayment = true; // Chuyển khoản => đánh dấu đã thanh toán khi xác nhận
            }




            // Tạo Transaction
            Transaction transaction = new Transaction
            {
                CustomerID = cus.CustomerID,
                PurchaseDate = DateTime.Now,
                PaymentMethod = paymentMethod,
                TotalPrice = totalPrice,
                IsPayment = isPayment,
                Status = isPayment ? "Completed" : "Pending" // Set status
            };

            db.Transactions.InsertOnSubmit(transaction);
            db.SubmitChanges();

            // Lưu vé và Seat Booking
            foreach (var item in carts)
            {
                Ticket ticket = new Ticket
                {
                    TransactionID = transaction.TransactionID,
                    ShowtimeID = item.ShowtimeId,
                    SeatID = item.SeatId,
                    BookingTime = DateTime.Now,
                    Price = item.Price
                };
                db.Tickets.InsertOnSubmit(ticket);

                var seatBooking = db.SeatBookings
                    .SingleOrDefault(sb => sb.ShowtimeID == item.ShowtimeId && sb.SeatID == item.SeatId);

                if (seatBooking != null)
                {
                    seatBooking.IsOccupied = true;
                }
                else
                {
                    db.SeatBookings.InsertOnSubmit(new SeatBooking
                    {
                        ShowtimeID = item.ShowtimeId,
                        SeatID = item.SeatId,
                        IsOccupied = true
                    });
                }
            }



            var customerInDb = db.Customers.SingleOrDefault(c => c.CustomerID == cus.CustomerID);
            if (customerInDb != null)
            {
                // Trừ điểm nếu dùng
                if (usedPoints > 0)
                {
                    customerInDb.Points -= usedPoints;
                }

                // Cộng 10 điểm tích lũy
                customerInDb.Points += 10;
            }
            db.SubmitChanges();

            // Gửi email xác nhận như cũ
            string contentCustomer = System.IO.File.ReadAllText(Server.MapPath("~/Content/templates/send2.html"));
            contentCustomer = contentCustomer.Replace("{{MaDon}}", transaction.TransactionID.ToString());
            contentCustomer = contentCustomer.Replace("{{NgayDatHang}}", transaction.PurchaseDate.Value.ToString("dd/MM/yyyy HH:mm"));
            contentCustomer = contentCustomer.Replace("{{TenKhachHang}}", cus.CustomerName);
            contentCustomer = contentCustomer.Replace("{{Phone}}", cus.PhoneNumber);
            contentCustomer = contentCustomer.Replace("{{Email}}", cus.Email);
            contentCustomer = contentCustomer.Replace("{{ThanhTien}}", totalPrice.ToString("N0") + " VND");
            contentCustomer = contentCustomer.Replace("{{TongTien}}", totalPrice.ToString("N0") + " VND");

            // Render chi tiết vé
            string strSanPham = "";
            foreach (var item in carts)
            {
                strSanPham += "<tr>";
                strSanPham += $"<td>{item.MovieName}</td>";
                strSanPham += $"<td>{item.SeatId}</td>";
                strSanPham += $"<td>{item.StartTime:dd/MM/yyyy HH:mm}</td>";
                strSanPham += $"<td>{item.Price:N0} VND</td>";
                strSanPham += "</tr>";
            }
            contentCustomer = contentCustomer.Replace("{{SanPham}}", strSanPham);

            MovieTheater.Common.Common.SendMail("Movie Theater", "Xác nhận đơn đặt vé #" + transaction.TransactionID, contentCustomer, cus.Email);

            // Xóa giỏ hàng
            Session["Cart"] = null;
            Session["QRScanned"] = false;


            // Chuyển đến trang xác nhận
            return RedirectToAction("ConfirmOrder", "Cart", new { id = transaction.TransactionID });
        }

        public JsonResult CheckSelectedCustomer()
        {
            var currentUser = Session["User"] as Customer;
            if (currentUser != null && currentUser.role == "customer")
            {
                // Nếu là khách hàng thật, không cần chọn lại
                return Json(new { isSelected = true }, JsonRequestBehavior.AllowGet);
            }

            var selected = Session["SelectedCustomer"];
            return Json(new { isSelected = selected != null }, JsonRequestBehavior.AllowGet);
        }


        //public ActionResult ScanQRCodeSuccess()
        //{
        //    Session["QRScanned"] = true;
        //    return Json(new { success = true, message = "QR code đã được quét thành công!" });
        //}

        //[HttpGet]
        //public JsonResult CheckQRStatus()
        //{
        //    string qrId = Session["QR_ID"] as string; // Lấy QR ID từ Session
        //    bool isScanned = (qrId == null); // Nếu QR_ID bị xóa thì đã quét

        //    return Json(new { success = isScanned }, JsonRequestBehavior.AllowGet);
        //}

        //public JsonResult GenerateQRCode()
        //{
        //    string qrId = Guid.NewGuid().ToString(); // Tạo QR ID
        //    Session["QR_ID"] = qrId; // Lưu vào Session

        //    return Json(new { qrId }, JsonRequestBehavior.AllowGet);
        //}


        public ActionResult ConfirmOrder(int id)
        {
            var transaction = db.Transactions.FirstOrDefault(t => t.TransactionID == id);
            if (transaction == null)
            {
                return RedirectToAction("Home", "Book");
            }

            // TEST: In ra status xem có đúng Pending không
            System.Diagnostics.Debug.WriteLine("Transaction Status: " + transaction.Status);

            return View(transaction);
        }




        // GET: Cart
        public ActionResult Index()
        {
            return View();
        }
    }
}