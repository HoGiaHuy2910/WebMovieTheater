using MovieTheater.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using PagedList.Mvc;
using PagedList;
using System.Drawing;
using System.Web.UI;
using System.Data.Linq.Mapping;

namespace MovieTheater.Controllers
{
    public class HomeController : Controller
    {
        dbMovieTheaterDataContext db = new dbMovieTheaterDataContext();


        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";

            return View();
        }

        public ActionResult Contact()
        {
            ViewBag.Message = "Your contact page.";

            return View();
        }

        //  public dbMovieTheaterDataContext() :
        //base(global::System.Configuration.ConfigurationManager.ConnectionStrings["MovieTheaterWeb_fixed_HuyConnectionString1"].ConnectionString, mappingSource)
        //  {
        //      OnCreated();
        //  }

        public ActionResult Home(string filter, int? size, int? page, string searchString, string genreFilter, string sortFilter)
        {
            // Dropdown chọn số lượng hiển thị
            List<SelectListItem> items = new List<SelectListItem>
    {
        new SelectListItem { Text = "4", Value = "4" },
        new SelectListItem { Text = "8", Value = "8" },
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

            int pageSize = size ?? 4;
            int pageNum = page ?? 1;

            DateTime now = DateTime.Now;
            DateTime sevenDaysLater = now.AddDays(7);

            // Bắt đầu truy vấn
            var movieQuery = db.Movies.AsQueryable();

            // Áp dụng bộ lọc theo thời gian
            switch (filter)
            {
                case "inTheater":
                    //movieQuery = movieQuery.Where(m => m.Showtimes.Any());
                    break;
                case "nowShowing":
                    movieQuery = movieQuery.Where(m => m.Showtimes.Any(s => s.StartTime >= now && s.StartTime <= sevenDaysLater));
                    break;
                case "comingSoon":
                    movieQuery = movieQuery.Where(m => m.Showtimes.Any(s => s.StartTime > sevenDaysLater));
                    break;
                default:
                    movieQuery = movieQuery.Where(m => m.Showtimes.Any(s => s.StartTime > now)); // Default: đang chiếu & sắp chiếu
                    break;
            }

            // Chuyển sang model tạm để lọc
            var moviesWithInfo = movieQuery
                .Select(m => new MoviesonShowTimes
                {
                    MovieID = m.MovieID,
                    MovieName = m.MovieName,
                    Genre = m.Genre,
                    PosterURL = m.PosterURL,
                    Trailer = m.Trailer,
                    Rating = m.Rating,
                    ShowtimeID = m.Showtimes
                        .Where(s => s.StartTime > now)
                        .OrderBy(s => s.StartTime)
                        .Select(s => s.ShowtimeID)
                        .FirstOrDefault(),
                    NearestShowtime = m.Showtimes
                        .Where(s => s.StartTime > now)
                        .OrderBy(s => s.StartTime)
                        .Select(s => s.StartTime)
                        .FirstOrDefault(),
                    TicketCount = m.Showtimes.SelectMany(s => s.Tickets).Count()
                })
                .GroupBy(m => m.MovieID)
                .Select(g => g.FirstOrDefault());

            // Lọc theo TÊN
            if (!string.IsNullOrEmpty(searchString))
            {
                moviesWithInfo = moviesWithInfo.Where(m => m.MovieName.Contains(searchString));
            }

            // Lọc theo THỂ LOẠI
            if (!string.IsNullOrEmpty(genreFilter))
            {
                moviesWithInfo = moviesWithInfo.Where(m => m.Genre == genreFilter);
            }

            // Sắp xếp
            switch (sortFilter)
            {
                case "popular":
                    moviesWithInfo = moviesWithInfo.OrderByDescending(m => m.Rating);
                    break;
                case "most_viewed":
                    moviesWithInfo = moviesWithInfo.OrderByDescending(m => m.TicketCount);
                    break;
                default:
                    moviesWithInfo = moviesWithInfo.OrderBy(m => m.NearestShowtime);
                    break;
            }


            // Gửi filter hiện tại vào ViewBag để giữ lại giá trị sau khi phân trang
            ViewBag.CurrentFilter = searchString;
            ViewBag.CurrentGenre = genreFilter;
            ViewBag.CurrentSort = sortFilter;
            ViewBag.CurrentPageSize = pageSize;
            ViewBag.CurrentFilterOption = filter;

            // Gửi danh sách thể loại vào dropdown lọc
            ViewBag.Genres = new SelectList(db.Movies.Select(m => m.Genre).Distinct());

            return View(moviesWithInfo.ToPagedList(pageNum, pageSize));
        }

        public ActionResult HomeCarousel()
        {
            DateTime now = DateTime.Now;
            DateTime sevenDaysLater = now.AddDays(7);

            var inTheater = db.Movies
                .Where(m => m.Showtimes.Any())
                .Distinct()
                .ToList();

            var nowShowing = db.Movies
                .Where(m => m.Showtimes.Any(s => s.StartTime >= now && s.StartTime <= sevenDaysLater))
                .Distinct()
                .ToList();

            var comingSoon = db.Movies
                .Where(m => m.Showtimes.Any(s => s.StartTime > sevenDaysLater))
                .Distinct()
                .ToList();

            var likeCounts = db.CustomerMovieActions
                .Where(a => a.IsLiked == true)
                .GroupBy(a => a.MovieID)
                .ToDictionary(g => g.Key, g => g.Count());

            var customer = Session["User"] as Customer;
            var customerId = customer?.CustomerID ?? 0;

            var actionsDict = db.CustomerMovieActions
                .Where(a => a.CustomerID == customerId)
                .ToDictionary(a => a.MovieID);

            // Lấy danh sách phim đã like hoặc đã save
            var likedOrSavedMovieIds = db.CustomerMovieActions
                .Where(a => a.CustomerID == customerId && (a.IsLiked == true  || a.IsSaved == true))
                .Select(a => a.MovieID)
                .ToList();


            List<Movie> suggestedMovies;

            if (likedOrSavedMovieIds.Count == 0)
            {
                // Nếu chưa like/save phim nào → đề xuất mặc định
                suggestedMovies = db.Movies
                    .Where(m => m.Showtimes.Any(s => s.StartTime >= now) &&
                               (
                                   m.Showtimes.SelectMany(s => s.Tickets).Count() > 0 ||
                                   m.Rating >= 3
                               )
                    )
                    .Select(m => new
                    {
                        Movie = m,
                        Score = m.Showtimes.SelectMany(s => s.Tickets).Count() * 10 + (int)(m.Rating ?? 0)
                    })
                    .OrderByDescending(x => x.Score)
                    .Take(10)
                    .Select(x => x.Movie)
                    .ToList();
            }
            else
            {
                // B1: Lấy danh sách các thể loại đã từng like/save
                var likedGenres = db.Movies
                    .Where(m => likedOrSavedMovieIds.Contains(m.MovieID))
                    .Select(m => m.Genre) // Chỉ là chuỗi string
                    .Distinct()
                    .ToList();

                // B2: Gợi ý phim cùng thể loại, chưa từng like/save và có suất chiếu sắp tới
                suggestedMovies = db.Movies
                    .Where(m => m.Showtimes.Any(s => s.StartTime >= now) &&
                                likedGenres.Contains(m.Genre) &&
                                !likedOrSavedMovieIds.Contains(m.MovieID))
                    .Take(10)
                    .ToList();
                if (suggestedMovies.Count == 0)
                {
                    suggestedMovies = db.Movies
                    .Where(m => m.Showtimes.Any(s => s.StartTime >= now) &&
                               (
                                   m.Showtimes.SelectMany(s => s.Tickets).Count() > 0 ||
                                   m.Rating >= 3
                               )
                    )
                    .Select(m => new
                    {
                        Movie = m,
                        Score = m.Showtimes.SelectMany(s => s.Tickets).Count() * 10 + (int)(m.Rating ?? 0)
                    })
                    .OrderByDescending(x => x.Score)
                    .Take(10)
                    .Select(x => x.Movie)
                    .ToList();
                }

            }
            var movieViewCounts = db.Movies
                                .Select(m => new
                                {
                                    m.MovieID,
                                    TicketCount = m.Showtimes.SelectMany(s => s.Tickets).Count()
                                })
                                .GroupBy(m => m.MovieID)
                                .Select(g => new MovieTheater.Models.MoviesonShowTimes
                                {
                                    MovieID = g.Key,
                                    TicketCount = g.Sum(x => x.TicketCount)
                                })
                                .ToList();

            ViewBag.MovieViewCounts = movieViewCounts;
            ViewBag.InTheater = inTheater;
            ViewBag.NowShowing = nowShowing;
            ViewBag.ComingSoon = comingSoon;
            ViewBag.SuggestedMovies = suggestedMovies;
            ViewBag.LikeCounts = likeCounts;
            ViewBag.Actions = actionsDict;

            return View();
        }

        public ActionResult Detail(int? Movieid, int page = 1)
        {
            if (Session["User"] == null || string.IsNullOrEmpty(Session["User"].ToString()))
            {
                return RedirectToAction("Login", "User");
            }

            if (Movieid == null)
                return HttpNotFound();

            var movieData = db.Movies.FirstOrDefault(s => s.MovieID == Movieid);
            if (movieData == null)
                return HttpNotFound();

            var user = Session["User"] as Customer;
            var currentUserId = user?.CustomerID ?? 0;

            // Kiểm tra trạng thái like / lưu
            var customerAction = db.CustomerMovieActions
                .FirstOrDefault(a => a.CustomerID == currentUserId && a.MovieID == Movieid);

            bool isLiked = customerAction?.IsLiked == true;
            bool isSaved = customerAction?.IsSaved == true;

            ViewBag.IsLiked = isLiked;
            ViewBag.IsSaved = isSaved;


            var now = DateTime.Now;

            // Gán movie là MoviesonShowTimes
            var movie = new MoviesonShowTimes
            {
                MovieID = movieData.MovieID,
                MovieName = movieData.MovieName,
                Genre = movieData.Genre,
                PosterURL = movieData.PosterURL,
                Trailer = movieData.Trailer,
                Rating = movieData.Rating,
                Duration = movieData.Duration,       
                Description = movieData.Description,
                ShowtimeID = db.Showtimes
                    .Where(s => s.MovieID == movieData.MovieID && s.StartTime > now)
                    .OrderBy(s => s.StartTime)
                    .Select(s => (int?)s.ShowtimeID)
                    .FirstOrDefault(),
                NearestShowtime = db.Showtimes
                    .Where(s => s.MovieID == movieData.MovieID && s.StartTime > now)
                    .OrderBy(s => s.StartTime)
                    .Select(s => (DateTime?)s.StartTime)
                    .FirstOrDefault(),
                TicketCount = db.Tickets.Count(t => t.Showtime.MovieID == movieData.MovieID)
            };


            // Lấy danh sách review của phim kèm user (chỉ lấy review cha - ParentReviewID == null)
            var parentReviewsQuery = (from r in db.Reviews
                                      join c in db.Customers on r.CustomerID equals c.CustomerID
                                      where r.MovieID == Movieid && r.ParentReviewID == null
                                      orderby r.ReviewID descending
                                      select new ReviewViewModel
                                      {
                                          ReviewID = r.ReviewID,
                                          CustomerID = r.CustomerID,
                                          CustomerName = c.CustomerName,
                                          MovieID = r.MovieID,
                                          Rating = r.Rating,
                                          Description = r.Description,
                                          ParentReviewID = r.ParentReviewID,
                                          Likes = r.Likes,
                                          IsLikedByCurrentUser = false
                                      }).ToList();

            foreach (var review in parentReviewsQuery)
            {
                review.IsLikedByCurrentUser = !string.IsNullOrEmpty(db.Reviews.FirstOrDefault(r => r.ReviewID == review.ReviewID)?.LikedUsers)
                                              && db.Reviews.FirstOrDefault(r => r.ReviewID == review.ReviewID)?.LikedUsers.Contains("|" + currentUserId + "|") == true;
            }


            // Phân trang review cha (5 review cha / trang)
            var parentReviewsPaged = parentReviewsQuery.ToPagedList(page, 5);
            ViewBag.ParentReviews = parentReviewsPaged;

            // Lấy toàn bộ reviews để xử lý show reply (reply không phân trang)
            var allReviews = (from r in db.Reviews
                              join c in db.Customers on r.CustomerID equals c.CustomerID
                              where r.MovieID == Movieid
                              select new ReviewViewModel
                              {
                                  ReviewID = r.ReviewID,
                                  CustomerID = r.CustomerID,
                                  CustomerName = c.CustomerName,
                                  MovieID = r.MovieID,
                                  Rating = r.Rating,
                                  Description = r.Description,
                                  ParentReviewID = r.ParentReviewID,
                                  Likes = r.Likes
                              }).ToList();
            ViewBag.Reviews = allReviews;
            //ViewBag.AllReviews = allReviews;
            return View(movie);  
        }


        [HttpPost]
        public ActionResult ToggleMovieLike(int movieId)
        {
            var customer = Session["User"] as Customer;
            if (customer == null)
                return Json(new { success = false, message = "Chưa đăng nhập." });

            var action = db.CustomerMovieActions
                .FirstOrDefault(a => a.CustomerID == customer.CustomerID && a.MovieID == movieId);

            if (action == null)
            {
                // Nếu chưa tồn tại, tạo mới
                action = new CustomerMovieAction
                {
                    CustomerID = customer.CustomerID,
                    MovieID = movieId,
                    IsLiked = true,
                    ActionDate = DateTime.Now
                };
                db.CustomerMovieActions.InsertOnSubmit(action);
            }
            else
            {
                // Nếu đã tồn tại, thì toggle trạng thái like
                action.IsLiked = !(action.IsLiked ?? false);
                action.ActionDate = DateTime.Now;
            }

            db.SubmitChanges();

            // Tính lại tổng lượt like sau khi cập nhật
            int likeCount = db.CustomerMovieActions.Count(a => a.MovieID == movieId && a.IsLiked == true);

            return Json(new { success = true, isLiked = action.IsLiked, likeCount = likeCount });
        }

        [HttpPost]
        public JsonResult ToggleMovieSave(int movieId)
        {
            var customer = Session["User"] as Customer;
            if (customer == null)
            {
                return Json(new { success = false, message = "Chưa đăng nhập." });
            }

            // Lấy hoặc tạo bản ghi action
            var action = db.CustomerMovieActions
                .SingleOrDefault(a => a.CustomerID == customer.CustomerID && a.MovieID == movieId);

            bool isSaved;

            if (action == null)
            {
                action = new CustomerMovieAction
                {
                    CustomerID = customer.CustomerID,
                    MovieID = movieId,
                    IsSaved = true,
                    IsLiked = false, // có thể null cũng được, tùy bạn
                    ActionDate = DateTime.Now
                };
                db.CustomerMovieActions.InsertOnSubmit(action);
                isSaved = true;
            }
            else
            {
                action.IsSaved = !(action.IsSaved ?? false); // xử lý null-safe
                action.ActionDate = DateTime.Now;
                isSaved = action.IsSaved == true;
            }

            db.SubmitChanges();

            return Json(new { success = true, isSaved = isSaved });
        }

        [HttpGet]
        public ActionResult Review(int movieId)
        {
            // Kiểm tra xem người dùng đã đăng nhập chưa
            if (Session["User"] == null || Session["User"].ToString() == "")
            {
                return RedirectToAction("Login", "User");
            }

            // Truy cập Customer từ session và lấy CustomerID
            var user = Session["User"] as Customer; // Ép kiểu an toàn
            if (user == null)
            {
                // Nếu không có user trong session, redirect đến đăng nhập
                return RedirectToAction("Login", "User");
            }

            var model = new ReviewViewModel
            {
                MovieID = movieId,
                CustomerID = user.CustomerID  // Lấy trực tiếp CustomerID từ session
            };
            return View(model);
        }

        // Action để xử lý việc lưu bình luận
        [HttpPost]
        public ActionResult Review(ReviewViewModel model)
        {
            // Kiểm tra đăng nhập
            if (Session["User"] == null || Session["User"].ToString() == "")
            {
                return RedirectToAction("Login", "User");
            }

            // Lấy thông tin user từ session
            var user = Session["User"] as Customer;
            if (user == null)
            {
                return RedirectToAction("Login", "User");
            }

            // Tạo review mới
            var review = new Review
            {
                CustomerID = user.CustomerID,
                MovieID = model.MovieID,
                Rating = model.Rating,
                Description = model.Description,
                Likes = 0,
                DateCreated = DateTime.Now
            };

            // Lưu vào database bằng LINQ to SQL
            db.Reviews.InsertOnSubmit(review);
            db.SubmitChanges();

            // Thông báo thành công
            TempData["SuccessMessage"] = "Đánh giá của bạn đã được gửi thành công!";

            // ✅ Redirect về Detail sau khi gửi xong
            return RedirectToAction("Detail", new { Movieid = model.MovieID });
        }

        [HttpPost]
        public JsonResult ToggleLike(int reviewId)
        {
            var user = Session["User"] as Customer;
            if (user == null)
            {
                return Json(new { success = false, message = "Bạn cần đăng nhập để thực hiện thao tác này." });
            }

            var userId = user.CustomerID;
            var review = db.Reviews.FirstOrDefault(r => r.ReviewID == reviewId);
            if (review == null)
            {
                return Json(new { success = false, message = "Review không tồn tại." });
            }

            if (string.IsNullOrEmpty(review.LikedUsers))
            {
                review.LikedUsers = "";
            }

            var likedUserIds = review.LikedUsers
                                      .Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries)
                                      .Select(int.Parse)
                                      .ToList();

            bool hasLiked = likedUserIds.Contains(userId);

            if (hasLiked)
            {
                likedUserIds.Remove(userId);
                review.Likes = Math.Max(review.Likes - 1, 0);
            }
            else
            {
                likedUserIds.Add(userId);
                review.Likes++;
            }

            review.LikedUsers = likedUserIds.Count > 0 ? "|" + string.Join("|", likedUserIds) + "|" : null;

            db.SubmitChanges();

            return Json(new { success = true, liked = !hasLiked, likes = review.Likes });
        }


        // Xóa review cha
        [HttpPost]
        public JsonResult DeleteParentReview(int reviewId)
        {
            try
            {
                var review = db.Reviews.FirstOrDefault(r => r.ReviewID == reviewId);
                if (review == null)
                {
                    return Json(new { success = false, message = "Review không tồn tại." });
                }

                var user = Session["User"] as Customer;
                bool isAdmin = user != null && user.Username.Contains("/admin");
                if (review.CustomerID != user.CustomerID && !isAdmin)
                {
                    return Json(new { success = false, message = "Bạn không có quyền xóa đánh giá này." });
                }

                // Xóa các review con nếu có
                var replies = db.Reviews.Where(r => r.ParentReviewID == review.ReviewID).ToList();
                foreach (var reply in replies)
                {
                    db.Reviews.DeleteOnSubmit(reply); // Xóa review con
                }

                db.Reviews.DeleteOnSubmit(review); // Xóa review cha
                db.SubmitChanges(); // Lưu thay đổi

                return Json(new { success = true, message = "Đánh giá và các reply đã được xóa." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        // Xóa review con (reply)
        [HttpPost]
        public JsonResult DeleteChildReview(int reviewId)
        {
            try
            {
                var review = db.Reviews.FirstOrDefault(r => r.ReviewID == reviewId);
                if (review == null)
                {
                    return Json(new { success = false, message = "Review không tồn tại." });
                }

                var user = Session["User"] as Customer;
                bool isAdmin = user != null && user.Username.Contains("/admin");
                if (review.CustomerID != user.CustomerID && !isAdmin)
                {
                    return Json(new { success = false, message = "Bạn không có quyền xóa đánh giá này." });
                }

                db.Reviews.DeleteOnSubmit(review); // Xóa review con
                db.SubmitChanges(); // Lưu thay đổi

                return Json(new { success = true, message = "Đánh giá con đã được xóa." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        [HttpPost]
        public JsonResult EditReview(int reviewId, int rating, string description)
        {
            var user = Session["User"] as Customer;
            if (user == null) return Json(new { success = false, message = "Bạn cần đăng nhập." });

            var review = db.Reviews.FirstOrDefault(r => r.ReviewID == reviewId);
            if (review == null) return Json(new { success = false, message = "Đánh giá không tồn tại." });

            bool isAdmin = user.Username.Contains("/admin");
            if (review.CustomerID != user.CustomerID && !isAdmin)
                return Json(new { success = false, message = "Bạn không có quyền chỉnh sửa." });

            review.Rating = rating;
            review.Description = description;
            db.SubmitChanges();

            return Json(new { success = true, message = "Chỉnh sửa đánh giá thành công." });
        }

        [HttpPost]
        public JsonResult EditReply(int reviewId, string description)
        {
            var user = Session["User"] as Customer;
            if (user == null) return Json(new { success = false, message = "Bạn cần đăng nhập." });

            var review = db.Reviews.FirstOrDefault(r => r.ReviewID == reviewId);
            if (review == null || review.ParentReviewID == null)
                return Json(new { success = false, message = "Bình luận không hợp lệ." });

            bool isAdmin = user.Username.Contains("/admin");
            if (review.CustomerID != user.CustomerID && !isAdmin)
                return Json(new { success = false, message = "Bạn không có quyền chỉnh sửa." });

            review.Description = description;
            db.SubmitChanges();

            return Json(new { success = true, message = "Chỉnh sửa bình luận thành công." });
        }


        [HttpPost]
        public JsonResult SubmitReply(int reviewId, string description)
        {
            try
            {
                // Kiểm tra người dùng đã đăng nhập chưa
                var user = Session["User"] as Customer;
                if (user == null)
                {
                    return Json(new { success = false, message = "You must be logged in to reply." });
                }

                // Tìm review cha dựa trên reviewId
                var parentReview = db.Reviews.FirstOrDefault(r => r.ReviewID == reviewId);
                if (parentReview == null)
                {
                    return Json(new { success = false, message = "Parent review not found." });
                }

                // Kiểm tra nếu description là null hoặc rỗng
                if (string.IsNullOrEmpty(description))
                {
                    return Json(new { success = false, message = "Please enter a reply description." });
                }

                // Tạo entity Review mới cho reply
                var reply = new Review
                {
                    CustomerID = user.CustomerID,
                    Description = description,
                    ParentReviewID = parentReview.ReviewID,
                    Rating = 1,
                    Likes = 0,
                    DateCreated = DateTime.Now,
                    MovieID = parentReview.MovieID  // Lấy MovieID từ review cha
                };

                // Lưu vào database
                db.Reviews.InsertOnSubmit(reply);
                db.SubmitChanges();

                return Json(new { success = true, message = "Reply submitted successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

    }
}