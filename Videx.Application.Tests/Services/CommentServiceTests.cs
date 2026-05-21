using AutoMapper;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using MockQueryable;
using MockQueryable.Moq;
using Moq;
using Videx.Application.DTOs.Comment;
using Videx.Application.Interfaces.Services;
using Videx.Application.Mappings;
using Videx.Domain.Entities;
using Videx.Domain.Interfaces;
using Videx.Infrastructure.Services;
using Xunit;

namespace Videx.Application.Tests.Services;

public class CommentServiceTests
{
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly Mock<IRepository<Comment>> _repoMock;
    private readonly Mock<IRepository<Video>> _videoRepoMock;
    private readonly Mock<IEmailService> _emailMock;
    private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
    private readonly IMapper _mapper;
    private readonly CommentService _service;

    public CommentServiceTests()
    {
        _uowMock       = new Mock<IUnitOfWork>();
        _repoMock      = new Mock<IRepository<Comment>>();
        _videoRepoMock = new Mock<IRepository<Video>>();

        var config = new MapperConfiguration(cfg => cfg.AddProfile<CommentMappingProfile>());
        _mapper = config.CreateMapper();

        _uowMock.Setup(u => u.Repository<Comment>()).Returns(_repoMock.Object);
        _uowMock.Setup(u => u.Repository<Video>()).Returns(_videoRepoMock.Object);

        _emailMock = new Mock<IEmailService>();

        var store = new Mock<IUserStore<ApplicationUser>>();
        _userManagerMock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        var loggerMock = new Mock<ILogger<CommentService>>();

        _service = new CommentService(
            _uowMock.Object,
            _mapper,
            _emailMock.Object,
            _userManagerMock.Object,
            loggerMock.Object);
    }

    [Fact]
    public async Task GetByVideoIdAsync_ReturnsCommentsForVideo()
    {
        // Arrange
        var videoId = Guid.NewGuid();
        var comments = new List<Comment>
        {
            new Comment { Id = Guid.NewGuid(), Content = "Great video!", VideoId = videoId,
                UserId = "user-1", User = new ApplicationUser { FirstName = "John", LastName = "Doe" } },
            new Comment { Id = Guid.NewGuid(), Content = "Nice", VideoId = videoId,
                UserId = "user-2", User = new ApplicationUser { FirstName = "Jane", LastName = "Smith" } },
            new Comment { Id = Guid.NewGuid(), Content = "Other", VideoId = Guid.NewGuid(),
                UserId = "user-3", User = new ApplicationUser { FirstName = "Other", LastName = "User" } }
        };

        _repoMock.Setup(r => r.Query()).Returns(comments.AsQueryable().BuildMock());

        // Act
        var result = await _service.GetByVideoIdAsync(videoId);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Should().HaveCount(2);
        result.Value.All(c => c.VideoId == videoId).Should().BeTrue();
    }

    [Fact]
    public async Task CreateAsync_WithValidContent_CreatesComment()
    {
        // Arrange
        var videoId = Guid.NewGuid();
        var userId  = "user-1";
        var dto = new CreateCommentDto(videoId, "Great surveillance setup!");

        Comment? savedComment = null;
        _repoMock.Setup(r => r.AddAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()))
            .Callback<Comment, CancellationToken>((c, _) => savedComment = c)
            .Returns(Task.FromResult(new Comment()));

        // Comment re-fetch after save
        _repoMock.Setup(r => r.Query())
            .Returns(() =>
            {
                var commenter = new ApplicationUser { Id = userId, FirstName = "John", LastName = "Doe" };
                var list = savedComment != null
                    ? new List<Comment> { new Comment {
                        Id = savedComment.Id, Content = savedComment.Content,
                        UserId = userId, VideoId = videoId,
                        User  = commenter,
                    }}
                    : new List<Comment>();
                return list.AsQueryable().BuildMock();
            });

        // VideoId is a synthetic segment UUID — no real Video row exists → skip notifications
        _videoRepoMock.Setup(r => r.Query())
            .Returns(new List<Video>().AsQueryable().BuildMock());

        // Act
        var result = await _service.CreateAsync(dto, userId);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()), Times.Once);
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithEmptyContent_ReturnsFailure()
    {
        // Arrange
        var dto = new CreateCommentDto(Guid.NewGuid(), "  ");

        // Act
        var result = await _service.CreateAsync(dto, "user-1");

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("empty");
    }

    [Fact]
    public async Task CreateAsync_WithTooLongContent_ReturnsFailure()
    {
        // Arrange
        var longContent = new string('x', 1001);
        var dto = new CreateCommentDto(Guid.NewGuid(), longContent);

        // Act
        var result = await _service.CreateAsync(dto, "user-1");

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("1000 characters");
    }

    [Fact]
    public async Task DeleteAsync_ByOwner_Succeeds()
    {
        // Arrange
        var commentId = Guid.NewGuid();
        var userId    = "user-1";
        var comment   = new Comment { Id = commentId, UserId = userId, Content = "Test" };

        _repoMock.Setup(r => r.GetByIdAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        // Act
        var result = await _service.DeleteAsync(commentId, userId);

        // Assert
        result.IsSuccess.Should().BeTrue();
        comment.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_ByNonOwner_ReturnsUnauthorized()
    {
        // Arrange
        var commentId = Guid.NewGuid();
        var comment   = new Comment { Id = commentId, UserId = "owner-user", Content = "Test" };

        _repoMock.Setup(r => r.GetByIdAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        // Act
        var result = await _service.DeleteAsync(commentId, "other-user");

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Unauthorized");
    }
}
