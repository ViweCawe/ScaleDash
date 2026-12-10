using BlazorDashboard.Shared.DTO;

namespace Dashboard.AApi.Services
{
    public interface IDashboardService
    {
        Task<List<DashboardCardDTO>> GetDashboardCardsAsync();
        Task<List<DashboardCardDTO>> GetUserDashboardCardsAsync(int userId);
    }
}
