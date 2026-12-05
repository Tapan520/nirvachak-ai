using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Nirvachak_AI.Domain.Entities;
using Nirvachak_AI.Domain.Enums;
using Nirvachak_AI.Infrastructure.Data;
using Nirvachak_AI.Infrastructure.Services;

namespace Nirvachak_AI.Pages.PhoneBanking;

[Authorize(Roles = "Admin,SuperAdmin,CampaignManager,Candidate,FieldWorker,BoothAgent")]
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly IExotelService _exotel;

    public IndexModel(AppDbContext db, UserManager<AppUser> userManager, IExotelService exotel)
    {
        _db = db;
        _userManager = userManager;
        _exotel = exotel;
    }

    public bool IsExotelEnabled { get; set; }

    public List<PhoneCallLog> TodaysCalls { get; set; } = new();
    public List<Voter> PendingCallVoters { get; set; } = new();
    public int TotalCallsToday { get; set; }
    public int TalkedCount { get; set; }
    public int NoAnswerCount { get; set; }
    public int CallBackCount { get; set; }
    public int CallsPageSize { get; } = 50;
    public int PendingPageSize { get; } = 50;
    public int CallsCurrentPage { get; set; } = 1;
    public int PendingCurrentPage { get; set; } = 1;
    public int CallsTotalPages { get; set; }
    public int PendingTotalPages { get; set; }

    [BindProperty(SupportsGet = true)] public int? CallsPage { get; set; }
    [BindProperty(SupportsGet = true)] public int? PendingPage { get; set; }

    public async Task OnGetAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        var isSuperAdmin = user?.Role == UserRole.SuperAdmin;
        int? cId = user?.ConstituencyId;
        CallsCurrentPage = Math.Max(1, CallsPage ?? 1);
        PendingCurrentPage = Math.Max(1, PendingPage ?? 1);
        // Non-SuperAdmin users are always scoped to their own constituency
        var todayStart = DateTime.UtcNow.Date;

        // IgnoreQueryFilters() must be called on the root DbSet BEFORE Include() in EF Core 8
        // so the soft-delete global filter on Voter is properly bypassed for the navigation include.
        IQueryable<PhoneCallLog> callQ = _db.PhoneCallLogs
            .IgnoreQueryFilters()
            .Include(c => c.Voter)
            .AsNoTracking();
        if (!isSuperAdmin && user != null) callQ = callQ.Where(c => c.CalledByUserId == user.Id);
        if (cId.HasValue) callQ = callQ.Where(c => c.ConstituencyId == cId.Value);
        else if (!isSuperAdmin) return; // no constituency and not superadmin — nothing to show

        var todayCallsQ = callQ.Where(c => c.CalledAt >= todayStart);

        TotalCallsToday = await todayCallsQ.CountAsync();
        TalkedCount    = await todayCallsQ.CountAsync(c => c.Outcome == CallOutcome.Talked);
        NoAnswerCount  = await todayCallsQ.CountAsync(c => c.Outcome == CallOutcome.NoAnswer);
        CallBackCount  = await todayCallsQ.CountAsync(c => c.Outcome == CallOutcome.CallBack);

        CallsTotalPages = Math.Max(1, (int)Math.Ceiling(TotalCallsToday / (double)CallsPageSize));
        CallsCurrentPage = Math.Min(CallsCurrentPage, CallsTotalPages);

        TodaysCalls = await todayCallsQ
            .OrderByDescending(c => c.CalledAt)
            .Skip((CallsCurrentPage - 1) * CallsPageSize)
            .Take(CallsPageSize)
            .ToListAsync();

        // Voters with mobile number not yet called today
        IQueryable<Voter> voterQ = _db.Voters.Where(v => !v.IsDeleted && v.MobileNumber != null);
        if (!isSuperAdmin && cId.HasValue) voterQ = voterQ.Where(v => v.ConstituencyId == cId.Value);

        var pendingCallQ = voterQ
            .Where(v => !todayCallsQ.Select(c => c.VoterId).Contains(v.Id)
                && (v.Sentiment == VoterSentiment.Floating || v.Sentiment == VoterSentiment.Unknown));

        var pendingCount = await pendingCallQ.CountAsync();
        PendingTotalPages = Math.Max(1, (int)Math.Ceiling(pendingCount / (double)PendingPageSize));
        PendingCurrentPage = Math.Min(PendingCurrentPage, PendingTotalPages);

        PendingCallVoters = await pendingCallQ
            .OrderBy(v => v.BoothNumber).ThenBy(v => v.SerialNumber)
            .Skip((PendingCurrentPage - 1) * PendingPageSize)
            .Take(PendingPageSize)
            .ToListAsync();

        if (user?.ConstituencyId.HasValue == true)
        {
            try { IsExotelEnabled = await _exotel.IsConfiguredAsync(user.ConstituencyId.Value); }
            catch { IsExotelEnabled = false; } // ExotelConfigs may not be configured — degrade gracefully
        }
    }
}
