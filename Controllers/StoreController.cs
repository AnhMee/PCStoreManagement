using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCStoreManagement.Models;
using PCStoreManagement.Services;
using System.Text.Json;

namespace PCStoreManagement.Controllers
{
    public class StoreController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ProductOrderService _orderService;

        public StoreController(ApplicationDbContext context, ProductOrderService orderService)
        {
            _context = context;
            _orderService = orderService;
        }

        // 1. HIỂN THỊ DANH SÁCH SẢN PHẨM & BỘ LỌC NÂNG CAO (Mục 1.1)
        public async Task<IActionResult> Index(string searchName, int? categoryId, decimal? minPrice, decimal? maxPrice)
        {
            // Lấy sản phẩm chưa bị xóa mềm
            var query = _context.Computers.Include(c => c.Category).Where(c => !c.IsDeleted).AsQueryable();

            // Lọc theo tên sản phẩm
            if (!string.IsNullOrEmpty(searchName))
                query = query.Where(c => c.Title.Contains(searchName));

            // Lọc nâng cao theo Danh mục (Laptop, PC, Linh kiện)
            if (categoryId.HasValue)
                query = query.Where(c => c.CategoryId == categoryId.Value);

            // Lọc nâng cao theo khoảng giá tiền
            if (minPrice.HasValue)
                query = query.Where(c => c.Price >= minPrice.Value);
            if (maxPrice.HasValue)
                query = query.Where(c => c.Price <= maxPrice.Value);

            ViewBag.Categories = await _context.Categories.ToListAsync();
            return View(await query.ToListAsync());
        }

        // 2. GIAO DIỆN GIỎ HÀNG (Mục 1.1)
        public IActionResult Cart()
        {
            var cart = GetCartFromSession();
            var cartVM = new List<CartItemViewModel>();

            foreach (var item in cart)
            {
                var product = _context.Computers.Find(item.Key);
                if (product != null)
                {
                    // Đếm số lượng máy thực tế còn "Sẵn có" trong kho để hiển thị
                    int stock = _context.ComputerSerials.Count(s => s.ComputerId == product.Id && s.Status == "Sẵn có");

                    cartVM.Add(new CartItemViewModel
                    {
                        ComputerId = product.Id,
                        Title = product.Title,
                        Price = product.Price,
                        Quantity = item.Value,
                        StockAvailable = stock
                    });
                }
            }
            return View(cartVM);
        }

        // 3. THÊM SẢN PHẨM VÀO GIỎ HÀNG ĐỘNG
        [HttpPost]
        public IActionResult AddToCart(int computerId)
        {
            var cart = GetCartFromSession();
            
            // Đếm kho thực tế trước khi cho thêm vào giỏ
            int stock = _context.ComputerSerials.Count(s => s.ComputerId == computerId && s.Status == "Sẵn có");
            
            int currentQtyInCart = cart.ContainsKey(computerId) ? cart[computerId] : 0;

            if (currentQtyInCart + 1 > stock)
            {
                TempData["Error"] = "Không thể thêm! Số lượng trong giỏ hàng đã đạt giới hạn tồn kho khả dụng."; // Mục 1.1 (Kiểm tra kho)
                return RedirectToAction(nameof(Index));
            }

            if (cart.ContainsKey(computerId))
                cart[computerId]++;
            else
                cart[computerId] = 1;

            SaveCartToSession(cart);
            return RedirectToAction(nameof(Cart));
        }

        // 4. XỬ LÝ ĐẶT HÀNG & THANH TOÁN (Bẫy lỗi tồn kho, Race Condition mục 3.2)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(Order order)
        {
            var cart = GetCartFromSession();
            if (cart.Count == 0)
            {
                ModelState.AddModelError("", "Giỏ hàng của bạn đang trống.");
                return View("Cart", new List<CartItemViewModel>());
            }

            if (!ModelState.IsValid) // Bẫy lỗi định dạng khách hàng điền sai SĐT, Email (Mục 3.1)
            {
                return View("Cart", GetCartViewModelList(cart));
            }

            try
            {
                // Gọi hàm xử lý Transaction khóa dữ liệu đã viết ở Giai đoạn trước
                await _orderService.CreateOrderWithLockAsync(order, cart);
                
                // Clear giỏ hàng sau khi đặt thành công
                HttpContext.Session.Remove("Cart");
                return View("OrderSuccess", order);
            }
            catch (Exception ex)
            {
                // Bẫy lỗi Race Condition mua sản phẩm cuối cùng hoặc đặt vượt kho
                ModelState.AddModelError("", ex.Message);
                return View("Cart", GetCartViewModelList(cart));
            }
        }

        // --- CÁC HÀM TRỢ GIÚP QUẢN LÝ SESSION GIỎ HÀNG ---
        private Dictionary<int, int> GetCartFromSession()
        {
            var sessionData = HttpContext.Session.GetString("Cart");
            return sessionData == null ? new Dictionary<int, int>() : JsonSerializer.Deserialize<Dictionary<int, int>>(sessionData);
        }

        private void SaveCartToSession(Dictionary<int, int> cart)
        {
            HttpContext.Session.SetString("Cart", JsonSerializer.Serialize(cart));
        }

        private List<CartItemViewModel> GetCartViewModelList(Dictionary<int, int> cart)
        {
            return cart.Select(item => {
                var p = _context.Computers.Find(item.Key);
                return new CartItemViewModel {
                    ComputerId = p.Id, Title = p.Title, Price = p.Price, Quantity = item.Value,
                    StockAvailable = _context.ComputerSerials.Count(s => s.ComputerId == p.Id && s.Status == "Sẵn có")
                };
            }).ToList();
        }
    }

    // Lớp ViewModel bổ trợ hiển thị Giỏ hàng
    public class CartItemViewModel
    {
        public int ComputerId { get; set; }
        public string Title { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public int StockAvailable { get; set; }
    }
}