
namespace backend.Repositories
{
    public class BookingRepository : IBookingRepository
    {
        private readonly BookifyDbContext _context;
        public BookingRepository(BookifyDbContext context)
        {
            _context = context;
        }
        public async Task<Booking> CreateBookingAsync(CreateBookingDto createBookingDto, string UserId)
        {
            var room = await _context.Rooms
                .Include(r=>r.RoomType).FirstOrDefaultAsync(r => r.RoomId == createBookingDto.RoomId);
            if (room == null)
                return null;
            var pricePerNight = room.RoomType.PricePerNight;
            var numberOfNights = (createBookingDto.CheckOut - createBookingDto.CheckIn).Days;
            if (numberOfNights <= 0)
                numberOfNights = 1;
            var TotalAmount = pricePerNight * numberOfNights;
            var newBooking = new Booking
            {
                RoomId = createBookingDto.RoomId,
                UserId = UserId, // parameter from token
                CheckInDate = createBookingDto.CheckIn,
                CheckOutDate = createBookingDto.CheckOut,
                BookingDate = DateTime.UtcNow,
                TotalAmount = TotalAmount,
                bookingStatus = BookingStatus.Pending
            };
            await _context.Bookings.AddAsync(newBooking);
            await _context.SaveChangesAsync();
            return newBooking;
        }
        public async Task<IEnumerable<BookingDto>> GetUserBookingsAsync(string userId)
        {
            return await _context.Bookings.Where(b => b.UserId == userId)
                .Include(b => b.Room).ThenInclude(r => r.RoomType).Include(b => b.Payment)
                .Select(b=> new BookingDto
                {
                    //booking props
                    BookingId = b.BookingId,
                    CheckInDate = b.CheckInDate,
                    CheckOutDate = b.CheckOutDate,
                    BookingDate = b.BookingDate,
                    TotalCost = b.TotalAmount,
                    Status = b.bookingStatus.ToString(),
                    //room props
                    RoomNumber = b.Room.RoomNumber,
                    Floor = b.Room.Floor,
                    RoomTypeName = b.Room.RoomType.Name,
                    // Payment props
                    PaymentMethod = b.Payment != null ? b.Payment.Method.ToString() : "N/A",
                    PaymentStatus = b.Payment != null ? b.Payment.Status.ToString() : "N/A"

                })
                .ToListAsync();
        }

        public Task<BookingDto> GetBookingByIdAsync(int bookingId, string userId)
        {
            var booking = _context.Bookings
                .Where(b => b.BookingId == bookingId && b.UserId == userId)
                .Include(b => b.Room).ThenInclude(r => r.RoomType)
                .Include(b => b.Payment)
                .Select(b => new BookingDto
                {
                    //booking props
                    BookingId = b.BookingId,
                    CheckInDate = b.CheckInDate,
                    CheckOutDate = b.CheckOutDate,
                    BookingDate = b.BookingDate,
                    TotalCost = b.TotalAmount,
                    Status = b.bookingStatus.ToString(),
                    //room props
                    RoomNumber = b.Room.RoomNumber,
                    Floor = b.Room.Floor,
                    RoomTypeName = b.Room.RoomType.Name,
                    // Payment props
                    PaymentMethod = b.Payment != null ? b.Payment.Method.ToString() : "N/A",
                    PaymentStatus = b.Payment != null ? b.Payment.Status.ToString() : "N/A"
                })
                .FirstOrDefaultAsync();
            return booking;
        }



        public async Task<bool> UpdateBookingStatusAsync(int bookingId, BookingStatus newStatus)
        {
            // 1. ابحث عن الـ Entity الأصلية في الداتا بيز
            var bookingToUpdate = await _context.Bookings.FindAsync(bookingId);

            // 2. اتأكد إنها (مش موجودة)
            if (bookingToUpdate == null)
            {
                return false; // (ارجع "فشل" - ملقناش الحجز ده أصلاً)
            }

            // 3. لو موجودة، عدل الحالة
            bookingToUpdate.bookingStatus = newStatus;

            // 4. (اختياري) إخبار الـ DbContext أن الحالة "تعدلت"
            _context.Entry(bookingToUpdate).State = EntityState.Modified;

            // 5. حفظ التغييرات
            await _context.SaveChangesAsync();

            return true; // (ارجع "نجاح" - تم التعديل)
        }
    }
}
