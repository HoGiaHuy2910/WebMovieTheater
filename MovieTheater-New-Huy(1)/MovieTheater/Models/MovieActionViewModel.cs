using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace MovieTheater.Models
{
	public class MovieActionViewModel
	{
        public Movie Movie { get; set; }
        public bool IsLiked { get; set; }
        public bool IsSaved { get; set; }
        public int LikeCount { get; set; }
        public int ViewCount { get; set; }
    }
}