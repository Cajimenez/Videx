using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Videx.Application.DTOs.Comment;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Common;
using Videx.Domain.Entities;
using Videx.Domain.Interfaces;

namespace Videx.Infrastructure.Services;

public class CommentService : ICommentService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly IEmailService _email;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<CommentService> _logger;

    public CommentService(
        IUnitOfWork uow,
        IMapper mapper,
        IEmailService email,
        UserManager<ApplicationUser> userManager,
        ILogger<CommentService> logger)
    {
        _uow         = uow;
        _mapper      = mapper;
        _email       = email;
        _userManager = userManager;
        _logger      = logger;
    }

    public async Task<Result<IReadOnlyList<CommentDto>>> GetByVideoIdAsync(Guid videoId, CancellationToken ct = default)
    {
        var comments = await _uow.Repository<Comment>().Query()
            .Include(c => c.User)
            .Where(c => c.VideoId == videoId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(ct);

        return Result<IReadOnlyList<CommentDto>>.Success(_mapper.Map<List<CommentDto>>(comments));
    }

    public async Task<Result<CommentDto>> CreateAsync(CreateCommentDto dto, string userId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Content))
            return Result<CommentDto>.Failure("Comment cannot be empty.");

        if (dto.Content.Length > 1000)
            return Result<CommentDto>.Failure("Comment cannot exceed 1000 characters.");

        var comment = new Comment
        {
            Content  = dto.IsGif ? dto.Content : dto.Content.Trim(),
            IsGif    = dto.IsGif,
            UserId   = userId,
            VideoId  = dto.VideoId
        };

        await _uow.Repository<Comment>().AddAsync(comment, ct);
        await _uow.SaveChangesAsync(ct);

        // Re-fetch with User navigation for the response DTO
        var saved = await _uow.Repository<Comment>().Query()
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.Id == comment.Id, ct);

        // Send notifications only when the comment is on a real stored video
        // (VideoId could be a synthetic segment UUID with no Video row)
        await TrySendCommentNotificationsAsync(comment.VideoId, saved!, userId, ct);

        return Result<CommentDto>.Success(_mapper.Map<CommentDto>(saved!));
    }

    public async Task<Result> DeleteAsync(Guid id, string userId, CancellationToken ct = default)
    {
        var comment = await _uow.Repository<Comment>().GetByIdAsync(id, ct);
        if (comment == null) return Result.Failure("Comment not found.");
        if (comment.UserId != userId) return Result.Failure("Unauthorized.");

        comment.IsDeleted = true;
        await _uow.Repository<Comment>().UpdateAsync(comment, ct);
        await _uow.SaveChangesAsync(ct);
        return Result.Success();
    }

    // ── Email helpers ────────────────────────────────────────────────────────

    private async Task TrySendCommentNotificationsAsync(Guid videoId, Comment comment, string commenterId, CancellationToken ct)
    {
        // Load the real video (if any) — VideoId may be a synthetic segment UUID
        var video = await _uow.Repository<Video>().Query()
            .Include(v => v.Business)
                .ThenInclude(b => b.Owner)
            .FirstOrDefaultAsync(v => v.Id == videoId, ct);

        if (video == null) return;   // synthetic segment — no notifications needed

        await SendCommentNotificationsAsync(video, comment, commenterId, ct);
    }

    private async Task SendCommentNotificationsAsync(Video video, Comment comment, string commenterId, CancellationToken ct)
    {
        try
        {
            var commenter   = comment.User;
            var commenterName = $"{commenter.FirstName} {commenter.LastName}".Trim();
            if (string.IsNullOrEmpty(commenterName)) commenterName = commenter.Email ?? "A user";

            var videoTitle = video.Title;

            // ── 1. Notify the business owner when someone comments on their video ──
            var owner = video.Business?.Owner;
            if (owner != null && owner.Id != commenterId && !string.IsNullOrEmpty(owner.Email))
            {
                var ownerName = $"{owner.FirstName} {owner.LastName}".Trim();
                if (string.IsNullOrEmpty(ownerName)) ownerName = owner.Email;
                var ownerEmailTarget = owner.NotificationEmail ?? owner.Email;

                await _email.SendAsync(
                    ownerEmailTarget,
                    $"New comment on your video — {videoTitle}",
                    BuildOwnerCommentEmail(ownerName, commenterName, videoTitle, comment.Content),
                    ct);
            }

            // ── 2. Notify previous commenters on the same video ──
            // Collect distinct user IDs who commented before (excluding the current commenter and owner already notified)
            var alreadyNotified = new HashSet<string> { commenterId };
            if (owner != null) alreadyNotified.Add(owner.Id);

            var previousCommenterIds = await _uow.Repository<Comment>().Query()
                .Where(c => c.VideoId == video.Id && c.Id != comment.Id && !alreadyNotified.Contains(c.UserId))
                .Select(c => c.UserId)
                .Distinct()
                .ToListAsync(ct);

            foreach (var prevUserId in previousCommenterIds)
            {
                var prevUser = await _userManager.FindByIdAsync(prevUserId);
                if (prevUser == null || string.IsNullOrEmpty(prevUser.Email)) continue;

                var prevUserName = $"{prevUser.FirstName} {prevUser.LastName}".Trim();
                if (string.IsNullOrEmpty(prevUserName)) prevUserName = prevUser.Email;
                var prevEmailTarget = prevUser.NotificationEmail ?? prevUser.Email;

                await _email.SendAsync(
                    prevEmailTarget,
                    $"New comment on a video you participated in — {videoTitle}",
                    BuildPreviousCommenterEmail(prevUserName, commenterName, videoTitle, comment.Content),
                    ct);

                alreadyNotified.Add(prevUserId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending comment notifications for comment {CommentId}", comment.Id);
        }
    }

    // ── HTML email templates ─────────────────────────────────────────────────

    private static string BuildOwnerCommentEmail(string ownerName, string commenterName, string videoTitle, string commentContent) => $"""
        <!DOCTYPE html>
        <html>
        <body style="font-family:Arial,sans-serif;background:#f5f5f5;margin:0;padding:20px;">
          <div style="max-width:560px;margin:0 auto;background:#fff;border-radius:12px;overflow:hidden;box-shadow:0 2px 8px rgba(0,0,0,.08);">
            <div style="background:linear-gradient(135deg,#6c63ff,#4facfe);padding:28px 32px;">
              <h1 style="color:#fff;margin:0;font-size:22px;">💬 New Comment on Your Video</h1>
            </div>
            <div style="padding:28px 32px;">
              <p style="color:#333;font-size:15px;">Hi <strong>{ownerName}</strong>,</p>
              <p style="color:#555;font-size:14px;line-height:1.6;">
                <strong>{commenterName}</strong> left a comment on your video <strong>&ldquo;{videoTitle}&rdquo;</strong>:
              </p>
              <div style="background:#f8f7ff;border-left:4px solid #6c63ff;padding:14px 18px;border-radius:4px;margin:16px 0;">
                <p style="color:#333;font-size:14px;margin:0;font-style:italic;">&ldquo;{commentContent}&rdquo;</p>
              </div>
              <p style="color:#555;font-size:14px;">Log in to Videx to view and reply to this comment.</p>
            </div>
            <div style="background:#f5f5f5;padding:16px 32px;text-align:center;">
              <p style="color:#aaa;font-size:12px;margin:0;">&copy; {DateTime.UtcNow.Year} Videx. All rights reserved.</p>
            </div>
          </div>
        </body>
        </html>
        """;

    private static string BuildPreviousCommenterEmail(string userName, string commenterName, string videoTitle, string commentContent) => $"""
        <!DOCTYPE html>
        <html>
        <body style="font-family:Arial,sans-serif;background:#f5f5f5;margin:0;padding:20px;">
          <div style="max-width:560px;margin:0 auto;background:#fff;border-radius:12px;overflow:hidden;box-shadow:0 2px 8px rgba(0,0,0,.08);">
            <div style="background:linear-gradient(135deg,#6c63ff,#4facfe);padding:28px 32px;">
              <h1 style="color:#fff;margin:0;font-size:22px;">💬 New Activity on a Video You Commented</h1>
            </div>
            <div style="padding:28px 32px;">
              <p style="color:#333;font-size:15px;">Hi <strong>{userName}</strong>,</p>
              <p style="color:#555;font-size:14px;line-height:1.6;">
                <strong>{commenterName}</strong> also commented on <strong>&ldquo;{videoTitle}&rdquo;</strong>, a video you previously commented on:
              </p>
              <div style="background:#f8f7ff;border-left:4px solid #6c63ff;padding:14px 18px;border-radius:4px;margin:16px 0;">
                <p style="color:#333;font-size:14px;margin:0;font-style:italic;">&ldquo;{commentContent}&rdquo;</p>
              </div>
              <p style="color:#555;font-size:14px;">Log in to Videx to join the conversation.</p>
            </div>
            <div style="background:#f5f5f5;padding:16px 32px;text-align:center;">
              <p style="color:#aaa;font-size:12px;margin:0;">&copy; {DateTime.UtcNow.Year} Videx. All rights reserved.</p>
            </div>
          </div>
        </body>
        </html>
        """;
}
