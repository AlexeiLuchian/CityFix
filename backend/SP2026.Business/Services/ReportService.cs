using Mapster;
using Microsoft.AspNetCore.Http;
using SP2026.Business.Exceptions;
using SP2026.Business.Interfaces;
using SP2026.Business.Models;
using SP2026.Infrastructure.Entities;
using SP2026.Infrastructure.Enums;
using SP2026.Infrastructure.Repositories;
using SP2026.Infrastructure.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace SP2026.Business.Services;

public class ReportService : IReportService
{
    private readonly IRepository<Report> _repository;
    private readonly IRepository<Comment> _commentRepository;
    private readonly IRepository<Image> _imageRepository;
    private readonly IRepository<StatusHistory> _statusHistoryRepository;
    private readonly IBlobRepository _blobRepository;
    private readonly IRepository<User> _userRepository;
    private readonly IEmailService _emailService;
    public ReportService(
        IRepository<Report> repository,
        IRepository<Comment> commentRepository,
        IRepository<Image> imageRepository,
        IRepository<StatusHistory> statusHistoryRepository,
        IBlobRepository blobRepository,
        IRepository<User> userRepository,
        IEmailService emailService)
    {
        _userRepository = userRepository;
        _repository = repository;
        _commentRepository = commentRepository;
        _imageRepository = imageRepository;
        _statusHistoryRepository = statusHistoryRepository;
        _blobRepository = blobRepository;
        _emailService = emailService;
    }

    public async Task<PagedResult<ReportModel>> GetAllAsync(
        CategoryEnum? category,
        StatusEnum? status,
        string? location,
        string? keyword,
        string? sortBy,
        int page,
        int pageSize
    )
    {
        var reports = await _repository.FindAsync(
            r => true,
            r => r.Images,
            r => r.Comments);

        if (category.HasValue)
            reports = reports.Where(r => r.Category == category.Value);

        if (status.HasValue)
            reports = reports.Where(r => r.Status == status.Value);

        if (!string.IsNullOrEmpty(location))
            reports = reports.Where(r => r.Location.Contains(location, StringComparison.OrdinalIgnoreCase));
        
        if (!string.IsNullOrEmpty(keyword))
            reports = reports.Where(r =>
                r.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                r.Description.Contains(keyword, StringComparison.OrdinalIgnoreCase));

        var totalCount = reports.Count();

        reports = sortBy?.ToLower() == "relevance"
        ? reports.OrderByDescending(r => r.Comments.Count)
        : reports.OrderByDescending(r => r.CreatedAt);

        var items = reports
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(MapToModel);

        return new PagedResult<ReportModel>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        };
    }

    public async Task<ReportModel> GetByIdAsync(Guid id)
    {
        var reports = await _repository.FindAsync(
            r => r.Id == id,
            r => r.Images,
            r => r.Comments);

        var report = reports.FirstOrDefault();

        if (report is null)
            throw new NotFoundException("Report not found");

        return MapToModel(report);
    }

    public async Task<ReportModel> CreateAsync(ReportModel model)
    {
        var romanianTimeZone = TimeZoneInfo.FindSystemTimeZoneById("E. Europe Standard Time");
        var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, romanianTimeZone);

        var report = model.Adapt<Report>();
        report.Id = Guid.NewGuid();


        report.CreatedAt = now;
        report.Status = StatusEnum.Submitted;

        report.StatusHistories.Add(new StatusHistory
        {
            Status = StatusEnum.Submitted,
            ChangedAt = now
        });

        await _repository.AddAsync(report);
        await _repository.SaveChangesAsync();

        return MapToModel(report);

    }

    public async Task<IEnumerable<CommentModel>> GetCommentsAsync(Guid reportId)
    {
        var comments = await _commentRepository.FindAsync(c => c.ReportId == reportId);
        return comments
            .OrderBy(c => c.CreatedAt)
            .Adapt<IEnumerable<CommentModel>>();
    }

    public async Task<IEnumerable<ImageModel>> GetImagesAsync(Guid reportId)
    {
        var images = await _imageRepository.FindAsync(i => i.ReportId == reportId);
        return images.Adapt<IEnumerable<ImageModel>>();
    }

    public async Task UpdateAsync(Guid id, ReportModel model, Guid currentUserId, bool isAdmin)
    {
        var report = await _repository.GetByIdAsync(id) ?? throw new NotFoundException("Report not found");

        if (report.UserId != currentUserId && !isAdmin)
            throw new ForbiddenException("Not your report");

        report.Title = model.Title;
        report.Location = model.Location;
        report.Description = model.Description;
        report.Category = model.Category;

        _repository.Update(report);
        await _repository.SaveChangesAsync();
    }

    public async Task<IEnumerable<StatusHistoryModel>> GetHistoryAsync(Guid reportId)
    {
        var history = await _statusHistoryRepository.FindAsync(h => h.ReportId == reportId);
        return history
            .OrderBy(h => h.ChangedAt)
            .Adapt<IEnumerable<StatusHistoryModel>>();
    }

    public async Task DeleteAsync(Guid id, Guid currentUserId, bool isAdmin)
    {
        var report = await _repository.GetByIdAsync(id) ?? throw new NotFoundException("Report not found");
        
        if (report.UserId != currentUserId && !isAdmin)
            throw new ForbiddenException("Not your report");

        var images = await _imageRepository.FindAsync(i => i.ReportId == id);
        foreach(var image in images)
        {
            await _blobRepository.DeleteImageAsync(image.BlobName);
        }

        _repository.Remove(report);
        await _repository.SaveChangesAsync();
    }

    public async Task<CommentModel> AddCommentAsync(Guid reportId, CommentModel model)
    {
        var report = await _repository.GetByIdAsync(reportId);
        if (report is null)
            throw new NotFoundException("Report not found");

        var comment = model.Adapt<Comment>();
        comment.ReportId = reportId;
        comment.CreatedAt = DateTime.UtcNow;

        await _commentRepository.AddAsync(comment);
        await _commentRepository.SaveChangesAsync();

        return comment.Adapt<CommentModel>();
    }

    public Task DuplicateAsync(Guid reportId)
    {
        return AddCommentAsync(reportId, new CommentModel { Content = "+1 (am si eu problema asta)" });
    }

    public async Task ChangeStatusAsync(Guid reportId, StatusEnum status)
    {
        var report = await _repository.GetByIdAsync(reportId);
        if (report is null)
            throw new NotFoundException("Report not found");

        if ((int)status <= (int)report.Status)
            throw new BusinessException("Status can only move forward.");

        report.Status = status;
        _repository.Update(report);

        var romanianTimeZone = TimeZoneInfo.FindSystemTimeZoneById("E. Europe Standard Time");
        var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, romanianTimeZone);

        var history = new StatusHistory
        {
            ReportId = reportId,
            Status = status,
            ChangedAt = now
        };

        await _statusHistoryRepository.AddAsync(history);
        await _statusHistoryRepository.SaveChangesAsync();

        await _repository.SaveChangesAsync();

        await NotifyStatusChangeAsync(report, status);
    }

    private async Task NotifyStatusChangeAsync(Report report, StatusEnum status)
    {
        var reporter = await _userRepository.GetByIdAsync(report.UserId);
        if (reporter is null || string.IsNullOrWhiteSpace(reporter.Email))
            return;

        var statusLabel = status switch
        {
            StatusEnum.InProgress => "In Progress",
            _ => status.ToString()
        };

        var subject = $"CityFix - your report is now \"{statusLabel}\"";
        var body = $@"
            <p>Hi {reporter.Name},</p>
            <p>The status of your report <strong>""{report.Title}""</strong> has been updated to
               <strong>{statusLabel}</strong>.</p>
            <p>Thank you for helping improve our city.</p>
            <p style=""color:#64748b;font-size:13px;"">- The CityFix team</p>";

        try
        {
            await _emailService.SendEmailAsync(reporter.Email, subject, body);
        }
        catch
        {
            // Email failed - the status change already succeeded, don't break it.
        }
    }

    public async Task DeleteCommentAsync(Guid commentId)
    {
        var comment = await _commentRepository.GetByIdAsync(commentId);
        if (comment == null)
            throw new NotFoundException("Comment not found");

        _commentRepository.Remove(comment);
        await _commentRepository.SaveChangesAsync();
    }

    public async Task DeleteImageAsync(Guid imageId, Guid currentUserId, bool isAdmin)
    {
        var image = await _imageRepository.GetByIdAsync(imageId) ?? throw new NotFoundException("Image not found");

        var report = await _repository.GetByIdAsync(image.ReportId)
        ?? throw new NotFoundException("Report not found");
        if (report.UserId != currentUserId && !isAdmin)
            throw new ForbiddenException("Not your report");


        _imageRepository.Remove(image);
        await _imageRepository.SaveChangesAsync();

        await _blobRepository.DeleteImageAsync(image.BlobName);
    }


    public async Task<ImageModel> UploadImageAsync(Guid reportId, IFormFile file, Guid currentUserId, bool isAdmin)
    {
        Report report = await _repository.GetByIdAsync(reportId) 
            ?? throw new NotFoundException("Report not found");

        Guid guid = Guid.NewGuid();
        string blobName = $"{guid}{Path.GetExtension(file.FileName)}";

        var imageUrl = await _blobRepository.UploadImageAsync(blobName, file);
        var image = new Image
        {
            ReportId = reportId,
            Path = imageUrl,
            BlobName = blobName,
            Id = guid
        };
        await _imageRepository.AddAsync(image);
        await _imageRepository.SaveChangesAsync();
        return image.Adapt<ImageModel>();
    }

    public IQueryable<ReportModel> Query()
    {
        return _repository.Query().Select(r => new ReportModel
        {
            Id = r.Id,
            Title = r.Title,
            Location = r.Location,
            Description = r.Description,
            CreatedAt = r.CreatedAt,
            Status = r.Status,
            Category = r.Category,
            UserId = r.UserId,
            MainImageUrl = r.Images.Select(i => i.Path).FirstOrDefault(),
            CommentsCount = r.Comments.Count
        });
    }

    public async Task<AdminStatsModel> GetStatsAsync()
    {
        var reports = _repository.Query();

        var byStatus = await reports
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        var byCategory = await reports
            .GroupBy(r => r.Category)
            .Select(g => new { Category = g.Key, Count = g.Count() })
            .ToListAsync();

        var overTime = await reports
            .GroupBy(r => r.CreatedAt.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .OrderBy(x => x.Date)
            .ToListAsync();

        var totalReports = await reports.CountAsync();
        var resolved = byStatus.FirstOrDefault(s => s.Status == StatusEnum.Resolved)?.Count ?? 0;
        var totalUsers = await _userRepository.Query().CountAsync();

        return new AdminStatsModel
        {
            TotalReports = totalReports,
            TotalUsers = totalUsers,
            ResolvedReports = resolved,
            ResolutionRate = totalReports == 0 ? 0 : Math.Round((double)resolved / totalReports * 100, 1),
            ByStatus = byStatus.ToDictionary(s => s.Status.ToString(), s => s.Count),
            ByCategory = byCategory.ToDictionary(c => c.Category.ToString(), c => c.Count),
            OverTime = overTime.Select(x => new MonthlyCount
            {
                Month = x.Date.ToString("yyyy-MM-dd"),
                Count = x.Count
            }).ToList()
        };
    }
    private static ReportModel MapToModel(Report report)
    {
        var model = report.Adapt<ReportModel>();
        model.MainImageUrl = report.Images.FirstOrDefault()?.Path;
        model.CommentsCount = report.Comments.Count;
        return model;
    }
}
