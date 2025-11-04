namespace backend.Interfaces
{
    public interface IBookingRepository
    {
        Task<Booking> CreateBookingAsync(CreateBookingDto createBookingDto,string UserId);
        Task<BookingDto> GetBookingByIdAsync(int bookingId, string userId);
        Task<IEnumerable<BookingDto>> GetUserBookingsAsync(string userId);
        Task<bool> UpdateBookingStatusAsync(int bookingId, BookingStatus newStatus);
    }
}
