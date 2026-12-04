using BookHive.Backend.Repositories;
using BookHive.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BookHive.Services;

public class FollowService : IFollowService
{
    private readonly IFollowRepository _followRepository;

    public FollowService(IFollowRepository followRepository)
    {
        _followRepository = followRepository;
    }

    // following someone you already follow does nothing (no error)
    public async Task FollowAsync(int followerId, int followeeId)
    {
        if (followerId == followeeId)
        {
            throw new ArgumentException("You cannot follow yourself.");
        }

        if (!await _followRepository.UserExistsAsync(followeeId))
        {
            throw new KeyNotFoundException("User was not found.");
        }

        if (await _followRepository.IsFollowingAsync(followerId, followeeId))
        {
            return;
        }

         _followRepository.Add(followerId, followeeId);

        try
        {
            await _followRepository.SaveAsync();
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // a parallel request already saved the same follow, nothing left to do
        }
    }

    // unfollowing someone you do not follow does nothing (no error)
    public async Task UnfollowAsync(int followerId, int followeeId)
    {
        bool removed = await _followRepository.RemoveAsync(followerId, followeeId);

        if (!removed)
        {
            return;
        }

        try
        {
            await _followRepository.SaveAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // a parallel request already removed the same follow, nothing left to do
        }
    }

    public async Task<bool> IsFollowingAsync(int followerId, int followeeId)
    {
        return await _followRepository.IsFollowingAsync(followerId, followeeId);
    }

    public async Task<List<User>> GetFollowersAsync(int userId)
    {
        await EnsureUserExistsAsync(userId);
        return await _followRepository.GetFollowersAsync(userId);
    }

    public async Task<List<User>> GetFollowingAsync(int userId)
    {
        await EnsureUserExistsAsync(userId);
        return await _followRepository.GetFollowingAsync(userId);
    }

    public async Task<(int Followers, int Following)> GetCountsAsync(int userId)
    {
        await EnsureUserExistsAsync(userId);

        int followers = await _followRepository.CountFollowersAsync(userId);
        int following = await _followRepository.CountFollowingAsync(userId);

        return (followers, following);
    }

    private async Task EnsureUserExistsAsync(int userId)
    {
        if (!await _followRepository.UserExistsAsync(userId))
        {
            throw new KeyNotFoundException("User was not found.");
        }
    }

    private static bool IsUniqueViolation(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
        };
    }
}
