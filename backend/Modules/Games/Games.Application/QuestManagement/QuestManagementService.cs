using Games.Application.QuestImages;
using Games.Application.QuestLocationChallenges;
using Games.Application.Quests;
using Games.Application.QuizManagement;
using Games.Application.Quizzes;
using Games.Domain.LocationChallenges;
using Games.Domain.QuestLocationChallenges;
using Games.Domain.Quests;
using QuestReadiness = Games.Domain.Quests.QuestReview;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;

namespace Games.Application.QuestManagement;

public sealed class QuestManagementService
{
    private readonly IQuestRepository _quests;
    private readonly IQuizRepository _quizzes;
    private readonly IQuestLocationChallengeRepository _challenges;
    private readonly QuestImagesQueries _photos;
    private readonly QuestReadiness _review;
    private readonly IUnitOfWork _unitOfWork;

    public QuestManagementService(
        IQuestRepository quests, IQuizRepository quizzes, IQuestLocationChallengeRepository challenges,
        QuestImagesQueries photos, QuestReadiness review, IUnitOfWork unitOfWork)
    {
        _quests = quests;
        _quizzes = quizzes;
        _challenges = challenges;
        _photos = photos;
        _review = review;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateAsync(Guid authorId, SaveQuestDto dto)
    {
        var quest = new Quest(authorId, dto.Name, dto.Description, dto.XpReward);
        _quests.Add(quest);
        await _unitOfWork.SaveChangesAsync();
        return quest.Id;
    }

    public Task UpdateAsync(Guid questId, Guid authorId, SaveQuestDto dto)
    {
        return EditAsync(questId, authorId, async quest =>
        {
            quest.UpdateDetails(dto.Name, dto.Description, dto.XpReward);
            if (quest.QuizId is Guid quizId)
            {
                var quiz = await _quizzes.GetQuestQuizAsync(quest.Id, quizId)
                    ?? throw new NotFoundException("The starting quiz does not exist.");
                quiz.SyncQuestDetails(quest.Name, quest.Description);
            }
        });
    }

    public Task SaveStartingQuizAsync(Guid questId, Guid authorId, SaveStartingQuizDto dto)
    {
        return EditAsync(questId, authorId, async quest =>
        {
            var questions = QuizManagementService.MapQuestions(dto.Questions);
            if (quest.QuizId is null)
            {
                var quiz = new Quiz(quest.Name, quest.Description, 0, questions, dto.Latitude, dto.Longitude, quest.Id);
                _quizzes.Add(quiz);
                quest.SetStartingQuiz(quiz.Id);
                return;
            }

            var startingQuiz = await _quizzes.GetQuestQuizAsync(quest.Id, quest.QuizId.Value)
                ?? throw new NotFoundException("The starting quiz does not exist.");
            startingQuiz.Update(quest.Name, quest.Description, startingQuiz.ExperiencePoints, questions,
                dto.Latitude, dto.Longitude);
        });
    }

    public Task<Guid> AddLocationStepAsync(Guid questId, Guid authorId, SaveQuestLocationStepDto dto)
    {
        return _quests.WithQuestLockAsync(questId, async () =>
        {
            var quest = await GetEditableQuestAsync(questId, authorId);
            await EnsurePhotoAvailableAsync(quest.Id, authorId, dto.PhotoId);

            var challenge = new QuestLocationChallenge(quest.Id, new Location(dto.Latitude, dto.Longitude),
                dto.Task, dto.TextClue, dto.PhotoId);
            quest.AddLocationStep(challenge.Id);
            _challenges.Add(challenge);
            await _unitOfWork.SaveChangesAsync();
            return challenge.Id;
        });
    }

    public Task UpdateLocationStepAsync(Guid questId, Guid stepId, Guid authorId, SaveQuestLocationStepDto dto)
    {
        return EditAsync(questId, authorId, async quest =>
        {
            var challenge = await GetStepAsync(quest.Id, stepId);
            await EnsurePhotoAvailableAsync(quest.Id, authorId, dto.PhotoId);
            challenge.Update(new Location(dto.Latitude, dto.Longitude), dto.Task, dto.TextClue, dto.PhotoId);
        });
    }

    public Task RemoveLocationStepAsync(Guid questId, Guid stepId, Guid authorId)
    {
        return EditAsync(questId, authorId, async quest =>
        {
            var challenge = await GetStepAsync(quest.Id, stepId);
            quest.RemoveLocationStep(challenge.Id);
            _challenges.Remove(challenge);
        });
    }

    public Task ReorderStepsAsync(Guid questId, Guid authorId, ReorderQuestStepsDto dto)
    {
        return EditAsync(questId, authorId, quest =>
        {
            quest.ReorderLocationSteps(dto.StepIds);
            return Task.CompletedTask;
        });
    }

    public Task SubmitForReviewAsync(Guid questId, Guid authorId)
    {
        return EditAsync(questId, authorId, async quest =>
        {
            var quiz = quest.QuizId is Guid quizId ? await _quizzes.GetQuestQuizAsync(quest.Id, quizId) : null;
            var challenges = await _challenges.GetForQuestAsync(quest.Id);
            _review.Submit(quest, quiz, challenges);
        });
    }

    private Task EditAsync(Guid questId, Guid authorId, Func<Quest, Task> edit)
    {
        return _quests.WithQuestLockAsync(questId, async () =>
        {
            var quest = await GetEditableQuestAsync(questId, authorId);
            await edit(quest);
            return await _unitOfWork.SaveChangesAsync();
        });
    }

    private async Task<Quest> GetEditableQuestAsync(Guid questId, Guid authorId)
    {
        var quest = await _quests.GetOwnedAsync(questId, authorId)
            ?? throw new NotFoundException($"Quest {questId} does not exist.");
        quest.EnsureEditable();
        return quest;
    }

    private async Task<QuestLocationChallenge> GetStepAsync(Guid questId, Guid stepId)
    {
        return await _challenges.GetAsync(questId, stepId)
            ?? throw new NotFoundException($"Location step {stepId} does not exist.");
    }

    private async Task EnsurePhotoAvailableAsync(Guid questId, Guid authorId, Guid? photoId)
    {
        if (photoId is Guid id)
        {
            await _photos.GetPhotoAsync(questId, id, authorId);
        }
    }
}
