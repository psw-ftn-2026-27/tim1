using Exploration.Application.AvailabilitySchedules;
using Exploration.Application.Tours;
using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Application.KeypointAvailabilityEditing;

public sealed class KeypointAvailabilityEditingService
{
    private readonly IAvailabilityScheduleRepository _scheduleRepository;
    private readonly ITourRepository _tourRepository;
    private readonly IUnitOfWork _unitOfWork;

    public KeypointAvailabilityEditingService(
        IAvailabilityScheduleRepository scheduleRepository,
        ITourRepository tourRepository,
        IUnitOfWork unitOfWork)
    {
        _scheduleRepository = scheduleRepository;
        _tourRepository = tourRepository;
        _unitOfWork = unitOfWork;
    }

    // The tour's schedule is created the first time one of its keypoints gets opening hours.
    public async Task SetAsync(Guid tourId, Guid authorId, Guid keypointId, AvailabilityDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);
        var schedule = await _scheduleRepository.GetByTourIdAsync(tourId);
        if (schedule is null)
        {
            schedule = new AvailabilitySchedule(tourId);
            _scheduleRepository.Add(schedule);
        }

        schedule.SetKeypointAvailability(tour, keypointId, dto.AlwaysOpen, dto.StayMinutes,
            dto.WeeklyHours.Select(interval => new OpeningInterval(interval.Day, interval.From, interval.To)).ToList(),
            dto.Exceptions.Select(exception => new AvailabilityException(exception.Date, exception.From, exception.To)).ToList());
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Tour> GetOwnedTourAsync(Guid tourId, Guid authorId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null || tour.AuthorId != authorId)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return tour;
    }
}
