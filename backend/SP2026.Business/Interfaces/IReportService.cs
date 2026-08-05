using Microsoft.AspNetCore.Http;
using SP2026.Business.Models;
using SP2026.Infrastructure.Enums;


namespace SP2026.Business.Interfaces;

public interface IReportService
{
    Task<PagedResult<ReportModel>> GetAllAsync(
        CategoryEnum? category,
        StatusEnum? status,
        string? location,
        string? keyword,
        string? sortBy,
        int page,
        int pageSize);
    Task<ReportModel> GetByIdAsync(Guid id);
    Task<ReportModel> CreateAsync(ReportModel model);
    Task<IEnumerable<CommentModel>> GetCommentsAsync(Guid reportId);
    Task<IEnumerable<ImageModel>> GetImagesAsync(Guid reportId);
    Task UpdateAsync(Guid id, ReportModel model, Guid currentUserId, bool isAdmin);
    Task<IEnumerable<StatusHistoryModel>> GetHistoryAsync(Guid reportId);
    Task DeleteAsync(Guid id, Guid currentUserId, bool isAdmin);
    Task<CommentModel> AddCommentAsync(Guid reportId, CommentModel model);
    Task DuplicateAsync(Guid reportId);
    Task ChangeStatusAsync(Guid reportId, StatusEnum status);
    Task DeleteCommentAsync(Guid commentId);
    Task DeleteImageAsync(Guid imageId, Guid currentUserId, bool isAdmin);
    Task<ImageModel> UploadImageAsync(Guid reportId, IFormFile file, Guid currentUserId, bool isAdmin);
    IQueryable<ReportModel> Query();
    Task<AdminStatsModel> GetStatsAsync();
}
