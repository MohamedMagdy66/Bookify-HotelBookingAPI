
namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class BookingsController : ControllerBase
    {
        private readonly IBookingRepository _bookingRepository;
        private readonly IRoomRepository _roomRepository; // (علشان نتأكد إن الغرفة موجودة)
        private readonly UserManager<ApplicationUser> _userManager; // (علشان نجيب ID اليوزر)
        public BookingsController(IBookingRepository bookingRepository, IRoomRepository roomRepository, UserManager<ApplicationUser> userManager)
        {
            _bookingRepository = bookingRepository;
            _roomRepository = roomRepository;
            _userManager = userManager;
        }
  
       
        [HttpPost] // POST: /api/bookings
        public async Task<IActionResult> CreateBooking([FromBody] CreateBookingDto bookingDto)
        {
            // 1. نتأكد إن البيانات اللي جاية (DTO) سليمة
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // --- 2. (الأمان) جلب الـ ID بتاع اليوزر من التوكن ---
            // إحنا "بنثق" في التوكن، مش في أي ID جاي من الفرونت إند
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Unauthorized("User ID not found in token.");
            }

            // --- 3. (التحقق) نتأكد إن الغرفة موجودة ---
            var room = await _roomRepository.GetRoomEntityByIdAsync(bookingDto.RoomId);
            if (room == null)
            {
                return BadRequest("Invalid Room ID.");
            }

            // (هنا المفروض نضيف "لوجيك" يتأكد إن الغرفة "متاحة" في التواريخ دي، 
            //  بس هنتخطاها للتبسيط حالياً)

            // --- 4. (الإنشاء) نطلب من "المطبخ" إنشاء الحجز ---
            var newBooking = await _bookingRepository.CreateBookingAsync(bookingDto, userId);

            if (newBooking == null)
            {
                // ده معناه إن الـ Repository رفضه (لأي سبب، زي السعر 0)
                return BadRequest("Could not create booking.");
            }


            // --- 5. (التحويل والرد) ---
            // (الكود الجديد)
            // بعد ما الحجز اتعمل (بقى معاه ID)، نطلب من المطبخ
            // "الإيصال" (DTO) الجاهز بتاع الحجز ده
            var bookingDtoResponse = await _bookingRepository.GetBookingByIdAsync(newBooking.BookingId, userId);

            // ونرجع "الإيصال" النظيف (DTO) للعميل
            return Ok(bookingDtoResponse);
        }
        // GET: /api/bookings/my-bookings
        [HttpGet("my-bookings")]
        public async Task<IActionResult> GetUserBookings()
        {
            // 1. (الأمان) جلب الـ ID بتاع اليوزر من التوكن
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Unauthorized("User ID not found in token.");
            }

            // 2. (الويتر) بيطلب من (المطبخ) كل "إيصالات" اليوزر ده
            var bookings = await _bookingRepository.GetUserBookingsAsync(userId);

            // 3. بنرجع اللستة (حتى لو فاضية)
            return Ok(bookings);
        }
        // GET: /api/bookings/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetBookingById(int id)
        {
            // 1. (الأمان) جلب الـ ID بتاع اليوزر من التوكن
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Unauthorized("User ID not found in token.");
            }

            // 2. (الويتر) بيطلب من (المطبخ) "الإيصال" المحدد
            // (لاحظ إننا بنبعت الـ bookingId والـ userId للأمان)
            var booking = await _bookingRepository.GetBookingByIdAsync(id, userId);

            // 3. (الويتر) بياخد قرار بناءً على الرد
            if (booking == null)
            {
                // لو المطبخ قال "null" (لأن الـ ID غلط أو الحجز مش بتاعه)
                return NotFound("Booking not found or you do not have permission.");
            }

            // 4. لو موجود، الويتر بيرجعه
            return Ok(booking);
        }


    }
}
