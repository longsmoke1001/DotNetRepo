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
    public async Task CreateNoteAsync_ShouldSetUserId()
    {
        using var context = CreateInMemoryContext();
        var service = new NoteService(context);
        var dto = new NoteDto { Title = "Test", Content = "Content", Category = "general" };

        var result = await service.CreateNoteAsync(dto, userId: 1);

        Assert.Equal(1, context.Notes.First().UserId);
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
    public async Task GetNoteByIdAsync_ShouldReturnNoteForCorrectUser()
    {
        using var context = CreateInMemoryContext();
        context.Notes.Add(new Note { Id = 1, UserId = 1, Title = "Test", Content = "Content", Category = NoteCategory.general, CreatedAt = DateTime.Now });
        await context.SaveChangesAsync();

        var service = new NoteService(context);
        var result = await service.GetNoteByIdAsync(id: 1, userId: 1);

        Assert.NotNull(result);
        Assert.Equal("Test", result.Title);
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
    public async Task GetNotesByCategoryPagedAsync_ValidCategory_ShouldReturnNotes()
    {
        using var context = CreateInMemoryContext();
        context.Notes.Add(new Note { Id = 1, UserId = 1, Title = "Test", Content = "Content", Category = NoteCategory.general, CreatedAt = DateTime.Now });
        await context.SaveChangesAsync();

        var service = new NoteService(context);
        var result = await service.GetNotesByCategoryPagedAsync(category: "general", pageNumber: 1, pageSize: 10, userId: 1);

        Assert.Single(result.Items);
    }
    [Fact]
    public async Task GetNotesByCategoryPagedAsync_InvalidCategory_ShouldReturnEmpty()
    {
        using var context = CreateInMemoryContext();
        context.Notes.Add(new Note { Id = 1, UserId = 1, Title = "Test", Content = "Content", Category = NoteCategory.general, CreatedAt = DateTime.Now });
        await context.SaveChangesAsync();

        var service = new NoteService(context);
        var result = await service.GetNotesByCategoryPagedAsync(category: "invalid", pageNumber: 1, pageSize: 10, userId: 1);

        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task SearchNotesAsync_ShouldReturnMatchingNotes()
    {
        using var context = CreateInMemoryContext();
        context.Notes.Add(new Note { Id = 1, UserId = 1, Title = "Test", Content = "Content", Category = NoteCategory.general, CreatedAt = DateTime.Now });
        await context.SaveChangesAsync();

        var service = new NoteService(context);
        var result = await service.SearchNotesAsync(query: "Test", userId: 1);

        Assert.Single(result);
    }

    [Fact]
    public async Task SearchNotesAsync_NoMatchingNotes_ShouldReturnEmpty()
    {
        using var context = CreateInMemoryContext();
        context.Notes.Add(new Note { Id = 1, UserId = 1, Title = "Test", Content = "Content", Category = NoteCategory.general, CreatedAt = DateTime.Now });
        await context.SaveChangesAsync();

        var service = new NoteService(context);
        var result = await service.SearchNotesAsync(query: "NonExistent", userId: 1);

        Assert.Empty(result);
    }
        [Fact]
    public async Task UpdateAsync_ShouldUpdateNote()
    {
        using var context = CreateInMemoryContext();
        context.Notes.Add(new Note { Id = 1, UserId = 1, Title = "Old", Content = "Old Content", Category = NoteCategory.general, CreatedAt = DateTime.Now });
        await context.SaveChangesAsync();

        var service = new NoteService(context);
        var dto = new NoteDto { Title = "Updated", Content = "Updated Content", Category = "general" };

        var result = await service.UpdateAsync(id: 1, dto, userId: 1);

        Assert.True(result);
        var updatedNote = await context.Notes.FindAsync(1);
        Assert.Equal("Updated", updatedNote!.Title);
        Assert.Equal("Updated Content", updatedNote!.Content);
    }
    [Fact]
    public async Task UpdateAsync_NonExistentNote_ShouldReturnFalse()
    {
        using var context = CreateInMemoryContext();
        var service = new NoteService(context);
        var dto = new NoteDto { Title = "Updated", Content = "Updated Content", Category = "general" };

        var result = await service.UpdateAsync(id: 999, dto, userId: 1);

        Assert.False(result);
    }

    [Fact]
    public async Task UpdateAsync_OtherUsersNote_ShouldReturnFalse()
    {
        using var context = CreateInMemoryContext();
        context.Notes.Add(new Note { Id = 1, UserId = 2, Title = "Old", Content = "Old Content", Category = NoteCategory.general, CreatedAt = DateTime.Now });
        await context.SaveChangesAsync();

        var service = new NoteService(context);
        var dto = new NoteDto { Title = "Updated", Content = "Updated Content", Category = "general" };

        var result = await service.UpdateAsync(id: 1, dto, userId: 1);

        Assert.False(result);
    }
    [Fact]
    public async Task DeleteAsync_ShouldDeleteNote()
    {
        using var context = CreateInMemoryContext();
        context.Notes.Add(new Note { Id = 1, UserId = 1, Title = "Test", Content = "Content", Category = NoteCategory.general, CreatedAt = DateTime.Now });
        await context.SaveChangesAsync();

        var service = new NoteService(context);
        var result = await service.DeleteAsync(id: 1, userId: 1);

        Assert.True(result);
        Assert.Null(await context.Notes.FindAsync(1));
    }
    [Fact]
    public async Task DeleteAsync_NonExistentNote_ShouldReturnFalse()
    {
        using var context = CreateInMemoryContext();
        var service = new NoteService(context);

        var result = await service.DeleteAsync(id: 999, userId: 1);

        Assert.False(result);
    }

    [Fact]
    public async Task DeleteAsync_OtherUsersNote_ShouldReturnFalse()
    {
        using var context = CreateInMemoryContext();
        context.Notes.Add(new Note { Id = 1, UserId = 2, Title = "Test", Content = "Content", Category = NoteCategory.general, CreatedAt = DateTime.Now });
        await context.SaveChangesAsync();

        var service = new NoteService(context);
        var result = await service.DeleteAsync(id: 1, userId: 1);

        Assert.False(result);
    }
}
