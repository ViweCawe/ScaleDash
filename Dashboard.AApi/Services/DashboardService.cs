using Dashboard.AApi.Models;
using BlazorDashboard.Shared.DTO;

namespace Dashboard.AApi.Services
{
    public class DashboardService : IDashboardService
    {
        List<DashboardCard> _cards = new List<DashboardCard>
        {
            new DashboardCard { Id = 1, Title = "Card 1", Content = "Content for Card 1" },
            new DashboardCard { Id = 2, Title = "Card 2", Content = "Content for Card 2" },
            new DashboardCard { Id = 3, Title = "Card 3", Content = "Content for Card 3" }
        };

        public async Task<List<DashboardCardDTO>> GetDashboardCardsAsync()
        {
            var result = _cards.Select(c => ConvertToDTO(c));
            return await Task.FromResult(result.ToList());
        }

        public DashboardCardDTO ConvertToDTO(DashboardCard card)
        {
            return new DashboardCardDTO
            {
                Id = card.Id,
                Title = card.Title,
                Content = card.Content
            };
        }
    }
}
