using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BlazorDashboard.Shared.DTO
{
    public class DashboardCardDTO
    {
        public int Id { get; set; }
        public  string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
    }
}
