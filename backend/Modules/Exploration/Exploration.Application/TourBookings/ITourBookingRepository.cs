using Exploration.Domain.TourBookings;

namespace Exploration.Application.TourBookings;

public interface ITourBookingRepository
{
    Task<TourBooking?> GetByIdAsync(Guid id);
    Task<TourBooking?> GetByNoticeIdAsync(Guid noticeId);
    // The bookings whose departure, in UTC, is at or after the first moment and before the second.
    Task<List<TourBooking>> GetDepartingBetweenAsync(DateTime from, DateTime to);
    Task<List<TourBooking>> GetByTouristAndTourDepartingBetweenAsync(Guid touristId, Guid tourId, DateTime from, DateTime to);
    Task<List<TourBooking>> GetByTouristAsync(Guid touristId);
    void Add(TourBooking booking);
}
