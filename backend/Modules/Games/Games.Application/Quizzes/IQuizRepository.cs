using Games.Domain.Quizzes;

namespace Games.Application.Quizzes;

public interface IQuizRepository
{
    Task<Quiz?> GetByIdAsync(Guid id);
    Task<Quiz?> GetQuestQuizAsync(Guid questId, Guid quizId);
    void Add(Quiz quiz);
    void Remove(Quiz quiz);
}
