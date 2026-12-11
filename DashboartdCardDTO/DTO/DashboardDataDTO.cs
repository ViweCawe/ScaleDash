using System;
using System.Collections.Generic;
using System.Text;

namespace BlazorDashboard.Shared.DTO
{
    public class DashboardDataDTO
    {
        public List<double> Scale1 { get; set; } = new List<double>();
        public List<double> Scale2 { get; set; } = new List<double>();
        public List<double> Scale3 { get; set; } = new List<double>();
    }
    
}
