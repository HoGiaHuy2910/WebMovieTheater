using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MovieTheater.Models
{
	public class ReviewViewModel
	{

        public int ReviewID { get; set; }             // ID của review (nên có để xử lý like và phản hồi)
        public int CustomerID { get; set; }
        public string CustomerName { get; set; }      // Tên người đánh giá
        public int MovieID { get; set; }
        public int? Rating { get; set; }              // Đánh giá sao
        public string Description { get; set; }       // Nội dung bình luận
        public int? ParentReviewID { get; set; }      // Nếu là phản hồi thì chứa ReviewID của review cha
        public int Likes { get; set; }
        public bool IsLikedByCurrentUser { get; set; }
    }
}