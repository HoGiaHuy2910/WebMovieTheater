using MovieTheater.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Mvc;

namespace MovieTheater.Controllers
{
    public class QRController : Controller
    {
        public static bool qrScanned = false;

        [HttpGet]
        public ActionResult Confirm(int? cid, string name, decimal? amount, string data)
        {
            if (cid == null || amount == null || string.IsNullOrEmpty(name) || string.IsNullOrEmpty(data))
                return Content("❌ Thiếu thông tin khách hàng, số tiền hoặc danh sách vé!");

            List<BookingItem> booking = new List<BookingItem>();

            try
            {
                // ✅ Decode Base64 và parse JSON
                var decodedBytes = Convert.FromBase64String(data);
                var json = Encoding.UTF8.GetString(decodedBytes);

                booking = JsonConvert.DeserializeObject<List<BookingItem>>(json);
            }
            catch (Exception ex)
            {
                return Content("❌ Lỗi giải mã dữ liệu: " + ex.Message);
            }

            var model = new QRConfirm
            {
                SenderCustomerId = cid.Value,
                SenderName = name,
                ReceiverName = "MovieTheater",
                TransferContent = $"MOVIEPAY-{cid}",
                Amount = amount.Value,
                BookingDetails = booking
            };

            return View("Confirm", model);
        }






        [HttpPost]
        public ActionResult ConfirmTransfer()
        {
            qrScanned = true;
            return View();
        }

        [HttpGet]
        public JsonResult CheckStatus()
        {
            return Json(new { scanned = qrScanned }, JsonRequestBehavior.AllowGet);
        }
    }
}