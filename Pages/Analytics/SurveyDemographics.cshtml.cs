using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Nirvachak_AI.Domain.Entities;
using Nirvachak_AI.Domain.Enums;
using Nirvachak_AI.Infrastructure.Data;
using System.Text.Json;

namespace Nirvachak_AI.Pages.Analytics;

[Authorize(Roles = "Admin,SuperAdmin,CampaignManager,Candidate,FieldWorker,BoothAgent")]
public class SurveyDemographicsModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public SurveyDemographicsModel(AppDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // ?? Filters ???????????????????????????????????????????????????
    [BindProperty(SupportsGet = true)] public int?    FilterBooth { get; set; }
    [BindProperty(SupportsGet = true)] public string? FilterWard  { get; set; }
    [BindProperty(SupportsGet = true)] public string? FilterTab   { get; set; } = "analytics";
    [BindProperty(SupportsGet = true)] public int?    SelectedConstituencyId { get; set; }
    [BindProperty(SupportsGet = true)] public int CompletedPage { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public int PendingPage { get; set; } = 1;

    public bool IsAdmin       { get; set; }
    public bool CanViewStats  { get; set; }
    public List<Constituency> Constituencies   { get; set; } = new();
    public List<int>    AvailableBooths { get; set; } = new();
    public List<string> AvailableWards  { get; set; } = new();

    // ?? Summary stats ?????????????????????????????????????????????
    public int    TotalVoters    { get; set; }
    public int    CompletedCount { get; set; }
    public double CompletionRate { get; set; }
    public int    CouponsIssued  { get; set; }
    public int    CouponsRedeemed { get; set; }
    public int    PendingCount   { get; set; }

    // ?? Consent counts ????????????????????????????????????????????
    public int ConsentThirdParty { get; set; }
    public int ConsentCampaign   { get; set; }
    public int ConsentWhatsApp   { get; set; }
    public int ConsentScheme     { get; set; }
    public int ConsentAnalytics  { get; set; }

    // ?? Demographic breakdowns ????????????????????????????????????
    public Dictionary<string, int> ByCaste      { get; set; } = new();
    public Dictionary<string, int> ByReligion   { get; set; } = new();
    public Dictionary<string, int> ByEducation  { get; set; } = new();
    public Dictionary<string, int> ByOccupation { get; set; } = new();
    public Dictionary<string, int> ByIncome     { get; set; } = new();
    public Dictionary<string, int> ByAgeBracket { get; set; } = new();
    public Dictionary<string, int> TopConcerns  { get; set; } = new();
    public Dictionary<int, int>    CompletionByBooth { get; set; } = new();

    // ?? Voter completion list ?????????????????????????????????????
    public List<VoterCompletionRow> CompletedVoters { get; set; } = new();
    public List<VoterPendingRow>    PendingVoters   { get; set; } = new();
    public string SurveyBaseUrl { get; set; } = string.Empty;
    public int PageSize { get; } = 100;
    public int TotalCompletedPages { get; set; }
    public int TotalPendingPages { get; set; }
    public int CompletedFrom { get; set; }
    public int CompletedTo { get; set; }
    public int PendingFrom { get; set; }
    public int PendingTo { get; set; }

    public record VoterCompletionRow(
        int VoterId, string Name, string VoterEpic,
        string? MobileNumber, int BoothNumber, string? WardNumber,
        DateTime CompletedAt, bool HasCoupon, string? CouponCode);

    public record VoterPendingRow(
        int VoterId, string Name, string VoterEpic,
        string? MobileNumber, int BoothNumber, string? WardNumber);

    public async Task OnGetAsync()
    {
        var activeTab = (FilterTab ?? "analytics").ToLowerInvariant();
        CompletedPage = Math.Max(1, CompletedPage);
        PendingPage = Math.Max(1, PendingPage);

        var user = await _userManager.GetUserAsync(User);
        IsAdmin      = user?.Role == UserRole.SuperAdmin;
        CanViewStats = user?.Role is UserRole.Admin or UserRole.SuperAdmin or UserRole.CampaignManager or UserRole.Candidate;

        if (IsAdmin)
            Constituencies = await _db.Constituencies.OrderBy(c => c.Name).ToListAsync();

        var cId = IsAdmin ? (SelectedConstituencyId ?? user?.ConstituencyId) : user?.ConstituencyId;

        // Resolve assigned booths for restricted roles
        var assignedBooths = (user?.Role is UserRole.FieldWorker or UserRole.BoothAgent)
            ? (user.AssignedBoothNumbers ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s.Trim(), out var n) ? (int?)n : null)
                .Where(n => n.HasValue).Select(n => n!.Value).ToHashSet()
            : null;

        // Build voter base query scoped to constituency + assigned booths
        IQueryable<Voter> voterQuery = _db.Voters.Where(v => !v.IsDeleted);
        if (cId.HasValue)        voterQuery = voterQuery.Where(v => v.ConstituencyId == cId);
        if (assignedBooths != null && assignedBooths.Count > 0)
            voterQuery = voterQuery.Where(v => assignedBooths.Contains(v.BoothNumber));
        if (FilterBooth.HasValue)
            voterQuery = voterQuery.Where(v => v.BoothNumber == FilterBooth.Value);
        if (!string.IsNullOrEmpty(FilterWard))
            voterQuery = voterQuery.Where(v => v.WardNumber == FilterWard);

        var scopedVoterIds = voterQuery.Select(v => v.Id);

        // Populate filter dropdown options
        AvailableBooths = await voterQuery.Select(v => v.BoothNumber).Distinct().OrderBy(b => b).ToListAsync();
        AvailableWards  = await voterQuery.Where(v => v.WardNumber != null)
                            .Select(v => v.WardNumber!).Distinct().OrderBy(w => w).ToListAsync();

        // Completions within scope
        var completionsInScope = _db.SurveyCompletions.Where(c => scopedVoterIds.Contains(c.VoterId));

        TotalVoters    = await voterQuery.CountAsync();
        CompletedCount = await completionsInScope.CountAsync();
        PendingCount   = TotalVoters - CompletedCount;
        CompletionRate = TotalVoters > 0 ? Math.Round((double)CompletedCount / TotalVoters * 100, 1) : 0;
        CouponsIssued  = await completionsInScope.CountAsync(c => c.CouponId.HasValue);
        CouponsRedeemed = await _db.CouponPools
            .Where(cp => completionsInScope.Select(c => c.CouponId).Contains(cp.Id))
            .CountAsync(cp => cp.IsRedeemed);

        TotalCompletedPages = Math.Max(1, (int)Math.Ceiling(CompletedCount / (double)PageSize));
        TotalPendingPages = Math.Max(1, (int)Math.Ceiling(PendingCount / (double)PageSize));
        CompletedPage = Math.Min(CompletedPage, TotalCompletedPages);
        PendingPage = Math.Min(PendingPage, TotalPendingPages);

        // Consent counts (scoped to these voters)
        if (CanViewStats)
        {
            var consentsQuery = _db.VoterConsents.Where(c => scopedVoterIds.Contains(c.VoterId));
            ConsentThirdParty = await consentsQuery.CountAsync(c => c.AllowThirdPartyAdvertising);
            ConsentCampaign   = await consentsQuery.CountAsync(c => c.AllowCampaignOutreach);
            ConsentWhatsApp   = await consentsQuery.CountAsync(c => c.AllowWhatsAppMessages);
            ConsentScheme     = await consentsQuery.CountAsync(c => c.AllowSchemeNotifications);
            ConsentAnalytics  = await consentsQuery.CountAsync(c => c.AllowDataForAnalytics);

            if (activeTab == "analytics")
            {
                var profilesQuery = _db.VoterProfiles.Where(p => scopedVoterIds.Contains(p.VoterId));

                ByCaste = await profilesQuery
                    .Where(p => p.CasteCategory != null && p.CasteCategory != "")
                    .GroupBy(p => p.CasteCategory!)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .ToDictionaryAsync(x => x.Key, x => x.Count);

                ByReligion = await profilesQuery
                    .Where(p => p.Religion != null && p.Religion != "")
                    .GroupBy(p => p.Religion!)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .ToDictionaryAsync(x => x.Key, x => x.Count);

                ByEducation = await profilesQuery
                    .Where(p => p.Education != null && p.Education != "")
                    .GroupBy(p => p.Education!)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .ToDictionaryAsync(x => x.Key, x => x.Count);

                ByOccupation = await profilesQuery
                    .Where(p => p.Occupation != null && p.Occupation != "")
                    .GroupBy(p => p.Occupation!)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .ToDictionaryAsync(x => x.Key, x => x.Count);

                ByIncome = await profilesQuery
                    .Where(p => p.MonthlyIncomeBracket != null && p.MonthlyIncomeBracket != "")
                    .GroupBy(p => p.MonthlyIncomeBracket!)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .ToDictionaryAsync(x => x.Key, x => x.Count);

                ByAgeBracket = await profilesQuery
                    .Where(p => p.AgeBracket != null && p.AgeBracket != "")
                    .GroupBy(p => p.AgeBracket!)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .ToDictionaryAsync(x => x.Key, x => x.Count);

                var concernRows = await profilesQuery
                    .Where(p => p.PrimaryConcerns != null && p.PrimaryConcerns != "")
                    .Select(p => p.PrimaryConcerns!)
                    .AsNoTracking()
                    .ToListAsync();

                var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (var raw in concernRows)
                {
                    var concerns = JsonSerializer.Deserialize<List<string>>(raw) ?? new();
                    foreach (var c in concerns)
                        counts[c] = counts.GetValueOrDefault(c) + 1;
                }

                TopConcerns = counts.OrderByDescending(x => x.Value)
                    .Take(10)
                    .ToDictionary(x => x.Key, x => x.Value);

                CompletionByBooth = await (
                    from v in voterQuery
                    join c in _db.SurveyCompletions on v.Id equals c.VoterId
                    group c by v.BoothNumber into g
                    select new { BoothNumber = g.Key, Count = g.Count() }
                ).ToDictionaryAsync(x => x.BoothNumber, x => x.Count);
            }
        }

        // Build survey base URL for share links
        var req = HttpContext.Request;
        SurveyBaseUrl = $"{req.Scheme}://{req.Host}/Survey";

        // ?? Paginated completed/pending lists ?????????????????????
        if (activeTab == "completed")
        {
            var completedRows = await (
                from v in voterQuery
                join sc in _db.SurveyCompletions on v.Id equals sc.VoterId
                join cp in _db.CouponPools on sc.CouponId equals (int?)cp.Id into cpj
                from cp in cpj.DefaultIfEmpty()
                orderby v.BoothNumber, v.Name
                select new
                {
                    v.Id,
                    v.Name,
                    v.VoterId,
                    v.MobileNumber,
                    v.BoothNumber,
                    v.WardNumber,
                    sc.CompletedAt,
                    sc.CouponId,
                    CouponCode = cp != null ? cp.CouponCode : null
                }
            )
            .Skip((CompletedPage - 1) * PageSize)
            .Take(PageSize)
            .AsNoTracking()
            .ToListAsync();

            CompletedVoters = completedRows
                .Select(v => new VoterCompletionRow(
                    v.Id,
                    v.Name,
                    v.VoterId,
                    v.MobileNumber,
                    v.BoothNumber,
                    v.WardNumber,
                    v.CompletedAt,
                    v.CouponId.HasValue,
                    v.CouponCode))
                .ToList();

            if (CompletedVoters.Count > 0)
            {
                CompletedFrom = ((CompletedPage - 1) * PageSize) + 1;
                CompletedTo = CompletedFrom + CompletedVoters.Count - 1;
            }
        }

        if (activeTab == "pending")
        {
            var completedIdsSubQuery = completionsInScope.Select(c => c.VoterId);

            PendingVoters = await voterQuery
                .Where(v => !completedIdsSubQuery.Contains(v.Id))
                .OrderBy(v => v.BoothNumber).ThenBy(v => v.Name)
                .Skip((PendingPage - 1) * PageSize)
                .Take(PageSize)
                .Select(v => new VoterPendingRow(
                    v.Id,
                    v.Name,
                    v.VoterId,
                    v.MobileNumber,
                    v.BoothNumber,
                    v.WardNumber))
                .AsNoTracking()
                .ToListAsync();

            if (PendingVoters.Count > 0)
            {
                PendingFrom = ((PendingPage - 1) * PageSize) + 1;
                PendingTo = PendingFrom + PendingVoters.Count - 1;
            }
        }
    }

    public async Task<IActionResult> OnGetExportCompletedCsvAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        var isAdmin = user?.Role == UserRole.SuperAdmin;
        var cId  = isAdmin ? (SelectedConstituencyId ?? user?.ConstituencyId) : user?.ConstituencyId;

        IQueryable<Voter> voterQuery = _db.Voters.Where(v => !v.IsDeleted);
        if (cId.HasValue) voterQuery = voterQuery.Where(v => v.ConstituencyId == cId);
        if (FilterBooth.HasValue) voterQuery = voterQuery.Where(v => v.BoothNumber == FilterBooth.Value);
        if (!string.IsNullOrEmpty(FilterWard)) voterQuery = voterQuery.Where(v => v.WardNumber == FilterWard);

        var voterIds = await voterQuery.Select(v => v.Id).ToListAsync();

        var completions = await _db.SurveyCompletions
            .Where(c => voterIds.Contains(c.VoterId))
            .AsNoTracking().ToListAsync();

        var completedIds = completions.Select(c => c.VoterId).ToHashSet();

        var couponMap = await _db.CouponPools
            .Where(cp => completions.Select(c => c.CouponId).Contains(cp.Id))
            .ToDictionaryAsync(cp => cp.Id, cp => cp.CouponCode);

        var completionMap = completions.ToDictionary(c => c.VoterId, c => c);

        var completed = await voterQuery
            .Where(v => completedIds.Contains(v.Id))
            .OrderBy(v => v.BoothNumber).ThenBy(v => v.Name)
            .Select(v => new { v.Name, v.VoterId, v.MobileNumber, v.BoothNumber, v.WardNumber, v.Id })
            .ToListAsync();

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Name,EPIC No.,Mobile,Booth,Ward,Completed On,Coupon Code");
        foreach (var v in completed)
        {
            var comp      = completionMap.GetValueOrDefault(v.Id);
            var couponId  = comp?.CouponId;
            var coupon    = couponId.HasValue && couponMap.TryGetValue(couponId.Value, out var code) ? code : "";
            var completedOn = comp?.CompletedAt.ToLocalTime().ToString("dd MMM yyyy HH:mm") ?? "";
            sb.AppendLine(string.Join(",",
                $"\"{ v.Name.Replace("\"", "\"\"")}\"",
                v.VoterId,
                v.MobileNumber ?? "",
                v.BoothNumber.ToString(),
                v.WardNumber ?? "",
                completedOn,
                coupon));
        }

        var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
        return File(bytes, "text/csv", $"completed_survey_{DateTime.Today:yyyyMMdd}.csv");
    }

    public async Task<IActionResult> OnGetExportProfilesCsvAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        var isAdmin = user?.Role == UserRole.SuperAdmin;
        var cId  = isAdmin ? (SelectedConstituencyId ?? user?.ConstituencyId) : user?.ConstituencyId;

        IQueryable<Voter> voterQuery = _db.Voters.Where(v => !v.IsDeleted);
        if (cId.HasValue) voterQuery = voterQuery.Where(v => v.ConstituencyId == cId);
        if (FilterBooth.HasValue) voterQuery = voterQuery.Where(v => v.BoothNumber == FilterBooth.Value);
        if (!string.IsNullOrEmpty(FilterWard)) voterQuery = voterQuery.Where(v => v.WardNumber == FilterWard);

        var voterIds = await voterQuery.Select(v => v.Id).ToListAsync();

        var profiles = await _db.VoterProfiles
            .Where(p => voterIds.Contains(p.VoterId))
            .AsNoTracking().ToListAsync();

        var profileMap = profiles.ToDictionary(p => p.VoterId);

        var voters = await voterQuery
            .Where(v => voterIds.Contains(v.Id))
            .OrderBy(v => v.BoothNumber).ThenBy(v => v.Name)
            .Select(v => new { v.Id, v.Name, v.VoterId, v.MobileNumber, v.BoothNumber, v.WardNumber })
            .ToListAsync();

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Name,EPIC No.,Mobile,Booth,Ward,Age Bracket,Caste,Religion,Education,Occupation,Preferred Language,Top Concerns");
        foreach (var v in voters)
        {
            profileMap.TryGetValue(v.Id, out var p);
            var concerns = string.Empty;
            if (p != null && !string.IsNullOrEmpty(p.PrimaryConcerns))
            {
                var list = JsonSerializer.Deserialize<List<string>>(p.PrimaryConcerns!) ?? new();
                concerns = string.Join(" | ", list);
            }
            sb.AppendLine(string.Join(",",
                $"\"{v.Name.Replace("\"", "\"\"")}\"",
                v.VoterId,
                v.MobileNumber ?? "",
                v.BoothNumber.ToString(),
                v.WardNumber ?? "",
                p?.AgeBracket ?? "",
                p?.CasteCategory ?? "",
                p?.Religion ?? "",
                p?.Education ?? "",
                p?.Occupation ?? "",
                p?.PreferredLanguage ?? "",
                $"\"{concerns.Replace("\"", "\"\"")}\""));
        }

        var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
        return File(bytes, "text/csv", $"voter_survey_profiles_{DateTime.Today:yyyyMMdd}.csv");
    }

    public async Task<IActionResult> OnGetExportPendingCsvAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        var isAdmin = user?.Role == UserRole.SuperAdmin;
        var cId = isAdmin ? (SelectedConstituencyId ?? user?.ConstituencyId) : user?.ConstituencyId;

        IQueryable<Voter> voterQuery = _db.Voters.Where(v => !v.IsDeleted);
        if (cId.HasValue) voterQuery = voterQuery.Where(v => v.ConstituencyId == cId);
        if (FilterBooth.HasValue) voterQuery = voterQuery.Where(v => v.BoothNumber == FilterBooth.Value);
        if (!string.IsNullOrEmpty(FilterWard)) voterQuery = voterQuery.Where(v => v.WardNumber == FilterWard);

        var voterIds = await voterQuery.Select(v => v.Id).ToListAsync();
        var completedIds = (await _db.SurveyCompletions
            .Where(c => voterIds.Contains(c.VoterId))
            .Select(c => c.VoterId)
            .ToListAsync()).ToHashSet();

        var pending = await voterQuery
            .Where(v => !completedIds.Contains(v.Id))
            .OrderBy(v => v.BoothNumber).ThenBy(v => v.Name)
            .Select(v => new { v.Name, v.VoterId, v.MobileNumber, v.BoothNumber, v.WardNumber })
            .ToListAsync();

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Name,EPIC No.,Mobile,Booth,Ward");
        foreach (var v in pending)
        {
            sb.AppendLine(string.Join(",",
                $"\"{v.Name.Replace("\"", "\"\"")}\"",
                v.VoterId,
                v.MobileNumber ?? "",
                v.BoothNumber.ToString(),
                v.WardNumber ?? ""));
        }

        var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
        return File(bytes, "text/csv", $"pending_survey_{DateTime.Today:yyyyMMdd}.csv");
    }
}
