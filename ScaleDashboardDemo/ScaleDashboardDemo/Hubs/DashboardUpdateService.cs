
using BlazorDashboard.Shared.DTO;
using Microsoft.AspNetCore.SignalR;
namespace ScaleDashboardDemo.Hubs
{
    public class DashboardUpdateService : BackgroundService
    {
        private readonly IHubContext<DashboardHub> _hubContext;
        public DashboardUpdateService(IHubContext<DashboardHub> hubContext)
        {
            _hubContext = hubContext;
        }
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                // Simulate data update
                var data = new DashboardDataDTO
                {
                    Scale1 = new List<double> { Random.Shared.NextDouble() * 100 },
                    Scale2 = new List<double> { Random.Shared.NextDouble() * 100 },
                    Scale3 = new List<double> { Random.Shared.NextDouble() * 100 }
                };
                await _hubContext.Clients.All.SendAsync("ReceiveDashboardData", data, stoppingToken);
                await Task.Delay(5000, stoppingToken); // Update every 5 seconds
            }
        }
    
    }
}
