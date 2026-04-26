using AutoMapper;
using FluentAssertions;
using MockQueryable;
using MockQueryable.Moq;
using Moq;
using Videx.Application.Mappings;
using Videx.Domain.Entities;
using Videx.Domain.Enums;
using Videx.Domain.Interfaces;
using Videx.Infrastructure.Services;
using Xunit;

namespace Videx.Application.Tests.Services;

public class SubscriptionExpirationTests
{
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly Mock<IRepository<Subscription>> _subRepoMock;
    private readonly SubscriptionService _service;

    public SubscriptionExpirationTests()
    {
        _uowMock = new Mock<IUnitOfWork>();
        _subRepoMock = new Mock<IRepository<Subscription>>();
        _uowMock.Setup(u => u.Repository<Subscription>()).Returns(_subRepoMock.Object);

        var config = new MapperConfiguration(cfg => cfg.AddProfile<SubscriptionMappingProfile>());
        var mapper = config.CreateMapper();

        _service = new SubscriptionService(_uowMock.Object, mapper);
    }

    // ── ExpireOverdueSubscriptionsAsync ──────────────────────────────────────

    [Fact]
    public async Task ExpireOverdue_WhenSubscriptionPastBillingDate_MarksExpired()
    {
        // Arrange — one subscription whose NextBillingDate is in the past
        var sub = new Subscription
        {
            Id = Guid.NewGuid(),
            Status = SubscriptionStatus.Active,
            NextBillingDate = DateTime.UtcNow.AddDays(-1)   // overdue
        };

        _subRepoMock.Setup(r => r.Query())
            .Returns(new List<Subscription> { sub }.AsQueryable().BuildMock());

        // Act
        var count = await _service.ExpireOverdueSubscriptionsAsync();

        // Assert
        count.Should().Be(1);
        sub.Status.Should().Be(SubscriptionStatus.Expired);
        sub.EndDate.Should().NotBeNull();
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExpireOverdue_WhenSubscriptionNotYetDue_LeavesActive()
    {
        // Arrange — billing date is still in the future
        var sub = new Subscription
        {
            Id = Guid.NewGuid(),
            Status = SubscriptionStatus.Active,
            NextBillingDate = DateTime.UtcNow.AddDays(10)   // not overdue
        };

        _subRepoMock.Setup(r => r.Query())
            .Returns(new List<Subscription> { sub }.AsQueryable().BuildMock());

        // Act
        var count = await _service.ExpireOverdueSubscriptionsAsync();

        // Assert
        count.Should().Be(0);
        sub.Status.Should().Be(SubscriptionStatus.Active);
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ExpireOverdue_WhenAlreadyCancelled_NotTouched()
    {
        // Arrange — already cancelled, even if past billing date
        var sub = new Subscription
        {
            Id = Guid.NewGuid(),
            Status = SubscriptionStatus.Cancelled,
            NextBillingDate = DateTime.UtcNow.AddDays(-5)
        };

        _subRepoMock.Setup(r => r.Query())
            .Returns(new List<Subscription> { sub }.AsQueryable().BuildMock());

        // Act
        var count = await _service.ExpireOverdueSubscriptionsAsync();

        // Assert — cancelled subscriptions are never re-processed
        count.Should().Be(0);
        sub.Status.Should().Be(SubscriptionStatus.Cancelled);
    }

    [Fact]
    public async Task ExpireOverdue_WhenNoBillingDateSet_LeavesActive()
    {
        // Arrange — subscription with no NextBillingDate (e.g. lifetime / manual)
        var sub = new Subscription
        {
            Id = Guid.NewGuid(),
            Status = SubscriptionStatus.Active,
            NextBillingDate = null
        };

        _subRepoMock.Setup(r => r.Query())
            .Returns(new List<Subscription> { sub }.AsQueryable().BuildMock());

        // Act
        var count = await _service.ExpireOverdueSubscriptionsAsync();

        // Assert — no NextBillingDate means it never auto-expires
        count.Should().Be(0);
        sub.Status.Should().Be(SubscriptionStatus.Active);
    }

    [Fact]
    public async Task ExpireOverdue_ExpiresBatchOfMultipleOverdueSubscriptions()
    {
        // Arrange — 3 overdue, 1 not
        var subs = new List<Subscription>
        {
            new() { Id = Guid.NewGuid(), Status = SubscriptionStatus.Active, NextBillingDate = DateTime.UtcNow.AddDays(-3) },
            new() { Id = Guid.NewGuid(), Status = SubscriptionStatus.Active, NextBillingDate = DateTime.UtcNow.AddDays(-1) },
            new() { Id = Guid.NewGuid(), Status = SubscriptionStatus.Active, NextBillingDate = DateTime.UtcNow.AddDays(-10) },
            new() { Id = Guid.NewGuid(), Status = SubscriptionStatus.Active, NextBillingDate = DateTime.UtcNow.AddDays(15) },  // still valid
        };

        _subRepoMock.Setup(r => r.Query())
            .Returns(subs.AsQueryable().BuildMock());

        // Act
        var count = await _service.ExpireOverdueSubscriptionsAsync();

        // Assert
        count.Should().Be(3);
        subs.Count(s => s.Status == SubscriptionStatus.Expired).Should().Be(3);
        subs.Count(s => s.Status == SubscriptionStatus.Active).Should().Be(1);
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── HasActiveSubscriptionAsync respects billing date ────────────────────

    [Fact]
    public async Task HasActive_WhenBillingDatePassed_ReturnsFalse()
    {
        // Arrange — technically still Active in DB but billing date is past
        var bizId = Guid.NewGuid();
        var sub = new Subscription
        {
            BusinessId = bizId,
            Status = SubscriptionStatus.Active,
            NextBillingDate = DateTime.UtcNow.AddDays(-1)
        };

        _subRepoMock.Setup(r => r.Query())
            .Returns(new List<Subscription> { sub }.AsQueryable().BuildMock());

        // Act
        var result = await _service.HasActiveSubscriptionAsync(bizId);

        // Assert — defence-in-depth: gate closed even before background job runs
        result.Should().BeFalse();
    }

    [Fact]
    public async Task HasActive_WhenBillingDateInFuture_ReturnsTrue()
    {
        var bizId = Guid.NewGuid();
        var sub = new Subscription
        {
            BusinessId = bizId,
            Status = SubscriptionStatus.Active,
            NextBillingDate = DateTime.UtcNow.AddDays(20)
        };

        _subRepoMock.Setup(r => r.Query())
            .Returns(new List<Subscription> { sub }.AsQueryable().BuildMock());

        var result = await _service.HasActiveSubscriptionAsync(bizId);

        result.Should().BeTrue();
    }
}
