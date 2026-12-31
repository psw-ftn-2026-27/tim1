using Exploration.Application.AvailabilitySchedules;
using Exploration.Application.TourBookings;
using Exploration.Application.Tours;
using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.TourBookings;
using Exploration.Domain.Tours;
using Hospitality.Contracts;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourScheduling;

public sealed class TourSchedulingService
{
    private readonly ITourBookingRepository _bookingRepository;
    private readonly ITourRepository _tourRepository;
    private readonly IAvailabilityScheduleRepository _scheduleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPaymentApi _paymentApi;
    private readonly IHospitalityApi _hospitalityApi;
    private readonly DeparturePlanner _departurePlanner;
    private readonly TourBookingPlanner _bookingPlanner;

    public TourSchedulingService(
        ITourBookingRepository bookingRepository,
        ITourRepository tourRepository,
        IAvailabilityScheduleRepository scheduleRepository,
        IUnitOfWork unitOfWork,
        IPaymentApi paymentApi,
        IHospitalityApi hospitalityApi,
        DeparturePlanner departurePlanner,
        TourBookingPlanner bookingPlanner)
    {
        _bookingRepository = bookingRepository;
        _tourRepository = tourRepository;
        _scheduleRepository = scheduleRepository;
        _unitOfWork = unitOfWork;
        _paymentApi = paymentApi;
        _hospitalityApi = hospitalityApi;
        _departurePlanner = departurePlanner;
        _bookingPlanner = bookingPlanner;
    }

    // Also books a suggested departure. The room counts the bookings of the chosen day.
    public async Task BookTourAsync(Guid touristId, BookTourDto dto)
    {
        var tour = await _tourRepository.GetByIdAsync(dto.TourId)
            ?? throw new NotFoundException($"Tour {dto.TourId} does not exist.");
        var schedule = await _scheduleRepository.GetByTourIdAsync(dto.TourId);
        var purchased = await _paymentApi.HasPurchasedAsync(touristId, ProductType.Tour, dto.TourId);
        var facts = await GetVenueFactsAsync(tour);
        var bookings = await _bookingRepository.GetDepartingBetweenAsync(
            _bookingPlanner.ToUtc(dto.Date, TimeOnly.MinValue), _bookingPlanner.ToUtc(dto.Date.AddDays(1), TimeOnly.MinValue));
        var transport = _departurePlanner.ChooseTransport(tour, dto.Transport);

        var booking = _bookingPlanner.Book(
            touristId, tour, schedule, transport, dto.Date, dto.Departure, dto.People, facts, bookings, DateTime.UtcNow, purchased);
        _bookingRepository.Add(booking);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeclineSuggestionAsync(Guid touristId, Guid bookingId)
    {
        var booking = await GetOwnedBookingAsync(touristId, bookingId);

        booking.DeclineSuggestion();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CancelBookingAsync(Guid touristId, Guid bookingId)
    {
        var booking = await GetOwnedBookingAsync(touristId, bookingId);

        booking.Cancel(DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<TourBooking> GetOwnedBookingAsync(Guid touristId, Guid bookingId)
    {
        var booking = await _bookingRepository.GetByIdAsync(bookingId);
        if (booking is null || booking.TouristId != touristId)
        {
            throw new NotFoundException($"Booking {bookingId} does not exist.");
        }
        return booking;
    }

    // Premium belongs to the venue's owner, so Payment is asked about the owner Hospitality names.
    private async Task<List<VenueFacts>> GetVenueFactsAsync(Tour tour)
    {
        var venueIds = tour.Keypoints
            .Where(keypoint => keypoint.VenueId is not null)
            .Select(keypoint => keypoint.VenueId!.Value)
            .Distinct()
            .ToList();
        var venues = venueIds.Count == 0 ? [] : await _hospitalityApi.GetVenuesAsync(venueIds);

        var facts = new List<VenueFacts>();
        foreach (var venue in venues)
        {
            facts.Add(new VenueFacts(venue.Id, venue.HourlyCapacity, await _paymentApi.IsPremiumAsync(venue.OwnerId)));
        }
        return facts;
    }
}
