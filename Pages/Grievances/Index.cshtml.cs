using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Nirvachak_AI.Domain.Entities;
using Nirvachak_AI.Domain.Enums;
using Nirvachak_AI.Infrastructure.Data;

namespace Nirvachak_AI.Pages.Grievances;

[Microsoft.AspNetCore.Authorization.Authorize]
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public IndexModel(AppDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [BindProperty(SupportsGet = true)]
    public int? SelectedConstituencyId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? SelectedWard { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? SelectedBoothNumber { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? PriorityFilter { get; set; }
    [BindProperty(SupportsGet = true)]
    public int Page { get; set; } = 1;

    public List<Constituency> Constituencies { get; set; } = new();
    public List<Ward> Wards { get; set; } = new();
    public List<Booth> Booths { get; set; } = new();
    public List<Grievance> Grievances { get; set; } = new();
    public int OpenCount { get; set; }
    public int InProgressCount { get; set; }
    public int ResolvedCount { get; set; }
    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    private const int PageSize = 50;

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user?.Role == UserRole.FieldWorker || user?.Role == UserRole.BoothAgent)
            return Forbid();
        var isAdmin = user?.Role == UserRole.SuperAdmin;

        if (isAdmin)
            Constituencies = await _db.Constituencies.OrderBy(c => c.Name).ToListAsync();

        int? cId = isAdmin ? SelectedConstituencyId : user?.ConstituencyId;

        // Load wards for drill-down
        if (cId.HasValue)
            Wards = await _db.Wards.Where(w => w.ConstituencyId == cId.Value).OrderBy(w => w.WardNumber).ToListAsync();

        // Load booths for drill-down
        if (cId.HasValue)
        {
            var boothQuery = _db.Booths.Where(b => b.ConstituencyId == cId.Value);
            if (!string.IsNullOrEmpty(SelectedWard))
                boothQuery = boothQuery.Where(b => b.WardNumber == SelectedWard);
            Booths = await boothQuery.OrderBy(b => b.BoothNumber).ToListAsync();
        }

        IQueryable<Grievance> query = _db.Grievances
            .Include(g => g.Constituency)
            .AsNoTracking();

        if (isAdmin)
        {
            if (SelectedConstituencyId.HasValue)
                query = query.Where(g => g.ConstituencyId == SelectedConstituencyId);
        }
        else if (user?.ConstituencyId.HasValue == true)
        {
            query = query.Where(g => g.ConstituencyId == user.ConstituencyId);
        }

        if (!string.IsNullOrEmpty(SelectedWard))
            query = query.Where(g => g.Ward == SelectedWard);
        if (SelectedBoothNumber.HasValue)
            query = query.Where(g => g.BoothNumber == SelectedBoothNumber.Value);
        if (!string.IsNullOrEmpty(PriorityFilter) && Enum.TryParse<GrievancePriority>(PriorityFilter, out var prio))
            query = query.Where(g => g.Priority == prio);

        TotalCount = await query.CountAsync();
        OpenCount = await query.CountAsync(g => g.Status == GrievanceStatus.Open);
        InProgressCount = await query.CountAsync(g => g.Status == GrievanceStatus.InProgress);
        ResolvedCount = await query.CountAsync(g => g.Status == GrievanceStatus.Resolved);

        TotalPages = Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
        CurrentPage = Math.Max(1, Math.Min(Page, TotalPages));

        Grievances = await query
            .OrderByDescending(g => g.ReportedAt)
            .Skip((CurrentPage - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();
        return Page();
    }
}

