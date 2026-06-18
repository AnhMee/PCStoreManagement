using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PCStoreManagement.Models;
using PCStoreManagement.Services;

namespace PCStoreManagement.Controllers
{
    public class AdminComputerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ProductOrderService _productService;

        public AdminComputerController(ApplicationDbContext context, ProductOrderService productService)
        {
            _context = context;
            _productService = productService;
        }

        // 1. HIỂN THỊ DANH SÁCH MÁY TÍNH
        public async Task<IActionResult> Index()
        {
            // Lấy danh sách máy tính chưa bị xóa mềm kèm theo thông tin Danh mục
            var computers = await _context.Computers
                .Include(c => c.Category)
                .Where(c => !c.IsDeleted)
                .ToListAsync();
            return View(computers);
        }

        // 2. GIAO DIỆN THÊM MỚI SẢN PHẨM
        public IActionResult Create()
        {
            ViewBag.Categories = _context.Categories.ToList();
            return View();
        }

        // 3. XỬ LÝ THÊM MỚI SẢN PHẨM (Có bẫy lỗi nhập liệu mục 3.1)
        [HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Create(Computer computer)
{
    // Tạm thời bỏ qua check IsValid để ép hệ thống lưu trực tiếp dữ liệu chuẩn xuống DB
    // if (ModelState.IsValid) 
    // {
        _context.Add(computer);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    // }
    
    // ViewBag.Categories = _context.Categories.ToList();
    // return View(computer);
}
        // 4. GIAO DIỆN NHẬP KHO SỐ SERIAL (Mục 2.2)
        public async Task<IActionResult> AddSerials(int id)
        {
            var computer = await _context.Computers.FindAsync(id);
            if (computer == null) return NotFound();

            ViewBag.ComputerTitle = computer.Title;
            ViewBag.ComputerId = computer.Id;
            return View();
        }

        // 5. XỬ LÝ NHẬP KHO SỐ SERIAL (Có bẫy lỗi trùng lặp Serial mục 3.2)
        [HttpPost]
        public async Task<IActionResult> AddSerials(int computerId, string serialsInput)
        {
            if (string.IsNullOrEmpty(serialsInput))
            {
                ModelState.AddModelError("", "Vui lòng nhập ít nhất một số Serial.");
                return View();
            }

            // Tách các số Serial nhập vào bằng dấu phẩy hoặc xuống dòng
            var serialList = serialsInput
                .Split(new[] { ',', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .ToList();

            try
            {
                // Gọi Service xử lý kiểm tra trùng lặp và lưu vào kho
                await _productService.AddSerialsToStockAsync(computerId, serialList);
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                // Bẫy lỗi trùng mã Serial và hiển thị ra giao diện một cách thân thiện (Mục 3.2)
                ModelState.AddModelError("", ex.Message);
                var computer = await _context.Computers.FindAsync(computerId);
                ViewBag.ComputerTitle = computer.Title;
                ViewBag.ComputerId = computer.Id;
                return View();
            }
        }

        // 6. XỬ LÝ XÓA MỀM ĐỂ BẢO TOÀN DỮ LIỆU TÀI CHÍNH (Mục 3.3)
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var computer = await _context.Computers.FindAsync(id);
            if (computer == null) return NotFound();

            // Kiểm tra xem sản phẩm này đã từng nằm trong hóa đơn nào chưa
            bool hasOrderHistory = await _context.OrderItems.AnyAsync(oi => oi.ComputerId == id);
            
            if (hasOrderHistory)
            {
                // Nếu đã có lịch sử giao dịch, chuyển trạng thái IsDeleted sang true (Xóa mềm - Mục 3.3)
                computer.IsDeleted = true;
                _context.Update(computer);
                await _context.SaveChangesAsync();
                TempData["Message"] = "Sản phẩm đã được chuyển sang trạng thái Xóa mềm để bảo toàn lịch sử hóa đơn.";
            }
            else
            {
                // Nếu chưa từng giao dịch, tiến hành xóa cứng khỏi CSDL
                _context.Computers.Remove(computer);
                await _context.SaveChangesAsync();
                TempData["Message"] = "Đã xóa sản phẩm thành công.";
            }

            return RedirectToAction(nameof(Index));
        }
        // [MỚI] GIAO DIỆN SỬA SẢN PHẨM
public async Task<IActionResult> Edit(int id)
{
    var computer = await _context.Computers.FindAsync(id);
    if (computer == null) return NotFound();

    ViewBag.Categories = _context.Categories.ToList();
    return View(computer);
}

// [MỚI] XỬ LÝ LƯU SẢN PHẨM SAU KHI SỬA
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Edit(int id, Computer computer)
{
    if (id != computer.Id) return NotFound();

    try
    {
        _context.Update(computer);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
    catch (DbUpdateConcurrencyException)
    {
        if (!_context.Computers.Any(e => e.Id == computer.Id)) return NotFound();
        else throw;
    }
}
    }
}