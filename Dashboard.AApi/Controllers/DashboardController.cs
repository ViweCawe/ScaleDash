using Dashboard.AApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Dashboard.AApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DashboardController(IDashboardService _service) : ControllerBase
    {
        [HttpGet("GetAllCards")]
        public async Task<IActionResult> GetAllCards()
        {
            var result = await _service.GetDashboardCardsAsync();
            return Ok(result);
        }


        [HttpGet("GetUserDashboardCards/{userId}")]
        public async Task<IActionResult> GetUserDashboardCards(int userId)
        {
            var result = await _service.GetUserDashboardCardsAsync(userId);
            return Ok(result);
        }

        [HttpPost("UpdateUserDashboard/{userId}")]
        public async Task<IActionResult> UpdateUserDashboard(int userId, [FromBody] List<int> cardIds)
        {
            await _service.UpdateUserDashboard(userId, cardIds);
            return Ok();
        }
    }
}
