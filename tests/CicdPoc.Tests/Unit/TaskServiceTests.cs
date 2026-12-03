using CicdPoc.Core;

namespace CicdPoc.Tests.Unit;

[Trait("Category", "Unit")]
public class TaskServiceTests
{
    [Fact]
    public void Add_ReturnsTaskWithIncrementingIds()
    {
        var service = new TaskService();

        var first = service.Add("Write tests");
        var second = service.Add("Open a pull request");

        Assert.Equal(1, first.Id);
        Assert.Equal(2, second.Id);
        Assert.False(first.IsDone);
    }

    [Fact]
    public void Add_TrimsTitle()
    {
        var service = new TaskService();

        var item = service.Add("  padded  ");

        Assert.Equal("padded", item.Title);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Add_RejectsEmptyTitle(string? title)
    {
        var service = new TaskService();

        Assert.Throws<ArgumentException>(() => service.Add(title));
    }

    [Fact]
    public void Add_RejectsTitleLongerThanMaximum()
    {
        var service = new TaskService();
        var tooLong = new string('x', TaskService.MaxTitleLength + 1);

        Assert.Throws<ArgumentException>(() => service.Add(tooLong));
    }

    [Fact]
    public void Complete_MarksTaskDone()
    {
        var service = new TaskService();
        var item = service.Add("Merge to develop");

        var result = service.Complete(item.Id);

        Assert.True(result);
        Assert.True(service.GetAll().Single().IsDone);
    }

    [Fact]
    public void Complete_ReturnsFalseForUnknownId()
    {
        var service = new TaskService();

        Assert.False(service.Complete(42));
    }

    [Fact]
    public void Remove_DeletesTask()
    {
        var service = new TaskService();
        var item = service.Add("Delete me");

        var result = service.Remove(item.Id);

        Assert.True(result);
        Assert.Empty(service.GetAll());
    }

    [Fact]
    public void Remove_ReturnsFalseForUnknownId()
    {
        var service = new TaskService();

        Assert.False(service.Remove(42));
    }

    [Fact]
    public void ClearCompleted_RemovesOnlyDoneTasks()
    {
        var service = new TaskService();
        var done = service.Add("Done");
        service.Add("Still open");
        service.Complete(done.Id);

        var removed = service.ClearCompleted();

        Assert.Equal(1, removed);
        Assert.Equal("Still open", service.GetAll().Single().Title);
    }

    [Fact]
    public void ClearCompleted_WithNothingDone_RemovesNothing()
    {
        var service = new TaskService();
        service.Add("Open");

        Assert.Equal(0, service.ClearCompleted());
        Assert.Single(service.GetAll());
    }

    [Fact]
    public void GetAll_ReturnsSnapshotThatLaterChangesDoNotAffect()
    {
        var service = new TaskService();
        service.Add("One");

        var snapshot = service.GetAll();
        service.Add("Two");

        Assert.Single(snapshot);
        Assert.Equal(2, service.GetAll().Count);
    }
}
