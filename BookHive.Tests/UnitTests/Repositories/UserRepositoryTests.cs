using BookHive.Backend.Data;
using BookHive.Backend.Repositories;
using BookHive.Models;
using BookHive.Tests.Helpers;

namespace BookHive.Tests.UnitTests.Repositories;

public class UserRepositoryTests : IDisposable
{
    private readonly BookHiveDbContext _context = TestDbContextFactory.Create();
    private readonly UserRepository _repository;

    public UserRepositoryTests()
    {
        _repository = new UserRepository(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    private User AddUser(string username, string? email = null)
    {
        var user = new User(username, email ?? $"{username}@test.com", "hash");
        _context.Users.Add(user);
        _context.SaveChanges();

        return user;
    }

    [Fact]
    public async Task UsernameExistsAsync_UppercaseInput_FindsLowercaseUser()
    {
        AddUser("alice");

        Assert.True(await _repository.UsernameExistsAsync("ALICE"));
        Assert.False(await _repository.UsernameExistsAsync("bob"));
    }

    [Fact]
    public async Task EmailExistsAsync_MixedCaseInput_FindsLowercaseEmail()
    {
        AddUser("alice", "alice@test.com");

        Assert.True(await _repository.EmailExistsAsync("Alice@Test.com"));
        Assert.False(await _repository.EmailExistsAsync("other@test.com"));
    }

    [Fact]
    public async Task FindByEmailOrUsernameAsync_WhenEmailMatches_ReturnsUser()
    {
        User alice = AddUser("alice", "alice@test.com");

        User? found = await _repository.FindByEmailOrUsernameAsync("ALICE@test.com");

        Assert.Equal(alice.Id, found?.Id);
    }

    [Fact]
    public async Task FindByEmailOrUsernameAsync_WhenUsernameMatches_ReturnsUser()
    {
        User alice = AddUser("alice");

        User? found = await _repository.FindByEmailOrUsernameAsync("Alice");

        Assert.Equal(alice.Id, found?.Id);
    }

    [Fact]
    public async Task FindByEmailOrUsernameAsync_WhenNoMatch_ReturnsNull()
    {
        Assert.Null(await _repository.FindByEmailOrUsernameAsync("nobody"));
    }

    [Fact]
    public async Task FindByIdAsync_ReturnsUserOrNull()
    {
        User alice = AddUser("alice");

        Assert.Equal("alice", (await _repository.FindByIdAsync(alice.Id))?.Username);
        Assert.Null(await _repository.FindByIdAsync(999));
    }

    [Fact]
    public async Task FindByUsernameAsync_UppercaseInput_ReturnsUser()
    {
        User alice = AddUser("alice");

        User? found = await _repository.FindByUsernameAsync("ALICE");

        Assert.Equal(alice.Id, found?.Id);
        Assert.Null(await _repository.FindByUsernameAsync("bob"));
    }

    [Fact]
    public async Task SearchAsync_ReturnsMatchesOrderedByUsername()
    {
        AddUser("carol");
        AddUser("malice");
        AddUser("alice");
        AddUser("bob");

        List<User> result = await _repository.SearchAsync("ALI", 10);

        Assert.Equal(new[] { "alice", "malice" }, result.Select(u => u.Username));
    }

    [Fact]
    public async Task SearchAsync_WhenLimitIsSmaller_ReturnsOnlyLimitedCount()
    {
        AddUser("user1");
        AddUser("user2");
        AddUser("user3");

        List<User> result = await _repository.SearchAsync("user", 2);

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task AddThenSaveAsync_PersistsUser()
    {
        var user = new User("dave", "dave@test.com", "hash");

        _repository.Add(user);
        await _repository.SaveAsync();

        Assert.NotEqual(0, user.Id);
        Assert.True(await _repository.UsernameExistsAsync("dave"));
    }

    [Fact]
    public async Task RemoveThenSaveAsync_DeletesUser()
    {
        User alice = AddUser("alice");

        _repository.Remove(alice);
        await _repository.SaveAsync();

        Assert.False(await _repository.UsernameExistsAsync("alice"));
    }
}
