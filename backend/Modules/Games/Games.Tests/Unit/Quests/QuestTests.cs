using FluentAssertions;
using Games.Domain.Quests;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Quests;

public sealed class QuestTests
{
    [Fact]
    public void A_new_quest_is_a_draft_and_a_new_step_goes_last()
    {
        var quest = NewQuest();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        quest.AddLocationStep(first);

        quest.AddLocationStep(second);

        quest.Status.Should().Be(QuestStatus.Draft);
        quest.Steps.Select(step => step.ChallengeId).Should().Equal(first, second);
        quest.Steps.Select(step => step.Position).Should().Equal(0, 1);
    }

    [Fact]
    public void An_existing_step_cannot_be_added_twice()
    {
        var quest = NewQuest();
        var challengeId = Guid.NewGuid();
        quest.AddLocationStep(challengeId);

        var add = () => quest.AddLocationStep(challengeId);

        add.Should().Throw<DomainException>();
        quest.Steps.Should().ContainSingle();
    }

    [Fact]
    public void An_author_can_reorder_every_step_in_a_draft()
    {
        var quest = NewQuest();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        quest.AddLocationStep(first);
        quest.AddLocationStep(second);

        quest.ReorderLocationSteps([second, first]);

        quest.Steps.Select(step => step.ChallengeId).Should().Equal(second, first);
        quest.Steps.Select(step => step.Position).Should().Equal(0, 1);
    }

    [Fact]
    public void A_repeated_step_in_a_new_order_keeps_the_previous_order()
    {
        var quest = NewQuest();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        quest.AddLocationStep(first);
        quest.AddLocationStep(second);

        var reorder = () => quest.ReorderLocationSteps([second, second]);

        reorder.Should().Throw<DomainException>();
        quest.Steps.Select(step => step.ChallengeId).Should().Equal(first, second);
    }

    [Fact]
    public void A_removed_step_leaves_the_remaining_step_in_its_new_position()
    {
        var quest = NewQuest();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        quest.AddLocationStep(first);
        quest.AddLocationStep(second);

        quest.RemoveLocationStep(first);

        var remaining = quest.Steps.Should().ContainSingle().Which;
        remaining.ChallengeId.Should().Be(second);
        remaining.Position.Should().Be(0);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_quest_can_be_edited_again_once_returned_for_revision(bool returned)
    {
        var quest = NewQuest();
        QuestReviewTests.SubmitReadyQuest(quest);
        if (returned)
        {
            quest.ReturnForRevision("Clarify the second clue.");
        }

        var edit = () => quest.UpdateDetails("A clearer name", "A clearer description.", 20);

        if (returned)
        {
            edit.Should().NotThrow();
            quest.Name.Should().Be("A clearer name");
        }
        else
        {
            edit.Should().Throw<DomainException>();
            quest.Name.Should().Be("Town walk");
        }
    }

    private static Quest NewQuest() => new(Guid.NewGuid(), "Town walk", "Find the clock.", 10);
}
