using Microsoft.EntityFrameworkCore;
using PCStoreManagement.Models;

namespace PCStoreManagement.Services
{
    public class ProductOrderService
    {
        private readonly ApplicationDbContext _context;

        public ProductOrderService(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. NGHIỆP VỤ NHẬP KHO: Bẫy lỗi trùng lặp Số Serial (Yêu cầu đề bài mục 3.2)
        public async Task AddSerialsToStockAsync(int computerId, List<string> serialList)
        {
            foreach (var sn in serialList)
            {
                // Kiểm tra xem số Serial này đã tồn tại trong hệ thống chưa
                bool isExist = await _context.ComputerSerials.AnyAsync(s => s.SerialNumber == sn);
                if (isExist)
                {
                    // Chặn lại và quăng ngoại lệ thông báo trực quan cho Admin
                    throw new InvalidOperationException($"Mã Serial [{sn}] đã tồn tại trên hệ thống, vui lòng kiểm tra lại!");
                }

                var newSerial = new ComputerSerial
                {
                    ComputerId = computerId,
                    SerialNumber = sn,
                    Status = "Sẵn có"
                };
                _context.ComputerSerials.Add(newSerial);
            }
            await _context.SaveChangesAsync();
        }

        // 2. NGHIỆP VỤ ĐẶT HÀNG: Xử lý trừ kho tự động và chống lỗi Race Condition (Mục 3.2)
        public async Task<Order> CreateOrderWithLockAsync(Order order, Dictionary<int, int> cartItems)
        {
            // Sử dụng Transaction với mức độ cô lập cao nhất (Serializable) để khóa dữ liệu khi có nhiều người mua cùng lúc
            using (var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
            {
                try
                {
                    decimal total = 0;

                    foreach (var item in cartItems)
                    {
                        int computerId = item.Key;
                        int quantityRequested = item.Value;

                        // Lấy danh sách số Serial còn "Sẵn có" của sản phẩm này trong kho
                        var availableSerials = await _context.ComputerSerials
                            .Where(s => s.ComputerId == computerId && s.Status == "Sẵn có")
                            .ToListAsync();

                        // Bẫy lỗi nếu số lượng khách đặt vượt quá số lượng thực tế còn trong kho
                        if (availableSerials.Count < quantityRequested)
                        {
                            throw new Exception("Sản phẩm đã hết hàng hoặc không đủ số lượng trong lúc bạn thao tác!");
                        }

                        // Tiến hành gán số Serial cụ thể vào Chi tiết hóa đơn và cập nhật trạng thái kho
                        for (int i = 0; i < quantityRequested; i++)
                        {
                            var targetSerial = availableSerials[i];
                            var computerProduct = await _context.Computers.FindAsync(computerId);

                            var orderItem = new OrderItem
                            {
                                ComputerId = computerId,
                                Price = computerProduct.Price,
                                SerialNumber = targetSerial.SerialNumber // Gắn số Serial vào hóa đơn phục vụ bảo hành sau này
                            };
                            order.OrderItems.Add(orderItem);

                            // Đánh dấu số Serial này đã được bán
                            targetSerial.Status = "Đã bán";
                            total += computerProduct.Price;
                        }
                    }

                    order.TotalPrice = total;
                    _context.Orders.Add(order);
                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync(); // Xác nhận giao dịch thành công toàn vẹn
                    return order;
                }
                catch (Exception)
                {
                    await transaction.RollbackAsync(); // Hoàn tác (hủy bỏ) toàn bộ thao tác nếu xảy ra lỗi giữa chừng
                    throw;
                }
            }
        }
    }
}