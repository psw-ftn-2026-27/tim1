using Exploration.Application.TourBookings;
using Exploration.Domain.TourBookings;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourBookings;

internal sealed class TourBookingRepository : ITourBookingRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourBookingRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TourBooking?> GetByIdAsync(Guid id)
    {
        return _dbContext.TourBookings.FirstOrDefaultAsync(booking => booking.Id == id);
    }

    public Task<TourBooking?> GetByNoticeIdAsync(Guid noticeId)
    {
        return _dbContext.TourBookings.FirstOrDefaultAsync(booking => booking.Notices.Any(notice => notice.Id == noticeId));
    }

    public Task<List<TourBooking>> GetDepartingBetweenAsync(DateTime from, DateTime to)
    {
        return _dbContext.TourBookings
            .Where(booking => booking.Departure >= from && booking.Departure < to)
            .ToListAsync();
    }

    public Task<List<TourBooking>> GetByTouristAndTourDepartingBetweenAsync(Guid touristId, Guid tourId, DateTime from, DateTime to)
    {
        return _dbContext.TourBookings
            .Where(booking => booking.TouristId == touristId
                && booking.TourId == tourId
                && booking.Departure >= from
                && booking.Departure < to)
            .ToListAsync();
    }

    public Task<List<TourBooking>> GetByTouristAsync(Guid touristId)
    {
        return _dbContext.TourBookings.Where(booking => booking.TouristId == touristId).ToListAsync();
    }

    public void Add(TourBooking booking)
    {
        _dbContext.TourBookings.Add(booking);
    }
}
