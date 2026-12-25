using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using _89244020117_DaoNgocHoangYen.Data;
using _89244020117_DaoNgocHoangYen.Extension;
using _89244020117_DaoNgocHoangYen.Models;

namespace _89244020117_DaoNgocHoangYen.Controllers
{
    public class MoviesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _config;
        private readonly ILogger<MoviesController> _logger;
        private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".gif", ".webp"
        };

        public MoviesController(
            ApplicationDbContext context,
            IWebHostEnvironment env,
            IConfiguration config,
            ILogger<MoviesController> logger)
        {
            _context = context;
            _env = env;
            _config = config;
            _logger = logger;
        }

        // GET: Movies
        public async Task<IActionResult> Index()
        {
            var applicationDbContext = _context.Movies.Include(m => m.GenreObj);
            return View(await applicationDbContext.ToListAsync());
        }

        public async Task<IActionResult> AddToCart(int id)
        {
            var movie = await _context.Movies.FirstOrDefaultAsync(x => x.ID == id);
            if (movie == null)
            {
                return RedirectToAction(nameof(Index));
            }

            var hoaDon = await GetCartAsync();
            var chiTietHoaDon = hoaDon.ChiTietHoaDons.FirstOrDefault(x => x.MaMovie == id);

            if (chiTietHoaDon == null)
            {
                chiTietHoaDon = new ChiTietHoaDon
                {
                    MaMovie = id,
                    MovieObj = movie,
                    SoLuong = 1
                };
                hoaDon.ChiTietHoaDons.Add(chiTietHoaDon);
            }
            else
            {
                chiTietHoaDon.SoLuong++;
            }

            hoaDon.TongTien = hoaDon.ChiTietHoaDons.Sum(x => x.SoLuong * x.MovieObj.Price);
            HttpContext.Session.Set("HoaDon", hoaDon);

            return View(hoaDon);
        }

        public async Task<IActionResult> Cart()
        {
            var hoaDon = await GetCartAsync();
            return View("AddToCart", hoaDon);
        }

        public async Task<IActionResult> RemoveFromCart(int maMovies)
        {
            var hoaDon = await GetCartAsync();
            var chiTietHoaDon = hoaDon.ChiTietHoaDons.FirstOrDefault(x => x.MaMovie == maMovies);

            if (chiTietHoaDon != null)
            {
                hoaDon.ChiTietHoaDons.Remove(chiTietHoaDon);
            }

            hoaDon.TongTien = hoaDon.ChiTietHoaDons.Sum(x => x.SoLuong * x.MovieObj.Price);
            HttpContext.Session.Set("HoaDon", hoaDon);

            return View("AddToCart", hoaDon);
        }

        [HttpGet]
        public IActionResult Checkout()
        {
            return View(new ShippingDetail { ReleaseDate = DateTime.Today });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(ShippingDetail detail)
        {
            if (detail == null)
            {
                return BadRequest();
            }

            var hoaDon = await GetCartAsync();
            if (hoaDon.ChiTietHoaDons.Count == 0)
            {
                ModelState.AddModelError(string.Empty, "Giỏ hàng của bạn đang trống.");
            }

            if (!ModelState.IsValid)
            {
                return View(detail);
            }

            if (detail.ReleaseDate == default)
            {
                detail.ReleaseDate = DateTime.Today;
            }

            var order = new HoaDon
            {
                NgayLap = DateTime.Now,
                TongTien = hoaDon.TongTien
            };

            foreach (var item in hoaDon.ChiTietHoaDons)
            {
                order.ChiTietHoaDons.Add(new ChiTietHoaDon
                {
                    MaMovie = item.MaMovie,
                    SoLuong = item.SoLuong
                });
            }

            _context.HoaDons.Add(order);
            _context.ShippingDetails.Add(detail);
            await _context.SaveChangesAsync();

            static string Encode(string value) => System.Net.WebUtility.HtmlEncode(value);
            var body = new StringBuilder()
                .AppendLine("<p>Đơn hàng mới đã được gửi.</p><hr />")
                .AppendLine("<p>Sản phẩm:</p><ul>");

            foreach (var item in hoaDon.ChiTietHoaDons)
            {
                var subtotal = item.MovieObj.Price * item.SoLuong;
                body.AppendLine($"<li>{item.SoLuong} x {Encode(item.MovieObj.Title)} (tạm tính: {subtotal:N0} VNĐ)</li>");
            }

            body.AppendLine("</ul>")
                .AppendLine($"<p>Tổng đơn hàng: {hoaDon.TongTien:N0} VNĐ</p><hr />")
                .AppendLine($"<p>Giao đến:<br/>{Encode(detail.Name)}<br/>{Encode(detail.Address)}<br/>{Encode(detail.Mobile)}</p>");

            var gmail = _config["Email:Address"];
            var appPassword = _config["Email:AppPassword"];
            var emailSent = false;
            if (string.IsNullOrWhiteSpace(gmail)
                || string.IsNullOrWhiteSpace(appPassword)
                || !MailAddress.TryCreate(gmail, out _))
            {
                _logger.LogWarning("Đơn hàng {OrderId} đã lưu nhưng chưa gửi email: cấu hình SMTP chưa đầy đủ hoặc địa chỉ gửi không hợp lệ.", order.MaHoaDon);
            }
            else
            {
                emailSent = await EmailServiceNew.SendMailGoogleSmtp(
                    gmail,
                    detail.Email,
                    "Đơn hàng mới",
                    body.ToString(),
                    gmail,
                    appPassword);

                if (!emailSent)
                {
                    _logger.LogWarning("Đơn hàng {OrderId} đã lưu nhưng gửi email thất bại.", order.MaHoaDon);
                }
            }

            HttpContext.Session.Remove("HoaDon");
            return View("CheckoutCompleted", new OrderConfirmationViewModel
            {
                CustomerName = detail.Name,
                OrderId = order.MaHoaDon,
                Total = order.TongTien,
                Email = detail.Email,
                EmailSent = emailSent
            });
        }

        // GET: Movies/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var movie = await _context.Movies
                .Include(m => m.GenreObj)
                .FirstOrDefaultAsync(m => m.ID == id);
            if (movie == null)
            {
                return NotFound();
            }

            return View(movie);
        }

        // GET: Movies/Create
        public IActionResult Create()
        {
            ViewData["GenreID"] = new SelectList(_context.Genres, "ID", "Name");
            return View();
        }

        // POST: Movies/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,Summary,ReleaseDate,Genre,GenreID,Price,Rated,PictureUpload")] Movie movie)
        {
            if (movie.PictureUpload != null && movie.PictureUpload.Length > 0 && !IsAllowedImage(movie.PictureUpload))
            {
                ModelState.AddModelError(nameof(Movie.PictureUpload), "Chỉ chấp nhận ảnh JPG, JPEG, PNG, GIF hoặc WEBP.");
            }

            if (ModelState.IsValid)
            {
                movie.PicturePath = await SaveImageAsync(movie.PictureUpload) ?? "/images/noimage.jpg";
                _context.Add(movie);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["GenreID"] = new SelectList(_context.Genres, "ID", "Name", movie.GenreID);
            return View(movie);
        }

        // GET: Movies/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var movie = await _context.Movies.FindAsync(id);
            if (movie == null)
            {
                return NotFound();
            }
            ViewData["GenreID"] = new SelectList(_context.Genres, "ID", "Name", movie.GenreID);
            return View(movie);
        }

        // POST: Movies/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ID,Title,Summary,ReleaseDate,Genre,GenreID,Price,Rated,PicturePath,PictureUpload")] Movie movie)
        {
            if (id != movie.ID)
            {
                return NotFound();
            }

            var existingMovie = await _context.Movies.FindAsync(id);
            if (existingMovie == null)
            {
                return NotFound();
            }

            if (movie.PictureUpload != null && movie.PictureUpload.Length > 0 && !IsAllowedImage(movie.PictureUpload))
            {
                ModelState.AddModelError(nameof(Movie.PictureUpload), "Chỉ chấp nhận ảnh JPG, JPEG, PNG, GIF hoặc WEBP.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    existingMovie.Title = movie.Title;
                    existingMovie.Summary = movie.Summary;
                    existingMovie.ReleaseDate = movie.ReleaseDate;
                    existingMovie.Genre = movie.Genre;
                    existingMovie.GenreID = movie.GenreID;
                    existingMovie.Price = movie.Price;
                    existingMovie.Rated = movie.Rated;

                    var newPath = await SaveImageAsync(movie.PictureUpload);
                    if (newPath != null)
                    {
                        existingMovie.PicturePath = newPath;
                    }
                    else if (string.IsNullOrEmpty(existingMovie.PicturePath))
                    {
                        existingMovie.PicturePath = "/images/noimage.jpg";
                    }

                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MovieExists(movie.ID))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            movie.PicturePath = existingMovie.PicturePath;
            ViewData["GenreID"] = new SelectList(_context.Genres, "ID", "Name", movie.GenreID);
            return View(movie);
        }

        // GET: Movies/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var movie = await _context.Movies
                .Include(m => m.GenreObj)
                .FirstOrDefaultAsync(m => m.ID == id);
            if (movie == null)
            {
                return NotFound();
            }

            return View(movie);
        }

        // POST: Movies/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var movie = await _context.Movies.FindAsync(id);
            if (movie != null)
            {
                _context.Movies.Remove(movie);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MovieExists(int id)
        {
            return _context.Movies.Any(e => e.ID == id);
        }

        private static bool IsAllowedImage(IFormFile file)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            return AllowedImageExtensions.Contains(ext);
        }

        private async Task<HoaDon> GetCartAsync()
        {
            var cart = HttpContext.Session.Get<HoaDon>("HoaDon") ?? new HoaDon();
            cart.ChiTietHoaDons ??= new List<ChiTietHoaDon>();

            var validDetails = cart.ChiTietHoaDons
                .Where(item => item != null && item.MaMovie > 0 && item.SoLuong > 0)
                .ToList();
            if (validDetails.Count != cart.ChiTietHoaDons.Count)
            {
                _logger.LogWarning("Đã loại bỏ dòng giỏ hàng không hợp lệ khỏi session.");
            }

            var movieIds = validDetails.Select(item => item.MaMovie).Distinct().ToList();
            var movies = movieIds.Count == 0
                ? new Dictionary<int, Movie>()
                : await _context.Movies
                    .Where(movie => movieIds.Contains(movie.ID))
                    .ToDictionaryAsync(movie => movie.ID);

            cart.ChiTietHoaDons = validDetails
                .Where(item => movies.ContainsKey(item.MaMovie))
                .ToList();

            if (cart.ChiTietHoaDons.Count != validDetails.Count)
            {
                _logger.LogWarning("Đã loại bỏ sản phẩm không còn tồn tại khỏi giỏ hàng.");
            }

            foreach (var item in cart.ChiTietHoaDons)
            {
                item.MovieObj = movies[item.MaMovie];
            }

            cart.TongTien = cart.ChiTietHoaDons.Sum(item => item.SoLuong * item.MovieObj.Price);
            HttpContext.Session.Set("HoaDon", cart);
            return cart;
        }

        private async Task<string> SaveImageAsync(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return null;
            }

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedImageExtensions.Contains(ext))
            {
                return null;
            }

            var webRootPath = string.IsNullOrWhiteSpace(_env.WebRootPath)
                ? Path.Combine(_env.ContentRootPath, "wwwroot")
                : _env.WebRootPath;
            var folder = Path.Combine(webRootPath, "images");
            Directory.CreateDirectory(folder);

            var fileName = Guid.NewGuid().ToString("N") + ext;
            var filePath = Path.Combine(folder, fileName);
            using var stream = System.IO.File.Create(filePath);
            await file.CopyToAsync(stream);

            return "/images/" + fileName;
        }
    }
}
