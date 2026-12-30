using AutoMapper;
using Social.Application.Blogs;
using Social.Application.Clubs;
using Social.Application.TravelViewing;
using Social.Domain.Blogs;
using Social.Domain.Clubs;
using Social.Domain.Travels;

namespace Social.Application;

public sealed class SocialMapperProfile : Profile
{
    public SocialMapperProfile()
    {
        CreateMap<Blog, BlogDto>();
        CreateMap<Comment, CommentDto>();
        CreateMap<Club, ClubDto>();
        CreateMap<TravelStatistics, TravelStatisticsDto>();
        CreateMap<ChallengeCount, ChallengeCountDto>();
        CreateMap<MonthlyExperience, MonthlyExperienceDto>();
    }
}
