using BookHive.Backend.Data;
using BookHive.Backend.Repositories;
using BookHive.Models;
using BookHive.Tests.Helpers;

namespace BookHive.Tests.UnitTests.Repositories;

public class FollowRepositoryTests : IDisposable
{
    private readonly BookHiveDbContext _context = TestDbContextFactory.Create();
    private readonly FollowRepository _repository;

    public FollowRepositoryTests()
    {
        _repository = new FollowRepository(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    private User AddUser(string username)
    {
        var user = new User(username, $"{username}@test.com", "hash");
        _context.Users.Add(user);
        _context.SaveChanges();

        return user;
    }

    private async Task FollowAsync(User follower, User followee)
    {
        _repository.Add(follower.Id, followee.Id);
        await _repository.SaveAsync();
    }

    [Fact]
    public async Task UserExistsAsync_WhenUserExists_ReturnsTrue()
    {
        User user = AddUser("alice");

        Assert.True(await _repository.UserExistsAsync(user.Id));
    }

    [Fact]
    public async Task UserExistsAsync_WhenUserMissing_ReturnsFalse()
    {
        Assert.False(await _repository.UserExistsAsync(999));
    }

    [Fact]
    public async Task IsFollowingAsync_WhenNotFollowing_ReturnsFalse()
    {
        User alice = AddUser("alice");
        User bob = AddUser("bob");

        Assert.False(await _repository.IsFollowingAsync(alice.Id, bob.Id));
    }

    [Fact]
    public async Task IsFollowingAsync_AfterAdd_ReturnsTrueOnlyInOneDirection()
    {
        User alice = AddUser("alice");
        User bob = AddUser("bob");

        await FollowAsync(alice, bob);

        Assert.True(await _repository.IsFollowingAsync(alice.Id, bob.Id));
        Assert.False(await _repository.IsFollowingAsync(bob.Id, alice.Id));
    }

    [Fact]
    public async Task RemoveAsync_WhenFollowExists_ReturnsTrueAndRemovesFollow()
    {
        User alice = AddUser("alice");
        User bob = AddUser("bob");
        await FollowAsync(alice, bob);

        bool removed = await _repository.RemoveAsync(alice.Id, bob.Id);
        await _repository.SaveAsync();

        Assert.True(removed);
        Assert.False(await _repository.IsFollowingAsync(alice.Id, bob.Id));
    }

    [Fact]
    public async Task RemoveAsync_WhenFollowMissing_ReturnsFalse()
    {
        User alice = AddUser("alice");
        User bob = AddUser("bob");

        Assert.False(await _repository.RemoveAsync(alice.Id, bob.Id));
    }

    [Fact]
    public async Task GetFollowingAsync_ReturnsFollowedUsersOrderedByUsername()
    {
        User alice = AddUser("alice");
        User charlie = AddUser("charlie");
        User bob = AddUser("bob");
        await FollowAsync(alice, charlie);
        await FollowAsync(alice, bob);

        List<User> following = await _repository.GetFollowingAsync(alice.Id);

        Assert.Equal(new[] { "bob", "charlie" }, following.Select(u => u.Username));
    }

    [Fact]
    public async Task GetFollowersAsync_ReturnsFollowersOrderedByUsername()
    {
        User alice = AddUser("alice");
        User charlie = AddUser("charlie");
        User bob = AddUser("bob");
        await FollowAsync(charlie, alice);
        await FollowAsync(bob, alice);

        List<User> followers = await _repository.GetFollowersAsync(alice.Id);

        Assert.Equal(new[] { "bob", "charlie" }, followers.Select(u => u.Username));
    }

    [Fact]
    public async Task GetFollowersAsync_WhenNobodyFollows_ReturnsEmptyList()
    {
        User alice = AddUser("alice");

        Assert.Empty(await _repository.GetFollowersAsync(alice.Id));
    }

    [Fact]
    public async Task CountFollowersAndFollowing_ReturnCorrectNumbers()
    {
        User alice = AddUser("alice");
        User bob = AddUser("bob");
        User charlie = AddUser("charlie");
        await FollowAsync(bob, alice);
        await FollowAsync(charlie, alice);
        await FollowAsync(alice, bob);

        Assert.Equal(2, await _repository.CountFollowersAsync(alice.Id));
        Assert.Equal(1, await _repository.CountFollowingAsync(alice.Id));
        Assert.Equal(0, await _repository.CountFollowersAsync(charlie.Id));
    }
}
