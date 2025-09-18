using Microsoft.EntityFrameworkCore;
using ODataRepositories.Models;

namespace ODataRepositories
{
    public class TimeseriesRepository : CRUDRepository<Models.Timeseries>
    {
        private readonly Models.ODataAssignmentContext _context;
        public TimeseriesRepository(Models.ODataAssignmentContext context) : base(context)
        {
            _context = context;
        }

        public async Task<Timeseries?> GetTimeseriesByLocationAndDate(int locationId, DateTime date)
        {
            return await _context.Timeseries.FirstOrDefaultAsync(t => t.LocationId == locationId && t.ReportDate == date);
        }

        public async Task<List<Timeseries>> GetByLocationId(int locationId)
        {
            return await _context.Timeseries.Where(t => t.LocationId == locationId).ToListAsync();
        }

        public async Task<List<Timeseries>> GetAllWithLocationAsync()
        {
            return await _context.Timeseries
                .Include(t => t.Location)
                .ToListAsync();
        }
    }
}
