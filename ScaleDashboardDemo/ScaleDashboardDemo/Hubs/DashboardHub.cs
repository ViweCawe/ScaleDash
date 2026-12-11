using BlazorDashboard.Shared.DTO;
using Microsoft.AspNetCore.SignalR;

namespace ScaleDashboardDemo.Hubs
{
    public class DashboardHub : Hub
    {
        public async Task SendDashboardData(DashboardDataDTO data)
        {
            await Clients.All.SendAsync("ReceiveDashboardData", data);
        }
    }

}
