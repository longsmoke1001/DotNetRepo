using Microsoft.EntityFrameworkCore;
using PersonalNotesApi.Data;
using PersonalNotesApi.DTOs;
using PersonalNotesApi.Models;
using PersonalNotesApi.Services;
using Xunit;

public class NoteServiceTests
{
    private AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task GetNotesPagedAsync_PageNumberZero_ShouldCorrectToOne()
    {
        using var context = CreateInMemoryContext();
        context.Notes.Add(new Note { Id = 1, UserId = 1, Title = "Test", Content = "Content", Category = NoteCategory.general, CreatedAt = DateTime.Now });
        await context.SaveChangesAsync();

        var service = new NoteService(context);
        var result = await service.GetNotesPagedAsync(pageNumber: 0, pageSize: 10, userId: 1);

        Assert.Equal(1, result.PageNumber);
    }

    [Fact]
    public async Task CreateNoteAsync_InvalidCategory_ShouldFallbackToGeneral()
    {
        using var context = CreateInMemoryContext();
        var service = new NoteService(context);
        var dto = new NoteDto { Title = "Test", Content = "Content", Category = "invalid" };

        var result = await service.CreateNoteAsync(dto, userId: 1);

        Assert.Equal("general", result.Category);
    }

    [Fact]
    public async Task GetNoteByIdAsync_OtherUsersNote_ShouldReturnNull()
    {
        using var context = CreateInMemoryContext();
        context.Notes.Add(new Note { Id = 1, UserId = 2, Title = "Other", Content = "Content", Category = NoteCategory.general, CreatedAt = DateTime.Now });
        await context.SaveChangesAsync();

        var service = new NoteService(context);
        var result = await service.GetNoteByIdAsync(id: 1, userId: 1);

        Assert.Null(result);
    }
}