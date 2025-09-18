using ODataRepositories.Models;

namespace ODataRepositories
{
    public class DailyReportRepository : CRUDRepository<Models.DailyReport>
    {
        private readonly Models.ODataAssignmentContext _context;
        public DailyReportRepository(Models.ODataAssignmentContext context) : base(context)
        {
            _context = context;
        }

        public IQueryable<DailyReport> GetAllDailyReportsAsync()
        {
            return _context.DailyReports.AsQueryable();
        }
    }
}
