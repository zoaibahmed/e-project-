using GiveAid.Models;
using System.Collections.Generic;

namespace GiveAid.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalNGOs { get; set; }
        public int TotalPartners { get; set; }
        public int TotalCauses { get; set; }
        public int TotalDonationsCount { get; set; }
        public decimal TotalDonationsAmount { get; set; }
        public int TotalProgrammes { get; set; }
        public int OpenQueriesCount { get; set; }

        public List<Donation> RecentDonations { get; set; } = new List<Donation>();
        public List<Query> RecentQueries { get; set; } = new List<Query>();
        public List<ProgrammeRegistration> RecentRegistrations { get; set; } = new List<ProgrammeRegistration>();

        // Chart Data Sources
        public Dictionary<string, decimal> DonationsByMonth { get; set; } = new Dictionary<string, decimal>();
        public Dictionary<string, decimal> DonationsByCause { get; set; } = new Dictionary<string, decimal>();
        public Dictionary<string, int> UserRegistrationsByMonth { get; set; } = new Dictionary<string, int>();
        public Dictionary<string, int> ProgrammeRegistrationsByMonth { get; set; } = new Dictionary<string, int>();
    }

    public class ReportViewModel
    {
        public int TotalDonationsCount { get; set; }
        public decimal TotalDonationsAmount { get; set; }
        public int TotalUsers { get; set; }
        public int TotalProgrammeRegistrations { get; set; }

        public List<DonationReportItem> DonationsByCause { get; set; } = new List<DonationReportItem>();
        public List<MonthlyReportItem> MonthlyDonations { get; set; } = new List<MonthlyReportItem>();
        public List<MonthlyReportItem> MonthlyUserRegistrations { get; set; } = new List<MonthlyReportItem>();
        public List<ProgrammeReportItem> ProgrammeRegistrations { get; set; } = new List<ProgrammeReportItem>();
    }

    public class DonationReportItem
    {
        public string CauseName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class MonthlyReportItem
    {
        public string MonthYear { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class ProgrammeReportItem
    {
        public string ProgrammeTitle { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string NGOName { get; set; } = string.Empty;
        public int RegistrationsCount { get; set; }
        public int Capacity { get; set; }
    }
}
