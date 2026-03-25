using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MovieTheater.Models
{
    public class QRConfirm
    {
        public int SenderCustomerId { get; set; }
        public string SenderName { get; set; }
        public string ReceiverName { get; set; }
        public string TransferContent { get; set; }
        public decimal Amount { get; set; }

        // 👉 Thêm danh sách các vé
        public List<BookingItem> BookingDetails { get; set; }
    }

}