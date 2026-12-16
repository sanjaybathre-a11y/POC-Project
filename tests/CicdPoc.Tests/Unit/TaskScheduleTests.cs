using CicdPoc.Core;

namespace CicdPoc.Tests.Unit;

[Trait("Category", "Unit")]
public class TaskScheduleTests
{
    private static readonly DateTime Now = new(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Add_StoresDueDateAndPriority()
    {
        var service = new TaskService();

        var item = service.Add("Ship release", Now.AddDays(2), TaskPriority.High);

        Assert.Equal(Now.AddDays(2), item.DueDate);
        Assert.Equal(TaskPriority.High, item.Priority);
    }

    [Fact]
    public void Add_WithoutScheduleDefaultsToNormalAndNoDueDate()
    {
        var service = new TaskService();

        var item = service.Add("Plain task");

        Assert.Null(item.DueDate);
        Assert.Equal(TaskPriority.Normal, item.Priority);
    }

    [Fact]
    public void GetOverdue_ReturnsOnlyOpenTasksPastDue_MostOverdueFirst()
    {
        var service = new TaskService();
        service.Add("Old", Now.AddDays(-5), TaskPriority.Normal);
        service.Add("Recent", Now.AddDays(-1), TaskPriority.Normal);
        service.Add("Future", Now.AddDays(3), TaskPriority.Normal);
        service.Add("No date");
        var finished = service.Add("Finished late", Now.AddDays(-2), TaskPriority.Normal);
        service.Complete(finished.Id);

        var overdue = service.GetOverdue(Now);

        Assert.Equal(new[] { "Old", "Recent" }, overdue.Select(t => t.Title));
    }

    [Fact]
    public void Find_FiltersByTextPriorityAndDone_AndSortsByPriority()
    {
        var service = new TaskService();
        service.Add("Write report", null, TaskPriority.Low);
        service.Add("Review report", null, TaskPriority.High);
        var done = service.Add("Archive report", null, TaskPriority.Normal);
        service.Complete(done.Id);
        service.Add("Buy milk", null, TaskPriority.High);

        Assert.Equal(new[] { "Review report", "Archive report", "Write report" },
            service.Find("REPORT", null, null).Select(t => t.Title));
        Assert.Equal(new[] { "Review report", "Buy milk" },
            service.Find(null, TaskPriority.High, null).Select(t => t.Title));
        Assert.Equal(new[] { "Archive report" },
            service.Find(null, null, true).Select(t => t.Title));
    }

    [Fact]
    public void Reschedule_ChangesDueDateAndPriority()
    {
        var service = new TaskService();
        var item = service.Add("Move me");

        var changed = service.Reschedule(item.Id, Now.AddDays(7), TaskPriority.High);

        Assert.True(changed);
        var updated = Assert.Single(service.GetAll());
        Assert.Equal(Now.AddDays(7), updated.DueDate);
        Assert.Equal(TaskPriority.High, updated.Priority);
    }

    [Fact]
    public void Reschedule_ReturnsFalseForUnknownId()
    {
        var service = new TaskService();

        Assert.False(service.Reschedule(42, null, TaskPriority.Low));
    }

    [Fact]
    public void GetStats_CountsEachGroup()
    {
        var service = new TaskService();
        service.Add("A", Now.AddDays(-1), TaskPriority.High);
        service.Add("B", Now.AddDays(1), TaskPriority.High);
        var c = service.Add("C", Now.AddDays(-3), TaskPriority.Low);
        service.Complete(c.Id);

        var stats = service.GetStats(Now);

        Assert.Equal(new TaskStats(Total: 3, Done: 1, Open: 2, Overdue: 1, HighPriorityOpen: 2), stats);
    }
}
