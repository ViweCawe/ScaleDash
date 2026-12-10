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

        List<DashboardUser> _userCards = new List<DashboardUser>
        {
           new DashboardUser { UserId = 1, CardId = 1 },
           new DashboardUser { UserId = 1, CardId = 2 },
        };

        public async Task UpdateUserDashboard(int userId , List<int> cardIds)
        {
            // Remove existing user cards
            _userCards.RemoveAll(uc => uc.UserId == userId);

            // Add new user cards
            foreach (var cardId in cardIds)
            {
                _userCards.Add(new DashboardUser { UserId = userId, CardId = cardId });
            }
        }

        public  async Task<List<DashboardCardDTO>> GetUserDashboardCardsAsync(int userId)
        {
            var userCardIds = _userCards.Where(uc => uc.UserId == userId).Select(uc => uc.CardId).ToList();
            var cards = from c in _cards 
                        join cu in _userCards on c.Id equals cu.CardId
                        where cu.UserId == userId
                        select ConvertToDTO(c);
            return await Task.FromResult(cards.ToList());
        }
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
